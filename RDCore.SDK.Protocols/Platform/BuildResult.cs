using RDCore.SDK.Model.Source;
using System.Text.Json.Serialization;

namespace RDCore.SDK.Platform.Protocol;

/// <summary>
/// How the build of a project's program ended, for a client that runs <c>rdc build</c>: the one JSON value that <c>--json</c> writes to the standard output,
/// whatever the outcome.
/// </summary>
/// <remarks>
/// Paths are absolute. Texts are in the language <c>rdc</c> writes its messages in, which can differ from the client's.
/// </remarks>
public sealed record class BuildResult
{
    /// <summary>
    /// Whether the program was built: <see cref="Reason"/> is <see cref="BuildReason.Built"/>.
    /// </summary>
    public bool Succeeded => Reason is BuildReason.Built;

    /// <summary>
    /// How the build ended.
    /// </summary>
    public BuildReason Reason { get; init; }

    /// <summary>
    /// The path of the folder the program is built in; <see langword="null"/> when the build ended before the folder was known.
    /// </summary>
    public string? Folder { get; init; }

    /// <summary>
    /// The path of the program that was built, or, for <see cref="BuildReason.ProgramInUse"/>, of the one that is running; <see langword="null"/> for any
    /// other reason.
    /// </summary>
    public string? Program { get; init; }

    /// <summary>
    /// What the build says beside <see cref="Errors"/>, such as why it was refused.
    /// </summary>
    public IReadOnlyList<string> Messages { get; init; } = [];

    /// <summary>
    /// The errors of the project's code, for <see cref="BuildReason.CompileErrors"/>.
    /// </summary>
    public IReadOnlyList<BuildError> Errors { get; init; } = [];
}

/// <summary>
/// An error of a project's code that a program cannot be built with.
/// </summary>
public sealed record class BuildError
{
    /// <summary>
    /// The path of the file the error is in; <see langword="null"/> for an error that is in no file.
    /// </summary>
    public string? File { get; init; }

    /// <summary>
    /// Where the error is in the file, zero-based; <see langword="null"/> when it has no place.
    /// </summary>
    public SourceRange? Range { get; init; }

    /// <summary>
    /// The error's diagnostic code, as <c>VBC00013</c>; empty when it has none.
    /// </summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// What is wrong.
    /// </summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// How a build ended.
/// </summary>
/// <remarks>
/// Written by name on the wire (<c>"built"</c>), unlike most enumerations of the protocol. A name that is not one of these is read as <see cref="Failed"/>.
/// </remarks>
[JsonConverter(typeof(BuildReasonJsonConverter))]
public enum BuildReason
{
    /// <summary>
    /// The build stopped on an error of its own, such as a file it could not write.
    /// </summary>
    [JsonStringEnumMemberName("failed")]
    Failed = 0,

    /// <summary>
    /// The program was built.
    /// </summary>
    [JsonStringEnumMemberName("built")]
    Built = 1,

    /// <summary>
    /// The project's code has errors (<see cref="BuildResult.Errors"/>).
    /// </summary>
    [JsonStringEnumMemberName("compileErrors")]
    CompileErrors = 2,

    /// <summary>
    /// The program of an earlier build is running, and its files cannot be replaced.
    /// </summary>
    [JsonStringEnumMemberName("programInUse")]
    ProgramInUse = 3,

    /// <summary>
    /// There is nothing to build as the project or the platform's settings are, as for a project that has no entry point (<see cref="BuildResult.Messages"/>).
    /// </summary>
    [JsonStringEnumMemberName("refused")]
    Refused = 4,
}

/// <summary>
/// Reads a reason this version does not have as <see cref="BuildReason.Failed"/>.
/// </summary>
internal sealed class BuildReasonJsonConverter() : LenientEnumJsonConverter<BuildReason>(BuildReason.Failed);
