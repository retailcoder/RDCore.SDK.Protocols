using System.Text.RegularExpressions;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

[TestClass]
public sealed class ModuleHeaderTests
{
    private const string ClassModule =
        "VERSION 1.0 CLASS\r\nBEGIN\r\n  MultiUse = -1  'True\r\nEND\r\nAttribute VB_Name = \"C1\"\r\n";

    private const string DesignerModule =
        "VERSION 5.00\r\nBegin {C62A69F0-16DC-11CE-9E98-00AA00574A4F} Form1 \r\nEnd\r\nAttribute VB_Name = \"Form1\"\r\n";

    private const string StandardModule =
        "Attribute VB_Name = \"M1\"\r\nOption Explicit\r\nPublic X As Long\r\n";

    // MS-VBA and VB6 take any character 128 to 255 of code page 1252 in a variable's name, first or later, and lblN° and lblM² as a control's name too.
    [TestMethod]
    [DataRow("lblN°", true)]
    [DataRow("lblM²", true)]
    [DataRow("œuvre", true)]
    [DataRow("°C", true, DisplayName = "a symbol first")]
    [DataRow("naïve_1", true)]
    [DataRow("1abc", false, DisplayName = "a digit first")]
    [DataRow("lbl N", false, DisplayName = "a space")]
    [DataRow("lbl-N", false, DisplayName = "an ASCII symbol")]
    [DataRow("lbl\u2028N", false, DisplayName = "a Unicode line separator")]
    public void NamePattern_IsANameAsSourceWritesOne(string text, bool isName)
        => Assert.AreEqual(isName, Regex.IsMatch(text, $@"\A(?:{ModuleHeader.NamePattern})\z"));

    [TestMethod]
    [DataRow(ClassModule)]
    [DataRow(DesignerModule)]
    [DataRow("version 1.0 class\r\n")]          // keywords are case-insensitive
    [DataRow("  VERSION 1.0 CLASS  \r\n")]      // leading/trailing whitespace
    [DataRow("\r\nVERSION 1.0 CLASS\r\n")]      // a leading blank line
    public void IsClassModule_True_WhenSourceHasAVersionHeader(string source)
        => Assert.AreEqual(true, ModuleHeader.IsClassModule(source));

    [TestMethod]
    [DataRow(StandardModule)]
    [DataRow("Option Explicit\r\n' VERSION 1.0 CLASS was here once\r\n")] // not on its own line
    [DataRow("Attribute VB_Name = \"NotAClass\"\r\n")]
    [DataRow("Option Explicit\r\nClass Logger\r\nVERSION 1.0 CLASS\r\nEnd Class\r\n")] // inside a block: the block's code
    [DataRow("Attribute VB_Name = \"M1\"\r\nPublic Sub Main()\r\n    Version 5\r\nEnd Sub\r\nPublic Sub Version(ByVal n As Long)\r\nEnd Sub\r\n")] // a call
    [DataRow("Option Explicit\r\n' see _\r\n  Version 2\r\n")] // a continued comment
    [DataRow("Public Sub Go()\r\n    VERSION 1.0 CLASS\r\nEnd Sub\r\n")] // a line of a procedure
    [DataRow("Attribute VB_Name = \"M1\"\rPublic Sub Main()\rVersion 5\rEnd Sub\r")] // lines a carriage return alone ends
    public void IsClassModule_False_WhenSourceHasNoVersionHeader(string source)
        => Assert.AreEqual(false, ModuleHeader.IsClassModule(source));

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void IsClassModule_Null_WhenThereIsNoSource(string? source)
        => Assert.IsNull(ModuleHeader.IsClassModule(source));

    private static string Lines(params string[] lines) => string.Join("\r\n", lines) + "\r\n";

