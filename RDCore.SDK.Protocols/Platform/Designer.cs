using RDCore.SDK.Client;
using RDCore.SDK.Model.Source;
using System.Text.Json.Serialization;

namespace RDCore.SDK.Platform.Protocol;

/// <summary>
/// What a language server says of the form designer it serves, in its <c>initialize</c> result: <c>capabilities.experimental.designer</c>
/// (<see cref="RDCorePlatformProtocol.DesignerCapability"/>). One that says nothing serves none.
/// </summary>
/// <remarks>
/// A server registers only the requests it answers, and any other ends with JSON-RPC's <c>MethodNotFound</c> (-32601). <c>rdcore/designer/handler</c>
/// (<see cref="RDCorePlatformProtocol.DesignerHandler"/>) belongs to no version: a client learns by that error that it is not answered.
/// </remarks>
public sealed record class DesignerServerCapability
{
    /// <summary>
    /// The version of a language server that draws a form and says its properties: <c>rdcore/designer/show</c> and <c>rdcore/designer/properties</c>.
    /// </summary>
    public const int Preview = 1;

    /// <summary>
    /// The version of a language server that answers the edits of a form too: <c>rdcore/designer/toolbox</c> and <c>rdcore/designer/edit</c>.
    /// </summary>
    public const int Edits = 2;

    /// <summary>
    /// The version the language server serves: <see cref="Preview"/> or <see cref="Edits"/>. A later version answers the requests of the earlier ones.
    /// </summary>
    public int Version { get; init; }
}

/// <summary>
/// What a control of a form is known by: its name, and its index in a control array.
/// </summary>
/// <remarks>
/// The form itself has none: where a message has one of these, <see langword="null"/> is the form.
/// </remarks>
public sealed record class DesignerControlName
{
    /// <summary>
    /// The name of the control.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The index of the control in its control array; <see langword="null"/> outside one.
    /// </summary>
    public int? Index { get; init; }
}

/// <summary>
/// A rectangle of a form's picture, in the pixels of RDForms, from the top left corner of the picture at scale 1.
/// </summary>
public sealed record class DesignerBounds
{
    /// <summary>
    /// The left edge.
    /// </summary>
    public double Left { get; init; }

    /// <summary>
    /// The top edge.
    /// </summary>
    public double Top { get; init; }

    /// <summary>
    /// The width.
    /// </summary>
    public double Width { get; init; }

    /// <summary>
    /// The height.
    /// </summary>
    public double Height { get; init; }
}

/// <summary>
/// A point of a form's picture, in the pixels of RDForms, from the top left corner of the picture at scale 1.
/// </summary>
public sealed record class DesignerPoint
{
    /// <summary>
    /// How far it is from the left edge of the picture.
    /// </summary>
    public double Left { get; init; }

    /// <summary>
    /// How far it is from the top edge of the picture.
    /// </summary>
    public double Top { get; init; }
}

/// <summary>
/// The page to show of a control that has pages.
/// </summary>
public sealed record class DesignerPage
{
    /// <summary>
    /// The control that has the pages: a MultiPage, an SSTab.
    /// </summary>
    public DesignerControlName? Control { get; init; }

    /// <summary>
    /// The page to show, from 0.
    /// </summary>
    public int Page { get; init; }
}

/// <summary>
/// Request <c>rdcore/designer/show</c> (<see cref="RDCorePlatformProtocol.DesignerShow"/>): asks the language server for the picture of a form and the places of
/// its controls, answered a <see cref="DesignerShowResult"/>.
/// </summary>
/// <remarks>
/// Nothing of the project runs. The request has the whole text of the form's <c>.xaml</c> document, as the editor has it. A request that a newer one for the
/// same document replaces is not drawn: it ends with LSP's <c>ContentModified</c> (-32801), and the client keeps its last picture.
/// </remarks>
public record class DesignerShowParams
{
    /// <summary>
    /// The address of the form's <c>.xaml</c> document.
    /// </summary>
    public Uri? Uri { get; init; }

    /// <summary>
    /// The whole text of the document.
    /// </summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The scale to draw at: 1.5 for a screen at 150 %.
    /// </summary>
    public double Scale { get; init; } = 1;

