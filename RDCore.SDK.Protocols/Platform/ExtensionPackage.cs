using System.IO.Compression;

namespace RDCore.SDK.Platform;

/// <summary>
/// The platform an extension is installed into: its <c>Extensions</c> folder, the RDCore.SDK it runs with, the system it runs on, and the
/// extension it bundles.
/// </summary>
/// <param name="ExtensionsFolder">The platform's <c>Extensions</c> folder, which holds one folder per extension, named by its title.</param>
/// <param name="Sdk">The RDCore.SDK version the platform runs with: an extension built against an incompatible one is not installed.</param>
/// <param name="RuntimeIdentifier">The platform's runtime identifier (<see cref="PlatformManifest.RuntimeIdentifier"/>); empty when its
/// manifest does not name one, and then any system's package is installed.</param>
/// <param name="CoreExtension">The extension the platform bundles (<see cref="PlatformManifest.CoreExtension"/>), which is never installed,
/// replaced, removed or carried.</param>
public sealed record ExtensionTarget(string ExtensionsFolder, PlatformVersion Sdk, string RuntimeIdentifier, string CoreExtension);

/// <summary>
/// What installing an extension package did, or why it did not install it.
/// </summary>
public enum ExtensionInstallOutcome
{
    /// <summary>
    /// The extension is installed, where none of its title was.
    /// </summary>
    Installed,
    /// <summary>
    /// The extension is installed in place of the one of its title.
    /// </summary>
    Replaced,
    /// <summary>
    /// The zip holds no <see cref="ExtensionPackageManifest.FileName"/> at its root.
    /// </summary>
    NotAPackage,
    /// <summary>
    /// An entry of the zip would be written outside the extension's folder.
    /// </summary>
    UnsafeEntry,
    /// <summary>
    /// The manifest's title is not the name of a folder: it is empty, or holds a path separator or a character no file name can hold.
    /// </summary>
    NotAFolderName,
    /// <summary>
    /// The manifest's title is the extension the platform bundles.
    /// </summary>
    CoreExtension,
    /// <summary>
    /// The zip holds no executable of the manifest's name, at its root.
    /// </summary>
    ExecutableMissing,
    /// <summary>
    /// The executable is not the one the manifest's file hash describes.
    /// </summary>
    FileHashMismatch,
    /// <summary>
    /// The zip's files are not the ones the manifest lists (<see cref="ExtensionFileHashes"/>): a file is missing, different or not listed,
    /// a file is held twice, the manifest lists none, or an entry's name holds a backslash.
    /// </summary>
    ContentMismatch,
    /// <summary>
    /// The package was published for another system than the platform's, or its manifest does not say which.
    /// </summary>
    OtherRuntime,
    /// <summary>
    /// The extension was built against an RDCore.SDK that is not compatible with the platform's (<see cref="PlatformVersion.IsCompatibleWith"/>),
    /// or its manifest does not say which.
    /// </summary>
    IncompatibleSdk,
    /// <summary>
    /// The installed extension of the title is a later version, and the install was not forced.
    /// </summary>
    Older,
    /// <summary>
    /// The installed extension of the title could not be moved out of the way: on Windows, a process runs from it.
    /// </summary>
    InUse,
    /// <summary>
    /// The package is not of the title or the version that was asked for (<see cref="ExtensionInstallRules.Title"/>,
    /// <see cref="ExtensionInstallRules.Version"/>).
    /// </summary>
    NotTheOneAskedFor,
    /// <summary>
    /// The extension, or its version, is blocked (<see cref="ExtensionInstallRules.Blocked"/>).
    /// </summary>
    Blocked,
    /// <summary>
    /// The package is not signed, and must be (<see cref="ExtensionInstallRules.AllowUnsigned"/>).
    /// </summary>
    NotSigned,
    /// <summary>
    /// The package is not signed, and its title is not allowed (<see cref="ExtensionInstallRules.AllowedTitles"/>).
    /// </summary>
    NotAllowed,
    /// <summary>
    /// The package's signature is not one of its manifest, or its signature file is not one (<see cref="ExtensionSignatureState.Invalid"/>).
    /// </summary>
    SignatureInvalid,
    /// <summary>
    /// The package is signed with a key the platform doesn't know (<see cref="ExtensionSignatureState.UnknownKey"/>): a later version of the
    /// platform may.
    /// </summary>
    SignatureKeyUnknown,
    /// <summary>
    /// The package is signed with a retired key (<see cref="ExtensionSignatureState.RetiredKey"/>): the extension's publisher signs it again.
    /// </summary>
    SignatureKeyRetired,
}