    private const string Form = "VERSION 5.00\r\nObject = \"{831FDD16-0C5C-11D2-A9FC-0000F8754DA1}#2.0#0\"; \"MSCOMCTL.OCX\"\r\n" +
        "Begin VB.Form Picker \r\n   Caption = \"Pick\"\r\n   Begin VB.CommandButton Ok \r\n      Caption = \"OK\"\r\n" +
        "      BeginProperty Font \r\n         Name = \"Tahoma\"\r\n      EndProperty\r\n   End\r\nEnd\r\n";

    [TestMethod]
    [DataRow(StandardModule, 0, 21, 23, DisplayName = "a standard module")]
    [DataRow(ClassModule, 4, 21, 23, DisplayName = "a class module, after its header")]
    [DataRow(DesignerModule, 3, 21, 26, DisplayName = "a designer module")]
    [DataRow("Option Explicit\r\n  attribute  vb_name=\"Late\"\r\n", 1, 22, 26, DisplayName = "any case and spacing, on a later line")]
    [DataRow("Attribute VB_Name = \"\"\r\n", 0, 21, 21, DisplayName = "an empty name")]
    [DataRow("Class Logger\r\nAttribute VB_Name = \"Other\"\r\nEnd Class\r\nAttribute VB_Name = \"Backup\"\r\n", 3, 21, 27,
        DisplayName = "the file's own, after a block that writes one")]
    [DataRow("Attribute VB_Name = \"A\"\"B\"\r\n", 0, 21, 25, DisplayName = "a doubled quote, as written")]
    [DataRow("Attribute VB_Name = \"X\" 'note\r\nAttribute VB_Name = \"Y\"\r\n", 1, 21, 22,
        DisplayName = "the line that names the module, after one with a comment")]
    [DataRow("VERSION 1.0 CLASS\rBEGIN\r\n  MultiUse = -1  'True\rEND\nAttribute VB_Name = \"Mixed\"\r\n", 4, 21, 26,
        DisplayName = "lines a carriage return, a line feed or both end, as a client counts them")]
    public void NameRangeOf_IsBetweenTheQuotesOfTheLineThatNamesTheModule(string source, int line, int start, int end)
        => Assert.AreEqual(new SourceRange(line, start, line, end), ModuleHeader.NameRangeOf(source));

    [TestMethod]
    [DataRow(null, DisplayName = "no source")]
    [DataRow("Option Explicit\r\nPublic X As Long\r\n", DisplayName = "no VB_Name line")]
    [DataRow("' Attribute VB_Name = \"Commented\"\r\n", DisplayName = "a comment that writes one")]
    [DataRow("Attribute VB_Description = \"VB_Name\"\r\n", DisplayName = "another attribute")]
    [DataRow("Attribute VB_Name = \"X\" 'note\r\n", DisplayName = "a line with a comment after the name, which names no module")]
    public void NameRangeOf_IsNull_WhenNoLineNamesTheModule(string? source)
        => Assert.IsNull(ModuleHeader.NameRangeOf(source));

    // the range is where the module's name is written: the name the platform reads there, a doubled quote unescaped.
    [TestMethod]
    [DataRow("Attribute VB_Name = \"A\"\"B\"\r\n", DisplayName = "a doubled quote")]
    [DataRow("Attribute VB_Name = \"X\" 'note\r\nAttribute VB_Name = \"Y\"\r\n", DisplayName = "after a line with a comment")]
    [DataRow("Class Logger\r\nAttribute VB_Name = \"Other\"\r\nEnd Class\r\nAttribute VB_Name = \"Backup\"\r\n", DisplayName = "after a block")]
    public void NameRangeOf_IsWhereTheModulesNameIsWritten(string source)
    {
        var range = ModuleHeader.NameRangeOf(source)!.Value;
        var written = source.Split('\n')[range.Start.Line][range.Start.Character..range.End.Character];

        Assert.AreEqual(ModuleName.FromSource(source), written.Replace("\"\"", "\""));
    }

