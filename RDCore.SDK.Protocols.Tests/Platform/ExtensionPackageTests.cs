using System.IO.Compression;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RDCore.SDK.Platform;

namespace RDCore.Tests.Platform;

/// <summary>
/// An extension package, the zip an extension's release attaches for one system, is installed into a platform's <c>Extensions</c> folder,
/// in a folder named by its title, when it was built for the platform's system and an RDCore.SDK compatible with the platform's. Installed
/// extensions are removed, listed, and carried into the next version deployed.
/// </summary>
[TestClass]
public sealed class ExtensionPackageTests
{
    private const string Title = "RDCore.Web";
    private const string Executable = "RDCore.Web.Host";
    private const string Rid = "linux-x64";
    private static readonly PlatformVersion Sdk = PlatformVersion.Parse("0.3.1-alpha");

    private string _folder = null!;
    private string _extensions = null!;

    [TestInitialize]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "RDCore", "extension-package", Guid.NewGuid().ToString("N"));
        _extensions = Path.Combine(_folder, "versions", "0.3.1", "Extensions");
        Directory.CreateDirectory(Path.Combine(_extensions, PlatformManifest.DefaultCoreExtension));
        File.WriteAllText(Path.Combine(_extensions, PlatformManifest.DefaultCoreExtension, ExtensionPackageManifest.FileName), "{}");
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private ExtensionTarget Target(string? extensions = null, string rid = Rid) =>
        new(extensions ?? _extensions, Sdk, rid, PlatformManifest.DefaultCoreExtension);

    /// <summary>
    /// An extension package to write: its manifest's members, its executable and one more file, and the hashes its manifest lists of them,
    /// which a test may leave out, make one of them different, list a file it does not hold, or hold a file it does not list or one twice.
    /// </summary>
    public sealed record Package(string Title = Title, string Version = "1.0.0.0", string? SdkVersion = "0.3.0", string? Rid = Rid,
        string Name = Executable, string Content = "host", string? Hash = null, bool WithExecutable = true, bool WithManifest = true,
        string? ExtraEntry = "lib/RDCore.Web.dll", bool WithFileHashes = true, bool ExtraChanged = false, string? Missing = null,
        string? Unlisted = null, bool ExtraTwice = false, Signer? SignedBy = null, string? Also = null, string AlsoContent = "",
        bool ExtraIsLink = false);

    /// <summary>
    /// What signs a package to write: an invented key, or none, for a signature file that is not one.
    /// </summary>
    public enum Signer { InUse, Retired, Unknown, None }

    private static readonly Dictionary<Signer, ECDsa> SigningKeys = new[] { Signer.InUse, Signer.Retired, Signer.Unknown }
        .ToDictionary(signer => signer, _ => ECDsa.Create(ECCurve.NamedCurves.nistP256));

    private static ExtensionSigningKey KeyOf(Signer signer, ExtensionSigningKeyState state) =>
        new(signer.ToString(), Convert.ToBase64String(SigningKeys[signer].ExportSubjectPublicKeyInfo()), state);

    private static ExtensionInstallRules Rules(params string[] allowed) => new()
    {
        AllowedTitles = allowed,
        AllowUnsigned = true,
        Keys = [KeyOf(Signer.InUse, ExtensionSigningKeyState.InUse), KeyOf(Signer.Retired, ExtensionSigningKeyState.Retired)],
    };

    private static string SignatureJson(Signer signer, string manifest) => signer is Signer.None
        ? "{ \"keyId\": "
        : JsonSerializer.Serialize(new
        {
            keyId = signer.ToString(),
            signature = SigningKeys[signer].SignHash(ExtensionSignature.Digest(Encoding.UTF8.GetBytes(manifest))),
        });

    private static string HashOf(string content) => Convert.ToBase64String(SHA512.HashData(Encoding.UTF8.GetBytes(content)));

    // the manifest describe-ext writes, PascalCase, with the members an installer does not read.
    private static string ManifestJson(Package package)
    {
        var manifest = new Dictionary<string, object?>
        {
            ["Name"] = package.Name,
            ["Title"] = package.Title,
            ["Version"] = package.Version,
            ["Publisher"] = "Rubberduck VBA",
            ["FileHash"] = package.Hash ?? HashOf(package.Content),
            ["Capabilities"] = Array.Empty<object>(),
            ["SdkVersion"] = package.SdkVersion,
            ["RuntimeIdentifier"] = package.Rid,
        };
        if (package.WithFileHashes)
        {
            var hashes = new Dictionary<string, string>();
            if (package.WithExecutable)
            {
                hashes[package.Name] = HashOf(package.Content);
            }

            if (package.ExtraEntry is { } extra)
            {
                hashes[extra] = HashOf(package.ExtraChanged ? "library, changed" : "library");
            }

            if (package.Missing is { } missing)
            {
                hashes[missing] = HashOf("missing");
            }

            manifest["FileHashes"] = hashes;
        }

        return JsonSerializer.Serialize(manifest);
    }

    private string Zip(Package package)
    {
        var path = Path.Combine(_folder, $"{Guid.NewGuid():N}.zip");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        void Add(string name, string content, bool link = false)
        {
            var entry = archive.CreateEntry(name);
            if (link)
            {
                // the Unix mode of a symbolic link, whose content is the path it leads to.
                entry.ExternalAttributes = 0xA1FF << 16;
            }

            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }

        if (package.WithManifest)
        {
            Add(ExtensionPackageManifest.FileName, ManifestJson(package));
        }

        if (package.SignedBy is { } signer)
        {
            Add(ExtensionSignature.FileName, SignatureJson(signer, ManifestJson(package)));
        }

        if (package.WithExecutable)
        {
            Add(package.Name, package.Content);
        }

        if (package.ExtraEntry is { } extra)
        {
            Add(extra, "library", package.ExtraIsLink);
            if (package.ExtraTwice)
            {
                Add(extra, "library");
            }
        }

        if (package.Unlisted is { } unlisted)
        {
            Add(unlisted, "unlisted");
        }

        if (package.Also is { } also)
        {
            Add(also, package.AlsoContent);
        }

        return path;
    }

    private string Installed(params string[] path) => Path.Combine([_extensions, Title, .. path]);

    private string[] ExtensionsFolders() =>
        [.. Directory.EnumerateDirectories(_extensions).Select(folder => Path.GetFileName(folder)).Order(StringComparer.Ordinal)];

    [TestMethod]
    public void APackageForThePlatform_IsInstalledInAFolderNamedByItsTitle()
    {
        var outcome = ExtensionPackage.Install(Zip(new()), Target());

        Assert.AreEqual(ExtensionInstallOutcome.Installed, outcome);
        Assert.AreEqual("host", File.ReadAllText(Installed(Executable)));
        Assert.AreEqual("library", File.ReadAllText(Installed("lib", "RDCore.Web.dll")));
        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension, Title }, ExtensionsFolders(), "nothing is left beside it");
    }

    [TestMethod]
    public void APackageOfAnInstalledTitle_ReplacesIt_Whole()
    {
        ExtensionPackage.Install(Zip(new()), Target());

        var outcome = ExtensionPackage.Install(Zip(new(Version: "1.1.0.0", Content: "host 1.1", ExtraEntry: null)), Target());

        Assert.AreEqual(ExtensionInstallOutcome.Replaced, outcome);
        Assert.AreEqual("host 1.1", File.ReadAllText(Installed(Executable)));
        Assert.IsFalse(File.Exists(Installed("lib", "RDCore.Web.dll")), "the replaced version's files are gone");
        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension, Title }, ExtensionsFolders(), "nothing is left beside it");
    }

    [TestMethod]
    public void AnEarlierVersion_IsRefused_UnlessForced()
    {
        ExtensionPackage.Install(Zip(new(Version: "1.1.0.0", Content: "host 1.1")), Target());
        var earlier = Zip(new(Version: "1.0.0.0"));

        Assert.AreEqual(ExtensionInstallOutcome.Older, ExtensionPackage.Install(earlier, Target()));
        Assert.AreEqual("host 1.1", File.ReadAllText(Installed(Executable)));
        Assert.AreEqual(ExtensionInstallOutcome.Replaced, ExtensionPackage.Install(earlier, Target(), force: true));
        Assert.AreEqual("host", File.ReadAllText(Installed(Executable)));
    }

    public static IEnumerable<object[]> Refusals =>
    [
        [new Package(WithManifest: false), ExtensionInstallOutcome.NotAPackage],
        [new Package(Title: "a/b"), ExtensionInstallOutcome.NotAFolderName],
        [new Package(Title: ".."), ExtensionInstallOutcome.NotAFolderName],
        [new Package(Title: "rdcore.diagnostics"), ExtensionInstallOutcome.CoreExtension],
        [new Package(WithExecutable: false), ExtensionInstallOutcome.ExecutableMissing],
        [new Package(Hash: "not the hash"), ExtensionInstallOutcome.FileHashMismatch],
        [new Package(Rid: "win-x64"), ExtensionInstallOutcome.OtherRuntime],
        [new Package(Rid: null), ExtensionInstallOutcome.OtherRuntime],
        [new Package(SdkVersion: "0.2.1"), ExtensionInstallOutcome.IncompatibleSdk],
        [new Package(SdkVersion: null), ExtensionInstallOutcome.IncompatibleSdk],
        [new Package(ExtraEntry: "../escaped.txt"), ExtensionInstallOutcome.UnsafeEntry],
        [new Package(WithFileHashes: false), ExtensionInstallOutcome.ContentMismatch],
        [new Package(ExtraChanged: true), ExtensionInstallOutcome.ContentMismatch],
        [new Package(Missing: "lib/RDCore.Web.Core.dll"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(Unlisted: "lib/RDCore.Web.Core.dll"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(ExtraTwice: true), ExtensionInstallOutcome.ContentMismatch],
    ];

    [TestMethod]
    [DynamicData(nameof(Refusals))]
    public void APackageThePlatformCannotRun_IsRefused_AndNothingIsWritten(Package package, ExtensionInstallOutcome refused)
    {
        var outcome = ExtensionPackage.Install(Zip(package), Target());

        Assert.AreEqual(refused, outcome);
        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension }, ExtensionsFolders());
        Assert.IsFalse(File.Exists(Path.Combine(_extensions, "escaped.txt")), "no entry is written outside the extension's folder");
    }

    /// <summary>
    /// Whose package it is, by what is asked of it: an unsigned one needs both the option and an allowed title.
    /// </summary>
    public static IEnumerable<object[]> Permissions =>
    [
        [new Package(SignedBy: Signer.InUse), Rules(), ExtensionInstallOutcome.Installed],
        [new Package(SignedBy: Signer.InUse), Rules() with { AllowUnsigned = false }, ExtensionInstallOutcome.Installed],
        [new Package(SignedBy: Signer.Retired), Rules(Title), ExtensionInstallOutcome.SignatureKeyRetired],
        [new Package(SignedBy: Signer.Unknown), Rules(Title), ExtensionInstallOutcome.SignatureKeyUnknown],
        [new Package(SignedBy: Signer.None), Rules(Title), ExtensionInstallOutcome.SignatureInvalid],
        [new Package(), Rules(Title), ExtensionInstallOutcome.Installed],
        [new Package(), new ExtensionInstallRules { AllowedTitles = [Title] }, ExtensionInstallOutcome.NotSigned],
        [new Package(), Rules("rdcore.web"), ExtensionInstallOutcome.NotAllowed],
        [new Package(SignedBy: Signer.InUse), Rules(Title) with { Blocked = [new("rdcore.web")] }, ExtensionInstallOutcome.Blocked],
        [new Package(), Rules(Title) with { Blocked = [new(Title, new Version(1, 0))] }, ExtensionInstallOutcome.Blocked],
        [new Package(), Rules(Title) with { Blocked = [new(Title, new Version(1, 0, 1)), new("RDCore.Other")] }, ExtensionInstallOutcome.Installed],
        [new Package(SignedBy: Signer.InUse), Rules() with { Title = "rdcore.web", Version = new Version(1, 0) }, ExtensionInstallOutcome.Installed],
        [new Package(SignedBy: Signer.InUse), Rules() with { Title = "RDCore.Other" }, ExtensionInstallOutcome.NotTheOneAskedFor],
        [new Package(SignedBy: Signer.InUse), Rules() with { Version = new Version(1, 1) }, ExtensionInstallOutcome.NotTheOneAskedFor],
    ];

    [TestMethod]
    [DynamicData(nameof(Permissions))]
    public void APackage_IsInstalled_WhenTheRulesLetIt(Package package, ExtensionInstallRules rules, ExtensionInstallOutcome expected)
    {
        var result = ExtensionPackage.Install(Zip(package), Target(), rules);

        Assert.AreEqual(expected, result.Outcome);
        Assert.AreEqual(Title, result.Manifest?.Title);
        Assert.AreEqual(expected is ExtensionInstallOutcome.Installed, Directory.Exists(Installed()));
    }

    /// <summary>
    /// Packages whose zip does not unzip to what is signed, or allowed: more than the manifest lists, a file twice, or another path to one.
    /// </summary>
    public static IEnumerable<object[]> OtherContents =>
    [
        [new Package(SignedBy: Signer.InUse, Also: "added.dll"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: Executable, AlsoContent: "another host"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "./" + Executable, AlsoContent: "another host"), ExtensionInstallOutcome.FileHashMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "extension.manifest.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "Extension.Manifest.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "./extension.manifest.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "extension.signature.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "Extension.Signature.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "./extension.signature.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(SignedBy: Signer.InUse, Also: "./lib\\RDCore.Web.dll"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(ExtraEntry: null, Missing: "lib/RDCore.Web.dll", Also: "lib\\RDCore.Web.dll", AlsoContent: "missing"),
            ExtensionInstallOutcome.ContentMismatch],
        [new Package(Also: "./extension.signature.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
        [new Package(Also: "Extension.Signature.json", AlsoContent: "{}"), ExtensionInstallOutcome.ContentMismatch],
    ];

    [TestMethod]
    [DynamicData(nameof(OtherContents))]
    public void APackageThatUnzipsToOtherFiles_IsRefused_AndTheInstalledExtensionStays(Package package, ExtensionInstallOutcome refused)
    {
        ExtensionPackage.Install(Zip(new(Version: "0.9.0.0", Content: "host 0.9")), Target());

        var result = ExtensionPackage.Install(Zip(package), Target(), Rules(Title));

        Assert.AreEqual(refused, result.Outcome);
        Assert.AreEqual("host 0.9", File.ReadAllText(Installed(Executable)));
        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension, Title }, ExtensionsFolders(), "nothing is left beside it");
    }

    [TestMethod]
    public void AnInstall_SaysWhichPackageItWas_WhatItReplaced_AndWhatItsSignatureSays()
    {
        ExtensionPackage.Install(Zip(new(Version: "0.9.0.0")), Target());

        var result = ExtensionPackage.Install(Zip(new(SignedBy: Signer.InUse)), Target(), Rules());

        Assert.AreEqual(ExtensionInstallOutcome.Replaced, result.Outcome);
        Assert.AreEqual(new Version(1, 0, 0, 0), result.Manifest?.Version);
        Assert.AreEqual(new Version(0, 9, 0, 0), result.Previous?.Version);
        Assert.AreEqual(ExtensionSignatureState.Valid, result.Signature);
        Assert.AreEqual(ExtensionSignatureState.NotSigned, ExtensionPackage.Install(Zip(new()), Target(), Rules(Title)).Signature);
    }

    // the caller that decides on the title still has the signature checked.
    [TestMethod]
    public void APackageInstalledWithoutRules_HasItsSignatureChecked()
        => Assert.AreEqual(ExtensionInstallOutcome.SignatureInvalid, ExtensionPackage.Install(Zip(new(SignedBy: Signer.None)), Target()));

    // a link would lead out of the extension's folder: it is unzipped as a file that holds the link's path.
    [TestMethod]
    public void ALinkInAPackage_IsNotALinkOnceInstalled()
    {
        var result = ExtensionPackage.Install(Zip(new(ExtraIsLink: true)), Target(), Rules(Title));

        Assert.AreEqual(ExtensionInstallOutcome.Installed, result.Outcome);
        Assert.IsNull(new FileInfo(Installed("lib", "RDCore.Web.dll")).LinkTarget);
    }

    [TestMethod]
    public void ASignedFolder_IsPackedWithItsSignature()
    {
        var folder = DescribedFolder(new());
        var manifest = File.ReadAllText(Path.Combine(folder, ExtensionPackageManifest.FileName));
        File.WriteAllText(Path.Combine(folder, ExtensionSignature.FileName), SignatureJson(Signer.InUse, manifest));
        var zip = Path.Combine(_folder, "package.zip");

        Assert.AreEqual(ExtensionPackOutcome.Packed, ExtensionPackage.Pack(folder, zip));

        Assert.AreEqual(ExtensionSignatureState.Valid, ExtensionPackage.Install(zip, Target(), Rules()).Signature);
        Assert.IsTrue(File.Exists(Installed(ExtensionSignature.FileName)), "the platform checks it again when it loads the extension");
    }

    // a development build's platform manifest may name no system.
    [TestMethod]
    public void APlatformThatNamesNoSystem_InstallsAnySystemsPackage()
        => Assert.AreEqual(ExtensionInstallOutcome.Installed, ExtensionPackage.Install(Zip(new(Rid: "osx-arm64")), Target(rid: "")));

    [TestMethod]
    public void APackagesManifest_IsReadWithoutInstallingIt()
    {
        var manifest = ExtensionPackage.ReadManifest(Zip(new()));

        Assert.IsNotNull(manifest);
        Assert.AreEqual(Title, manifest.Title);
        Assert.AreEqual(new Version(1, 0, 0, 0), manifest.Version);
        Assert.AreEqual("0.3.0", manifest.SdkVersion?.Text);
        Assert.AreEqual(Rid, manifest.RuntimeIdentifier);
        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension }, ExtensionsFolders());
    }

    [TestMethod]
    public void AnInstalledExtension_IsRemoved_AndTheCoreExtensionIsNot()
    {
        ExtensionPackage.Install(Zip(new()), Target());

        Assert.AreEqual(ExtensionRemoveOutcome.Removed, ExtensionPackage.Remove(Target(), "rdcore.web"));
        Assert.AreEqual(ExtensionRemoveOutcome.NotInstalled, ExtensionPackage.Remove(Target(), Title));
        Assert.AreEqual(ExtensionRemoveOutcome.CoreExtension, ExtensionPackage.Remove(Target(), PlatformManifest.DefaultCoreExtension));
        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension }, ExtensionsFolders());
    }

    // on Windows, a folder a process holds a file of cannot be moved: the extension stays whole, and installed.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void AnExtensionInUse_IsNeitherReplacedNorRemoved()
    {
        ExtensionPackage.Install(Zip(new()), Target());
        using var held = new FileStream(Installed(Executable), FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.AreEqual(ExtensionInstallOutcome.InUse, ExtensionPackage.Install(Zip(new(Version: "1.1.0.0", Content: "host 1.1")), Target()));
        Assert.AreEqual(ExtensionRemoveOutcome.InUse, ExtensionPackage.Remove(Target(), Title));
        Assert.AreEqual("host", File.ReadAllText(Installed(Executable)));
        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension, Title }, ExtensionsFolders());
    }

    // a zip made on Windows records no Unix mode.
    [TestMethod]
    [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
    [UnsupportedOSPlatform("windows")]
    public void AnInstalledExtensionsExecutable_IsExecutable()
    {
        ExtensionPackage.Install(Zip(new()), Target());

        Assert.IsTrue(File.GetUnixFileMode(Installed(Executable)).HasFlag(UnixFileMode.UserExecute));
    }

    [TestMethod]
    public void TheInstalledExtensions_AreListed_WithoutTheFoldersAnInstallLeft()
    {
        ExtensionPackage.Install(Zip(new()), Target());
        Directory.CreateDirectory(Path.Combine(_extensions, "RDCore.Other.partial"));
        File.WriteAllText(Path.Combine(_extensions, "RDCore.Other.partial", ExtensionPackageManifest.FileName), "{}");

        var listed = ExtensionPackage.List(_extensions);

        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension, Title }, listed.Select(e => Path.GetFileName(e.Folder)).ToArray());
        Assert.AreEqual(Title, listed[1].Manifest?.Title);
    }

    [TestMethod]
    public void TheFoldersAnInstallLeft_AreSwept()
    {
        Directory.CreateDirectory(Path.Combine(_extensions, $"{Title}.partial"));
        Directory.CreateDirectory(Path.Combine(_extensions, $"{Title}.removing-0123"));

        ExtensionPackage.SweepLeftovers(_extensions);

        CollectionAssert.AreEqual(new[] { PlatformManifest.DefaultCoreExtension }, ExtensionsFolders());
    }

    // the next version deployed runs on RDCore.SDK 0.3.x: an extension built on 0.2.x stays in the version it was installed in.
    [TestMethod]
    public void TheExtensionsTheNextVersionCanRun_AreCarriedIntoIt_AndTheOthersAreLeftBehind()
    {
        var current = Path.Combine(_folder, "versions", "0.2.0", "Extensions");
        var currentTarget = new ExtensionTarget(current, PlatformVersion.Parse("0.3.0"), "", PlatformManifest.DefaultCoreExtension);
        Directory.CreateDirectory(Path.Combine(current, PlatformManifest.DefaultCoreExtension));
        File.WriteAllText(Path.Combine(current, PlatformManifest.DefaultCoreExtension, ExtensionPackageManifest.FileName),
            "{\"Title\":\"RDCore.Diagnostics\",\"SdkVersion\":\"0.3.0\"}");
        ExtensionPackage.Install(Zip(new()), currentTarget);
        ExtensionPackage.Install(Zip(new(Title: "RDCore.Old", SdkVersion: "0.2.0")), currentTarget with { Sdk = PlatformVersion.Parse("0.2.0") });
        ExtensionPackage.Install(Zip(new(Title: "RDCore.Mac", Rid: "osx-arm64")), currentTarget);
        var next = Path.Combine(_folder, "versions", "0.3.1.partial", "Extensions");

        var carried = ExtensionPackage.CarryForward(current, Target(next));

        CollectionAssert.AreEqual(new[] { Title }, carried.Carried.Select(m => m.Title).ToArray());
        CollectionAssert.AreEquivalent(new[] { "RDCore.Old", "RDCore.Mac" }, carried.LeftBehind.Select(m => m.Title).ToArray());
        Assert.AreEqual("host", File.ReadAllText(Path.Combine(next, Title, Executable)));
        CollectionAssert.AreEqual(new[] { Title }, Directory.EnumerateDirectories(next).Select(Path.GetFileName).ToArray(),
            "neither the core extension nor the extensions left behind are copied");
        Assert.IsTrue(File.Exists(Path.Combine(current, "RDCore.Old", Executable)), "an extension left behind stays where it is");
    }

    // the version being deployed holds its own copy of an extension, as a release that bundles it: that copy is the one kept.
    [TestMethod]
    public void AnExtensionTheNextVersionHolds_IsNotCarried()
    {
        ExtensionPackage.Install(Zip(new()), Target());
        var next = Path.Combine(_folder, "versions", "0.3.2.partial", "Extensions");
        Directory.CreateDirectory(Path.Combine(next, Title));
        File.WriteAllText(Path.Combine(next, Title, Executable), "its own");

        var carried = ExtensionPackage.CarryForward(_extensions, Target(next));

        Assert.IsEmpty(carried.Carried);
        Assert.AreEqual("its own", File.ReadAllText(Path.Combine(next, Title, Executable)));
    }

    // an extension's folder as describe-ext leaves it: its published files and its manifest.
    private string DescribedFolder(Package package)
    {
        var folder = Path.Combine(_folder, "publish", package.Title);
        Directory.CreateDirectory(Path.Combine(folder, "lib"));
        File.WriteAllText(Path.Combine(folder, ExtensionPackageManifest.FileName), ManifestJson(package));
        if (package.WithExecutable)
        {
            File.WriteAllText(Path.Combine(folder, package.Name), package.Content);
        }

        File.WriteAllText(Path.Combine(folder, "lib", "RDCore.Web.dll"), "library");
        if (package.Unlisted is { } unlisted)
        {
            File.WriteAllText(Path.Combine(folder, unlisted), "unlisted");
        }

        return folder;
    }

    [TestMethod]
    public void AnExtensionsFolder_IsPacked_IntoAPackageThatInstalls()
    {
        var zip = Path.Combine(_folder, "RDCore.Web-1.0.0-linux-x64.zip");

        Assert.AreEqual(ExtensionPackOutcome.Packed, ExtensionPackage.Pack(DescribedFolder(new()), zip));

        Assert.AreEqual(ExtensionInstallOutcome.Installed, ExtensionPackage.Install(zip, Target()));
        Assert.AreEqual("host", File.ReadAllText(Installed(Executable)));
        Assert.AreEqual("library", File.ReadAllText(Installed("lib", "RDCore.Web.dll")));
        Assert.IsFalse(File.Exists(zip + ".partial"));
    }

    // Unix reads a file's mode from the upper half of the entry's external attributes, whichever system wrote the zip.
    [TestMethod]
    public void APackagesExecutable_IsMarkedExecutable_AndItsOtherFilesAreNot()
    {
        var zip = Path.Combine(_folder, "package.zip");
        ExtensionPackage.Pack(DescribedFolder(new()), zip);

        using var archive = ZipFile.OpenRead(zip);
        Assert.AreEqual(0x1ED, (archive.GetEntry(Executable)!.ExternalAttributes >> 16) & 0x1FF, "rwxr-xr-x");
        Assert.AreEqual(0x1A4, (archive.GetEntry("lib/RDCore.Web.dll")!.ExternalAttributes >> 16) & 0x1FF, "rw-r--r--");
    }

    // a package written into the folder it packs is not packed into itself.
    [TestMethod]
    public void APackageWrittenInItsOwnFolder_DoesNotHoldItself()
    {
        var folder = DescribedFolder(new());
        var zip = Path.Combine(folder, "package.zip");

        ExtensionPackage.Pack(folder, zip);

        using var archive = ZipFile.OpenRead(zip);
        CollectionAssert.AreEquivalent(new[] { ExtensionPackageManifest.FileName, Executable, "lib/RDCore.Web.dll" },
            archive.Entries.Select(entry => entry.FullName).ToArray());
    }

    public static IEnumerable<object[]> PackRefusals =>
    [
        [new Package(WithManifest: false), ExtensionPackOutcome.NoManifest],
        [new Package(WithExecutable: false), ExtensionPackOutcome.ExecutableMissing],
        [new Package(Hash: "not the hash"), ExtensionPackOutcome.FileHashMismatch],
        [new Package(WithFileHashes: false), ExtensionPackOutcome.ContentMismatch],
        [new Package(ExtraChanged: true), ExtensionPackOutcome.ContentMismatch],
        [new Package(Missing: "lib/RDCore.Web.Core.dll"), ExtensionPackOutcome.ContentMismatch],
        [new Package(Unlisted: "lib/RDCore.Web.Core.dll"), ExtensionPackOutcome.ContentMismatch],
    ];

    [TestMethod]
    [DynamicData(nameof(PackRefusals))]
    public void AFolderThatIsNotADescribedExtension_IsNotPacked(Package package, ExtensionPackOutcome refused)
    {
        var folder = DescribedFolder(package);
        if (!package.WithManifest)
        {
            File.Delete(Path.Combine(folder, ExtensionPackageManifest.FileName));
        }

        var zip = Path.Combine(_folder, "package.zip");

        Assert.AreEqual(refused, ExtensionPackage.Pack(folder, zip));
        Assert.IsFalse(File.Exists(zip));
    }

    // the manifest holds the hashes, so it is not among them; a file in a subfolder is named with a slash on every system.
    [TestMethod]
    public void TheHashesOfAFolder_AreThoseOfEveryFileButItsManifest_ByItsPathInTheFolder()
    {
        var hashes = ExtensionFileHashes.Of(DescribedFolder(new()));

        CollectionAssert.AreEquivalent(
            new[] { $"{Executable}={HashOf("host")}", $"lib/RDCore.Web.dll={HashOf("library")}" },
            hashes.Select(file => $"{file.Key}={file.Value}").ToArray());
    }

    // on Linux and macOS a backslash is a character of a file's name: the file is not the one in the subfolder, and is not packed.
    [TestMethod]
    [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
    public void AFileNameWithABackslash_IsAFileOfItsOwn_AndIsNotPacked()
    {
        var folder = DescribedFolder(new());
        File.WriteAllText(Path.Combine(folder, "lib\\RDCore.Web.dll"), "another");

        var hashes = ExtensionFileHashes.Of(folder);

        Assert.AreEqual(HashOf("library"), hashes["lib/RDCore.Web.dll"]);
        Assert.AreEqual(HashOf("another"), hashes["lib\\RDCore.Web.dll"]);
        var manifest = ExtensionPackageManifest.Read(folder)!;
        Assert.IsFalse(ExtensionFileHashes.Match(manifest.FileHashes, hashes));
        File.WriteAllText(Path.Combine(folder, ExtensionPackageManifest.FileName),
            JsonSerializer.Serialize(new { manifest.Title, manifest.Name, manifest.FileHash, FileHashes = hashes }));
        Assert.AreEqual(ExtensionPackOutcome.ContentMismatch, ExtensionPackage.Pack(folder, Path.Combine(_folder, "package.zip")));
    }

    [TestMethod]
    public void AManifestsFileHashes_AreRead()
    {
        var manifest = ExtensionPackage.ReadManifest(Zip(new()));

        Assert.AreEqual(HashOf("library"), manifest?.FileHashes?["lib/RDCore.Web.dll"]);
    }

    [TestMethod]
    [DataRow("\"0.2.1-alpha\"", "0.2.1-alpha", DisplayName = "a platform version")]
    [DataRow("\"0.2.1.0\"", "0.2.1", DisplayName = "the four-part version an assembly reference writes")]
    [DataRow("\"0.2\"", "0.2.0", DisplayName = "a two-part version")]
    [DataRow("\"not a version\"", null, DisplayName = "not a version")]
    [DataRow("12", null, DisplayName = "a number")]
    [DataRow("null", null, DisplayName = "null")]
    public void AManifestsSdkVersion_IsReadAsAPlatformVersion(string json, string? expected)
        => Assert.AreEqual(expected, ExtensionPackageManifest.Parse(Encoding.UTF8.GetBytes($"{{\"sdkVersion\":{json}}}")).SdkVersion?.Text);

    [TestMethod]
    public void AVersion_IsWrittenAsItsText()
        => Assert.AreEqual("\"0.2.1-alpha\"", JsonSerializer.Serialize(PlatformVersion.Parse("0.2.1-alpha"),
            new JsonSerializerOptions { Converters = { new PlatformVersionJsonConverter() } }));

    [TestMethod]
    public void AFileThatIsNotAManifest_IsInvalidData()
        => Assert.ThrowsExactly<InvalidDataException>(() => ExtensionPackageManifest.Parse("[1, 2"u8));

    [TestMethod]
    public void AManifestLongerThanTheLargestRead_IsInvalidData()
        => Assert.ThrowsExactly<InvalidDataException>(() => ExtensionPackageManifest.Parse(new byte[ExtensionPackageManifest.MaxBytes + 1]));
}
