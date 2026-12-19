using RDCore.SDK.Model.Source;
using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

/// <summary>
/// Where a <c>.rdproj</c> writes the name of a reference (<c>ProjectFile.ReferenceRangeIn</c>), whichever form the entry is written in.
/// </summary>
[TestClass]
public sealed class ProjectFileReferenceRangeTests
{
    // the references of the file's project, as a file that was written by hand: one entry of each form, the project's own name on the line before.
    private const string Mixed = "{\n  \"Version\": \"1.4\",\n  \"ProjectInfo\": {\n    \"Name\": \"MSForms\",\n    \"References\": [\"Scripting\", { \"Name\": \"MSForms\", \"Major\": 2 }, \"stdole\"]\n  }\n}";

    [TestMethod]
    public void AReferenceWrittenAsItsName_IsWhereTheStringIs_BetweenItsQuotes()
        => Assert.AreEqual(new SourceRange(4, 20, 4, 29), ProjectFile.ReferenceRangeIn(Mixed, "Scripting"));

    [TestMethod]
    public void AReferenceWrittenAsAnObject_IsWhereItsNameIs_AndNotTheProjectsOwnNameOfTheSameText()
        => Assert.AreEqual(new SourceRange(4, 43, 4, 50), ProjectFile.ReferenceRangeIn(Mixed, "MSForms"));

    [TestMethod]
    public void AnEntryAfterAnObjectEntry_IsFound()
        => Assert.AreEqual(new SourceRange(4, 68, 4, 74), ProjectFile.ReferenceRangeIn(Mixed, "stdole"));

    [TestMethod]
    public void TheNameIsMatchedWhateverItsCase_AsANameIsInVBA()
        => Assert.AreEqual(new SourceRange(4, 20, 4, 29), ProjectFile.ReferenceRangeIn(Mixed, "SCRIPTING"));

    [TestMethod]
    public void AnEntryThatIsNotInTheList_HasNoRange()
        => Assert.IsNull(ProjectFile.ReferenceRangeIn(Mixed, "NoSuchLib"));

    [TestMethod]
    public void TheProjectsOwnName_IsNoReference()
        => Assert.IsNull(ProjectFile.ReferenceRangeIn("{ \"ProjectInfo\": { \"Name\": \"Mine\", \"References\": [] } }", "Mine"));

    [TestMethod]
    public void ANameInAnotherMemberOfAnEntry_IsNotItsName()
        => Assert.AreEqual(new SourceRange(0, 100, 0, 103),
            ProjectFile.ReferenceRangeIn("{ \"ProjectInfo\": { \"References\": [{ \"Extra\": { \"Name\": \"Lib\" }, \"Path\": [\"Lib\"], \"Name\": \"Real\" }, \"Lib\"] } }", "Lib"));

    [TestMethod]
    public void AFileWithBothAByteOrderMarkAndWindowsLines_PlacesTheRangeInTheLinesAnEditorShows()
    {
        const string text = "﻿{\r\n  \"ProjectInfo\": {\r\n    \"References\": [\r\n      \"Café\",\r\n      \"Lib\"\r\n    ]\r\n  }\r\n}";

        Assert.AreEqual(new SourceRange(4, 7, 4, 10), ProjectFile.ReferenceRangeIn(text, "Lib"));
    }

    [TestMethod]
    public void ANameWithAnEscape_IsMatchedAsItReads_AndPlacedAsItIsWritten()
        => Assert.AreEqual(new SourceRange(0, 35, 0, 47), ProjectFile.ReferenceRangeIn("{ \"ProjectInfo\": { \"References\": [\"Caf\\u00e9Lib\"] } }", "CaféLib"));

    [TestMethod]
    public void CommentsAndTrailingCommas_AreSkipped()
        => Assert.AreEqual(new SourceRange(2, 3, 2, 6),
            ProjectFile.ReferenceRangeIn("{ \"ProjectInfo\": { // the references\n \"References\": [\n  \"Lib\", /* last */\n ], } }", "Lib"));

    [TestMethod]
    [DataRow("not a project", DisplayName = "no JSON")]
    [DataRow("[\"Lib\"]", DisplayName = "no object")]
    [DataRow("{ \"References\": [\"Lib\"] }", DisplayName = "references outside the project")]
    [DataRow("{ \"ProjectInfo\": { \"References\": \"Lib\" } }", DisplayName = "references that are no list")]
    [DataRow("{ \"ProjectInfo\": [\"Lib\"] }", DisplayName = "a project that is no object")]
    [DataRow("{ \"ProjectInfo\": { \"References\": [\"Other\", ", DisplayName = "a text that stops before the entry")]
    public void AFileThatListsNoReferenceOfTheName_HasNoRangeOfIt(string text)
        => Assert.IsNull(ProjectFile.ReferenceRangeIn(text, "Lib"));
}
