using RDCore.SDK.Assistant;
using RDCore.SDK.Client;
using RDCore.SDK.Platform.Protocol;
using RDCore.SDK.Runtime.Abstract.Execution;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;

namespace RDCore.Tests.Assistant;

/// <summary>
/// The arguments and results of the tools that run the workspace's code, as an assistant writes and reads them: the platform's JSON, which refuses a
/// member a record does not have, as the tools read their arguments.
/// </summary>
[TestClass]
public sealed class RunToolsJsonTests
{
    private static readonly JsonSerializerOptions Options = new(RDCorePlatformJson.Options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    // a model that names only the procedure starts a session that stops at errors, not at entry, with no breakpoints.
    [TestMethod]
    public void ADebugStartThatNamesOnlyTheProcedure_StopsAtErrorsAndNowhereElse()
    {
        var read = JsonSerializer.Deserialize<DebugStartToolArguments>("""{"procedure":"Module1.Divide"}""", Options)!;

        Assert.AreEqual(("Module1.Divide", true, false), (read.Procedure, read.BreakOnErrors, read.StopOnEntry));
        Assert.IsEmpty(read.Breakpoints);
        Assert.IsNull(read.TimeLimitSeconds);
    }

    // the model reads how a run ended, and why a program waits, by name.
    [TestMethod]
    public void OutcomesAndStopReasons_AreWrittenByName()
    {
        var snapshot = new DebugSnapshotToolResult
        {
            Session = "d1",
            State = DebugSessionState.Ended,
            Result = new RunToolResult { Outcome = RunToolOutcome.NotImplemented },
        };

        var json = JsonNode.Parse(JsonSerializer.Serialize(snapshot, Options))!;
        var stopped = JsonNode.Parse(JsonSerializer.Serialize(new ToolDebugStop { Reason = DebugStopReason.TimeLimit }, Options))!;

        Assert.AreEqual(("Ended", "NotImplemented", "TimeLimit"), ((string?)json["state"], (string?)json["result"]!["outcome"], (string?)stopped["reason"]));
    }

    // a step names how far the program goes, as the debugger's step kinds name it; a step that names none runs the program to its next stop.
    [TestMethod]
    [DataRow("""{"session":"d1","step":"Over"}""", StepKind.Over)]
    [DataRow("""{"session":"d1","step":"Out"}""", StepKind.Out)]
    [DataRow("""{"session":"d1"}""", null)]
    [DataRow("""{"session":"d1","step":null}""", null)]
    public void AStep_IsReadByTheNameOfItsKind(string written, StepKind? kind)
    {
        var read = JsonSerializer.Deserialize<DebugStepToolArguments>(written, Options)!;

        Assert.AreEqual(kind, read.Step);
        Assert.AreEqual("Into", (string?)JsonNode.Parse(JsonSerializer.Serialize(read with { Step = StepKind.Into }, Options))!["step"]);
    }

    // the schema the model is given offers the names of the step kinds, and null.
    [TestMethod]
    public void TheSchemaOfAStep_OffersTheNamesOfTheStepKinds()
    {
        var schema = JsonSchemaExporter.GetJsonSchemaAsNode(Options, typeof(DebugStepToolArguments));

        var offered = schema["properties"]!["step"]!["enum"]!.AsArray().Select(name => (string?)name).ToArray();

        CollectionAssert.AreEquivalent(new[] { "Into", "Over", "Out", null }, offered, schema.ToJsonString());
    }

    [TestMethod]
    public void ARunsResult_IsWrittenAndReadBack()
    {
        var result = new RunToolResult
        {
            Outcome = RunToolOutcome.RuntimeError,
            ByRef = new Dictionary<string, RunValue> { ["total"] = new("Double", "7.5") },
            Output = ["a", "b"],
            TotalLines = 2,
            Dialogs = [new ToolDialog { Kind = "MsgBox", Prompt = "Go on?", Buttons = ["vbYes", "vbNo"], Answered = true, Answer = "vbYes" }],
            Error = new ToolRunError { Number = 11, Code = "VBR00011", Description = "Division by zero" },
            Stack = [new ToolStackFrame { Module = "Module1", Procedure = "Divide", Location = new TextLocation("Calc.bas", new(new(4, 5), new(4, 10))) }],
            RefusedCalls = [new ToolRefusedCall { Call = "CreateObject(\"Excel.Application\")", Reason = "automation is disabled" }],
            DurationMilliseconds = 900,
            WaitedOnUserMilliseconds = 700,
            Attended = true,
        };

        var read = JsonSerializer.Deserialize<RunToolResult>(JsonSerializer.Serialize(result, Options), Options)!;

        Assert.AreEqual(result.ByRef["total"], read.ByRef["total"]);
        CollectionAssert.AreEqual(new[] { "vbYes", "vbNo" }, read.Dialogs.Single().Buttons.ToArray());
        Assert.AreEqual("vbYes", read.Dialogs.Single().Answer);
        Assert.AreEqual((11, "VBR00011"), (read.Error!.Number, read.Error.Code));
        Assert.AreEqual(result.Stack.Single(), read.Stack.Single());
        Assert.AreEqual(result.RefusedCalls.Single(), read.RefusedCalls.Single());
        Assert.AreEqual((900L, 700L, true), (read.DurationMilliseconds, read.WaitedOnUserMilliseconds, read.Attended));
    }
}
