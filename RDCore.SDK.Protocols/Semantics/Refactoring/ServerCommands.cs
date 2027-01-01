namespace RDCore.SDK.Semantics.Refactoring;

/// <summary>
/// The commands the language server runs (<strong>LSP 3.17</strong> <c>workspace/executeCommand</c>): a client that takes a code action of such a
/// command sends the command back as it is, with its arguments, and one that offers its user a command asks for it by its name. The commands a client
/// runs itself are <see cref="RefactoringCommands"/>.
/// </summary>
public static class ServerCommands
{
    /// <summary>
    /// Imports a VB6 project: writes a <c>.rdproj</c> project file (<see cref="RDCore.SDK.Workspace.ProjectFile"/>) of the VB6 project in the folder of its
    /// <c>.vbp</c>. Its one argument is the URI of the <c>.vbp</c>. It is the command of the <see cref="RefactoringKinds.ImportProject"/> source action.
    /// </summary>
    public const string ImportProject = "rdcore.importProject";

    /// <summary>
    /// Ports a form to RDForms. The port renames the <c>.frm</c> to a <c>.rdform</c>, and deletes everything in it before the module text: the
    /// <c>VERSION</c> line, the form's property block and the <c>Object =</c> lines. The <c>Attribute</c> lines and the code stay. It writes the form's
    /// designer to a <c>.xaml</c> of the same base name in the same folder, and deletes the <c>.frx</c> (it is kept, with a notice, when one of its records
    /// cannot be read). It rewrites the code of the form, and the code of the other modules that use the form, to the RDForms types, members, events,
    /// handler shapes, units and constants. Its first argument is the URI of the <c>.frm</c>. An optional second one is the unit of <c>VB.Screen</c> in the
    /// ported code, written as the project file writes it (<c>Twips</c> or <c>Pixels</c>); without it, the unit is the project's. The answer is the edit
    /// that does all of it, with the notices of what the port changed, or one refusal, with an empty edit, when the form cannot be ported. It is the command
    /// of the <see cref="RefactoringKinds.PortForm"/> source action.
    /// </summary>
    public const string PortForm = "rdcore.portForm";

    /// <summary>
    /// Changes the project of the workspace to fix a finding: makes the changes of a diagnostic's project fix (<c>DiagnosticFixes.Project</c>), writes the
    /// project file, and loads the workspace it then lists. Its arguments are the URI of the document the diagnostic is in, and the project fix, as the
    /// diagnostic's <c>data</c> writes it. It is the command of the quick fix of such a diagnostic.
    /// </summary>
    public const string ChangeProject = "rdcore.changeProject";

    /// <summary>
    /// Imports the indenter settings the user had in Rubberduck: the language server asks the client what it found
    /// (<c>rdcore/formatting/indenterSettings</c>), and asks it to take the <c>Formatting</c> settings they map to as its own
    /// (<c>rdcore/formatting/indenterSettings/apply</c>). It takes no argument, and is refused by a client that did not say it reads those settings.
    /// </summary>
    public const string ImportIndenterSettings = "rdcore.importIndenterSettings";
}
