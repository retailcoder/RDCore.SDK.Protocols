using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

/// <summary>
/// The unit of <c>VB.Screen</c> in a <c>.rdproj</c>, and the unit a project runs in.
/// </summary>
[TestClass]
public sealed class ProjectScreenUnitTests
{
    private static async Task<ProjectFile> ReadAsync(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return await ProjectFile.ReadAsync(stream, "C:/Work/Boats");
    }

    private static JsonObject Written(ProjectFile project) => JsonNode.Parse(JsonSerializer.Serialize(project.WithSchemaVersion()))!.AsObject();

    [TestMethod]
    [DataRow("\"Pixels\"", ProjectScreenUnit.Pixels)]
    [DataRow("\"pixels\"", ProjectScreenUnit.Pixels)]
    [DataRow("\"Twips\"", ProjectScreenUnit.Twips)]
    [DataRow("null", null)]
    [DataRow("\"dips\"", null)]
    [DataRow("1", null)]
    [DataRow("{ \"Unit\": [\"Pixels\"] }", null)]
    public async Task AUnit_IsReadByItsName_AndAnythingElseIsNone_WithTheRestOfTheProject(string json, ProjectScreenUnit? expected)
    {
        var project = await ReadAsync($$"""{ "Version": "1.5", "ProjectInfo": { "ScreenUnit": {{json}}, "Name": "Boats" } }""");

        Assert.AreEqual(expected, project.ProjectInfo.ScreenUnit);
        Assert.AreEqual("Boats", project.ProjectInfo.Name);
        Assert.AreEqual(expected?.ToString(), (string?)Written(project)["ProjectInfo"]!["ScreenUnit"]);
    }

    [TestMethod]
    public async Task AProjectFileOfTheFormat14_SaysNoUnit_AndIsWrittenInThisFormatWithoutOne()
    {
        var project = await ReadAsync("""{ "Version": "1.4", "ProjectInfo": { "Name": "Boats" } }""");
        var written = Written(project);

        Assert.AreEqual("1.4", project.Version, "reading it changes nothing");
        Assert.IsNull(project.ProjectInfo.ScreenUnit);
        Assert.AreEqual(ProjectFile.SchemaVersion, (string?)written["Version"]);
        Assert.IsFalse(written["ProjectInfo"]!.AsObject().ContainsKey("ScreenUnit"));
    }

    [TestMethod]
    public void AUnitThatIsSet_IsAChangeToTheProject_AndCanBeTakenOut()
    {
        var project = new ProjectFile("C:/Work/Boats", new RDCoreProject { Name = "Boats" }).WithScreenUnit(ProjectScreenUnit.Pixels);

        Assert.IsTrue(project.IsDirty);
        Assert.AreEqual("Pixels", (string?)Written(project)["ProjectInfo"]!["ScreenUnit"]);
        Assert.IsFalse(Written(project.WithScreenUnit(null))["ProjectInfo"]!.AsObject().ContainsKey("ScreenUnit"));
    }

    [TestMethod]
    [DataRow("vba", "Board.rdform", null, ProjectScreenUnit.Pixels)]
    [DataRow("vba", "Board.rdform", ProjectScreenUnit.Twips, ProjectScreenUnit.Pixels)]
    [DataRow("vbscript", "Board.vbs", ProjectScreenUnit.Twips, ProjectScreenUnit.Pixels)]
    [DataRow("vb6", "Board.bas", null, ProjectScreenUnit.Twips)]
    [DataRow("vb6", "Board.frm", ProjectScreenUnit.Pixels, ProjectScreenUnit.Twips)]
    [DataRow("vb6", "Board.RDFORM", null, ProjectScreenUnit.Twips)]
    [DataRow("vb6", "Board.RDFORM", ProjectScreenUnit.Twips, ProjectScreenUnit.Twips)]
    [DataRow("vb6", "Board.RDFORM", ProjectScreenUnit.Pixels, ProjectScreenUnit.Pixels)]
    public void AProjectRuns_InPixels_ExceptInVB6_WhereOneWithAnRDFormsFormChooses(
        string languageId, string module, ProjectScreenUnit? unit, ProjectScreenUnit expected)
    {
        var language = SupportedLanguages.All.Single(each => each.Id == languageId);
        var project = new RDCoreProject { ScreenUnit = unit, Modules = [new RDCoreModule { RelativeUri = "Main.bas" }, new RDCoreModule { RelativeUri = module }] };

        Assert.AreEqual(expected, project.ScreenUnitIn(language));
    }
}