    /// <summary>
    /// The pages the user chose to look at, which the document does not say; a control that is not here shows the page its document selects.
    /// </summary>
    public IReadOnlyList<DesignerPage> Pages { get; init; } = [];
}

/// <summary>
/// The picture of a form, where its controls are in it, and what is wrong with its document.
/// </summary>
public sealed record class DesignerShowResult
{
    /// <summary>
    /// The picture; <see langword="null"/> when there is none (<see cref="Problem"/>), and the client keeps its last one.
    /// </summary>
    public DesignerPicture? Picture { get; init; }

    /// <summary>
    /// The form itself, then its controls in the order they are drawn: back to front, a container before what it holds.
    /// </summary>
    public IReadOnlyList<DesignerControl> Controls { get; init; } = [];

    /// <summary>
    /// What the document has that a form cannot be made of.
    /// </summary>
    public IReadOnlyList<DesignerError> Errors { get; init; } = [];

    /// <summary>
    /// Why there is no picture, in the language of the user interface; <see langword="null"/> when there is one.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// The picture of a form.
/// </summary>
public sealed record class DesignerPicture
{
    /// <summary>
    /// The width of the PNG, in its own pixels.
    /// </summary>
    public int Width { get; init; }

    /// <summary>
    /// The height of the PNG, in its own pixels. It includes the form's menu bar, which the form's <see cref="DesignerControl.Bounds"/> do not.
    /// </summary>
    public int Height { get; init; }

    /// <summary>
    /// The scale the picture is drawn at: how many of its own pixels one pixel of RDForms takes.
    /// </summary>
    public double Scale { get; init; } = 1;

    /// <summary>
    /// The picture as a PNG file, written in base64.
    /// </summary>
    public byte[] Png { get; init; } = [];
}

/// <summary>
/// A form or a control of it, as a designer shows it.
/// </summary>
public sealed record class DesignerControl
{
    /// <summary>
    /// The control; <see langword="null"/> for the form itself.
    /// </summary>
    public DesignerControlName? Control { get; init; }

    /// <summary>
    /// The name of its class: <c>CommandButton</c>.
    /// </summary>
    public string ClassName { get; init; } = string.Empty;

    /// <summary>
    /// The control it is in; <see langword="null"/> for the form, and for a control that is directly on it.
    /// </summary>
    public DesignerControlName? Parent { get; init; }

    /// <summary>
    /// The page of its parent it is on, from 0; <see langword="null"/> outside a page.
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// Where it is in the picture; for the form, its client area, below a menu bar.
    /// </summary>
    public DesignerBounds Bounds { get; init; } = new();

    /// <summary>
    /// For a container, where a control at <c>Left</c> 0 and <c>Top</c> 0 in it is in the picture; <see langword="null"/> for the others, and where it is not known.
    /// </summary>
    public DesignerPoint? Inside { get; init; }

    /// <summary>
    /// Its element in the text that was sent, from its start tag to its end tag; <see langword="null"/> where it is not known.
    /// </summary>
    public SourceRange? Range { get; init; }

    /// <summary>
    /// Whether the picture shows it: <see langword="false"/> on a page that is not selected.
    /// </summary>
    public bool IsShown { get; init; }

    /// <summary>
    /// Whether it can hold controls.
    /// </summary>
    public bool IsContainer { get; init; }

    /// <summary>
    /// Whether the user can move it.
    /// </summary>
    public bool CanMove { get; init; }

    /// <summary>
    /// Whether the user can change its size.
    /// </summary>
    public bool CanResize { get; init; }

    /// <summary>
    /// The controls that contain this one, such as the Frame it is in and the Frame around that one.
    /// </summary>
    /// <param name="controls">The controls of the form (<see cref="DesignerShowResult.Controls"/>).</param>
    /// <returns>
    /// Their names, the nearest first; none for the form, and for a control that is directly on it. A container that is not in
    /// <paramref name="controls"/> is the last one named.
    /// </returns>
    public IEnumerable<DesignerControlName> ContainersIn(IReadOnlyList<DesignerControl> controls)
    {
        var named = new HashSet<DesignerControlName>();
        for (var container = Parent; container is not null && container != Control && named.Add(container);
            container = controls.FirstOrDefault(control => control.Control == container)?.Parent)
        {
            yield return container;
        }
    }

