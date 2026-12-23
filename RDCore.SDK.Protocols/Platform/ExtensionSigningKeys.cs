namespace RDCore.SDK.Platform;

/// <summary>
/// Whether packages signed with a key are installed, or only those installed already are loaded.
/// </summary>
public enum ExtensionSigningKeyState
{
    /// <summary>
    /// A package signed with the key is installed, and loaded.
    /// </summary>
    InUse,
    /// <summary>
    /// A package signed with the key is no longer installed. An installed extension signed with it is still loaded.
    /// </summary>
    Retired,
}

/// <summary>
/// The public part of a key that signs extension packages (<see cref="ExtensionSignature"/>).
/// </summary>
/// <param name="Id">The key's id, which a signature names; compared by case.</param>
/// <param name="PublicKey">The base64 of the ECDSA P-256 public key, as a DER <c>SubjectPublicKeyInfo</c>: the lines of a PEM
/// <c>PUBLIC KEY</c>, joined.</param>
/// <param name="State">Whether packages signed with the key are installed.</param>
public sealed record ExtensionSigningKey(string Id, string PublicKey, ExtensionSigningKeyState State);

/// <summary>
/// The keys whose signatures the platform accepts on an extension package.
/// </summary>
public static class ExtensionSigningKeys
{
    /// <summary>
    /// The platform's keys: those in use, the current one and the next, and those retired.
    /// </summary>
    /// <remarks>
    /// While the list is empty, every signature is by a key the platform doesn't know (<see cref="ExtensionSignatureState.UnknownKey"/>), so
    /// no signed package is installed or loaded.
    /// </remarks>
    public static IReadOnlyList<ExtensionSigningKey> Platform { get; } =
    [
        // the author's public keys go here, and nowhere else, one line each:
        // new("<id>", "<base64 of the public key>", ExtensionSigningKeyState.InUse),
        // a key is never removed to retire it: its state becomes Retired, so that the extensions it signed still load.
    ];
}