    [TestMethod]
    [DataRow("Option Explicit\r\nPublic Sub Go()\r\nEnd Sub\r\n", 0, DisplayName = "no header: its first line")]
    [DataRow(null, 0, DisplayName = "no source")]
    [DataRow("VERSION 1.0 CLASS\r\nBEGIN\r\n  MultiUse = -1  'True\r\nEND\r\nOption Explicit\r\n", 4, DisplayName = "a class: after its BEGIN block")]
    [DataRow(Form + "Option Explicit\r\n", 11, DisplayName = "a form: after its Object lines and its block, the blocks of its controls included")]
    [DataRow("VERSION 5.00\r\nObject = \"{X}#1.0#0\"; \"A.OCX\"\r\nObject = \"{Y}#1.0#0\"; \"B.OCX\"\r\nOption Explicit\r\n", 3,
        DisplayName = "Object lines and no block: after them")]
    [DataRow("VERSION 5.00\r\nBegin VB.Form Picker \r\n   Begin VB.Label L \r\n   End\r\n", 4, DisplayName = "a block never ended: its last line")]
    [DataRow("\r\n \r\nVERSION 1.0 CLASS\r\nBEGIN\r\nEND\r\nOption Explicit\r\n", 5, DisplayName = "blank lines before the header")]
    [DataRow("\r\n\r\nOption Explicit\r\n", 0, DisplayName = "blank lines and no header: its first line")]
    [DataRow("VERSION 1.0 CLASS\r\n\r\nBEGIN\r\nEND\r\nOption Explicit\r\n", 4, DisplayName = "a blank line before the BEGIN block")]
    [DataRow("VERSION 5.00\r\nObject = \"{X}#1.0#0\"; \"A.OCX\"\r\n\r\nObject = \"{Y}#1.0#0\"; \"B.OCX\"\r\n\r\nBegin VB.Form F \r\nEnd\r\n", 7,
        DisplayName = "blank lines among the Object lines and before the block")]
    [DataRow("VERSION 5.00\r\nObject = \"{X}#1.0#0\"; \"A.OCX\"\r\n\r\nOption Explicit\r\n", 2, DisplayName = "no block: after the last Object line")]
    public void AttributesLineOf_IsTheLineAfterTheHeader(string? source, int line)
        => Assert.AreEqual(line, ModuleHeader.AttributesLineOf(source));

    [TestMethod]
    public void AttributesLineOf_AModuleThatHasAVBName_IsTheLineOfIt()
    {
        var source = Form + "Attribute VB_Name = \"Picker\"\r\nOption Explicit\r\n";

        Assert.AreEqual(ModuleHeader.NameRangeOf(source)?.Start.Line, ModuleHeader.AttributesLineOf(source));
    }

