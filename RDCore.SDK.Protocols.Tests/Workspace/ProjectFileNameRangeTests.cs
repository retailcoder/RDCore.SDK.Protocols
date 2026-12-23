using RDCore.SDK.Model.Source;
using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

/// <summary>
/// Where a <c>.rdproj</c> writes the project's name (<c>ProjectFile.NameRangeIn</c>): the <c>Name</c> of its <c>ProjectInfo</c>, as the platform writes and
/// reads it, wherever the text puts it among the members.
/// </summary>
[TestClass]
public sealed class ProjectFileNameRangeTests
{
    // each row is a text, the text that comes right before the value the range is of (it appears once in the text), and the value as the text writes it between
    // its quotes, escapes and all. The expected range is worked out from the text by counting, never from what NameRangeIn answers.
    [TestMethod]
    [DataRow("{ \"Version\": \"1.4\", \"ProjectInfo\": { \"Name\": \"Mine\", \"Modules\": [] } }", "\"Name\": \"", "Mine", DisplayName = "the format 1.4: the name is the ProjectInfo's")]
    [DataRow("{\n  \"Version\": \"1.4\",\n  \"ProjectInfo\": {\n    \"Name\": \"Mine\",\n    \"Modules\": []\n  }\n}", "    \"Name\": \"", "Mine", DisplayName = "the format 1.4, as it is written on lines")]
    [DataRow("{ \"Name\": \"Old\", \"ProjectInfo\": { \"Name\": \"New\" } }", "{ \"Name\": \"Old\", \"ProjectInfo\": { \"Name\": \"", "New", DisplayName = "both, the Name beside ProjectInfo first: the ProjectInfo's")]
    [DataRow("{ \"ProjectInfo\": { \"Name\": \"New\" }, \"Name\": \"Old\" }", "\"ProjectInfo\": { \"Name\": \"", "New", DisplayName = "both, the Name beside ProjectInfo last: the ProjectInfo's")]
    [DataRow("{ \"Other\": { \"Name\": \"NotMe\" }, \"ProjectInfo\": { \"Name\": \"Me\" } }", "\"ProjectInfo\": { \"Name\": \"", "Me", DisplayName = "a Name in another object of the file is skipped")]
    [DataRow("{ \"ProjectInfo\": { \"References\": [{ \"Name\": \"Lib\" }, \"Name\"], \"OtherFiles\": [{ \"Name\": \"x\" }], \"build\": { \"Name\": \"b\" }, \"Name\": \"Mine\" } }", "\"b\" }, \"Name\": \"", "Mine", DisplayName = "the Names of the members before it are not the project's")]
    [DataRow("{ \"ProjectInfo\": { \"Notes\": \"{ \\\"Name\\\": \\\"Fake\\\" }\", \"Name\": \"Real\" } }", "}\", \"Name\": \"", "Real", DisplayName = "a Name key written inside a string value is not a key")]
    [DataRow("{ \"ProjectInfo\": { \"Name\": \"Caf\\u00e9 \\\"Q\\\"\" } }", "\"Name\": \"", "Caf\\u00e9 \\\"Q\\\"", DisplayName = "escapes are as written")]
    [DataRow("{ \"ProjectInfo\": { \"Name\": \"Été 😀 Proj\" } }", "\"Name\": \"", "Été 😀 Proj", DisplayName = "an accent and a surrogate pair count as the editor counts them")]
    [DataRow("﻿{\r\n  \"Version\": \"1.4\",\r\n  \"ProjectInfo\": {\r\n    \"Name\": \"Café\"\r\n  }\r\n}", "    \"Name\": \"", "Café", DisplayName = "a byte order mark and Windows lines")]
    [DataRow("{ // the file\n  \"ProjectInfo\": { /* the project */ \"Name\": /* its name */ \"Mine\", },\n}", "\"Name\": /* its name */ \"", "Mine", DisplayName = "comments and trailing commas")]
    [DataRow("{ \"ProjectInfo\": { \"Name\": \"Mine\", oops", "\"Name\": \"", "Mine", DisplayName = "a file that is not valid JSON after the name still says where it is")]
    public void TheProjectsName_IsWhereItsFileWritesIt_BetweenTheQuotes(string text, string before, string written)
        => Assert.AreEqual(RangeOfWrittenValue(text, before, written), ProjectFile.NameRangeIn(text));

