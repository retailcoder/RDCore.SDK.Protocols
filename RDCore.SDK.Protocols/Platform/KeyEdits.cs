using RDCore.SDK.Client;
using RDCore.SDK.Model.Source;
using System.Text.Json.Serialization;

namespace RDCore.SDK.Platform.Protocol;

/// <summary>
/// What a key did, or is to do, that the language server is asked the rest of (<see cref="KeyEditsParams"/>).
/// </summary>
/// <remarks>
/// Written by name on the wire (<c>"deletedOpener"</c>), unlike most enumerations of the protocol.
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter<KeyEditsKind>))]
public enum KeyEditsKind
{
    /// <summary>
    /// Backspace deleted a <c>(</c>, a <c>[</c> or a <c>"</c> (<see cref="KeyEditsParams.Deleted"/>), and the document no longer has it: the edits delete its
    /// closer, or join a string literal to the one on the line above.
    /// </summary>
    [JsonStringEnumMemberName("deletedOpener")]
    DeletedOpener = 0,

    /// <summary>
    /// Ctrl+Enter was pressed, and the document is as it was: the edit splits the string literal at the caret in two, with a <c>vbNewLine</c> between them.
    /// </summary>
    [JsonStringEnumMemberName("breakString")]
    BreakString = 1,

    /// <summary>
    /// A selection was put in quotes, and the document has them: the edits double the quotes in the text between.
    /// </summary>
    [JsonStringEnumMemberName("wrapped")]
    Wrapped = 2,
}

/// <summary>
/// The document of a <see cref="KeyEditsParams"/> (<strong>LSP 3.17</strong> §TextDocumentIdentifier).
/// </summary>
public sealed record class KeyEditsDocument
{
    /// <summary>
    /// The address of the document.
    /// </summary>
    public Uri? Uri { get; init; }
}

/// <summary>
/// Request <c>rdcore/textDocument/keyEdits</c> (<see cref="RDCorePlatformProtocol.KeyEdits"/>): asks the language server what else a key changes in a document,
/// for a key that <c>textDocument/onTypeFormatting</c> does not cover.
/// </summary>
/// <remarks>
/// <para>
/// The language server answers the edits (<see cref="RefactorTextEdit"/>, as <strong>LSP 3.17</strong> §TextEdit has them), which the client applies, or
/// <see langword="null"/> when there is nothing to add. <see langword="null"/> means that there is nothing for the server to do, and the editor applies the key
/// itself: for <see cref="KeyEditsKind.BreakString"/> it does what the key usually does, and for the other kinds the document has the key's effect already. An
/// error, such as -32801 (<c>ContentModified</c>) for a document that has changed, is treated the same way, so that a key never does nothing.
/// </para>
/// <para>
/// The answer has no caret. Text inserted at the caret goes before it, and the caret of a <see cref="KeyEditsKind.BreakString"/> goes to the end of the last
/// edit's text. The edits are of the document as it was when the request was sent: a client drops an answer for a document that has changed since.
/// </para>
/// </remarks>
public record class KeyEditsParams
{
    /// <summary>
    /// The document.
    /// </summary>
    public KeyEditsDocument? TextDocument { get; init; }

    /// <summary>
    /// The caret, as an empty range; for <see cref="KeyEditsKind.Wrapped"/>, the text between the new quotes.
    /// </summary>
    public SourceRange Range { get; init; }

    /// <summary>
    /// What the key did, or is to do.
    /// </summary>
    public KeyEditsKind Kind { get; init; }

    /// <summary>
    /// For <see cref="KeyEditsKind.DeletedOpener"/>, the character that was deleted; <see langword="null"/> otherwise.
    /// </summary>
    public string? Deleted { get; init; }
}
