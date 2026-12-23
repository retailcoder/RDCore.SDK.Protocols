using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RDCore.SDK.Platform;

/// <summary>
/// What the signature of an extension's manifest says of it (<see cref="ExtensionSignature.Verify"/>).
/// </summary>
public enum ExtensionSignatureState
{
    /// <summary>
    /// There is no signature.
    /// </summary>
    NotSigned,
    /// <summary>
    /// The manifest is signed with a key in use.
    /// </summary>
    Valid,
    /// <summary>
    /// The manifest is signed with a retired key (<see cref="ExtensionSigningKeyState.Retired"/>).
    /// </summary>
    RetiredKey,
    /// <summary>
    /// The signature names a key that is not among those given: it can't be checked.
    /// </summary>
    UnknownKey,
    /// <summary>
    /// The signature is not one of the manifest, or its file is not a signature file.
    /// </summary>
    Invalid,
}

/// <summary>
/// The signature of an extension package: a file beside the manifest, <see cref="FileName"/>, which signs the manifest's exact bytes.
/// </summary>
/// <remarks>
/// <para>
/// The manifest lists the hash of every other file (<see cref="ExtensionFileHashes"/>), with the extension's title, version, SDK and system,
/// so its signature covers the whole package.
/// </para>
/// <para>
/// The file is a JSON object of two strings, in UTF-8 without a byte order mark: <c>keyId</c>, the id of the key
/// (<see cref="ExtensionSigningKey.Id"/>), and <c>signature</c>, the base64 of the signature. Other members are ignored.
/// </para>
/// <para>
/// The signature is ECDSA on the P-256 curve, of <see cref="Digest"/>, as its two numbers of 32 bytes side by side (IEEE P1363). Azure Key
/// Vault returns that form for <c>ES256</c>. The DER form, which OpenSSL writes, is refused.
/// </para>
/// </remarks>
public static class ExtensionSignature
{
    /// <summary>
    /// The name of the signature file, in the extension's folder and at the root of its package.
    /// </summary>
    public const string FileName = "extension.signature.json";

    /// <summary>
    /// The largest signature file that is read, in bytes: 4 KiB. A longer one is <see cref="ExtensionSignatureState.Invalid"/>.
    /// </summary>
    public const int MaxBytes = 4 << 10;

    // signed before the manifest, so that a signature the key made for anything else is never one of a manifest.
    private static ReadOnlySpan<byte> Purpose => "RDCore extension manifest, signature format 1\n"u8;

    /// <summary>
    /// The digest that is signed: the SHA-256 of the line <c>RDCore extension manifest, signature format 1</c>, ended by a line feed, then the
    /// manifest's bytes.
    /// </summary>
    /// <param name="manifest">The content of the manifest's file, byte for byte.</param>
    public static byte[] Digest(ReadOnlySpan<byte> manifest)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Purpose);
        hash.AppendData(manifest);
        return hash.GetHashAndReset();
    }

    /// <summary>
    /// Checks the signature of an extension's manifest.
    /// </summary>
    /// <param name="manifest">The content of the manifest's file, byte for byte. The caller parses these same bytes, and doesn't read the file
    /// again.</param>
    /// <param name="signatureFile">The content of the signature file; null when there is none.</param>
    /// <param name="keys">The keys that are accepted, such as <see cref="ExtensionSigningKeys.Platform"/>.</param>
    /// <returns>What the signature says. The hashes the manifest lists are not checked here (<see cref="ExtensionFileHashes.Match"/>).</returns>
    /// <exception cref="CryptographicException">The key the signature names is not a public key.</exception>
    /// <exception cref="FormatException">The key the signature names is not base64.</exception>
    public static ExtensionSignatureState Verify(ReadOnlySpan<byte> manifest, byte[]? signatureFile, IReadOnlyList<ExtensionSigningKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (signatureFile is null)
        {
            return ExtensionSignatureState.NotSigned;
        }

        if (Parse(signatureFile) is not { KeyId: { } id, Signature: { } signature })
        {
            return ExtensionSignatureState.Invalid;
        }

        if (keys.FirstOrDefault(key => string.Equals(key.Id, id, StringComparison.Ordinal)) is not { } signer)
        {
            return ExtensionSignatureState.UnknownKey;
        }

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(signer.PublicKey), out _);
        if (!ecdsa.VerifyHash(Digest(manifest), signature, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        {
            return ExtensionSignatureState.Invalid;
        }

        return signer.State is ExtensionSigningKeyState.InUse ? ExtensionSignatureState.Valid : ExtensionSignatureState.RetiredKey;
    }

    private static SignatureFile? Parse(byte[] content)
    {
        try
        {
            return content.Length > MaxBytes ? null : JsonSerializer.Deserialize<SignatureFile>(content);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record SignatureFile(
        [property: JsonPropertyName("keyId")] string? KeyId,
        [property: JsonPropertyName("signature")] byte[]? Signature);
}