/// <summary>
/// What packing an extension's folder did, or why it did not pack it.
/// </summary>
public enum ExtensionPackOutcome
{
    /// <summary>
    /// The package is written.
    /// </summary>
    Packed,
    /// <summary>
    /// The folder holds no <see cref="ExtensionPackageManifest.FileName"/>.
    /// </summary>
    NoManifest,
    /// <summary>
    /// The folder holds no executable of the manifest's name.
    /// </summary>
    ExecutableMissing,
    /// <summary>
    /// The executable is not the one the manifest's file hash describes: it changed after the extension was described.
    /// </summary>
    FileHashMismatch,
    /// <summary>
    /// The folder's files are not the ones the manifest lists (<see cref="ExtensionFileHashes"/>): a file is missing, changed or not listed,
    /// the manifest lists none, or a file's name holds a backslash, which Linux and macOS allow.
    /// </summary>
    ContentMismatch,
}

/// <summary>
/// What removing an installed extension did, or why it did not remove it.
/// </summary>
public enum ExtensionRemoveOutcome
{
    /// <summary>
    /// The extension's folder is removed.
    /// </summary>
    Removed,
    /// <summary>
    /// No extension of the title is installed.
    /// </summary>
    NotInstalled,
    /// <summary>
    /// The title is the extension the platform bundles, which is not removed.
    /// </summary>
    CoreExtension,
    /// <summary>
    /// The extension's folder could not be moved out of the way: on Windows, a process runs from it.
    /// </summary>
    InUse,
}

/// <summary>
/// The extensions a newly deployed version of the platform was given from the current one, and those it was not.
/// </summary>
/// <param name="Carried">The extensions copied into the new version.</param>
/// <param name="LeftBehind">The extensions the new version cannot run: built against an incompatible RDCore.SDK, or for another system.
/// They stay in the version they were installed in.</param>
public sealed record CarriedExtensions(IReadOnlyList<ExtensionPackageManifest> Carried, IReadOnlyList<ExtensionPackageManifest> LeftBehind);

/// <summary>
/// Packs an extension's folder into a package, installs packages into a deployed platform, removes and lists its extensions, and carries
/// them into the next version that is deployed.
/// </summary>
/// <remarks>
/// <para>
/// An extension package is the zip an extension's release attaches for one system: the files of the extension's folder, its
/// <see cref="ExtensionPackageManifest.FileName"/> among them, at the zip's root (<see cref="Pack"/>). It is installed into the platform's
/// <c>Extensions</c> folder, in a folder named by its title, under the platform root: no other folder holds extensions. Installing runs none of
/// the extension's code.
/// </para>
/// <para>
/// A folder is packed, and a package installed, only when its files are the ones its manifest lists, each with its hash, and no other
/// (<see cref="ExtensionFileHashes"/>). A package may hold a signature of its manifest beside it, and so of all its files
/// (<see cref="ExtensionSignature"/>).
/// </para>
/// <para>
/// A folder is written whole into a <c>.partial</c> folder beside it, then moved into place. A folder that is replaced or removed is first
/// moved aside, to a <c>.removing</c> folder, then deleted; one that could not be deleted is deleted by the next install or removal
/// (<see cref="SweepLeftovers"/>).
/// </para>
/// <para>
/// A deployed platform's own files never change: only the folders of the extensions it does not bundle are added and removed. The caller
/// holds the shared root's lock (<see cref="SharedPlatformRoot.LockAsync"/>) for each call.
/// </para>
/// </remarks>
public static class ExtensionPackage
{
    private const string PartialSuffix = ".partial";
    private const string RemovingSuffix = ".removing";

