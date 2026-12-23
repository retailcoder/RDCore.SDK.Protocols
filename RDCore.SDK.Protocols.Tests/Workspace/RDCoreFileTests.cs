using System.Text;
using System.Text.Json;
using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

[TestClass]
public sealed class RDCoreFileTests
{
    [TestMethod]
    [DataRow("README.md", ".md")]
    [DataRow("docs/notes.v2.txt", ".txt")]
    [DataRow("src/Module1.bas", ".bas")]
    [DataRow("LICENSE", "")]
    public void Extension_IsTheFileNamesLastExtension_WithItsPeriod(string relativeUri, string expected)
    {
        Assert.AreEqual(expected, new RDCoreFile { RelativeUri = relativeUri }.Extension);
    }

    [TestMethod]
    [DataRow("Modules", "{ }", DisplayName = "a module object with no path")]
    [DataRow("Modules", """{ "Super": "ExcelWorksheet" }""", DisplayName = "a document module with no path")]
    [DataRow("Modules", """{ "RelativeUri": null }""", DisplayName = "a null path")]
    [DataRow("Modules", """{ "RelativeUri": "  " }""", DisplayName = "a blank path")]
    [DataRow("Modules", "\"\"", DisplayName = "an empty module path")]
    [DataRow("OtherFiles", "{ }", DisplayName = "a file object with no path")]
    [DataRow("OtherFiles", "\"\"", DisplayName = "an empty file path")]
    public async Task AProjectFile_WithAnEntryThatHasNoPath_IsRefused(string list, string entry)
    {
        var json = $$"""{ "ProjectInfo": { "Name": "P", "{{list}}": [ {{entry}} ] } }""";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

        var error = await Assert.ThrowsExactlyAsync<JsonException>(() => ProjectFile.ReadAsync(stream, "C:/Work/P"));

        StringAssert.Contains(error.Message, "RelativeUri");
    }
}
