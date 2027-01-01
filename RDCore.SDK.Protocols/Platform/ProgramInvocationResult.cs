using System.Text.Json.Nodes;

namespace RDCore.SDK.Platform.Protocol;

/// <summary>
/// How an invocation of one procedure of a program ended: the value the procedure returned, as JSON, or why it did not complete.
/// </summary>
/// <remarks>
/// A run-time error of the program is a result (<see cref="ExecutionOutcome.RuntimeError"/>), never an exception. So is an argument that does not convert to
/// its parameter's type, most often run-time error 13 (Type mismatch). See <see cref="RefusedArgument"/> for when its parameter is named.
/// </remarks>
public sealed record class ProgramInvocationResult
{
    /// <summary>
    /// How the invocation ended.
    /// </summary>
    public ExecutionOutcome Outcome { get; init; }

    /// <summary>
    /// Whether the procedure returned a value: a <c>Function</c> or a <c>Property Get</c> that completed. A <c>Sub</c> returns none.
    /// </summary>
    public bool HasValue { get; init; }

    /// <summary>
    /// The value the procedure returned, as JSON: <see langword="null"/>, written as JSON <c>null</c>, for <c>Empty</c>, <c>Null</c> and <c>Nothing</c>,
    /// and when <see cref="HasValue"/> is <see langword="false"/>.
    /// </summary>
    public JsonNode? Value { get; init; }

    /// <summary>
    /// The number of the run-time error, as <c>Err.Number</c> reports it, when <see cref="Outcome"/> is <see cref="ExecutionOutcome.RuntimeError"/>; 0
    /// otherwise.
    /// </summary>
    public int ErrorNumber { get; init; }

    /// <summary>
    /// The description of the run-time error, as <c>Err.Description</c> reports it, or a short explanation of any other outcome that is not
    /// <see cref="ExecutionOutcome.Completed"/>.
    /// </summary>
    public string ErrorMessage { get; init; } = string.Empty;

    /// <summary>
    /// What the runtime says of the run-time error beyond its description (<see cref="ErrorMessage"/>), as plain text: such as the name a named argument
    /// gives that no parameter has, or the argument that is not of its parameter's type. <see langword="null"/> when it says no more, and for any other
    /// outcome. A host shows it as a client shows <see cref="ExecuteResult.ErrorVerbose"/>, under the description.
    /// </summary>
    public string? ErrorVerbose { get; init; }

    /// <summary>
    /// The <strong>RD-VBAL §2.6.3</strong> diagnostic code of the run-time error (<c>VBR</c> for one the runtime raised, <c>VBA</c> for one the program
    /// raised); empty for any other outcome.
    /// </summary>
    public string ErrorCode { get; init; } = string.Empty;

    /// <summary>
    /// Whether the invocation ended the program. <see langword="true"/> when it did: the program's module-level variables, <c>Static</c> locals and objects are
    /// gone, and the next invocation finds them as the program was composed with them. <see langword="false"/> when it did not. <see langword="null"/> when the
    /// result does not say, as one from a runtime that does not know this member; a reader must not take it to mean that the program goes on.
    /// </summary>
    /// <remarks>
    /// An <c>End</c> statement ends the program, and so does code the runtime does not run (<see cref="ExecutionOutcome.NotImplemented"/>). So does a
    /// run-time error that nothing handles in the called procedure, or in a call made with it, such as a guard, a factory or a hook. Other run-time errors of
    /// an invocation end nothing, such as an argument that does not convert to its parameter's type, an error that <c>Class_Initialize</c> leaves unhandled as
    /// the invocation's objects are made, or a returned value that has no JSON. <see cref="Outcome"/> is <see cref="ExecutionOutcome.RuntimeError"/> for both
    /// kinds of error. An invocation that a <c>Stop</c> statement or a cancellation leaves <see cref="ExecutionOutcome.Interrupted"/> ends nothing.
    /// </remarks>
    public bool? EndedProgram { get; init; }

    /// <summary>
    /// The parameter of the invoked procedure whose argument was refused, as the procedure declares its name: the JSON value given for it does not convert to
    /// its type, or it is not <c>Optional</c> and no value was given. <see langword="null"/> for any other result.
    /// </summary>
    /// <remarks>
    /// <see cref="Outcome"/> is <see cref="ExecutionOutcome.RuntimeError"/>, with the run-time error that refused the argument, and the procedure did not run.
    /// A host whose caller gave the arguments can answer that the request is not valid. It is <see langword="null"/> for an error that the program's own code
    /// raised as the argument was made, such as a <c>Property Let</c> of an object filled from JSON, for a parameter of a type that no JSON value converts to,
    /// for an argument of a call made with the procedure, such as a guard, a factory or a hook, and in a result from a runtime that does not know this member.
    /// </remarks>
    public string? RefusedArgument { get; init; }