    [TestMethod]
    [DataRow("{ \"Version\": \"1.4\" }", DisplayName = "no name")]
    [DataRow("{ \"Version\": \"1.1\", \"Name\": \"Flat\", \"Modules\": [] }", DisplayName = "only a Name beside the members of the file: no platform reads it")]
    [DataRow("{ \"Name\": \"Flat\", \"ProjectInfo\": { \"Modules\": [] } }", DisplayName = "a Name beside a ProjectInfo that has none")]
    [DataRow("{ \"ProjectInfo\": { \"Modules\": [] }, \"Name\": \"Flat\" }", DisplayName = "the same, after the ProjectInfo")]
    [DataRow("{ \"Name\": \"Flat\", oops", DisplayName = "a Name beside ProjectInfo, and a text that is not valid JSON after it")]
    [DataRow("{ \"ProjectInfo\": { \"Modules\": [] } }", DisplayName = "a ProjectInfo with no name")]
    [DataRow("{ \"ProjectInfo\": { \"References\": [{ \"Name\": \"Lib\" }, \"Name\"] } }", DisplayName = "only the Names of references")]
    [DataRow("{ \"ProjectInfo\": { \"build\": { \"Name\": \"b\" }, \"Make\": { \"Name\": \"m\" } } }", DisplayName = "only the Names of other sections")]
    [DataRow("{ \"ProjectInfo\": { \"Name\": 3 } }", DisplayName = "a ProjectInfo name that is not a string")]
    [DataRow("{ \"Name\": 3 }", DisplayName = "a name that is not a string")]
    [DataRow("{ \"ProjectInfo\": null }", DisplayName = "a null project")]
    [DataRow("{ \"ProjectInfo\": [{ \"Name\": \"Mine\" }] }", DisplayName = "a project that is a list")]
    [DataRow("[{ \"Name\": \"Mine\" }]", DisplayName = "a text that is a list")]
    [DataRow("not a project", DisplayName = "a text that is not JSON")]
    [DataRow("", DisplayName = "no text")]
    public void AFileThatWritesNoNameWhereTheProjectsIs_HasNoRangeOfIt(string text)
        => Assert.IsNull(ProjectFile.NameRangeIn(text));

    [TestMethod]
    public void ANullText_IsRefused()
        => Assert.ThrowsExactly<ArgumentNullException>(() => ProjectFile.NameRangeIn(null!));

    // the range of the value that comes right after `before`, by line and character from 0 as an editor counts them: a line ends at a line feed, a character is
    // a UTF-16 unit, and a byte order mark is not a character of the text.
    private static SourceRange RangeOfWrittenValue(string text, string before, string written)
    {
        var shown = text.StartsWith('﻿') ? text[1..] : text;
        var at = shown.IndexOf(before, StringComparison.Ordinal);
        Assert.AreNotEqual(-1, at, "the row's text does not have what comes before the value");
        Assert.AreEqual(at, shown.LastIndexOf(before, StringComparison.Ordinal), "what comes before the value must be in the text once");

        var from = at + before.Length;
        Assert.AreEqual(written, shown.Substring(from, written.Length), "the row's value is not what the text writes after it");

        return new SourceRange(LineOf(shown, from), CharacterOf(shown, from), LineOf(shown, from + written.Length), CharacterOf(shown, from + written.Length));
    }

    private static int LineOf(string text, int offset) => text[..offset].Count(c => c == '\n');

    private static int CharacterOf(string text, int offset) => offset - (text[..offset].LastIndexOf('\n') + 1);
}
