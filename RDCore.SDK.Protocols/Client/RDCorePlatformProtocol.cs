namespace RDCore.SDK.Client;

/// <summary>
/// The names of the methods of the RDCore platform's own protocol (<c>rdcore/*</c>) that a client sends or answers, which travel on the same JSON-RPC connection
/// as <strong>LSP</strong>: the handshake, those a client sends the language server (<c>rdcore/session/*</c>), and those the language server sends a client.
/// </summary>
/// <remarks>
/// The language server serves a <c>rdcore/session/*</c> request with the component that owns what it asks about - the environment host, for the runtime session and
/// the program it runs - over methods of its own that no client sends (<c>RDCoreComponentProtocol</c>, in <c>RDCore.SDK</c>).
/// </remarks>
public static class RDCorePlatformProtocol
{
    /// <summary>
    /// The platform handshake: what a client says it expects of the component it connected to, once LSP's <c>initialize</c> is answered, and is answered what that
    /// component provides.
    /// </summary>
    public const string PlatformInitialize = "rdcore/platform/initialize";

    /// <summary>
    /// Asks the language server for the state of the platform's runtime session.
    /// </summary>
    public const string SessionStatus = "rdcore/session/status";

    /// <summary>
    /// Asks the language server to run one procedure of a module the client supplies.
    /// </summary>
    public const string SessionExecute = "rdcore/session/execute";

    /// <summary>
    /// Asks the language server to take a module the client supplied out of the runtime session.
    /// </summary>
    public const string SessionDiscard = "rdcore/session/discard";

    /// <summary>
    /// Asks a client to answer a program's <c>MsgBox</c>: sent to a client that expects the <c>SessionInteraction</c> capability, while the program waits for the
    /// answer as it waits for the dialog.
    /// </summary>
    public const string SessionMessageBox = "rdcore/session/interaction/msgBox";

    /// <summary>
    /// Asks a client to answer a program's <c>InputBox</c>. See <see cref="SessionMessageBox"/>.
    /// </summary>
    public const string SessionInputBox = "rdcore/session/interaction/inputBox";

    /// <summary>Asks the language server to resume, or step, the program a client ran under a debugger.</summary>
    public const string SessionDebugResume = "rdcore/session/debug/resume";

    /// <summary>Asks the language server to stop the program that is running where it is, so that it waits.</summary>
    public const string SessionDebugPause = "rdcore/session/debug/pause";

    /// <summary>Asks the language server to move the point the program that waits goes on from.</summary>
    public const string SessionDebugGoto = "rdcore/session/debug/goto";

    /// <summary>Asks the language server which edits made while a program waits are not applied to it: what resuming it would be refused for.</summary>
    public const string SessionDebugEditStatus = "rdcore/session/debug/editStatus";

    /// <summary>Asks the language server to end the program that is running or waits.</summary>
    public const string SessionDebugTerminate = "rdcore/session/debug/terminate";

    /// <summary>Asks the language server to set the lines of a module that a program under a debugger waits at.</summary>
    public const string SessionDebugBreakpoints = "rdcore/session/debug/breakpoints";

    /// <summary>
    /// Asks the language server to set which run-time errors a program under a debugger waits at. See <see cref="Platform.Protocol.SessionDebugErrorBreakParams"/>.
    /// </summary>
    public const string SessionDebugErrorBreak = "rdcore/session/debug/errorBreak";

    /// <summary>Asks the language server for the call stack of the program that waits.</summary>
    public const string SessionDebugStack = "rdcore/session/debug/stack";

    /// <summary>Asks the language server for the variables of an activation of the program that waits.</summary>
    public const string SessionDebugVariables = "rdcore/session/debug/variables";

    /// <summary>Asks the language server for the value of an expression, as text, in an activation of the program that waits.</summary>
    public const string SessionDebugEvaluate = "rdcore/session/debug/evaluate";

    /// <summary>Asks the language server to run a statement, as text, in an activation of the program that waits.</summary>
    public const string SessionDebugExecute = "rdcore/session/debug/execute";

    /// <summary>
    /// Tells a client that the handler of an event stopped while no program runs, and waits there: sent to a client that expects the <c>SessionStops</c>
    /// capability. See <see cref="Platform.Protocol.SessionDebugStoppedParams"/>.
    /// </summary>
    public const string SessionDebugStopped = "rdcore/session/debug/stopped";