    [TestMethod]
    [DataRow(Form, "VB", "Form", null, "Picker", 2, 14, DisplayName = "a form, after its Object line")]
    [DataRow("VERSION 5.00\r\nBegin VB.MDIForm Main\r\nEnd\r\n", "VB", "MDIForm", null, "Main", 1, 17, DisplayName = "an MDI form")]
    [DataRow("VERSION 5.00\r\nObject = \"{X}#1.0#0\"; \"A.OCX\"\r\n\r\nBegin VB.UserControl Gauge \r\nEnd\r\n", "VB", "UserControl", null, "Gauge", 3, 21,
        DisplayName = "a user control, after an Object line and a blank line")]
    [DataRow("\r\n  version 5.00\r\n   begin VB.PropertyPage General\r\n   End\r\n", "VB", "PropertyPage", null, "General", 2, 25,
        DisplayName = "a property page, in any case and indentation, after a blank line")]
    [DataRow(DesignerModule, "MSForms", "UserForm", "C62A69F0-16DC-11CE-9E98-00AA00574A4F", "Form1", 1, 45, DisplayName = "a UserForm")]
    [DataRow("VERSION 5.00\r\nBegin {8BD21D10-EC42-11CE-9E0D-00AA006002F3} Report1\r\nEnd\r\n", null, null, "8BD21D10-EC42-11CE-9E0D-00AA006002F3",
        "Report1", 1, 45, DisplayName = "another ActiveX designer: its class identifier alone")]
    [DataRow("VERSION 5.00\r\nBegin VB.Form Étang \r\nEnd\r\n", "VB", "Form", null, "Étang", 1, 14, DisplayName = "a form named with an accent")]
    [DataRow("VERSION 5.00\r\nBegin {C62A69F0-16DC-11CE-9E98-00AA00574A4F} Été_2 \r\nEnd\r\n", "MSForms", "UserForm",
        "C62A69F0-16DC-11CE-9E98-00AA00574A4F", "Été_2", 1, 45, DisplayName = "a UserForm named with accents")]
    [DataRow("VERSION 5.00\r\nBegin VB.Form แบบที่ \r\nEnd\r\n", "VB", "Form", null, "แบบที่", 1, 14, DisplayName = "a name whose letters have combining marks")]
    public void DesignerOf_IsTheClassAndNameOfTheBeginLineAfterTheHeader(
        string source, string? library, string? className, string? classId, string formName, int line, int nameColumn)
    {
        var expected = new DesignerHeader(new(library, className, classId is null ? null : Guid.Parse(classId)), formName, line, nameColumn, EndLine: null);

        var actual = ModuleHeader.DesignerOf(source);

        Assert.IsNotNull(actual);
        Assert.AreEqual(expected, actual with { EndLine = null });
    }

