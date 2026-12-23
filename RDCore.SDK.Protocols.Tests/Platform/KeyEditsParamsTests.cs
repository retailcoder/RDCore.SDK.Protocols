using RDCore.SDK.Client;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Platform.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RDCore.Tests.Platform;

/// <summary>
/// The JSON of <c>rdcore/textDocument/keyEdits</c>, which a client that is not .NET writes and reads by hand.
/// </summary>
[TestClass]
public sealed class KeyEditsParamsTests
{
    [TestMethod]
    [DataRow(KeyEditsKind.DeletedOpener, "(", "\"deletedOpener\"", "\"(\"")]
    [DataRow(KeyEditsKind.BreakString, null, "\"breakString\"", "null")]
    [DataRow(KeyEditsKind.Wrapped, null, "\"wrapped\"", "null")]
    public void ARequest_IsWrittenAndReadByTheNamesOfItsKinds(KeyEditsKind kind, string? deleted, string kindJson, string deletedJson)
    {
        var request = new KeyEditsParams
        {
            TextDocument = new KeyEditsDocument { Uri = new Uri("file:///c:/workspace/Module1.bas") },
            Range = new SourceRange(1, 2, 1, 2),
            Kind = kind,
            Deleted = deleted,
        };
        var expected = $$$"""
            {
              "textDocument": { "uri": "file:///c:/workspace/Module1.bas" },
              "range": { "start": { "line": 1, "character": 2 }, "end": { "line": 1, "character": 2 }, "isEmpty": true },
              "kind": {{{kindJson}}},
              "deleted": {{{deletedJson}}}
            }
            """;

        var written = JsonSerializer.Serialize(request, RDCorePlatformJson.Options);

        Assert.IsTrue(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(written)), written);
        Assert.AreEqual(request, JsonSerializer.Deserialize<KeyEditsParams>(written, RDCorePlatformJson.Options));
    }

    // LSP's Range has no isEmpty, and a client leaves out a member that has no value.
    [TestMethod]
    public void ARequestWithTheMembersOfLspOnly_IsRead()
    {
        var read = JsonSerializer.Deserialize<KeyEditsParams>("""
            {"textDocument":{"uri":"file:///c:/workspace/Module1.bas"},"range":{"start":{"line":1,"character":2},"end":{"line":1,"character":5}},"kind":"wrapped"}
            """, RDCorePlatformJson.Options)!;

        Assert.AreEqual((KeyEditsKind.Wrapped, new SourceRange(1, 2, 1, 5)), (read.Kind, read.Range));
        Assert.IsNull(read.Deleted);
        Assert.AreEqual(new Uri("file:///c:/workspace/Module1.bas"), read.TextDocument?.Uri);
    }
}
