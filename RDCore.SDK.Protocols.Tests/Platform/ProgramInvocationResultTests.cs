using RDCore.SDK.Platform.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RDCore.Tests.Platform;

/// <summary>
/// How an invocation of one procedure ended, as its factories make it and as <c>System.Text.Json</c> writes it.
/// </summary>
[TestClass]
public sealed class ProgramInvocationResultTests
{
    [TestMethod]
    public void AReturnedValue_IsACompletedResultWithThatValue_AndASubsIsOneWithNone()
    {
        var value = new JsonObject { ["total"] = 42 };

        var returned = ProgramInvocationResult.Returned(value);
        var completed = ProgramInvocationResult.Completed();

        Assert.AreEqual((ExecutionOutcome.Completed, true), (returned.Outcome, returned.HasValue));
        Assert.AreSame(value, returned.Value);
        Assert.AreEqual((ExecutionOutcome.Completed, false), (completed.Outcome, completed.HasValue));
        Assert.IsNull(completed.Value);
    }

    [TestMethod]
    public void ARunTimeError_CarriesItsNumberDescriptionAndCode()
    {
        var result = ProgramInvocationResult.RuntimeError(13, "Type mismatch", "VBR00013");

        Assert.AreEqual((ExecutionOutcome.RuntimeError, 13, "Type mismatch", "VBR00013"),
            (result.Outcome, result.ErrorNumber, result.ErrorMessage, result.ErrorCode));
        Assert.IsFalse(result.HasValue);
    }

    // what the runtime says of the error beside its description goes with it, and a result that says nothing more has none.
    [TestMethod]
    public void ARunTimeErrorsVerboseText_IsWrittenAndReadBack()
    {
        var result = ProgramInvocationResult.RuntimeError(448, "Named argument not found", "VBR00448") with { ErrorVerbose = "Fire has no parameter Range." };

        var back = JsonSerializer.Deserialize<ProgramInvocationResult>(JsonSerializer.Serialize(result))!;

        Assert.AreEqual(result.ErrorVerbose, back.ErrorVerbose);
        Assert.IsNull(ProgramInvocationResult.RuntimeError(13, "Type mismatch", "VBR00013").ErrorVerbose);
    }

    // a result that does not carry the member, as a machine of an older runtime makes it, does not say whether the program ended.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void WhetherTheProgramEnded_IsWrittenAndReadBack_AndIsNullWhenNothingSaysSo(bool ended)
    {
        var result = ProgramInvocationResult.RuntimeError(13, "Type mismatch", "VBR00013") with { EndedProgram = ended };

        var back = JsonSerializer.Deserialize<ProgramInvocationResult>(JsonSerializer.Serialize(result))!;
        var silent = JsonSerializer.Deserialize<ProgramInvocationResult>("""{"Outcome":3,"ErrorNumber":13}""")!;

        Assert.AreEqual(ended, back.EndedProgram);
        Assert.AreEqual((ExecutionOutcome.RuntimeError, 13), (silent.Outcome, silent.ErrorNumber));
        Assert.IsNull(silent.EndedProgram);
    }

    // a result that does not carry the member, as a machine of an older runtime makes it, names no refused argument.
    [TestMethod]
    public void TheRefusedArgument_IsWrittenAndReadBack_AndIsNullWhenNothingSaysSo()
    {
        var result = ProgramInvocationResult.RuntimeError(13, "Type mismatch", "VBR00013") with { RefusedArgument = "id" };

        var back = JsonSerializer.Deserialize<ProgramInvocationResult>(JsonSerializer.Serialize(result))!;
        var silent = JsonSerializer.Deserialize<ProgramInvocationResult>("""{"Outcome":3,"ErrorNumber":13}""")!;

        Assert.AreEqual("id", back.RefusedArgument);
        Assert.AreEqual((ExecutionOutcome.RuntimeError, 13), (silent.Outcome, silent.ErrorNumber));
        Assert.IsNull(silent.RefusedArgument);
    }

    // line 0 is a place, and -1 is none, which is what a result of an older runtime says.
    [TestMethod]
    public void ThePlaceOfTheError_IsWrittenAndReadBack_AndIsNoneWhenNothingSaysSo()
    {
        var result = ProgramInvocationResult.RuntimeError(11, "Division by zero", "VBR00011") with
        {
            ErrorModule = "Pricing", ErrorLine = 0, ErrorDocumentUri = new Uri("file:///c:/w/Lib/Pricing.bas"),
        };

        var back = JsonSerializer.Deserialize<ProgramInvocationResult>(JsonSerializer.Serialize(result))!;
        var silent = JsonSerializer.Deserialize<ProgramInvocationResult>("""{"Outcome":3,"ErrorNumber":11}""")!;

        Assert.AreEqual(("Pricing", 0), (back.ErrorModule, back.ErrorLine));
        Assert.AreEqual((ExecutionOutcome.RuntimeError, 11), (silent.Outcome, silent.ErrorNumber));
        Assert.AreEqual((string.Empty, -1), (silent.ErrorModule, silent.ErrorLine));
        Assert.AreEqual(result.ErrorDocumentUri, back.ErrorDocumentUri);
        Assert.IsNull(silent.ErrorDocumentUri);
    }

    [TestMethod]
    [DataRow(ExecutionOutcome.Completed)]
    [DataRow(ExecutionOutcome.RuntimeError)]
    public void AnOtherwiseEndedInvocation_IsNeverCompletedNorARunTimeError(ExecutionOutcome outcome)
        => Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ProgramInvocationResult.Ended(outcome, "no"));

    [TestMethod]
    public void AnInterruptedInvocation_CarriesItsExplanation()
    {
        var result = ProgramInvocationResult.Ended(ExecutionOutcome.Interrupted, "the request was cancelled");

        Assert.AreEqual((ExecutionOutcome.Interrupted, "the request was cancelled", false), (result.Outcome, result.ErrorMessage, result.HasValue));
    }

    [TestMethod]
    public void TheValue_IsWrittenAsTheJsonItIs_AndReadBackSo()
    {
        var json = JsonSerializer.Serialize(ProgramInvocationResult.Returned(new JsonObject { ["items"] = new JsonArray(1, "two") }));

        var back = JsonSerializer.Deserialize<ProgramInvocationResult>(json)!;

        Assert.AreEqual("""{"items":[1,"two"]}""", JsonNode.Parse(json)!["Value"]!.ToJsonString(), "the value is JSON in the payload, not a string of it");
        Assert.IsTrue(JsonNode.DeepEquals(new JsonObject { ["items"] = new JsonArray(1, "two") }, back.Value));
        Assert.IsTrue(back.HasValue);
    }
}
