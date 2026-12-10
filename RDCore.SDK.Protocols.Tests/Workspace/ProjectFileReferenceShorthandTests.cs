using System.Text;
using System.Text.Json;
using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

/// <summary>
/// A reference of a <c>.rdproj</c> written as its name alone (RD-VBAL §2.2.3.2): read from either form, and always written as an object.
/// </summary>
[TestClass]
public sealed class ProjectFileReferenceShorthandTests
{
    private static async Task<RDCoreReference[]> ReadReferencesAsync(string referencesJson)
    {
        var json = $$"""{ "Version": "1.3", "ProjectInfo": { "Name": "Mvvm", "References": {{referencesJson}} } }""";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return (await ProjectFile.ReadAsync(stream, "C:/Work/Mvvm")).ProjectInfo.References;
    }

    private static JsonElement WrittenReferences(params RDCoreReference[] references)
        => JsonDocument.Parse(JsonSerializer.Serialize(new RDCoreProject { Name = "Mvvm", References = references })).RootElement.GetProperty("References");

    [TestMethod]
    public async Task ReferencesWrittenAsTheirNames_ReadAsReferencesOfThoseNames_TheirCaseKept()
    {
        var references = await ReadReferencesAsync("""["MSForms", "stdole"]""");

        CollectionAssert.AreEqual(new[] { "MSForms", "stdole" }, references.Select(reference => reference.Name).ToArray());
        Assert.IsTrue(references.All(reference => reference is { Guid: null, AbsolutePath: null, IsProject: false }));
    }

    [TestMethod]
    public async Task AMixedList_ReadsEachEntryInItsOwnForm_InOrder()
    {
        var references = await ReadReferencesAsync("""["MSForms", { "Name": "NavalLib", "IsProject": true }, "stdole"]""");

        CollectionAssert.AreEqual(new[] { "MSForms", "NavalLib", "stdole" }, references.Select(reference => reference.Name).ToArray());
        CollectionAssert.AreEqual(new[] { false, true, false }, references.Select(reference => reference.IsProject).ToArray());
    }

    [TestMethod]
    public async Task AListOfObjects_ReadsEachObject_ItsUnknownMembersKept()
    {
        var guid = Guid.Parse("0d452ee1-e08f-101a-852e-02608c4d0bb4");

        var references = await ReadReferencesAsync(
            $$"""[{ "Name": "MSForms", "Guid": "{{guid}}", "Major": 2, "Minor": 0, "Other": 1 }, { "Name": "stdole" }]""");

        Assert.HasCount(2, references);
        Assert.AreEqual(new RDCoreReference { Name = "MSForms", Guid = guid, Major = 2, Minor = 0 }.Name, references[0].Name);
        Assert.AreEqual(guid, references[0].Guid);
        Assert.AreEqual(2, references[0].Major);
        Assert.AreEqual(0, references[0].Minor);
        Assert.IsTrue(references[0].ExtensionData!.ContainsKey("Other"), "a member this model does not know is kept");
        Assert.AreEqual("stdole", references[1].Name);
    }

    [TestMethod]
    public void AReferenceThatIsOnlyAName_IsWrittenAsAnObject_SoThatEveryPlatformOfTheFormat1ReadsIt()
    {
        var written = WrittenReferences(new RDCoreReference { Name = "MSForms" }, new RDCoreReference { Name = "stdole" });

        Assert.IsTrue(written.EnumerateArray().All(entry => entry.ValueKind == JsonValueKind.Object), written.GetRawText());
        Assert.AreEqual("MSForms", written[0].GetProperty("Name").GetString());
        Assert.AreEqual("stdole", written[1].GetProperty("Name").GetString());
    }

    [TestMethod]
    public void AReferenceThatSaysMore_IsWrittenAsAnObject()
    {
        var guid = Guid.Parse("0d452ee1-e08f-101a-852e-02608c4d0bb4");
        var written = WrittenReferences(
            new RDCoreReference
            {
                Name = "MSForms", Guid = guid, Major = 2, Minor = 0, AbsolutePath = "C:/Windows/FM20.DLL", TypeLibInfoPath = "FM20.tlb", IsUnremovable = true,
            },
            new RDCoreReference { Name = "NavalLib", IsProject = true },
            new RDCoreReference { Name = "Other", ExtensionData = new() { ["Later"] = JsonDocument.Parse("1").RootElement.Clone() } });

        Assert.IsTrue(written.EnumerateArray().All(entry => entry.ValueKind == JsonValueKind.Object), written.GetRawText());
        Assert.AreEqual(guid, written[0].GetProperty("Guid").GetGuid());
        Assert.IsTrue(written[1].GetProperty("IsProject").GetBoolean());
        Assert.AreEqual(1, written[2].GetProperty("Later").GetInt32());
    }

    [TestMethod]
    public async Task AReferenceOfEitherForm_SurvivesAWriteAndARead()
    {
        var read = await ReadReferencesAsync("""["MSForms", { "Name": "NavalLib", "IsProject": true }]""");

        var written = WrittenReferences(read);
        var again = await ReadReferencesAsync(written.GetRawText());

        Assert.AreEqual(JsonValueKind.Object, written[0].ValueKind);
        Assert.AreEqual(JsonValueKind.Object, written[1].ValueKind);
        CollectionAssert.AreEqual(new[] { "MSForms", "NavalLib" }, again.Select(reference => reference.Name).ToArray());
        Assert.IsTrue(again[1].IsProject);
    }

    [TestMethod]
    [DataRow("""["MSForms", 1]""", "Number", DisplayName = "a number")]
    [DataRow("""["MSForms", null]""", "Null", DisplayName = "a null")]
    public async Task AReferenceThatIsNeitherANameNorAnObject_IsRefused_AndTheErrorNamesIt(string references, string kind)
    {
        var error = await Assert.ThrowsExactlyAsync<JsonException>(() => ReadReferencesAsync(references));

        StringAssert.Contains(error.Message, $"not a {kind} (References[1])");
    }
}