    /// <summary>
    /// Packs an extension's folder, as <c>rdc describe-ext</c> left it, into an extension package: the folder's files at the
    /// zip's root, the executable marked executable for Linux and macOS.
    /// </summary>
    /// <param name="extensionFolder">The extension's folder: its published files, its manifest, and its signature if it has one, which is packed
    /// without being checked.</param>
    /// <param name="zip">The package's path. A file there is replaced once the package is whole.</param>
    /// <returns>What packing did, or why it did not pack: nothing is written but for <see cref="ExtensionPackOutcome.Packed"/>.</returns>
    /// <exception cref="InvalidDataException">The manifest is longer than <see cref="ExtensionPackageManifest.MaxBytes"/>, or not an
    /// extension manifest.</exception>
    /// <exception cref="IOException">The folder cannot be read, or the package cannot be written.</exception>
    public static ExtensionPackOutcome Pack(string extensionFolder, string zip)
    {
        if (ExtensionPackageManifest.Read(extensionFolder) is not { } manifest)
        {
            return ExtensionPackOutcome.NoManifest;
        }

        var executable = Path.Combine(extensionFolder, manifest.Name);
        if (!IsFolderName(manifest.Name) || !File.Exists(executable))
        {
            return ExtensionPackOutcome.ExecutableMissing;
        }

        using (var stream = File.OpenRead(executable))
        {
            if (!string.Equals(ExtensionFileHashes.HashOf(stream), manifest.FileHash, StringComparison.Ordinal))
            {
                return ExtensionPackOutcome.FileHashMismatch;
            }
        }

        // a package written into the folder it packs is not packed into itself.
        var partial = zip + PartialSuffix;
        var written = new[] { Path.GetFullPath(partial), Path.GetFullPath(zip) };
        var files = Directory.EnumerateFiles(extensionFolder, "*", SearchOption.AllDirectories)
            .Where(file => !written.Contains(Path.GetFullPath(file), StringComparer.OrdinalIgnoreCase)).Order(StringComparer.Ordinal).ToList();
        var found = ExtensionFileHashes.OfFiles(extensionFolder, files);
        if (found.Keys.Any(HoldsABackslash) || !ExtensionFileHashes.Match(manifest.FileHashes, found))
        {
            return ExtensionPackOutcome.ContentMismatch;
        }

        try
        {
            using (var archive = ZipFile.Open(partial, ZipArchiveMode.Create))
            {
                foreach (var file in files)
                {
                    var name = ExtensionFileHashes.PathOf(Path.GetRelativePath(extensionFolder, file));
                    var entry = archive.CreateEntryFromFile(file, name);
                    // a regular file's Unix mode, in the upper half: rwxr-xr-x for the executable, rw-r--r-- for the others.
                    entry.ExternalAttributes = (string.Equals(name, manifest.Name, StringComparison.Ordinal) ? 0x81ED : 0x81A4) << 16;
                }
            }

            File.Move(partial, zip, overwrite: true);
        }
        finally
        {
            File.Delete(partial);
        }

        return ExtensionPackOutcome.Packed;
    }

    /// <summary>
    /// Reads the manifest of an extension package, without installing it.
    /// </summary>
    /// <param name="zip">The package's path.</param>
    /// <returns>The manifest; null when the zip holds none at its root.</returns>
    /// <exception cref="InvalidDataException">The zip is not one, or its manifest is longer than <see cref="ExtensionPackageManifest.MaxBytes"/>
    /// or not an extension manifest.</exception>
    /// <exception cref="IOException">The zip cannot be read.</exception>
    public static ExtensionPackageManifest? ReadManifest(string zip)
    {
        using var archive = ZipFile.OpenRead(zip);
        return ManifestBytesOf(archive, zip) is { } content ? ExtensionPackageManifest.Parse(content, ManifestPathOf(zip)) : null;
    }

    /// <summary>
    /// Installs an extension package into a platform, whatever its title, and also when it is not signed: the caller decides which titles are
    /// installed.
    /// </summary>
    /// <param name="zip">The package's path.</param>
    /// <param name="target">The platform it is installed into.</param>
    /// <param name="force">Whether a version earlier than the installed one replaces it.</param>
    /// <returns>What the install did, or why it did not install. A signature the package holds is checked, as by
    /// <see cref="Install(string, ExtensionTarget, ExtensionInstallRules)"/>.</returns>
    /// <remarks>
    /// This method installs unsigned packages, and blocks no extension. A package that holds a signature is refused when the signature is
    /// invalid, or made with a retired or an unknown key. Use <see cref="Install(string, ExtensionTarget, ExtensionInstallRules)"/>, which
    /// refuses an unsigned package unless <see cref="ExtensionInstallRules.AllowUnsigned"/> is set, and a blocked one.
    /// </remarks>
    /// <exception cref="InvalidDataException">The zip is not one, or its manifest is longer than <see cref="ExtensionPackageManifest.MaxBytes"/>
    /// or not an extension manifest.</exception>
    /// <exception cref="IOException">The zip cannot be read, or the extension's folder cannot be written.</exception>
    public static ExtensionInstallOutcome Install(string zip, ExtensionTarget target, bool force = false) =>
        Install(zip, target, new ExtensionInstallRules { AllowedTitles = [], AllowUnsigned = true, Force = force }, anyTitle: true).Outcome;

