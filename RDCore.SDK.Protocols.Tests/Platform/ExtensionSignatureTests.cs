using System.Security.Cryptography;
using System.Text;
using RDCore.SDK.Platform;

namespace RDCore.Tests.Platform;

/// <summary>
/// The signature file of an extension signs the exact bytes of its manifest, with a key the platform knows.
/// </summary>
/// <remarks>
/// The key pair is invented, and its private part was not kept. OpenSSL made the signature, so that the format is checked against another
/// implementation than the one that reads it.
/// </remarks>
[TestClass]
public sealed class ExtensionSignatureTests
{
    private const string Manifest = "{\"Title\":\"RDCore.Web\"}";
    private const string PublicKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAESPYlXWl050mI87axEUQRpkX+wRFRrOVgX9ysn9rCP5xzZsloJRj57N2MDITSR7x8Ia9YA4qpYlbR8uq/MgmWdQ==";
    private const string Signature = "nd5/Bv3uKuqO0QgSXIJDAOCRgQ5JExtnjykStjMI3vlUG8zLFsFPgst2C4wrNP4B7va3hAeALt2nAF4Las4TQQ==";
    private const string DerSignature =
        "MEUCIQCd3n8G/e4q6o7RCBJcgkMA4JGBDkkTG2ePKRK2Mwje+QIgVBvMyxbBT4LLdguMKzT+Ae72t4QHgC7dpwBeC2rOE0E=";
    private const string SignatureFile = "{\"keyId\":\"test-1\",\"signature\":\"" + Signature + "\"}";

    private static ExtensionSignatureState Verify(string manifest, string? signatureFile,
        ExtensionSigningKeyState state = ExtensionSigningKeyState.InUse) =>
        ExtensionSignature.Verify(Encoding.UTF8.GetBytes(manifest), signatureFile is null ? null : Encoding.UTF8.GetBytes(signatureFile),
            [new("test-1", PublicKey, state)]);

    // openssl dgst -sha256, of the line and the manifest.
    [TestMethod]
    public void TheDigest_IsOfTheFormatsLineThenTheManifest()
        => Assert.AreEqual("8EAFDCC7DB7FE68960BBC600DD9471D51F203E5414E9703810E15D4A0B333283",
            Convert.ToHexString(ExtensionSignature.Digest(Encoding.UTF8.GetBytes(Manifest))));

    [TestMethod]
    [DataRow(SignatureFile, ExtensionSignatureState.Valid, DisplayName = "signed")]
    [DataRow("{\"note\":[1],\"signature\":\"" + Signature + "\",\"keyId\":\"test-1\"}", ExtensionSignatureState.Valid, DisplayName = "another member")]
    [DataRow(null, ExtensionSignatureState.NotSigned, DisplayName = "no file")]
    [DataRow("{\"keyId\":\"TEST-1\",\"signature\":\"" + Signature + "\"}", ExtensionSignatureState.UnknownKey, DisplayName = "a key of another case")]
    [DataRow("{\"keyId\":\"test-1\",\"signature\":\"" + DerSignature + "\"}", ExtensionSignatureState.Invalid, DisplayName = "the DER form")]
    [DataRow("{\"keyId\":\"test-1\",\"signature\":\"\"}", ExtensionSignatureState.Invalid, DisplayName = "an empty signature")]
    [DataRow("{\"keyId\":\"test-1\",\"signature\":\"not base64\"}", ExtensionSignatureState.Invalid, DisplayName = "not base64")]
    [DataRow("{\"keyId\":\"test-1\"}", ExtensionSignatureState.Invalid, DisplayName = "no signature")]
    [DataRow("{\"signature\":\"" + Signature + "\"}", ExtensionSignatureState.Invalid, DisplayName = "no key")]
    [DataRow("null", ExtensionSignatureState.Invalid, DisplayName = "null")]
    [DataRow("", ExtensionSignatureState.Invalid, DisplayName = "an empty file")]
    public void ASignatureFile_SaysWhetherTheManifestIsSigned(string? signatureFile, ExtensionSignatureState expected)
        => Assert.AreEqual(expected, Verify(Manifest, signatureFile));

    // each reads as the same title: the bytes are what is signed.
    [TestMethod]
    [DataRow("{\"Title\": \"RDCore.Web\"}", DisplayName = "a space")]
    [DataRow("{\"title\":\"RDCore.Web\"}", DisplayName = "a member of another case")]
    [DataRow("{\"Title\":\"RDCore.Other\",\"Title\":\"RDCore.Web\"}", DisplayName = "a member twice")]
    public void ASignature_IsOfTheManifestsExactBytes(string manifest)
        => Assert.AreEqual(ExtensionSignatureState.Invalid, Verify(manifest, SignatureFile));

    [TestMethod]
    public void ASignatureByARetiredKey_IsToldFromOneInUse_AndIsStillChecked()
    {
        Assert.AreEqual(ExtensionSignatureState.RetiredKey, Verify(Manifest, SignatureFile, ExtensionSigningKeyState.Retired));
        Assert.AreEqual(ExtensionSignatureState.Invalid, Verify("{}", SignatureFile, ExtensionSigningKeyState.Retired));
    }

    [TestMethod]
    public void WithNoKeys_NoSignatureIsAccepted()
        => Assert.AreEqual(ExtensionSignatureState.UnknownKey,
            ExtensionSignature.Verify(Encoding.UTF8.GetBytes(Manifest), Encoding.UTF8.GetBytes(SignatureFile), []));

    [TestMethod]
    public void AFileLongerThanTheLargestRead_IsNotASignature()
    {
        Assert.AreEqual(ExtensionSignatureState.Valid, Verify(Manifest, SignatureFile.PadRight(ExtensionSignature.MaxBytes)));
        Assert.AreEqual(ExtensionSignatureState.Invalid, Verify(Manifest, SignatureFile.PadRight(ExtensionSignature.MaxBytes + 1)));
    }

    // a key pasted wrong would refuse, or fail on, every package signed with it. The invented key is checked too, as the list may be empty.
    [TestMethod]
    public void ThePlatformsKeys_ArePublicKeysOnP256_EachWithItsOwnId()
    {
        CollectionAssert.AllItemsAreUnique(ExtensionSigningKeys.Platform.Select(key => key.Id).ToArray());
        foreach (var key in ExtensionSigningKeys.Platform.Append(new("test-1", PublicKey, ExtensionSigningKeyState.InUse)))
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(key.PublicKey), out _);
            Assert.AreEqual(ECCurve.NamedCurves.nistP256.Oid.Value, ecdsa.ExportParameters(includePrivateParameters: false).Curve.Oid.Value, key.Id);
        }

        Assert.AreSame(ExtensionSigningKeys.Platform, new ExtensionInstallRules { AllowedTitles = [] }.Keys);
    }
}
