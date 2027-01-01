using RDCore.SDK.Client;
using RDCore.SDK.Platform.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RDCore.Tests.Platform;

/// <summary>
/// The documents that a run's answer and its breakpoints name, which tell apart the modules of one name in two projects.
/// </summary>
[TestClass]
public sealed class ModuleDocumentTests
{
    private static readonly Uri InApp = new("file:///c:/w/App/Module1.bas");
    private static readonly Uri InLib = new("file:///c:/w/Lib/Module1.bas");

    private static JsonNode Written<T>(T message) => JsonNode.Parse(JsonSerializer.Serialize(message, RDCorePlatformJson.Options))!;

    private static T Read<T>(JsonNode json) => json.Deserialize<T>(RDCorePlatformJson.Options)!;

    [TestMethod]
    public void AnErrorInTheSecondOfTwoModulesOfOneName_SaysItsDocument_AndSoDoesEachCaller()
    {
        var written = Written(new ExecuteResult
        {
            Outcome = ExecutionOutcome.RuntimeError, ErrorNumber = 11, ErrorModule = "Module1", ErrorLine = 7, ErrorCharacter = 4, ErrorDocumentUri = InLib,
            StackTrace = [new("Fail", 7, 4) { Module = "Module1", DocumentUri = InLib }, new("Main", 2, 4) { Module = "Module1", DocumentUri = InApp }],
            RefusedCalls = [new ExecuteRefusal { Call = "Shell", Module = "Module1", Line = 5, Character = 4, DocumentUri = InLib }],
        });
        var read = Read<ExecuteResult>(written);

        Assert.AreEqual(InLib.AbsoluteUri, (string?)written["errorDocumentUri"]);
        Assert.AreEqual(InLib, read.ErrorDocumentUri);
        CollectionAssert.AreEqual(new[] { InLib, InApp }, read.StackTrace.Select(frame => frame.DocumentUri).ToArray());
        Assert.AreEqual(InLib, read.RefusedCalls.Single().DocumentUri);
    }

    [TestMethod]
    public void AnAnswerOfAnOlderHost_HasItsPlaces_AndNamesNoDocument()
    {
        var read = Read<ExecuteResult>(JsonNode.Parse("""
            {"outcome":3,"errorNumber":11,"errorModule":"Module1","errorLine":7,"errorCharacter":4,
             "stackTrace":[{"procedure":"Fail","line":7,"character":4,"returnLines":[],"module":"Module1"}],
             "refusedCalls":[{"call":"Shell","reason":"","module":"Module1","line":5,"character":4}]}
            """)!);

        Assert.AreEqual(("Module1", 7), (read.ErrorModule, read.ErrorLine));
        Assert.AreEqual(("Module1", 7), (read.StackTrace.Single().Module, read.StackTrace.Single().Line));
        Assert.AreEqual(("Module1", 5), (read.RefusedCalls.Single().Module, read.RefusedCalls.Single().Line));
        Assert.IsNull(read.ErrorDocumentUri);
        Assert.IsNull(read.StackTrace.Single().DocumentUri);
        Assert.IsNull(read.RefusedCalls.Single().DocumentUri);
    }

    [TestMethod]
    public void Breakpoints_SayTheDocumentTheyAreIn_AndThoseOfAnOlderClientSayNone()
    {
        var asked = new SessionDebugBreakpointsParams { ModuleName = "Module1", DocumentUri = InLib, Breakpoints = [new SessionBreakpointLine { Line = 3 }] };

        Assert.AreEqual(InLib, Read<SessionDebugBreakpointsParams>(Written(asked)).DocumentUri);

        var older = Read<SessionDebugBreakpointsParams>(JsonNode.Parse("""{"moduleName":"Module1","breakpoints":[{"line":3}]}""")!);
        Assert.AreEqual(("Module1", 3), (older.ModuleName, older.Breakpoints.Single().Line));
        Assert.IsNull(older.DocumentUri);
    }

    [TestMethod]
    public void ACallOfAFakedTarget_SaysTheDocumentItIsIn_AndOneOfAnOlderHostSaysNone()
    {
        var call = new FakeInvocationRecord("VBA.MsgBox", 1, [], "Module1", "Fail", 7, 4, true) { DocumentUri = InLib };

        Assert.AreEqual(InLib, Read<FakeInvocationRecord>(Written(call)).DocumentUri);

        var older = Read<FakeInvocationRecord>(JsonNode.Parse("""
            {"target":"VBA.MsgBox","ordinal":1,"arguments":[],"module":"Module1","procedure":"Fail","line":7,"character":4,"answered":true}
            """)!);
        Assert.AreEqual(("Module1", 7), (older.Module, older.Line));
        Assert.IsNull(older.DocumentUri);
    }
}