    /// <summary>
    /// Installs an extension package into a platform, in place of the installed extension of its title, if there is one, when the rules let it.
    /// </summary>
    /// <param name="zip">The package's path.</param>
    /// <param name="target">The platform it is installed into.</param>
    /// <param name="rules">Which packages are installed.</param>
    /// <returns>What the install did, or why it did not install, and the package's manifest: no extension is added or replaced but for
    /// <see cref="ExtensionInstallOutcome.Installed"/> and <see cref="ExtensionInstallOutcome.Replaced"/>. An install that unpacks the zip
    /// has also deleted the leftovers of earlier ones (<see cref="SweepLeftovers"/>).</returns>
    /// <remarks>
    /// The zip is opened once: the rules apply to the manifest whose signature is checked, and the files are checked once unpacked, against that
    /// manifest, before they are moved into place.
    /// </remarks>
    /// <exception cref="InvalidDataException">The zip is not one, or its manifest is longer than <see cref="ExtensionPackageManifest.MaxBytes"/>
    /// or not an extension manifest.</exception>
    /// <exception cref="IOException">The zip cannot be read, or the extension's folder cannot be written.</exception>
    public static ExtensionInstallResult Install(string zip, ExtensionTarget target, ExtensionInstallRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return Install(zip, target, rules, anyTitle: false);
    }

    private static ExtensionInstallResult Install(string zip, ExtensionTarget target, ExtensionInstallRules rules, bool anyTitle)
    {
        ArgumentNullException.ThrowIfNull(target);
        using var archive = ZipFile.OpenRead(zip);
        if (ManifestBytesOf(archive, zip) is not { } manifestBytes)
        {
            return new(ExtensionInstallOutcome.NotAPackage, null, null, ExtensionSignatureState.NotSigned);
        }

        var manifest = ExtensionPackageManifest.Parse(manifestBytes, ManifestPathOf(zip));
        var signatureBytes = archive.GetEntry(ExtensionSignature.FileName) is { } entry ? BytesOf(entry, ExtensionSignature.MaxBytes) : null;
        var signature = ExtensionSignature.Verify(manifestBytes, signatureBytes, rules.Keys);
        if ((Refusal(manifest, target) ?? Refusal(manifest, signature, rules, anyTitle)) is { } refused)
        {
            return new(refused, manifest, null, signature);
        }

        var folder = Path.Combine(target.ExtensionsFolder, manifest.Title);
        var partial = folder + PartialSuffix;
        if (archive.Entries.Any(file => !IsUnder(partial, file.FullName)))
        {
            return new(ExtensionInstallOutcome.UnsafeEntry, manifest, null, signature);
        }

        if (archive.GetEntry(manifest.Name) is null)
        {
            return new(ExtensionInstallOutcome.ExecutableMissing, manifest, null, signature);
        }

        if (archive.Entries.Any(file => HoldsABackslash(file.FullName)) || HoldsAFileTwice(archive))
        {
            return new(ExtensionInstallOutcome.ContentMismatch, manifest, null, signature);
        }

        var installed = Directory.Exists(folder) ? ReadInstalled(folder) : null;
        if (!rules.Force && installed?.Version is { } current && manifest.Version is { } version && version < current)
        {
            return new(ExtensionInstallOutcome.Older, manifest, installed, signature);
        }

        SweepLeftovers(target.ExtensionsFolder);
        Directory.CreateDirectory(partial);
        ExtensionInstallOutcome? mismatch;
        try
        {
            archive.ExtractToDirectory(partial, overwriteFiles: true);
            mismatch = Mismatch(partial, manifest, manifestBytes, signatureBytes);
            if (mismatch is null)
            {
                MakeExecutable(Path.Combine(partial, manifest.Name));
            }
        }
        catch
        {
            Directory.Delete(partial, recursive: true);
            throw;
        }

        var replacing = Directory.Exists(folder);
        if (mismatch is null && replacing && !TryMoveAside(folder))
        {
            mismatch = ExtensionInstallOutcome.InUse;
        }

        if (mismatch is { } outcome)
        {
            Directory.Delete(partial, recursive: true);
            return new(outcome, manifest, installed, signature);
        }

        Directory.Move(partial, folder);
        SweepLeftovers(target.ExtensionsFolder);
        return new(replacing ? ExtensionInstallOutcome.Replaced : ExtensionInstallOutcome.Installed, manifest, installed, signature);
    }