    /// <summary>
    /// The programmatic name of the module <see cref="ErrorLine"/> is a line of. Empty when <see cref="ErrorLine"/> is <c>-1</c>.
    /// </summary>
    public string ErrorModule { get; init; } = string.Empty;

    /// <summary>
    /// The line that raised the run-time error, zero-based, in the source file of <see cref="ErrorModule"/> as the program was composed from it. <c>-1</c> for
    /// any other outcome, for an error that no code of the program raised, such as an argument that does not convert to its parameter's type, and in a result
    /// from a runtime that does not know this member.
    /// </summary>
    /// <remarks>
    /// An error that a handler raises again with <c>Err.Raise</c> is a new error, and the line is the handler's. An error that a member of a library raises is
    /// at the statement that called the member. The place is for the log of a host that serves visitors, and not for its responses.
    /// </remarks>
    public int ErrorLine { get; init; } = -1;

    /// <summary>
    /// The address of the document that <see cref="ErrorLine"/> is a line of, as the program was composed from it; <see langword="null"/> when
    /// <see cref="ErrorLine"/> is <c>-1</c>, when it is not known, and from a runtime that does not say it.
    /// </summary>
    /// <remarks>
    /// It tells apart two modules of one name in two projects of the program. As <see cref="ErrorLine"/> is, it is for a log, and not for a response.
    /// </remarks>
    public Uri? ErrorDocumentUri { get; init; }

    /// <summary>
    /// A procedure that completed and returned a value.
    /// </summary>
    /// <param name="value">The value, as JSON; <see langword="null"/> for <c>Empty</c>, <c>Null</c> and <c>Nothing</c>.</param>
    /// <returns>A <see cref="ExecutionOutcome.Completed"/> result with a value.</returns>
    public static ProgramInvocationResult Returned(JsonNode? value) => new() { Outcome = ExecutionOutcome.Completed, HasValue = true, Value = value };

    /// <summary>
    /// A procedure that completed and returned no value: a <c>Sub</c>.
    /// </summary>
    /// <returns>A <see cref="ExecutionOutcome.Completed"/> result with no value.</returns>
    public static ProgramInvocationResult Completed() => new() { Outcome = ExecutionOutcome.Completed };

    /// <summary>
    /// A procedure that raised a run-time error that nothing handled.
    /// </summary>
    /// <param name="number">The error's number, as <c>Err.Number</c> reports it.</param>
    /// <param name="description">The error's description, as <c>Err.Description</c> reports it.</param>
    /// <param name="code">The error's <strong>RD-VBAL §2.6.3</strong> diagnostic code.</param>
    /// <returns>A <see cref="ExecutionOutcome.RuntimeError"/> result.</returns>
    public static ProgramInvocationResult RuntimeError(int number, string description, string code)
        => new() { Outcome = ExecutionOutcome.RuntimeError, ErrorNumber = number, ErrorMessage = description, ErrorCode = code };

    /// <summary>
    /// An invocation that ended otherwise, such as a procedure that was not found, a program that an <c>End</c> statement halted or that was interrupted,
    /// or an invocation the machine refused.
    /// </summary>
    /// <param name="outcome">How it ended: neither <see cref="ExecutionOutcome.Completed"/> nor <see cref="ExecutionOutcome.RuntimeError"/>.</param>
    /// <param name="explanation">A short explanation of the outcome.</param>
    /// <returns>A result of that outcome.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="outcome"/> is <see cref="ExecutionOutcome.Completed"/> or <see cref="ExecutionOutcome.RuntimeError"/>, which
    /// <see cref="Returned"/>, <see cref="Completed"/> and <see cref="RuntimeError"/> make.
    /// </exception>
    public static ProgramInvocationResult Ended(ExecutionOutcome outcome, string explanation)
        => outcome is ExecutionOutcome.Completed or ExecutionOutcome.RuntimeError
            ? throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null)
            : new() { Outcome = outcome, ErrorMessage = explanation };
}