    /// <summary>
    /// Asks the language server to analyze a module the client supplies.
    /// </summary>
    public const string SessionAnalyze = "rdcore/session/analyze";

    /// <summary>
    /// Asks the language server what can be written at a position of a module the client supplies.
    /// </summary>
    public const string SessionCompletion = "rdcore/session/completion";

    /// <summary>
    /// Asks the client for the indenter settings its user had in Rubberduck, as Rubberduck has them. A request the language server sends.
    /// </summary>
    public const string RubberduckIndenterSettings = "rdcore/formatting/indenterSettings";

    /// <summary>
    /// Asks the client to take the <c>Formatting</c> settings the language server mapped from Rubberduck's indenter settings as its own. A request the language server sends.
    /// </summary>
    public const string RubberduckIndenterSettingsApply = "rdcore/formatting/indenterSettings/apply";

    /// <summary>
    /// Asks the client to add an item to the list of a setting, or to remove one from it, in the user's settings of the platform or in a workspace's. A request
    /// the language server sends.
    /// </summary>
    public const string ListSettingValue = "rdcore/settings/listValue";

    /// <summary>
    /// Asks the language server what the call being written at a position of a module the client supplies takes.
    /// </summary>
    public const string SessionSignatureHelp = "rdcore/session/signatureHelp";

    /// <summary>
    /// Asks the language server what the tokens of code fragments the client supplies are, with the legend of <c>textDocument/semanticTokens/full</c>.
    /// </summary>
    public const string SessionSemanticTokens = "rdcore/session/semanticTokens";

    /// <summary>
    /// Registers the verbs of a client's own commands with the language server, described, which completes them as they are typed.
    /// </summary>
    public const string SessionCommands = "rdcore/session/commands";

    /// <summary>
    /// Reads one byte of the runtime session's memory.
    /// </summary>
    public const string SessionPeek = "rdcore/session/memory/peek";

    /// <summary>
    /// Writes one byte of the runtime session's memory.
    /// </summary>
    public const string SessionPoke = "rdcore/session/memory/poke";

    /// <summary>
    /// Asks the language server what a refactoring of a document's range asks its user, and what it refuses or would change, before it is applied: sent by a
    /// client that expects the <c>Refactoring</c> capability.
    /// </summary>
    public const string RefactorPrepare = "rdcore/refactor/prepare";

    /// <summary>
    /// Asks the language server for the edit a refactoring of a document's range makes with its user's answers, which the client applies.
    /// </summary>
    public const string RefactorApply = "rdcore/refactor/apply";

    /// <summary>
    /// Asks the language server about an identifier the user is typing for a refactoring of a document's range, before it is applied: whether it can be declared
    /// where the refactoring declares it, and what it would hide.
    /// </summary>
    public const string RefactorCheckIdentifier = "rdcore/refactor/checkIdentifier";

    /// <summary>
    /// Asks the language server for the tools it serves an assistant: sent by a client that expects the <c>AssistantTools</c> capability. See
    /// <see cref="Assistant.ToolsListParams"/>.
    /// </summary>
    public const string ToolsList = "rdcore/tools/list";

    /// <summary>
    /// Asks the language server to call one of the tools it serves an assistant. See <see cref="Assistant.ToolCallParams"/>.
    /// </summary>
    public const string ToolsCall = "rdcore/tools/call";

    /// <summary>
    /// Asks the language server which native libraries a call of one of its tools would run in its own process, for the person asked to allow the call to
    /// see them. See <see cref="Assistant.ToolCallParams"/> and <see cref="Assistant.InProcessLibrariesResult"/>. A language server that does not know the
    /// method runs none in process.
    /// </summary>
    public const string ToolsInProcessLibraries = "rdcore/tools/inProcessLibraries";

    /// <summary>
    /// The key under <c>experimental</c> of the <c>initialize</c> result that a language server serving assistant tools declares them with:
    /// <c>hexide.chatTools</c>, which HexIDE's chat reads. Its value names the methods that list and call the tools (<see cref="ToolsList"/>,
    /// <see cref="ToolsCall"/>) as <c>list</c> and <c>call</c>.
    /// </summary>
    public const string ChatToolsCapability = "hexide.chatTools";