    /// <summary>
    /// The labels of its pages, for a control that has some: a MultiPage, an SSTab.
    /// </summary>
    public IReadOnlyList<string> Pages { get; init; } = [];

    /// <summary>
    /// The page the picture shows, from 0; <see langword="null"/> for a control without pages.
    /// </summary>
    public int? SelectedPage { get; init; }

    /// <summary>
    /// Why a box with its name stands for it in the picture; <see langword="null"/> when the control itself is drawn.
    /// </summary>
    public string? StandIn { get; init; }
}

/// <summary>
/// Something in a form's document that a form cannot be made of.
/// </summary>
public sealed record class DesignerError
{
    /// <summary>
    /// Where it is in the text that was sent.
    /// </summary>
    public SourceRange Range { get; init; }

    /// <summary>
    /// What is wrong, in the language of the user interface.
    /// </summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// Request <c>rdcore/designer/properties</c> (<see cref="RDCorePlatformProtocol.DesignerProperties"/>): asks the language server for the properties of the
/// controls that are selected, answered a <see cref="DesignerPropertiesResult"/>.
/// </summary>
public record class DesignerPropertiesParams
{
    /// <inheritdoc cref="DesignerShowParams.Uri"/>
    public Uri? Uri { get; init; }

    /// <inheritdoc cref="DesignerShowParams.Text"/>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The controls; none for the form itself.
    /// </summary>
    public IReadOnlyList<DesignerControlName> Controls { get; init; } = [];
}

/// <summary>
/// The properties of a form, of a control, or that several controls have in common.
/// </summary>
public sealed record class DesignerPropertiesResult
{
    /// <summary>
    /// The properties, in the order a list shows them.
    /// </summary>
    public IReadOnlyList<DesignerProperty> Properties { get; init; } = [];

    /// <summary>
    /// Why there are none, in the language of the user interface; <see langword="null"/> when there are.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// What a property is edited with.
/// </summary>
/// <remarks>
/// Written by name on the wire (<c>"yesNo"</c>), unlike most enumerations of the protocol.
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter<DesignerEditor>))]
public enum DesignerEditor
{
    /// <summary>
    /// Nothing: a list shows the value only.
    /// </summary>
    [JsonStringEnumMemberName("none")]
    None = 0,

    /// <summary>
    /// A line of text.
    /// </summary>
    [JsonStringEnumMemberName("text")]
    Text = 1,

    /// <summary>
    /// A number.
    /// </summary>
    [JsonStringEnumMemberName("number")]
    Number = 2,

    /// <summary>
    /// Yes or no.
    /// </summary>
    [JsonStringEnumMemberName("yesNo")]
    YesNo = 3,

    /// <summary>
    /// One of the property's choices (<see cref="DesignerProperty.Choices"/>).
    /// </summary>
    [JsonStringEnumMemberName("choice")]
    Choice = 4,

    /// <summary>
    /// A color.
    /// </summary>
    [JsonStringEnumMemberName("color")]
    Color = 5,

    /// <summary>
    /// A font.
    /// </summary>
    [JsonStringEnumMemberName("font")]
    Font = 6,
}

/// <summary>
/// One property in a designer's list.
/// </summary>
public sealed record class DesignerProperty
{
    /// <summary>
    /// The name of the property, as the document writes it.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The group a list shows it in, in the language of the user interface.
    /// </summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>
    /// What the property does, in the language of the user interface.
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// The value, as the document writes it; <see langword="null"/> when the controls that are selected differ.
    /// </summary>
    public string? Value { get; init; }

    /// <summary>
    /// The text to show for the value, in the language of the user interface, as <c>MS Sans Serif, 8.25 pt, bold</c> for a font;
    /// <see langword="null"/> where <see cref="Value"/> reads well as it is, or is <see langword="null"/>.
    /// </summary>
    public string? Display { get; init; }

    /// <summary>
    /// Whether the value is the class's default.
    /// </summary>
    public bool IsDefault { get; init; }

