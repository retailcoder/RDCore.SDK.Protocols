using RDCore.SDK.Client;
using RDCore.SDK.Platform.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RDCore.Tests.Platform;

/// <summary>
/// The JSON of an activation in the answer to <c>rdcore/session/debug/stack</c>.
/// </summary>
[TestClass]
public sealed class DebugStackFrameTests
{
    [TestMethod]
    public void AFrame_SaysTheDocumentItsLineIsIn()
    {
        var frame = new DebugStackFrame(1, "Main", "Module1", 4, 8) { DocumentUri = new Uri("file:///c:/w/Lib/Module1.bas") };

        var written = JsonSerializer.Serialize(frame, RDCorePlatformJson.Options);

        Assert.AreEqual("file:///c:/w/Lib/Module1.bas", (string?)JsonNode.Parse(written)!["documentUri"]);
        Assert.AreEqual(frame.DocumentUri, JsonSerializer.Deserialize<DebugStackFrame>(written, RDCorePlatformJson.Options)!.DocumentUri);
    }

    [TestMethod]
    public void AFrameOfAnOlderRuntime_HasNoDocument()
    {
        var frame = JsonSerializer.Deserialize<DebugStackFrame>(
            """{"id":1,"procedure":"Main","module":"Module1","line":4,"character":8,"returnLines":[],"handler":null,"beginsAnEvent":true}""",
            RDCorePlatformJson.Options)!;

        Assert.AreEqual((1, "Main", "Module1", 4, 8, true), (frame.Id, frame.Procedure, frame.Module, frame.Line, frame.Character, frame.BeginsAnEvent));
        Assert.IsNull(frame.DocumentUri);
    }
}
