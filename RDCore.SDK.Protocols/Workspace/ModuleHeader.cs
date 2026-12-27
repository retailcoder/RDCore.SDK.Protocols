using System.Text.RegularExpressions;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Workspace.Forms;

namespace RDCore.SDK.Workspace;

/// <summary>
/// Reads what a VBA module's header says about the module itself, and writes the header of a new module.
/// </summary>
/// <remarks>
/// A class or designer module (a <c>.cls</c>, a <c>UserForm</c>) is exported with a <c>VERSION</c>
/// header line (<c>VERSION 1.0 CLASS</c> for a class, <c>VERSION 5.00</c> for a designer) followed by
/// a <c>BEGIN … END</c> attribute block. A standard module has no such header and opens directly on
/// its <c>Attribute VB_Name</c>. A <em>VERSION line at the top of the text</em> is the signal, independent
/// of the file extension: RD-VBA determines a module's kind from its source, not from <c>.cls</c> vs
/// <c>.bas</c>.
/// <para>
/// A document module's export (a <c>.doccls</c>) carries no header: what makes a module one is the
/// project's word for it, which <see cref="ProjectModuleKinds.Of(DocClassType?, string?, string?)"/> reads before this.
/// </para>
/// </remarks>
public static partial class ModuleHeader
{
    /// <summary>
    /// The regular expression of a name as a module's source writes one (<strong>MS-VBAL §3.3.5</strong>): a letter or an underscore, then letters,
    /// digits and underscores, where any character that is not ASCII counts as a letter. <c>État</c> and <c>lblN°</c> are names, as <c>Etat</c> is.
    /// </summary>
    /// <remarks>
    /// Two characters that are not ASCII end a name, the line separators U+2028 and U+2029. The pattern has no anchor and no group: a pattern that reads a
    /// line of a module's header or code is built with it. No name code declares begins with an underscore, but a designer writes properties that do
    /// (<c>_ExtentX</c>).
    /// </remarks>
    public const string NamePattern = @"[A-Za-z_\u0080-\u2027\u202A-\uFFFF][A-Za-z0-9_\u0080-\u2027\u202A-\uFFFF]*";