    /// <summary>
    /// Removes an installed extension from a platform.
    /// </summary>
    /// <param name="target">The platform.</param>
    /// <param name="title">The extension's title, the name of its folder, in any case.</param>
    /// <returns>What the removal did, or why it did not remove the extension.</returns>
    /// <exception cref="IOException">The <c>Extensions</c> folder cannot be read.</exception>
    public static ExtensionRemoveOutcome Remove(ExtensionTarget target, string title)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (string.Equals(title, target.CoreExtension, StringComparison.OrdinalIgnoreCase))
        {
            return ExtensionRemoveOutcome.CoreExtension;
        }

        if (!IsFolderName(title) || FolderOf(target.ExtensionsFolder, title) is not { } folder)
        {
            return ExtensionRemoveOutcome.NotInstalled;
        }

        SweepLeftovers(target.ExtensionsFolder);
        if (!TryMoveAside(folder))
        {
            return ExtensionRemoveOutcome.InUse;
        }

        SweepLeftovers(target.ExtensionsFolder);
        return ExtensionRemoveOutcome.Removed;
    }

    /// <summary>
    /// The extensions installed in a platform's <c>Extensions</c> folder, the one it bundles among them: each folder that holds a manifest.
    /// </summary>
    /// <param name="extensionsFolder">The platform's <c>Extensions</c> folder.</param>
    /// <returns>Each extension's folder and its manifest, by title; a manifest that cannot be read is null. None when the folder does not
    /// exist.</returns>
    public static IReadOnlyList<(string Folder, ExtensionPackageManifest? Manifest)> List(string extensionsFolder)
    {
        if (!Directory.Exists(extensionsFolder))
        {
            return [];
        }

        return [.. Directory.EnumerateDirectories(extensionsFolder)
            .Where(folder => !IsLeftover(folder) && File.Exists(Path.Combine(folder, ExtensionPackageManifest.FileName)))
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(folder => (folder, ReadInstalled(folder)))];
    }

    /// <summary>
    /// Copies the extensions of the current version into a version that is being deployed, before it is moved into place: each one the new
    /// version can run, which is neither the one it bundles nor one it holds already.
    /// </summary>
    /// <param name="fromExtensionsFolder">The current version's <c>Extensions</c> folder.</param>
    /// <param name="into">The version being deployed: its <c>Extensions</c> folder, under its <see cref="SharedPlatformRoot.PartialRoot"/>.</param>
    /// <returns>The extensions copied, and those left behind: built against an RDCore.SDK incompatible with the new version's, or for
    /// another system. An extension whose manifest cannot be read, or whose folder is not named by its title, is neither.</returns>
    /// <exception cref="IOException">An extension cannot be copied.</exception>
    public static CarriedExtensions CarryForward(string fromExtensionsFolder, ExtensionTarget into)
    {
        ArgumentNullException.ThrowIfNull(into);
        List<ExtensionPackageManifest> carried = [];
        List<ExtensionPackageManifest> leftBehind = [];
        foreach (var (folder, manifest) in List(fromExtensionsFolder))
        {
            if (manifest is null || string.Equals(manifest.Title, into.CoreExtension, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Path.GetFileName(folder), manifest.Title, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!IsCompatible(manifest, into))
            {
                leftBehind.Add(manifest);
                continue;
            }

            var copy = Path.Combine(into.ExtensionsFolder, manifest.Title);
            if (!Directory.Exists(copy))
            {
                CopyFolder(folder, copy);
                carried.Add(manifest);
            }
        }

        return new CarriedExtensions(carried, leftBehind);
    }

    /// <summary>
    /// Deletes the folders an install or a removal left in a platform's <c>Extensions</c> folder: a <c>.partial</c> folder an interrupted
    /// install left, and a <c>.removing</c> folder that could not be deleted. One that still cannot be deleted is left.
    /// </summary>
    /// <param name="extensionsFolder">The platform's <c>Extensions</c> folder.</param>
    public static void SweepLeftovers(string extensionsFolder)
    {
        if (!Directory.Exists(extensionsFolder))
        {
            return;
        }

        foreach (var folder in Directory.EnumerateDirectories(extensionsFolder).Where(IsLeftover))
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // a process still runs from it: the next sweep deletes it.
            }
        }
    }

    private static ExtensionInstallOutcome? Refusal(ExtensionPackageManifest manifest, ExtensionTarget target)
    {
        if (!IsFolderName(manifest.Title))
        {
            return ExtensionInstallOutcome.NotAFolderName;
        }

        if (string.Equals(manifest.Title, target.CoreExtension, StringComparison.OrdinalIgnoreCase))
        {
            return ExtensionInstallOutcome.CoreExtension;
        }

        if (!IsFolderName(manifest.Name))
        {
            return ExtensionInstallOutcome.ExecutableMissing;
        }

        if (!IsForTheSystem(manifest, target))
        {
            return ExtensionInstallOutcome.OtherRuntime;
        }

        return manifest.SdkVersion is { } sdk && sdk.IsCompatibleWith(target.Sdk) ? null : ExtensionInstallOutcome.IncompatibleSdk;
    }

    private static ExtensionInstallOutcome? Refusal(ExtensionPackageManifest manifest, ExtensionSignatureState signature,
        ExtensionInstallRules rules, bool anyTitle)
    {
        if ((rules.Title is { } title && !string.Equals(title, manifest.Title, StringComparison.OrdinalIgnoreCase))
            || (rules.Version is { } version && !BlockedExtension.IsSame(version, manifest.Version)))
        {
            return ExtensionInstallOutcome.NotTheOneAskedFor;
        }

        if (rules.Blocked.Any(blocked => blocked.Blocks(manifest.Title, manifest.Version)))
        {
            return ExtensionInstallOutcome.Blocked;
        }

        return signature switch
        {
            ExtensionSignatureState.Valid => null,
            ExtensionSignatureState.RetiredKey => ExtensionInstallOutcome.SignatureKeyRetired,
            ExtensionSignatureState.UnknownKey => ExtensionInstallOutcome.SignatureKeyUnknown,
            ExtensionSignatureState.NotSigned when !rules.AllowUnsigned => ExtensionInstallOutcome.NotSigned,
            ExtensionSignatureState.NotSigned => anyTitle || rules.AllowedTitles.Contains(manifest.Title, StringComparer.Ordinal)
                ? null
                : ExtensionInstallOutcome.NotAllowed,
            _ => ExtensionInstallOutcome.SignatureInvalid,
        };
    }

    // what is on disk is what was checked: the same manifest and signature, byte for byte, and the files the manifest lists.
    private static ExtensionInstallOutcome? Mismatch(string folder, ExtensionPackageManifest manifest, byte[] manifestBytes, byte[]? signatureBytes)
    {
        var found = ExtensionFileHashes.Of(folder);
        if (!string.Equals(found.GetValueOrDefault(manifest.Name), manifest.FileHash, StringComparison.Ordinal))
        {
            return ExtensionInstallOutcome.FileHashMismatch;
        }

        return ExtensionFileHashes.Match(manifest.FileHashes, found)
            && Holds(Path.Combine(folder, ExtensionPackageManifest.FileName), manifestBytes)
            && Holds(Path.Combine(folder, ExtensionSignature.FileName), signatureBytes)
                ? null
                : ExtensionInstallOutcome.ContentMismatch;
    }

    // whether a file has a content; null when there must be none.
    private static bool Holds(string path, byte[]? content)
    {
        var file = new FileInfo(path);
        return content is null
            ? !file.Exists
            : file.Exists && file.Length == content.Length && File.ReadAllBytes(path).AsSpan().SequenceEqual(content);
    }

    private static bool IsCompatible(ExtensionPackageManifest manifest, ExtensionTarget target) =>
        IsForTheSystem(manifest, target) && manifest.SdkVersion is { } sdk && sdk.IsCompatibleWith(target.Sdk);

    // a platform that does not name its system runs any package: a development build's manifest may name none.
    private static bool IsForTheSystem(ExtensionPackageManifest manifest, ExtensionTarget target) =>
        target.RuntimeIdentifier.Length == 0
        || string.Equals(manifest.RuntimeIdentifier, target.RuntimeIdentifier, StringComparison.OrdinalIgnoreCase);

    // a title, or an executable's name, is one file name: no separator, nothing a file name cannot hold, and no folder of its own suffix.
    private static bool IsFolderName(string name) =>
        name.Length > 0 && name is not ("." or "..") && name.Trim() == name
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name.IndexOfAny(['/', '\\', ':']) < 0
        && !name.EndsWith(PartialSuffix, StringComparison.OrdinalIgnoreCase) && !name.Contains(RemovingSuffix, StringComparison.OrdinalIgnoreCase);

    private static bool IsLeftover(string folder)
    {
        var name = Path.GetFileName(folder);
        return name.EndsWith(PartialSuffix, StringComparison.OrdinalIgnoreCase) || name.Contains(RemovingSuffix, StringComparison.OrdinalIgnoreCase);
    }

    // the folder of a title, in the case it is written on disk.
    private static string? FolderOf(string extensionsFolder, string title) =>
        Directory.Exists(extensionsFolder)
            ? Directory.EnumerateDirectories(extensionsFolder)
                .FirstOrDefault(folder => !IsLeftover(folder) && string.Equals(Path.GetFileName(folder), title, StringComparison.OrdinalIgnoreCase))
            : null;

    private static string ManifestPathOf(string zip) => $"{zip}!{ExtensionPackageManifest.FileName}";

    private static byte[]? ManifestBytesOf(ZipArchive archive, string zip)
    {
        if (archive.GetEntry(ExtensionPackageManifest.FileName) is not { } entry)
        {
            return null;
        }

        return entry.Length > ExtensionPackageManifest.MaxBytes
            ? throw ExtensionPackageManifest.TooLarge(ManifestPathOf(zip), entry.Length)
            : BytesOf(entry, ExtensionPackageManifest.MaxBytes);
    }

    // an entry's content, or one byte more than the most its reader takes, whatever length the zip says it has.
    private static byte[] BytesOf(ZipArchiveEntry entry, int most)
    {
        using var stream = entry.Open();
        var content = new byte[most + 1];
        return content[..stream.ReadAtLeast(content, content.Length, throwOnEndOfStream: false)];
    }

    private static ExtensionPackageManifest? ReadInstalled(string folder)
    {
        try
        {
            return ExtensionPackageManifest.Read(folder);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsUnder(string folder, string entryName)
    {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(folder, entryName));
        return !Path.IsPathRooted(entryName)
            && path.StartsWith(root, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    // a separator on Windows, and a character of a file's name elsewhere: no package holds one, so that each unzips to the same files everywhere.
    private static bool HoldsABackslash(string name) => name.Contains('\\');

    // two entries of one name: some systems tell their cases apart, and others unzip them to one file.
    private static bool HoldsAFileTwice(ZipArchive archive)
    {
        var files = archive.Entries.Select(entry => entry.FullName).Where(name => !name.EndsWith('/')).ToList();
        return files.Distinct(StringComparer.OrdinalIgnoreCase).Count() != files.Count;
    }

    // a zip made on Windows records no Unix mode: the executable the platform starts is made executable by its owner, its group and others.
    private static void MakeExecutable(string executable)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(executable, File.GetUnixFileMode(executable)
                | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
        }
    }

    // moved aside whole, then deleted: false when it cannot be moved, which on Windows is while a process runs from it.
    private static bool TryMoveAside(string folder)
    {
        var aside = $"{folder}{RemovingSuffix}-{Guid.NewGuid():N}";
        try
        {
            Directory.Move(folder, aside);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void CopyFolder(string from, string to)
    {
        var partial = to + PartialSuffix;
        Directory.CreateDirectory(partial);
        try
        {
            foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            {
                var copy = Path.Combine(partial, Path.GetRelativePath(from, file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(file, copy);
            }
        }
        catch
        {
            Directory.Delete(partial, recursive: true);
            throw;
        }

        Directory.Move(partial, to);
    }
}
