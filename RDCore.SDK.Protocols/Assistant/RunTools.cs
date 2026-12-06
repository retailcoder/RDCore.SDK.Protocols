using RDCore.SDK.Platform.Protocol;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RDCore.SDK.Assistant;

public static partial class CoreAssistantTools
{
    /// <summary>
    /// A procedure of the workspace run as the user runs it under a debugger, from a fresh start: <see cref="ProcedureToolArguments"/>, answered with a
    /// <see cref="RunToolResult"/>. Served only to a client that expects <see cref="Client.AssistantRuns"/>; the run is attended unless the client also
    /// expects <see cref="Client.Unattended"/> (<see cref="RunToolResult.Attended"/>).
    /// </summary>
    public const string RunProcedure = "run_procedure";

    /// <summary>
    /// An expression evaluated as the Immediate window evaluates it, with the public names of the workspace, from a fresh start:
    /// <see cref="EvaluateToolArguments"/>, answered with a <see cref="RunToolResult"/> whose <see cref="RunToolResult.ReturnValue"/> is the expression's
    /// value. Served only to a client that expects <see cref="Client.AssistantRuns"/>.
    /// </summary>
    public const string Evaluate = "evaluate";
}

/// <summary>
/// The arguments of a tool that starts a procedure of the workspace: <see cref="CoreAssistantTools.RunProcedure"/>,
/// <see cref="CoreAssistantTools.DebugStart"/>.
/// </summary>
public record class ProcedureToolArguments
{
    /// <summary>
    /// The procedure: <c>Module1.Add</c>, or <c>Add</c> where one module alone has it. <see langword="null"/> for the workspace's entry point, as the
    /// debugger finds it.
    /// </summary>
    public string? Procedure { get; init; }

    /// <summary>
    /// The document whose module has the procedure: a path relative to the workspace root, or absolute. <see langword="null"/> when
    /// <see cref="Procedure"/> names its module, or is unique.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    /// The procedure's arguments, by parameter name, as JSON. Each is let-coerced to its parameter's type, as a call written in the language would pass it.
    /// A parameter left out is <c>Missing</c> when it is <c>Optional</c>; <see langword="null"/> passes none.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Arguments { get; init; }

    /// <summary>
    /// How long the program may run, in seconds: 30 when the call does not say, and at most 300, a longer limit being taken as 300. Time the program
    /// waits on the person (a dialog shown) does not count.
    /// </summary>
    public int? TimeLimitSeconds { get; init; }
}

/// <summary>
/// The arguments of <see cref="CoreAssistantTools.Evaluate"/>.
/// </summary>
public sealed record class EvaluateToolArguments
{
    /// <summary>
    /// The expression, as it is written after <c>?</c> in the Immediate window.
    /// </summary>
    public required string Expression { get; init; }

    /// <summary>
    /// How long the evaluation may run, in seconds, as <see cref="ProcedureToolArguments.TimeLimitSeconds"/> says.
    /// </summary>
    public int? TimeLimitSeconds { get; init; }
}

/// <summary>
/// How a run an assistant started ended.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<RunToolOutcome>))]
public enum RunToolOutcome
{
    /// <summary>
    /// The procedure completed.
    /// </summary>
    Completed,

    /// <summary>
    /// A run-time error was raised and nothing handled it: <see cref="RunToolResult.Error"/> says which, and <see cref="RunToolResult.Stack"/> where.
    /// </summary>
    RuntimeError,

    /// <summary>
    /// The program ended itself: an <c>End</c> statement, or a <c>Stop</c> statement outside a debug session.
    /// </summary>
    Ended,

    /// <summary>
    /// The program ran for as long as the call allowed (<see cref="ProcedureToolArguments.TimeLimitSeconds"/>), and was stopped:
    /// <see cref="RunToolResult.Stack"/> says where.
    /// </summary>
    TimeLimit,

