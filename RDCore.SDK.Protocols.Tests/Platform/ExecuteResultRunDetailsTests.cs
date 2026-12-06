using RDCore.SDK.Client;
using RDCore.SDK.Platform.Protocol;
using System.Text.Json;

namespace RDCore.Tests.Platform;

/// <summary>
/// What a run's result says of the run beyond its outcome (its return value, its <c>ByRef</c> values, its dialogs, its time waiting on the person, the
/// calls the policy refused), as the platform's JSON writes and reads it.
/// </summary>
[TestClass]
public sealed class ExecuteResultRunDetailsTests
{
    [TestMethod]
    public void ARunsDetails_AreWrittenAndReadBack()
    {
        var result = new ExecuteResult
        {
            Outcome = ExecutionOutcome.Completed,
            ReturnValue = new RunValue("Long", "5"),
            ByRef = new Dictionary<string, RunValue> { ["total"] = new("Double", "7.5") },
            Dialogs =
            [
                new ExecuteDialog { Kind = ExecuteDialogKind.MessageBox, Title = "Calc", Prompt = "Go on?", Style = 4, Answered = true, Result = 6 },
                new ExecuteDialog { Kind = ExecuteDialogKind.InputBox, Prompt = "Name?", Answered = true, Value = "Ada" },
            ],
            DurationMilliseconds = 900,
            WaitedOnUserMilliseconds = 700,
            RefusedCalls =
            [
                new ExecuteRefusal { Call = "CreateObject(\"Excel.Application\")", Reason = "automation is off", Module = "Module1", Line = 3, Character = 8 },
            ],
        };

        var read = JsonSerializer.Deserialize<ExecuteResult>(JsonSerializer.Serialize(result, RDCorePlatformJson.Options), RDCorePlatformJson.Options)!;

        Assert.AreEqual(result.ReturnValue, read.ReturnValue);
        Assert.AreEqual(result.ByRef["total"], read.ByRef["total"]);
        CollectionAssert.AreEqual(result.Dialogs.ToArray(), read.Dialogs.ToArray());
        Assert.AreEqual(700L, read.WaitedOnUserMilliseconds);
        CollectionAssert.AreEqual(result.RefusedCalls.ToArray(), read.RefusedCalls.ToArray());
    }

    // a host that says nothing of these details answered a run that had none: no value, no ByRef, no dialog, no wait, no refusal.
    [TestMethod]
    public void AnAnswerThatNamesNoDetails_ReadsAsARunWithNone()
    {
        var read = JsonSerializer.Deserialize<ExecuteResult>("""{"outcome":0,"durationMilliseconds":12}""", RDCorePlatformJson.Options)!;

        Assert.IsNull(read.ReturnValue);
        Assert.IsEmpty(read.ByRef);
        Assert.IsEmpty(read.Dialogs);
        Assert.AreEqual(0L, read.WaitedOnUserMilliseconds);
        Assert.IsEmpty(read.RefusedCalls);
        Assert.IsFalse(read.StoppedAtTimeLimit);
    }

    // under a debugger, a program that reaches its time limit waits where it is: the answer says that is why it waits, and where.
    [TestMethod]
    public void ADebuggedRunThatReachedItsTimeLimit_SaysThatIsWhyItWaits()
    {
        var result = new ExecuteResult
        {
            Outcome = ExecutionOutcome.Suspended, StoppedAtTimeLimit = true, ErrorModule = "Module1", ErrorLine = 4, ErrorCharacter = 4,
        };

        var read = JsonSerializer.Deserialize<ExecuteResult>(JsonSerializer.Serialize(result, RDCorePlatformJson.Options), RDCorePlatformJson.Options)!;

        Assert.AreEqual((ExecutionOutcome.Suspended, true, "Module1", 4), (read.Outcome, read.StoppedAtTimeLimit, read.ErrorModule, read.ErrorLine));
    }
}