    /// <summary>
    /// What the property is edited with.
    /// </summary>
    public DesignerEditor Editor { get; init; }

    /// <summary>
    /// The values to choose from, for a <see cref="DesignerEditor.Choice"/>; none for any other.
    /// </summary>
    public IReadOnlyList<DesignerChoice> Choices { get; init; } = [];

    /// <summary>
    /// Whether the property cannot be changed here.
    /// </summary>
    public bool IsReadOnly { get; init; }
}

/// <summary>
/// One of the values of a property.
/// </summary>
public sealed record class DesignerChoice
{
    /// <summary>
    /// The value, as the document writes it.
    /// </summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>
    /// What a list shows for it.
    /// </summary>
    public string Label { get; init; } = string.Empty;
}

/// <summary>
/// The controls that can be added to a form, which the language server answers <c>rdcore/designer/toolbox</c> with
/// (<see cref="RDCorePlatformProtocol.DesignerToolbox"/>), a request whose parameters are an empty object.
/// </summary>
public sealed record class DesignerToolboxResult
{
    /// <summary>
    /// The classes, in the order a toolbox shows them.
    /// </summary>
    public IReadOnlyList<DesignerClass> Classes { get; init; } = [];
}

/// <summary>
/// A class of controls in the toolbox.
/// </summary>
public sealed record class DesignerClass
{
    /// <summary>
    /// The name of the class, by which a control of it is added (<see cref="DesignerAction.ClassName"/>).
    /// </summary>
    public string ClassName { get; init; } = string.Empty;

    /// <summary>
    /// What the toolbox shows for it, in the language of the user interface.
    /// </summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>
    /// The group the toolbox shows it in, in the language of the user interface.
    /// </summary>
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// The width a control of it is added with when none is given.
    /// </summary>
    public double Width { get; init; }

    /// <summary>
    /// The height a control of it is added with when none is given.
    /// </summary>
    public double Height { get; init; }
}

/// <summary>
/// What a <see cref="DesignerAction"/> does.
/// </summary>
/// <remarks>
/// Written by name on the wire (<c>"place"</c>), unlike most enumerations of the protocol.
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter<DesignerActionKind>))]
public enum DesignerActionKind
{
    /// <summary>
    /// Moves controls, or changes their size (<see cref="DesignerAction.Moves"/>).
    /// </summary>
    [JsonStringEnumMemberName("place")]
    Place = 0,

    /// <summary>
    /// Adds a control (<see cref="DesignerAction.ClassName"/>).
    /// </summary>
    [JsonStringEnumMemberName("add")]
    Add = 1,

    /// <summary>
    /// Deletes controls (<see cref="DesignerAction.Controls"/>).
    /// </summary>
    [JsonStringEnumMemberName("delete")]
    Delete = 2,

    /// <summary>
    /// Sets a property (<see cref="DesignerAction.Property"/>).
    /// </summary>
    [JsonStringEnumMemberName("set")]
    Set = 3,
}