    /// <summary>
    /// The key of a tool's annotations that says the tool runs the user's code (<see cref="Assistant.ToolAnnotations.RunsCodeHint"/>):
    /// <c>hexide.runsCode</c>, which HexIDE's chat reads.
    /// </summary>
    public const string RunsCodeAnnotation = "hexide.runsCode";

    /// <summary>
    /// Asks the language server what the name or expression written at a position of a document is: the symbol it binds to, and the facts of the
    /// expression. See <see cref="Platform.Protocol.SemanticsDescribeParams"/>.
    /// </summary>
    public const string SemanticsDescribe = "rdcore/semantics/describe";

    /// <summary>
    /// Asks the language server for the outline of a document's module: its declarations and their members, in the order they are written. See
    /// <see cref="Platform.Protocol.SemanticsOutlineParams"/>.
    /// </summary>
    public const string SemanticsOutline = "rdcore/semantics/outline";

    /// <summary>
    /// Asks the language server what else a key changes in a document: the closer of a deleted opener, the two halves of a string literal, the quotes to double
    /// in a text that was put in quotes. See <see cref="Platform.Protocol.KeyEditsParams"/>.
    /// </summary>
    public const string KeyEdits = "rdcore/textDocument/keyEdits";

    /// <summary>
    /// The key under <c>experimental</c> of the <c>initialize</c> result that a language server serving the form designer says so with: <c>designer</c>. Its value
    /// is a <see cref="Platform.Protocol.DesignerServerCapability"/>.
    /// </summary>
    public const string DesignerCapability = "designer";

    /// <summary>
    /// Asks the language server for the picture of a form and the places of its controls. See <see cref="Platform.Protocol.DesignerShowParams"/>.
    /// </summary>
    public const string DesignerShow = "rdcore/designer/show";

    /// <summary>
    /// Asks the language server for the properties of a form or of its controls. See <see cref="Platform.Protocol.DesignerPropertiesParams"/>.
    /// </summary>
    public const string DesignerProperties = "rdcore/designer/properties";

    /// <summary>
    /// Asks the language server for the controls that can be added to a form. See <see cref="Platform.Protocol.DesignerToolboxParams"/>.
    /// </summary>
    public const string DesignerToolbox = "rdcore/designer/toolbox";

    /// <summary>
    /// Asks the language server for the edits of a form's document that make a change of the form. See <see cref="Platform.Protocol.DesignerEditParams"/>.
    /// </summary>
    public const string DesignerEdit = "rdcore/designer/edit";

    /// <summary>
    /// Asks the language server for the procedure that handles an event of a form's control. See <see cref="Platform.Protocol.DesignerHandlerParams"/>.
    /// </summary>
    public const string DesignerHandler = "rdcore/designer/handler";

    /// <summary>
    /// Asks the language server for the events of a form or of a control of it. See <see cref="Platform.Protocol.DesignerEventsParams"/>.
    /// </summary>
    public const string DesignerEvents = "rdcore/designer/events";

    /// <summary>
    /// Asks the language server for the edit that renames a form or a control of it. See <see cref="Platform.Protocol.DesignerRenameParams"/>.
    /// </summary>
    public const string DesignerRename = "rdcore/designer/rename";

    /// <summary>
    /// Asks the language server for the files of a new form, or for a name for one. See <see cref="Platform.Protocol.DesignerNewFormParams"/>.
    /// </summary>
    public const string DesignerNewForm = "rdcore/designer/newForm";

    /// <summary>
    /// Tells the language server of the files a client has created and deleted. See <see cref="Platform.Protocol.DesignerFilesParams"/>.
    /// </summary>
    public const string DesignerFiles = "rdcore/designer/files";

    /// <summary>
    /// Asks the language server where controls can go in a container of a form. See <see cref="Platform.Protocol.DesignerDropParams"/>.
    /// </summary>
    public const string DesignerDrop = "rdcore/designer/drop";

    /// <summary>
    /// Asks the language server for the text that copies controls of a form. See <see cref="Platform.Protocol.DesignerCopyParams"/>.
    /// </summary>
    public const string DesignerCopy = "rdcore/designer/copy";
}