    /// <summary>
    /// A module's <c>Attribute VB_Name</c> line (<strong>MS-VBAL §4.2</strong>): the whole header of a new standard module's file, as the VBE exports
    /// one, and the line an edit inserts at <see cref="AttributesLineOf"/> into a module of any kind that does not name itself.
    /// </summary>
    /// <param name="name">The module's name; a quote in it is written doubled, as <see cref="ModuleName.FromSource"/> reads it.</param>
    /// <param name="newLine">The line break that ends the line: the text the line goes in uses one.</param>
    /// <returns>The line, ended: the module's code or its next attribute follows it.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="newLine"/> is empty.</exception>
    public static string NameAttribute(string name, string newLine)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(newLine);
        return $"Attribute VB_Name = \"{name.Replace("\"", "\"\"")}\"{newLine}";
    }

    /// <summary>
    /// The header of a new class module's file, as the VBE exports one: the <c>VERSION 1.0 CLASS</c> block, then its attributes (<strong>MS-VBAL §4.2</strong>,
    /// <strong>§5.2.4.1</strong>): <c>VB_Name</c>, <c>VB_GlobalNameSpace = False</c>, <c>VB_Creatable</c> and <c>VB_Exposed</c> for its
    /// <paramref name="instancing"/>, and <c>VB_PredeclaredId</c>.
    /// </summary>
    /// <param name="name">The class's name; a quote in it is written doubled, as <see cref="ModuleName.FromSource"/> reads it.</param>
    /// <param name="instancing">Whether projects that reference the class's project see it and create it.</param>
    /// <param name="predeclaredId">Whether the class has a default instance (<strong>MS-VBAL §5.2.4.1.2</strong>).</param>
    /// <param name="newLine">The line break that ends each line: the text the header goes in uses one.</param>
    /// <returns>The header, its last line ended: the class's code follows it.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="newLine"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="instancing"/> is not a <see cref="ClassInstancing"/> value.</exception>
    public static string OfClassModule(string name, ClassInstancing instancing, bool predeclaredId, string newLine)
    {
        var (exposed, creatable) = instancing switch
        {
            ClassInstancing.Private => (false, false),
            ClassInstancing.PublicNotCreatable => (true, false),
            ClassInstancing.PublicCreatable => (true, true),
            _ => throw new ArgumentOutOfRangeException(nameof(instancing), instancing, null),
        };

        string Line(string text) => text + newLine;
        string Flag(bool value) => value ? "True" : "False";
        return Line("VERSION 1.0 CLASS") + Line("BEGIN") + Line("  MultiUse = -1  'True") + Line("END")
            + NameAttribute(name, newLine)
            + Line("Attribute VB_GlobalNameSpace = False")
            + Line($"Attribute VB_Creatable = {Flag(creatable)}")
            + Line($"Attribute VB_PredeclaredId = {Flag(predeclaredId)}")
            + Line($"Attribute VB_Exposed = {Flag(exposed)}");
    }

    /// <summary>
    /// Whether <paramref name="source"/> opens on a module <c>VERSION</c> header: it is a class
    /// or designer module. <c>null</c> when there is no source to inspect.
    /// </summary>
    /// <remarks>
    /// The header is the first line of the text that is not blank. A <c>VERSION</c> line further down is code.
    /// </remarks>
    /// <param name="source">The raw module source, or <c>null</c> when it could not be read.</param>
    public static bool? IsClassModule(string? source)
        => string.IsNullOrEmpty(source) ? null : VersionHeader().IsMatch(source);

    /// <summary>
    /// Where the <c>Attribute VB_Name</c> line that names the module (<see cref="ModuleName.FromSource"/>) writes its name: the range between its quotes.
    /// </summary>
    /// <remarks>
    /// Lines are the text's as a client of the protocol counts them: a carriage return and a line feed, a line feed, and a carriage return each end
    /// one. The range is zero-based, on one line, and covers the name as written, a doubled quote included. A line that does not name the module is
    /// not it: a line inside a block of the file (<see cref="FileBlocks"/>), or one with more than the attribute on it, such as a comment.
    /// </remarks>
    /// <param name="source">The module file's text, or <c>null</c> when it could not be read.</param>
    /// <returns>The name's range, which is empty for <c>Attribute VB_Name = ""</c>; or <c>null</c> when no line names the module, which is then named by
    /// its file.</returns>
    public static SourceRange? NameRangeOf(string? source)
    {
        if (string.IsNullOrEmpty(source) || ModuleName.NameOf(source) is not { } name)
        {
            return null;
        }

        var line = FileBlocks.LineOf(source, name.Index);
        var character = name.Index - (source.LastIndexOfAny(['\r', '\n'], name.Index - 1) + 1);
        return new SourceRange(line, character, line, character + name.Length);
    }

    /// <summary>
    /// The line of <paramref name="source"/> a module's first attribute goes on, which is where an edit inserts its <c>Attribute VB_Name</c>
    /// when its source writes none. A module's name is its <c>VB_Name</c> (<strong>MS-VBAL §4.2</strong>); a module whose source writes none is named
    /// by its file.
    /// </summary>
    /// <remarks>
    /// The line follows the header: after the <c>VERSION</c> line, the <c>Object</c> lines of the controls the module uses, and the header's
    /// <c>Begin</c> … <c>End</c> block, at the <c>End</c> of its own <c>Begin</c> (a designer's block holds its controls' blocks). A module
    /// whose first line that is not blank is not a <c>VERSION</c> line has no header: its attributes go on its first line. Blank lines before the header,
    /// and between its parts, are passed over. A block whose <c>End</c> the text never writes ends with the text, and the attributes go on its last
    /// line. Lines are split as <see cref="NameRangeOf"/> splits them.
    /// </remarks>
    /// <param name="source">The module file's text, or <c>null</c> when it could not be read.</param>
    /// <returns>The zero-based line; <c>0</c> for no text.</returns>
    public static int AttributesLineOf(string? source)
    {
        var lines = LinesOf(source);
        var top = Array.FindIndex(lines, text => !string.IsNullOrWhiteSpace(text));
        if (top < 0 || !lines[top].TrimStart().StartsWith("VERSION ", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        // past the Object lines, and on to the Begin of the header's block when it has one: a blank line among them is the header's.
        var line = top + 1;
        for (var next = line; next < lines.Length; next++)
        {
            if (lines[next].TrimStart().StartsWith("Object ", StringComparison.OrdinalIgnoreCase))
            {
                line = next + 1;
            }
            else if (!string.IsNullOrWhiteSpace(lines[next]))
            {
                line = IsBegin(lines[next]) ? next : line;
                break;
            }
        }

        if (line < lines.Length && IsBegin(lines[line]))
        {
            for (var depth = 0; line < lines.Length; line++)
            {
                depth += IsBegin(lines[line]) ? 1 : lines[line].Trim().Equals("End", StringComparison.OrdinalIgnoreCase) ? -1 : 0;
                if (depth == 0)
                {
                    break;
                }
            }

            line = Math.Min(line + 1, lines.Length - 1);
        }

        return Math.Min(line, lines.Length - 1);
    }

    /// <summary>
    /// The designer <paramref name="source"/>'s header names: the <c>Begin &lt;class&gt; &lt;name&gt;</c> line that opens a designer module's designer
    /// block, which is what makes the module a form, an MDI form, a user control or a property page of Visual Basic 6.0 (<c>VB.Form</c>,
    /// <c>VB.MDIForm</c>, <c>VB.UserControl</c>, <c>VB.PropertyPage</c>), or a VBA UserForm.
    /// </summary>
    /// <remarks>
    /// The header is a <c>VERSION</c> line (<c>VERSION 5.00</c>) on the text's first line that is not blank; then the <c>Object</c> lines of the ActiveX
    /// controls a Visual Basic 6.0 designer uses, and blank lines; then the <c>Begin</c> line. A class module's header names no designer: its
    /// <c>VERSION 1.0 CLASS</c> is followed by <c>BEGIN</c> alone. A Microsoft Forms class identifier names a UserForm, whose class is
    /// <c>MSForms.UserForm</c> (<see cref="FormControlClass.MSFormsDesignerClassId"/>); any other is the class identifier alone. Lines are split as
    /// <see cref="NameRangeOf"/> splits them.
    /// </remarks>
    /// <param name="source">The module file's text, or <c>null</c> when it could not be read.</param>
    /// <returns>
    /// The designer, its class, the name it gives the form, where, and the line that closes its block (<see cref="DesignerHeader.EndLine"/>); or
    /// <c>null</c> when the text has no such header: a standard or class module, or no text.
    /// </returns>
    public static DesignerHeader? DesignerOf(string? source)
    {
        var lines = LinesOf(source);
        var index = 0;
        while (index < lines.Length && string.IsNullOrWhiteSpace(lines[index]))
        {
            index++;
        }

        if (index == lines.Length || !DesignerVersionLine().IsMatch(lines[index]))
        {
            return null;
        }

        for (index++; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.Length > 0 && !line.StartsWith("Object", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
        }

        if (index == lines.Length || DesignerBeginLine().Match(lines[index]) is not { Success: true } begin)
        {
            return null;
        }

        var name = begin.Groups["name"];
        return new DesignerHeader(DesignerClassOf(begin.Groups["class"].Value), name.Value, index, name.Index, EndOf(lines, index));
    }

    // the line of the End that closes the block opened at `begin`, past the blocks of its controls, or null when the text never closes it. A property
    // group's lines (BeginProperty ... EndProperty) are the property's: no Begin or End among them opens or closes a block.
    private static int? EndOf(string[] lines, int begin)
    {
        var open = 1;
        var propertyDepth = 0;
        for (var index = begin + 1; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.StartsWith("BeginProperty", StringComparison.OrdinalIgnoreCase))
            {
                propertyDepth++;
            }
            else if (line.StartsWith("EndProperty", StringComparison.OrdinalIgnoreCase))
            {
                propertyDepth = Math.Max(0, propertyDepth - 1);
            }
            else if (propertyDepth > 0)
            {
                continue;
            }
            else if (DesignerBeginLine().IsMatch(lines[index]))
            {
                open++;
            }
            else if (line.Equals("End", StringComparison.OrdinalIgnoreCase) && --open == 0)
            {
                return index;
            }
        }

        return null;
    }

    // a designer's class as its Begin line writes it; the Microsoft Forms designer's class identifier is a UserForm's
    private static FormControlClass DesignerClassOf(string token)
    {
        var @class = FormControlClass.Parse(token);
        return @class.ClassId == FormControlClass.MSFormsDesignerClassId
            ? @class with { Library = FormControlClass.MSFormsLibrary, Name = "UserForm" }
            : @class;
    }

    private static string[] LinesOf(string? source) => string.IsNullOrEmpty(source) ? [] : [.. FileBlocks.Lines(source)];

    // a line that opens a block of the header: BEGIN, or Begin and what it describes; BeginProperty opens a property group inside a block
    private static bool IsBegin(string line)
    {
        var trimmed = line.Trim();
        return trimmed.StartsWith("Begin", StringComparison.OrdinalIgnoreCase) && (trimmed.Length == 5 || char.IsWhiteSpace(trimmed[5]));
    }

    // the `VERSION <n>[.<n>][ CLASS]` line VBA writes at the top of a class or designer module, alone on the first line of the text that is not blank:
    // only blank lines go before it, and CR LF, LF and CR alone each end a line. The strict shape (digits and an optional CLASS keyword only) keeps any
    // other first line from matching.
    [GeneratedRegex(@"\A(?:\s*[\r\n])?[ \t]*VERSION[ \t]+[0-9]+(?:\.[0-9]+)?(?:[ \t]+CLASS)?[ \t]*(?=[\r\n]|\z)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VersionHeader();

    // a designer module's VERSION line (VERSION 5.00), alone on the first line of its text that is not blank
    [GeneratedRegex(@"^[ \t]*VERSION[ \t]+[0-9]+(?:\.[0-9]+)?[ \t]*\r?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DesignerVersionLine();

    // the line that opens a designer block, or a control's block inside it: Begin, then a class (VB.Form, a bare name, a {CLSID}), then a name
    [GeneratedRegex(@"^[ \t]*Begin[ \t]+(?<class>\{[0-9A-Fa-f-]+\}|" + NamePattern + @"(?:\." + NamePattern + @")?)"
        + @"[ \t]+(?<name>" + NamePattern + @")[ \t]*\r?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DesignerBeginLine();
}