    /// <summary>
    /// The run did not start: another run or a debug session holds the program. <see cref="RunToolResult.Reason"/> says why.
    /// </summary>
    Refused,

    /// <summary>
    /// The run did not start: no such procedure, or no entry point. <see cref="RunToolResult.Reason"/> says what was looked for.
    /// </summary>
    NotFound,

    /// <summary>
    /// The run did not start: the code does not compile. <see cref="RunToolResult.Reason"/> lists the errors.
    /// </summary>
    SyntaxError,

    /// <summary>
    /// The program was stopped before its end, where it was: the call was cancelled, or <see cref="CoreAssistantTools.DebugStop"/> ended it.
    /// </summary>
    Cancelled,

    /// <summary>
    /// The interpreter reached something it has no implementation for. Not an error of the program: a gap of the platform, which a change to the code does
    /// not fix. <see cref="RunToolResult.Reason"/> has the platform's message.
    /// </summary>
    NotImplemented,
}

/// <summary>
/// What <see cref="CoreAssistantTools.RunProcedure"/> and <see cref="CoreAssistantTools.Evaluate"/> answer, and how a debug session's program ended
/// (<see cref="DebugSnapshotToolResult.Result"/>): how the run went, what it returned, printed and showed, and where it failed.
/// </summary>
public sealed record class RunToolResult
{
    /// <summary>
    /// How the run ended.
    /// </summary>
    public RunToolOutcome Outcome { get; init; }

    /// <summary>
    /// The value the procedure returned, or the expression's value, as <see cref="RunValue"/>'s remarks write it. <see langword="null"/> for a <c>Sub</c>,
    /// and for a run that did not complete.
    /// </summary>
    public RunValue? ReturnValue { get; init; }

    /// <summary>
    /// The values the procedure left in the <c>ByRef</c> parameters the call gave arguments for, by parameter name; empty for a run that did not complete.
    /// </summary>
    public IReadOnlyDictionary<string, RunValue> ByRef { get; init; } = new Dictionary<string, RunValue>();

    /// <summary>
    /// What the program printed (<c>Debug.Print</c>), one line each, in order: at most the first 500.
    /// </summary>
    public IReadOnlyList<string> Output { get; init; } = [];

    /// <summary>
    /// How many lines the program printed, those beyond the cap included.
    /// </summary>
    public int TotalLines { get; init; }

    /// <summary>
    /// Whether some output is left out (<see cref="TotalLines"/> is more than <see cref="Output"/> has, or the result's size cap cut it short).
    /// </summary>
    public bool OutputTruncated { get; init; }

    /// <summary>
    /// The dialogs the program showed, in order, with how each was answered.
    /// </summary>
    public IReadOnlyList<ToolDialog> Dialogs { get; init; } = [];

    /// <summary>
    /// The run-time error, when <see cref="Outcome"/> is <see cref="RunToolOutcome.RuntimeError"/>; <see langword="null"/> otherwise.
    /// </summary>
    public ToolRunError? Error { get; init; }

    /// <summary>
    /// The call stack where the program was when it stopped, the activation it was in first: where the error was raised
    /// (<see cref="RunToolOutcome.RuntimeError"/>), or where the time limit stopped it (<see cref="RunToolOutcome.TimeLimit"/>). Empty for any other
    /// outcome.
    /// </summary>
    public IReadOnlyList<ToolStackFrame> Stack { get; init; } = [];

    /// <summary>
    /// Why the run did not start, what was looked for, or the platform's message of what it has no implementation for, in the language of the client's
    /// user interface, when <see cref="Outcome"/> is <see cref="RunToolOutcome.Refused"/>, <see cref="RunToolOutcome.NotFound"/>,
    /// <see cref="RunToolOutcome.SyntaxError"/> or <see cref="RunToolOutcome.NotImplemented"/>; <see langword="null"/> otherwise.
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    /// The calls the platform's execution policy refused, in order. Each raised run-time error 70 (Permission denied), which the program may have handled
    /// unless the policy halts the run there.
    /// </summary>
    public IReadOnlyList<ToolRefusedCall> RefusedCalls { get; init; } = [];