    [TestMethod]
    [DataRow(Form, 10, DisplayName = "a form: past the blocks of its controls and their property groups")]
    [DataRow("VERSION 5.00\r\nBegin VB.MDIForm Main\r\nEnd\r\n", 2, DisplayName = "a block of no controls")]
    [DataRow("\r\n  version 5.00\r\n   begin VB.PropertyPage General\r\n   end\r\n", 3, DisplayName = "an End in any case and indentation")]
    [DataRow("VERSION 5.00\r\nBegin VB.Form F\r\n   BeginProperty Font\r\n      End\r\n   EndProperty\r\nEnd\r\n", 5,
        DisplayName = "an End inside a property group is the property's")]
    [DataRow("VERSION 5.00\r\nBegin VB.Form Broken\r\n   Caption = \"Broken\"\r\nAttribute VB_Name = \"Broken\"\r\n", null,
        DisplayName = "a block never closed")]
    [DataRow("VERSION 5.00\r\nBegin VB.Form F\r\n   Begin VB.Label L\r\n   End\r\n", null, DisplayName = "a control's End does not close the form's block")]
    [DataRow("VERSION 5.00\r\nBegin VB.Form F\r\n   Begin Étude.Côté fraÉtat \r\n      Begin VB.Label é \r\n      End\r\n   End\r\nEnd\r\n", 6,
        DisplayName = "past the nested blocks of controls and a library named with accents")]
    [DataRow("VERSION 5.00\rBegin VB.Form Mixed\n   Caption = \"Mixed\"\r\nEnd\r\n", 3,
        DisplayName = "lines a carriage return, a line feed or both end, as a client counts them")]
    public void DesignerOf_EndLine_IsTheEndThatClosesTheDesignerBlock(string source, int? endLine)
    {
        var header = ModuleHeader.DesignerOf(source);

        Assert.IsNotNull(header);
        Assert.AreEqual(endLine, header.EndLine);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "no source")]
    [DataRow("", DisplayName = "an empty text")]
    [DataRow(StandardModule, DisplayName = "a standard module")]
    [DataRow(ClassModule, DisplayName = "a class module: BEGIN alone")]
    [DataRow("Option Explicit\r\nVERSION 5.00\r\nBegin VB.Form F\r\nEnd\r\n", DisplayName = "a VERSION line that is not the first")]
    [DataRow("VERSION 5.00\r\nOption Explicit\r\nBegin VB.Form F\r\nEnd\r\n", DisplayName = "a Begin line that does not follow the header")]
    [DataRow("Option Explicit\r\nClass Shown\r\nVERSION 5.00\r\nBegin VB.Form F\r\nEnd\r\nEnd Class\r\n", DisplayName = "a header inside a block")]
    public void DesignerOf_IsNull_WithoutADesignerHeader(string? source)
        => Assert.IsNull(ModuleHeader.DesignerOf(source));

    // ---- writing ----

    [TestMethod]
    [DataRow(ClassInstancing.Private, false, "False", "False", DisplayName = "Private")]
    [DataRow(ClassInstancing.PublicNotCreatable, true, "True", "False", DisplayName = "PublicNotCreatable, with a default instance")]
    [DataRow(ClassInstancing.PublicCreatable, false, "True", "True", DisplayName = "PublicCreatable")]
    public void AClassModulesHeader_IsReadBackAsAClassOfItsName_WithTheAttributesOfItsInstancing(
        ClassInstancing instancing, bool predeclaredId, string exposed, string creatable)
    {
        var source = ModuleHeader.OfClassModule("Widget", instancing, predeclaredId, "\r\n") + "Option Explicit\r\n";

        Assert.AreEqual(true, ModuleHeader.IsClassModule(source));
        Assert.IsNull(ModuleHeader.DesignerOf(source));
        Assert.AreEqual("Widget", ModuleName.FromSource(source));
        var lines = source.Split("\r\n");
        CollectionAssert.Contains(lines, $"Attribute VB_Exposed = {exposed}");
        CollectionAssert.Contains(lines, $"Attribute VB_Creatable = {creatable}");
        CollectionAssert.Contains(lines, $"Attribute VB_PredeclaredId = {(predeclaredId ? "True" : "False")}");
        CollectionAssert.Contains(lines, "Attribute VB_GlobalNameSpace = False");
    }

    // the VBE's export of a PublicNotCreatable class with a default instance, line for line and in its order.
    [TestMethod]
    public void AClassModulesHeader_IsTheOneTheVBEExports()
    {
        const string exported = """
            VERSION 1.0 CLASS
            BEGIN
              MultiUse = -1  'True
            END
            Attribute VB_Name = "Widget"
            Attribute VB_GlobalNameSpace = False
            Attribute VB_Creatable = False
            Attribute VB_PredeclaredId = True
            Attribute VB_Exposed = True

            """;

        Assert.AreEqual(exported.ReplaceLineEndings("\r\n"), ModuleHeader.OfClassModule("Widget", ClassInstancing.PublicNotCreatable, true, "\r\n"));
    }

    [TestMethod]
    [DataRow("\r\n")]
    [DataRow("\n")]
    [DataRow("\r")]
    public void AStandardModulesHeader_IsItsNameLine_ReadBackWithItsQuotes(string newLine)
    {
        var source = ModuleHeader.NameAttribute("Odd\"Name", newLine) + "Option Explicit" + newLine;

        Assert.AreEqual(false, ModuleHeader.IsClassModule(source));
        Assert.AreEqual("Odd\"Name", ModuleName.FromSource(source));
        Assert.AreEqual(new SourceRange(0, 21, 0, 30), ModuleHeader.NameRangeOf(source), "the name as written, its quote doubled");
        Assert.AreEqual("Option Explicit", source.Split(newLine)[1]);
    }

    [TestMethod]
    public void AHeader_NeedsAName_AndALineBreak()
    {
        Assert.ThrowsExactly<ArgumentException>(() => ModuleHeader.NameAttribute("", "\r\n"));
        Assert.ThrowsExactly<ArgumentException>(() => ModuleHeader.OfClassModule("Widget", ClassInstancing.Private, false, ""));
    }
}
