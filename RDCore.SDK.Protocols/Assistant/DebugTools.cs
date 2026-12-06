using RDCore.SDK.Platform.Protocol;
using RDCore.SDK.Runtime.Abstract.Execution;
using System.Text.Json.Serialization;

namespace RDCore.SDK.Assistant;

public static partial class CoreAssistantTools
{
    /// <summary>
    /// A debug session started: a procedure of the workspace run as <see cref="RunProcedure"/> runs it, under the debugger, to its first stop:
    /// <see cref="DebugStartToolArguments"/>, answered with a <see cref="DebugSnapshotToolResult"/>. One session at a time; served only to a client that
    /// expects <see cref="Client.AssistantRuns"/>.
    /// </summary>
    public const string DebugStart = "debug_start";

    /// <summary>
    /// The program of a debug session resumed, or stepped, to its next stop: <see cref="DebugStepToolArguments"/>, answered with a
    /// <see cref="DebugSnapshotToolResult"/>.
    /// </summary>
    public const string DebugStep = "debug_step";

    /// <summary>
    /// The variables of an activation of the stopped program, or the parts of one of them: <see cref="DebugVariablesToolArguments"/>, answered with a
    /// <see cref="DebugVariablesToolResult"/>.
    /// </summary>
    public const string DebugVariables = "debug_variables";

    /// <summary>
    /// An expression evaluated in an activation of the stopped program, as the Immediate window evaluates it there: <see cref="DebugEvaluateToolArguments"/>,
    /// answered with a <see cref="DebugEvaluateToolResult"/>. What the expression does stays done.
    /// </summary>
    public const string DebugEvaluate = "debug_evaluate";

    /// <summary>
    /// Breakpoints of a debug session set and cleared: <see cref="DebugBreakpointsToolArguments"/>, answered with a <see cref="DebugBreakpointsToolResult"/>.
    /// </summary>
    public const string DebugBreakpoints = "debug_breakpoints";

    /// <summary>
    /// A debug session ended, and its program with it: <see cref="DebugSessionToolArguments"/>, answered with a <see cref="DebugSnapshotToolResult"/> whose
    /// <see cref="DebugSnapshotToolResult.State"/> is <see cref="DebugSessionState.Ended"/>, its program <see cref="RunToolOutcome.Cancelled"/>.
    /// </summary>
    public const string DebugStop = "debug_stop";
}

/// <summary>
/// The arguments of <see cref="CoreAssistantTools.DebugStart"/>.
/// </summary>
public sealed record class DebugStartToolArguments : ProcedureToolArguments
{
    /// <summary>
    /// The breakpoints to stop at.
    /// </summary>
    public IReadOnlyList<ToolBreakpoint> Breakpoints { get; init; } = [];

    /// <summary>
    /// Whether the program stops where it raises a run-time error that nothing handles; <see langword="true"/> when the call does not say.
    /// </summary>
    public bool BreakOnErrors { get; init; } = true;

    /// <summary>
    /// Whether the program stops at its first statement.
    /// </summary>
    public bool StopOnEntry { get; init; }
}

/// <summary>
/// The arguments of a tool that acts on a debug session: <see cref="CoreAssistantTools.DebugStop"/>.
/// </summary>
public record class DebugSessionToolArguments
{
    /// <summary>
    /// The session, as <see cref="DebugSnapshotToolResult.Session"/> names it.
    /// </summary>
    public required string Session { get; init; }
}

/// <summary>
/// The arguments of <see cref="CoreAssistantTools.DebugStep"/>.
/// </summary>
public sealed record class DebugStepToolArguments : DebugSessionToolArguments
{
    /// <summary>
    /// How far the program goes, by name: <c>Into</c>, <c>Over</c> or <c>Out</c> (<see cref="StepKind"/>). <see langword="null"/> runs it to its next
    /// stop: a breakpoint, an error, a <c>Stop</c> statement, the time limit, or the end.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter<StepKind>))]
    public StepKind? Step { get; init; }
}

/// <summary>
/// The arguments of <see cref="CoreAssistantTools.DebugVariables"/>.
/// </summary>
public sealed record class DebugVariablesToolArguments : DebugSessionToolArguments
{
    /// <summary>
    /// The activation, by its index in <see cref="DebugSnapshotToolResult.Stack"/>: <c>0</c>, the one that waits, when the call does not say.
    /// </summary>
    public int Frame { get; init; }

    /// <summary>
    /// Which variables of the activation: its procedure's, or its module's.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter<DebugVariableScope>))]
    public DebugVariableScope Scope { get; init; }

    /// <summary>
    /// A variable whose parts to list instead (the elements of an array, the fields of a user-defined type, the members of an object), by the
    /// <see cref="ToolVariable.Reference"/> a previous answer gave it; <c>0</c> for the variables of <see cref="Scope"/>.
    /// </summary>
    public int Expand { get; init; }
}

