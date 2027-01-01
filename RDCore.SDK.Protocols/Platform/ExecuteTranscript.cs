namespace RDCore.SDK.Platform.Protocol;

/// <summary>
/// Which dialog a program showed.
/// </summary>
public enum ExecuteDialogKind
{
    /// <summary>
    /// A message box: <c>MsgBox</c> (<strong>MS-VBAL §6.1.2.8.1.13</strong>).
    /// </summary>
    MessageBox,

    /// <summary>
    /// A prompt for text: <c>InputBox</c> (<strong>MS-VBAL §6.1.2.8.1.12</strong>).
    /// </summary>
    InputBox,
}

/// <summary>
/// A dialog a program showed during a run, and how it was answered (<see cref="ExecuteResult.Dialogs"/>).
/// </summary>
public sealed record class ExecuteDialog
{
    /// <summary>
    /// Which dialog it was.
    /// </summary>
    public ExecuteDialogKind Kind { get; init; }

    /// <summary>
    /// Its title, as the program gave it; empty when the program gave none.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Its prompt, as the program gave it.
    /// </summary>
    public string Prompt { get; init; } = string.Empty;

    /// <summary>
    /// The buttons, icon and default button of a <see cref="ExecuteDialogKind.MessageBox"/>: the <c>VbMsgBoxStyle</c> value the program gave. <c>0</c> for
    /// an <see cref="ExecuteDialogKind.InputBox"/>.
    /// </summary>
    public int Style { get; init; }

    /// <summary>
    /// Whether the dialog was answered. <see langword="false"/> when the run is unattended or the client declined to show it: the dialog then raised a
    /// run-time error, and <see cref="Result"/> and <see cref="Value"/> are not set.
    /// </summary>
    public bool Answered { get; init; }

    /// <summary>
    /// The button the person chose in a <see cref="ExecuteDialogKind.MessageBox"/>: the <c>VbMsgBoxResult</c> value <c>MsgBox</c> returned. <c>0</c> for an
    /// <see cref="ExecuteDialogKind.InputBox"/>.
    /// </summary>
    public int Result { get; init; }

    /// <summary>
    /// What an <see cref="ExecuteDialogKind.InputBox"/> returned: the text the person typed. <see langword="null"/> when the person cancelled it
    /// (<c>InputBox</c> then returns an empty string), and for a <see cref="ExecuteDialogKind.MessageBox"/>.
    /// </summary>
    public string? Value { get; init; }
}

/// <summary>
/// A call the platform's execution policy refused during a run (<see cref="ExecuteResult.RefusedCalls"/>).
/// </summary>
public sealed record class ExecuteRefusal
{
    /// <summary>
    /// The call, as the runtime describes it: its target and its arguments.
    /// </summary>
    public string Call { get; init; } = string.Empty;

    /// <summary>
    /// Why the policy refused it, such as automation being disabled for the environment.
    /// </summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>
    /// The programmatic name of the module the call is in, whose source <see cref="Line"/> and <see cref="Character"/> are positions in. Empty when the call
    /// carries no location.
    /// </summary>
    public string Module { get; init; } = string.Empty;

    /// <summary>
    /// The address of the document that <see cref="Line"/> and <see cref="Character"/> are positions in, as <see cref="ExecuteResult.ErrorDocumentUri"/> is said;
    /// <see langword="null"/> when the call carries no location, and from a runtime that does not say it.
    /// </summary>
    public Uri? DocumentUri { get; init; }

    /// <summary>
    /// Zero-based line of the call in the source of <see cref="Module"/>, or <c>-1</c> when the call carries no location.
    /// </summary>
    public int Line { get; init; } = -1;

    /// <summary>
    /// Zero-based character of the call within <see cref="Line"/>, or <c>-1</c> when the call carries no location.
    /// </summary>
    public int Character { get; init; } = -1;
}
