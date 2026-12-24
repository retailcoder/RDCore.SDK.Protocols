using System.Text;
using System.Text.Json;
using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

/// <summary>
/// The <c>Guid</c> of a reference of a <c>.rdproj</c> (RD-VBAL §2.2.3.2): read in any form a Guid is written in, written with hyphens and no braces.
/// </summary>
[TestClass]
public sealed class ProjectFileReferenceGuidTests
{
    private const string Excel = "00020813-0000-0000-c000-000000000046";

    private static async Task<RDCoreReference[]> ReadReferencesAsync(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return (await ProjectFile.ReadAsync(stream, "C:/Work/Book1")).ProjectInfo.References;
    }

    private static string ProjectOf(string references) => $$"""{ "ProjectInfo": { "Name": "Book1", "References": {{references}} } }""";

    [TestMethod]
    [DataRow("00020813-0000-0000-c000-000000000046", DisplayName = "hyphens")]
    [DataRow("00020813-0000-0000-C000-000000000046", DisplayName = "upper case")]
    [DataRow("{00020813-0000-0000-C000-000000000046}", DisplayName = "braces")]
    [DataRow("{00020813-0000-0000-c000-000000000046}", DisplayName = "braces, lower case")]
    [DataRow("(00020813-0000-0000-C000-000000000046)", DisplayName = "parentheses")]
    [DataRow("0002081300000000C000000000000046", DisplayName = "digits only")]
    public async Task AGuidInAnyForm_IsRead_AndWrittenWithHyphensAndNoBraces(string written)
    {
        var references = await ReadReferencesAsync(ProjectOf($$"""[{ "Name": "Excel", "Guid": "{{written}}", "Major": 1, "Minor": 9 }]"""));

        Assert.AreEqual(Guid.Parse(Excel), references[0].Guid);
        using var saved = JsonDocument.Parse(JsonSerializer.Serialize(new RDCoreProject { Name = "Book1", References = references }));
        Assert.AreEqual(Excel, saved.RootElement.GetProperty("References")[0].GetProperty("Guid").GetString());
    }

    [TestMethod]
    [DataRow("null", DisplayName = "null")]
    [DataRow("\"\"", DisplayName = "empty")]
    public async Task AReferenceWithNoGuid_HasNone(string written)
    {
        var references = await ReadReferencesAsync(ProjectOf($$"""[{ "Name": "Excel", "Guid": {{written}} }]"""));

        Assert.IsNull(references[0].Guid);
        Assert.AreEqual("Excel", references[0].Name);
    }

    [TestMethod]
    public async Task TheStandardLibrary_ByItsGuidInBraces_IsNoReferenceOfTheProject()
    {
        var references = await ReadReferencesAsync(ProjectOf(
            """[{ "Name": "Visual Basic For Applications", "Guid": "{000204EF-0000-0000-C000-000000000046}" }, { "Name": "Excel" }]"""));

        CollectionAssert.AreEqual(new[] { "Excel" }, references.Select(reference => reference.Name).ToArray());
    }

    [TestMethod]
    [DataRow("\"Guid\": \"Excel\"", "$.Guid", DisplayName = "a word")]
    [DataRow("\"Guid\": \"{00020813-0000-0000-C000-000000000046\"", "$.Guid", DisplayName = "one brace")]
    [DataRow("\"Guid\": 46", "$.Guid", DisplayName = "a number")]
    [DataRow("\"Major\": \"one\"", "$.Major", DisplayName = "another member")]
    public async Task AMemberThatCannotBeRead_IsRefused_AndTheErrorIsPlacedAtIt(string member, string path)
    {
        // the member is on the line 9, counted from 0.
        var json = $$"""
            {
              "ProjectInfo": {
                "Name": "Book1",
                "References": [
                  "MSForms",


                  {
                    "Name": "Scripting",
                    {{member}}
                  }
                ]
              }
            }
            """;

        var error = await Assert.ThrowsExactlyAsync<JsonException>(() => ReadReferencesAsync(json));

        Assert.AreEqual(path, error.Path);
        Assert.AreEqual(9L, error.LineNumber, error.Message);
    }
}