/// <summary>
/// The arguments of <see cref="CoreAssistantTools.DebugEvaluate"/>.
/// </summary>
public sealed record class DebugEvaluateToolArguments : DebugSessionToolArguments
{
    /// <summary>
    /// The expression, as it is written after <c>?</c> in the Immediate window.
    /// </summary>
    public required string Expression { get; init; }

    /// <summary>
    /// The activation whose names the expression sees first, by its index in <see cref="DebugSnapshotToolResult.Stack"/>; <c>0</c> when the call does not
    /// say.
    /// </summary>
    public int Frame { get; init; }
}

/// <summary>
/// The arguments of <see cref="CoreAssistantTools.DebugBreakpoints"/>.
/// </summary>
public sealed record class DebugBreakpointsToolArguments : DebugSessionToolArguments
{
    /// <summary>
    /// The breakpoints to set. One already set on the line is replaced.
    /// </summary>
    public IReadOnlyList<ToolBreakpoint> Set { get; init; } = [];

    /// <summary>
    /// The breakpoints to clear, by document and line; their conditions are ignored.
    /// </summary>
    public IReadOnlyList<ToolBreakpoint> Clear { get; init; } = [];
}

/// <summary>
/// A breakpoint of a debug session.
/// </summary>
public record class ToolBreakpoint
{
    /// <summary>
    /// The document: a path relative to the workspace root, or absolute.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// The line, from 1.
    /// </summary>
    public required int Line { get; init; }

    /// <summary>
    /// The expression that must be <c>True</c> for the program to stop there; <see langword="null"/> to stop every time.
    /// </summary>
    public string? Condition { get; init; }
}

/// <summary>
/// A breakpoint, as a debug session has it.
/// </summary>
public sealed record class ToolBreakpointState : ToolBreakpoint
{
    /// <summary>
    /// Whether the program can stop there: the line has a statement.
    /// </summary>
    public bool Verified { get; init; }

    /// <summary>
    /// Why the breakpoint is not verified, or what is wrong with its condition; <see langword="null"/> when nothing is.
    /// </summary>
    public string? Message { get; init; }
}

/// <summary>
/// Whether a debug session's program waits, or is over.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<DebugSessionState>))]
public enum DebugSessionState
{
    /// <summary>
    /// The program waits where <see cref="DebugSnapshotToolResult.Stop"/> says.
    /// </summary>
    Stopped,

    /// <summary>
    /// The program is over, and the session with it: <see cref="DebugSnapshotToolResult.Result"/> says how it ended.
    /// </summary>
    Ended,
}

/// <summary>
/// Why a debug session's program waits.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<DebugStopReason>))]
public enum DebugStopReason
{
    /// <summary>
    /// It is at its first statement (<see cref="DebugStartToolArguments.StopOnEntry"/>).
    /// </summary>
    Entry,

    /// <summary>
    /// It reached a breakpoint.
    /// </summary>
    Breakpoint,

    /// <summary>
    /// A step completed.
    /// </summary>
    Step,

    /// <summary>
    /// It raised a run-time error that nothing handles: <see cref="ToolDebugStop.Error"/> says which.
    /// </summary>
    Error,

    /// <summary>
    /// It ran a <c>Stop</c> statement.
    /// </summary>
    StopStatement,

    /// <summary>
    /// It ran for as long as the call allowed: where it waits is where it was running.
    /// </summary>
    TimeLimit,
}

/// <summary>
/// Why a debug session's program waits, and the line it waits at. Where it waits is the first activation of <see cref="DebugSnapshotToolResult.Stack"/>.
/// </summary>
public sealed record class ToolDebugStop
{
    /// <summary>
    /// Why it waits.
    /// </summary>
    public DebugStopReason Reason { get; init; }

    /// <summary>
    /// The source of the line it waits at: the line of the first activation of <see cref="DebugSnapshotToolResult.Stack"/>.
    /// </summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The run-time error, when <see cref="Reason"/> is <see cref="DebugStopReason.Error"/>; <see langword="null"/> otherwise.
    /// </summary>
    public ToolRunError? Error { get; init; }
}

/// <summary>
/// A variable of an activation, or a part of one, as a debug session shows it.
/// </summary>
public sealed record class ToolVariable
{
    /// <summary>
    /// Its name; <c>(2)</c> for an element, and the field's name for a field.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Its type, as the Locals window shows it: <c>Long</c>, <c>Variant/String</c>, <c>Long(1 To 3)</c>.
    /// </summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// Its value, as the Locals window shows it: a string quoted, a date between <c>#</c>. Empty for a variable whose value is its parts.
    /// </summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>
    /// What <see cref="DebugVariablesToolArguments.Expand"/> takes to list its parts; <c>0</c> for a variable that has none. Valid until the program goes
    /// on.
    /// </summary>
    public int Reference { get; init; }
}

