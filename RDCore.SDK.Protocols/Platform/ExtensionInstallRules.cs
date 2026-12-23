namespace RDCore.SDK.Platform;

/// <summary>
/// An extension that <see cref="ExtensionInstallRules"/> refuses to install, whoever signed it: one version of it, or all of them.
/// </summary>
/// <param name="Title">The extension's title, in any case.</param>
/// <param name="Version">The version that is blocked, that one only; null blocks them all.</param>
public sealed record BlockedExtension(string Title, Version? Version = null)
{
    /// <summary>
    /// Whether a version of an extension is blocked.
    /// </summary>
    /// <param name="title">The extension's title.</param>
    /// <param name="version">Its version, whose missing parts are 0: <c>1.2</c> is <c>1.2.0.0</c>. Null, for a manifest that does not say, is
    /// blocked only when every version is.</param>
    public bool Blocks(string title, Version? version) =>
        string.Equals(title, Title, StringComparison.OrdinalIgnoreCase) && (Version is null || IsSame(Version, version));

    // System.Version tells 1.2 from 1.2.0.0.
    internal static bool IsSame(Version version, Version? other) => other is not null && Whole(version) == Whole(other);

    private static Version Whole(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
}

/// <summary>
/// Which extension packages are installed into a platform
/// (<see cref="ExtensionPackage.Install(string, ExtensionTarget, ExtensionInstallRules)"/>).
/// </summary>
/// <remarks>
/// A package signed with a key in use needs no allowed title. One that is not signed is refused, unless
/// <see cref="AllowUnsigned"/> is set and its title is allowed. One whose signature is invalid, or made with a retired or an
/// unknown key, is never installed.
/// </remarks>
public sealed record ExtensionInstallRules
{
    /// <summary>
    /// The titles that are installed without a signature when <see cref="AllowUnsigned"/> is set, compared by case.
    /// </summary>
    public required IReadOnlyCollection<string> AllowedTitles { get; init; }

    /// <summary>
    /// Whether a package that is not signed is installed when its title is allowed, as a developer's own build is. False by default. It changes
    /// nothing for a package whose signature is invalid, or made with a retired or an unknown key.
    /// </summary>
    public bool AllowUnsigned { get; init; }

    /// <summary>
    /// The extensions that are not installed, signed or not.
    /// </summary>
    public IReadOnlyCollection<BlockedExtension> Blocked { get; init; } = [];

    /// <summary>
    /// The title that was asked for, in any case: a package of another is refused. Null when none was.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// The version that was asked for, whose missing parts are 0: a package of another is refused. Null when none was.
    /// </summary>
    public Version? Version { get; init; }

    /// <summary>
    /// Whether a version earlier than the installed one replaces it.
    /// </summary>
    public bool Force { get; init; }

    /// <summary>
    /// The keys whose signatures are accepted: the platform's (<see cref="ExtensionSigningKeys.Platform"/>), unless a test gives its own.
    /// </summary>
    public IReadOnlyList<ExtensionSigningKey> Keys { get; init; } = ExtensionSigningKeys.Platform;
}

/// <summary>
/// What installing an extension package did, and which package it was.
/// </summary>
/// <param name="Outcome">What the install did, or why it did not install.</param>
/// <param name="Manifest">The package's manifest; null when it holds none.</param>
/// <param name="Previous">The manifest of the extension of the title that was installed before; null when there was none, when its manifest
/// cannot be read, or when the package was refused before it was looked for.</param>
/// <param name="Signature">What the package's signature says.</param>
public sealed record ExtensionInstallResult(ExtensionInstallOutcome Outcome, ExtensionPackageManifest? Manifest,
    ExtensionPackageManifest? Previous, ExtensionSignatureState Signature);