/// <summary>
/// One change of a form that its user makes in a designer. Each kind reads its own members, and the others have no meaning.
/// </summary>
public sealed record class DesignerAction
{
    /// <summary>
    /// What the action does.
    /// </summary>
    public DesignerActionKind Kind { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Place"/>, the controls and their new places.
    /// </summary>
    public IReadOnlyList<DesignerMove> Moves { get; init; } = [];

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the class of the control (<see cref="DesignerClass.ClassName"/>).
    /// </summary>
    public string? ClassName { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the control to add it in; <see langword="null"/> for the form.
    /// </summary>
    public DesignerControlName? Container { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the page of the container, from 0; <see langword="null"/> for a container without pages.
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the left edge of the control in the picture.
    /// </summary>
    public double Left { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the top edge of the control in the picture.
    /// </summary>
    public double Top { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the width of the control; <see langword="null"/> for the class's default.
    /// </summary>
    public double? Width { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the height of the control; <see langword="null"/> for the class's default.
    /// </summary>
    public double? Height { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Delete"/>, the controls to delete; for <see cref="DesignerActionKind.Set"/>, the controls whose property is set, none
    /// for the form itself.
    /// </summary>
    public IReadOnlyList<DesignerControlName> Controls { get; init; } = [];

    /// <summary>
    /// For <see cref="DesignerActionKind.Set"/>, the name of the property.
    /// </summary>
    public string? Property { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Set"/>, the value, as the document writes it; <see langword="null"/> to go back to the class's default.
    /// </summary>
    public string? Value { get; init; }
}

/// <summary>
/// The new place of a control, in the picture.
/// </summary>
public sealed record class DesignerMove
{
    /// <summary>
    /// The control; <see langword="null"/> for the form itself, whose width and height count only.
    /// </summary>
    public DesignerControlName? Control { get; init; }

    /// <inheritdoc cref="DesignerBounds.Left"/>
    public double Left { get; init; }

    /// <inheritdoc cref="DesignerBounds.Top"/>
    public double Top { get; init; }

    /// <inheritdoc cref="DesignerBounds.Width"/>
    public double Width { get; init; }

    /// <inheritdoc cref="DesignerBounds.Height"/>
    public double Height { get; init; }
}

/// <summary>
/// Request <c>rdcore/designer/edit</c> (<see cref="RDCorePlatformProtocol.DesignerEdit"/>): asks the language server for the edits of the document's text that
/// make a change of the form, answered a <see cref="DesignerEditResult"/>. The client applies them.
/// </summary>
public record class DesignerEditParams
{
    /// <inheritdoc cref="DesignerShowParams.Uri"/>
    public Uri? Uri { get; init; }

    /// <inheritdoc cref="DesignerShowParams.Text"/>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The change.
    /// </summary>
    public DesignerAction Action { get; init; } = new();
}

/// <summary>
/// The edits that make a change of a form.
/// </summary>
public sealed record class DesignerEditResult
{
    /// <summary>
    /// The edits, of ranges of the text that was sent; none when the change is refused.
    /// </summary>
    public IReadOnlyList<RefactorTextEdit> Edits { get; init; } = [];

    /// <summary>
    /// The controls to select once the edits are applied; none for the form itself.
    /// </summary>
    public IReadOnlyList<DesignerControlName> Select { get; init; } = [];

    /// <summary>
    /// Why the change is refused, in the language of the user interface; <see langword="null"/> when it is not.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// Request <c>rdcore/designer/handler</c> (<see cref="RDCorePlatformProtocol.DesignerHandler"/>): asks the language server where the procedure that handles an
/// event of a control is, or for the edit that adds it, answered a <see cref="DesignerHandlerResult"/>.
/// </summary>
public record class DesignerHandlerParams
{
    /// <inheritdoc cref="DesignerShowParams.Uri"/>
    public Uri? Uri { get; init; }

    /// <inheritdoc cref="DesignerShowParams.Text"/>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The control; <see langword="null"/> for the form itself.
    /// </summary>
    public DesignerControlName? Control { get; init; }

    /// <summary>
    /// The name of the event; <see langword="null"/> for the default event of the control's class.
    /// </summary>
    public string? Event { get; init; }
}

/// <summary>
/// Where the procedure that handles an event is, and the edit that adds it when the module does not have it.
/// </summary>
public sealed record class DesignerHandlerResult
{
    /// <summary>
    /// The address of the module; <see langword="null"/> when there is no answer (<see cref="Problem"/>).
    /// </summary>
    public Uri? Uri { get; init; }

    /// <summary>
    /// Where the caret goes in the module, once <see cref="Edit"/> is applied; <see langword="null"/> when there is no answer.
    /// </summary>
    public SourcePosition? Position { get; init; }

    /// <summary>
    /// The edit that adds the procedure, which the client applies first; <see langword="null"/> when the module has it.
    /// </summary>
    public DesignerWorkspaceEdit? Edit { get; init; }

    /// <summary>
    /// Why there is no answer, in the language of the user interface; <see langword="null"/> when there is one.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// The edits of documents other than the form's, as <strong>LSP 3.17</strong> §WorkspaceEdit has them.
/// </summary>
public sealed record class DesignerWorkspaceEdit
{
    /// <summary>
    /// The edits of each document, by its address.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<RefactorTextEdit>> Changes { get; init; } = new Dictionary<string, IReadOnlyList<RefactorTextEdit>>();
}