/// <summary>
/// What <see cref="CoreAssistantTools.DebugStart"/>, <see cref="CoreAssistantTools.DebugStep"/> and <see cref="CoreAssistantTools.DebugStop"/> answer:
/// the debug session where its program waits, or how it ended.
/// </summary>
public sealed record class DebugSnapshotToolResult
{
    /// <summary>
    /// The session's name, which the other debug tools take.
    /// </summary>
    public string Session { get; init; } = string.Empty;

    /// <summary>
    /// Whether the program waits, or is over.
    /// </summary>
    public DebugSessionState State { get; init; }

    /// <summary>
    /// Where and why the program waits, when <see cref="State"/> is <see cref="DebugSessionState.Stopped"/>; <see langword="null"/> otherwise.
    /// </summary>
    public ToolDebugStop? Stop { get; init; }

    /// <summary>
    /// The call stack of the program that waits, the activation that waits first, at the statement it waits at; the innermost ones alone where the stack
    /// is deep.
    /// </summary>
    public IReadOnlyList<ToolStackFrame> Stack { get; init; } = [];

    /// <summary>
    /// The variables of the activation that waits, in the order they are declared in; the first ones alone where there are many
    /// (<see cref="CoreAssistantTools.DebugVariables"/> lists them all).
    /// </summary>
    public IReadOnlyList<ToolVariable> Locals { get; init; } = [];

    /// <summary>
    /// What the program printed since the previous answer of the session, one line each, in order.
    /// </summary>
    public IReadOnlyList<string> Output { get; init; } = [];

    /// <summary>
    /// The dialogs the program showed since the previous answer of the session, in order.
    /// </summary>
    public IReadOnlyList<ToolDialog> Dialogs { get; init; } = [];

    /// <summary>
    /// The session's breakpoints.
    /// </summary>
    public IReadOnlyList<ToolBreakpointState> Breakpoints { get; init; } = [];

    /// <summary>
    /// Why the program cannot go on, in the language of the client's user interface: a document of it was edited while it waited. <see langword="null"/>
    /// when it can.
    /// </summary>
    public string? CannotResume { get; init; }

    /// <summary>
    /// How the run ended, when <see cref="State"/> is <see cref="DebugSessionState.Ended"/>; <see langword="null"/> otherwise. Its
    /// <see cref="RunToolResult.Output"/> and <see cref="RunToolResult.Dialogs"/> are empty: <see cref="Output"/> and <see cref="Dialogs"/> have what the
    /// program printed and showed since the previous answer.
    /// </summary>
    public RunToolResult? Result { get; init; }
}

/// <summary>
/// What <see cref="CoreAssistantTools.DebugEvaluate"/> answers.
/// </summary>
public sealed record class DebugEvaluateToolResult
{
    /// <summary>
    /// The expression's value, as <see cref="CoreAssistantTools.DebugVariables"/> shows a variable: its <see cref="ToolVariable.Name"/> is the expression,
    /// and its <see cref="ToolVariable.Reference"/> lists its parts. <see langword="null"/> when the expression had none (<see cref="Error"/>).
    /// </summary>
    public ToolVariable? Value { get; init; }

    /// <summary>
    /// What a call in the expression printed, one line each, in order.
    /// </summary>
    public IReadOnlyList<string> Output { get; init; } = [];

    /// <summary>
    /// Why the expression has no value, in the language of the client's user interface: a name that is not defined, an error it raised.
    /// <see langword="null"/> when it has one.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// Whether what ran ended the program, and the session with it: an <c>End</c> in the expression, or in a procedure it called.
    /// </summary>
    public bool Ended { get; init; }
}

/// <summary>
/// What <see cref="CoreAssistantTools.DebugVariables"/> answers.
/// </summary>
public sealed record class DebugVariablesToolResult
{
    /// <summary>
    /// The variables, or the parts, in the order they are declared in; at most as many as the tool's cap.
    /// </summary>
    public IReadOnlyList<ToolVariable> Variables { get; init; } = [];

    /// <summary>
    /// How many there are, those beyond the cap included.
    /// </summary>
    public int Total { get; init; }

    /// <summary>
    /// Whether some are left out.
    /// </summary>
    public bool Truncated { get; init; }
}

/// <summary>
/// What <see cref="CoreAssistantTools.DebugBreakpoints"/> answers.
/// </summary>
public sealed record class DebugBreakpointsToolResult
{
    /// <summary>
    /// The session's breakpoints, as they are after the call.
    /// </summary>
    public IReadOnlyList<ToolBreakpointState> Breakpoints { get; init; } = [];
}