    /// <summary>
    /// How long the run took, in milliseconds, the time it waited on the person (<see cref="WaitedOnUserMilliseconds"/>) included.
    /// </summary>
    public long DurationMilliseconds { get; init; }

    /// <summary>
    /// How much of <see cref="DurationMilliseconds"/> the program spent waiting on the person: a dialog or a modal form shown. It ran for the rest.
    /// </summary>
    public long WaitedOnUserMilliseconds { get; init; }

    /// <summary>
    /// The run's mode: whether it ran attended, its dialogs shown to the person. In a run that is not attended, a dialog raises a run-time error.
    /// </summary>
    public bool Attended { get; init; }
}

/// <summary>
/// A dialog a program showed, as a <see cref="RunToolResult"/> lists it.
/// </summary>
public sealed record class ToolDialog
{
    /// <summary>
    /// The function that showed it: <c>MsgBox</c> or <c>InputBox</c>.
    /// </summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>
    /// Its title, as the program gave it; empty when the program gave none.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Its prompt, as the program gave it.
    /// </summary>
    public string Prompt { get; init; } = string.Empty;

    /// <summary>
    /// The buttons of a <c>MsgBox</c>, by the names of the values it returns (<c>vbYes</c>, <c>vbNo</c>); empty for an <c>InputBox</c>.
    /// </summary>
    public IReadOnlyList<string> Buttons { get; init; } = [];

    /// <summary>
    /// Whether the person answered it. <see langword="false"/> in a run that is not attended: the dialog then raised a run-time error.
    /// </summary>
    public bool Answered { get; init; }

    /// <summary>
    /// The answer: the button chosen in a <c>MsgBox</c> (<c>vbYes</c>), or the text typed in an <c>InputBox</c>. <see langword="null"/> when the dialog was
    /// not answered, or the <c>InputBox</c> was cancelled.
    /// </summary>
    public string? Answer { get; init; }
}

/// <summary>
/// A run-time error, as a <see cref="RunToolResult"/> and a <see cref="ToolDebugStop"/> say it. Where it was raised is the stack beside it.
/// </summary>
public sealed record class ToolRunError
{
    /// <summary>
    /// The error's number, as <c>Err.Number</c> reports it.
    /// </summary>
    public int Number { get; init; }

    /// <summary>
    /// The error's diagnostic code: <c>VBR00011</c> for one the runtime raised, <c>VBA</c> for one the program raised.
    /// </summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// The error's description, as <c>Err.Description</c> reports it.
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// What the runtime says of the error beyond its description, such as the argument that is not of its parameter's type; <see langword="null"/> when it
    /// says no more.
    /// </summary>
    public string? Verbose { get; init; }
}

/// <summary>
/// An activation of a program's call stack.
/// </summary>
public sealed record class ToolStackFrame
{
    /// <summary>
    /// The name of the module the procedure is in.
    /// </summary>
    public string Module { get; init; } = string.Empty;

    /// <summary>
    /// The name of the procedure.
    /// </summary>
    public string Procedure { get; init; } = string.Empty;

    /// <summary>
    /// Where the activation is: the statement that raised the error or waits, or for a caller, its call. <see langword="null"/> when the activation carries no
    /// location.
    /// </summary>
    public TextLocation? Location { get; init; }
}

/// <summary>
/// A call the platform's execution policy refused, as a <see cref="RunToolResult"/> lists it.
/// </summary>
public sealed record class ToolRefusedCall
{
    /// <summary>
    /// The call: its target and its arguments.
    /// </summary>
    public string Call { get; init; } = string.Empty;

    /// <summary>
    /// Why the policy refused it.
    /// </summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>
    /// Where the call is; <see langword="null"/> when it carries no location.
    /// </summary>
    public TextLocation? Location { get; init; }
}
