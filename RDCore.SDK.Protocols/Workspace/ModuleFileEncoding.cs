using System.Text;
using System.Text.Unicode;

namespace RDCore.SDK.Workspace;

/// <summary>
/// The encoding a module file is written in, by the platform's one rule: what decodes a module's file, and writes it back, asks here.
/// </summary>
/// <remarks>
/// <para>
/// A file's encoding is read from its byte order mark: UTF-8, UTF-16 (little or big endian), or UTF-32 (little endian). A file without one is UTF-8 when its
/// bytes are valid UTF-8, and is otherwise in an ANSI code page: the environment's (<c>Environment.AnsiCodePage</c>), or <see cref="DefaultAnsiCodePage"/>.
/// The code page of the operating system is never used: Linux and macOS have none, and a file would read differently on each machine.
/// </para>
/// <para>
/// The language server's edits count the characters of the text this encoding gives. A client that applies them to a file it has not opened decodes the file
/// this way: a text decoded in another encoding has other columns after the first character that is not ASCII, and an edit would change the wrong ones.
/// </para>
/// </remarks>
public static class ModuleFileEncoding
{
    /// <summary>
    /// The ANSI code page a file without a byte order mark that is not UTF-8 is read in when no setting names one: Windows-1252, the code page Office for
    /// Windows writes Western European module files in.
    /// </summary>
    public const int DefaultAnsiCodePage = 1252;

    /// <summary>
    /// The encoding of a file, in <see cref="DefaultAnsiCodePage"/> when it has no byte order mark and is not UTF-8.
    /// </summary>
    /// <param name="bytes">The bytes of the file.</param>
    /// <returns>The encoding, as <see cref="Of(ReadOnlySpan{byte}, Encoding)"/> gives it. It refuses a character it cannot write.</returns>
    public static Encoding Of(ReadOnlySpan<byte> bytes) => Of(bytes,
        CodePagesEncodingProvider.Instance.GetEncoding(DefaultAnsiCodePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!);

    /// <summary>
    /// The encoding of an RDForms form's document (<see cref="ProjectModuleKinds.RDFormsDocumentExtension"/>), which is XML: UTF-8 when it has no byte order
    /// mark, and never an ANSI code page.
    /// </summary>
    /// <param name="bytes">The bytes of the document.</param>
    /// <returns>
    /// The encoding, as <see cref="Of(ReadOnlySpan{byte}, Encoding)"/> gives it. It refuses bytes that are not valid in it
    /// (<see cref="DecoderFallbackException"/>).
    /// </returns>
    public static Encoding OfRDFormsDocument(ReadOnlySpan<byte> bytes)
        => Of(bytes, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));

    /// <summary>
    /// The encoding of a file.
    /// </summary>
    /// <param name="bytes">The bytes of the file.</param>
    /// <param name="ansi">
    /// The encoding of a file that has no byte order mark and is not UTF-8. It is returned as it is given: one that replaces what it cannot decode or write
    /// loses it without an error.
    /// </param>
    /// <returns>
    /// The encoding. Its preamble (<see cref="Encoding.GetPreamble"/>) is the byte order mark the file starts with, which is no part of its text, and is empty
    /// when the file has none. A Unicode encoding refuses bytes that are not valid in it (<see cref="DecoderFallbackException"/>).
    /// </returns>
    public static Encoding Of(ReadOnlySpan<byte> bytes, Encoding ansi)
    {
        ArgumentNullException.ThrowIfNull(ansi);
        return bytes switch
        {
            [0xEF, 0xBB, 0xBF, ..] => new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true),
            // before UTF-16 LE, whose mark it starts with.
            [0xFF, 0xFE, 0x00, 0x00, ..] => new UTF32Encoding(bigEndian: false, byteOrderMark: true, throwOnInvalidCharacters: true),
            [0xFF, 0xFE, ..] => new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true),
            [0xFE, 0xFF, ..] => new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true),
            _ when Utf8.IsValid(bytes) => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
            _ => ansi,
        };
    }
}
