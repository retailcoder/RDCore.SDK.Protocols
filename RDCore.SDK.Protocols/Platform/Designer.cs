using RDCore.SDK.Client;
using RDCore.SDK.Model.Source;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RDCore.SDK.Platform.Protocol;

/// <summary>
/// What a language server says of the form designer it serves, in its <c>initialize</c> result: <c>capabilities.experimental.designer</c>
/// (<see cref="RDCorePlatformProtocol.DesignerCapability"/>). One that says nothing serves none.
/// </summary>
/// <remarks>
/// A server registers only the requests it answers, and any other ends with JSON-RPC's <c>MethodNotFound</c> (-32601): a client that does not see the
/// <c>initialize</c> result learns by that error what is not answered.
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
    /// The version of a language server whose designer reaches the code: <c>rdcore/designer/handler</c>, <c>rdcore/designer/events</c>,
    /// <c>rdcore/designer/rename</c>, <c>rdcore/designer/newForm</c> and <c>rdcore/designer/files</c>. It says <see cref="DesignerControl.TabIndex"/>,
    /// <see cref="DesignerControl.IsTabStop"/> and <see cref="DesignerProperty.Font"/>, and takes <see cref="DesignerAction.Font"/>.
    /// </summary>
    public const int Code = 3;

    /// <summary>
    /// The version of a language server whose designer edits what the form format 2026.1 has: the sides a control holds on to
    /// (<see cref="DesignerEditor.Sides"/>), pictures by path (<see cref="DesignerEditor.Picture"/>), the items of a list (<see cref="DesignerEditor.Items"/>),
    /// inherited values (<see cref="DesignerProperty.IsInherited"/>), the order of the controls (<see cref="DesignerActionKind.Order"/>), and the upgrade of a
    /// form in an earlier format (<see cref="DesignerShowResult.Upgrade"/>, <see cref="DesignerActionKind.Upgrade"/>). It shows a form in light or dark
    /// (<see cref="DesignerShowParams.IsDark"/>), and says the colors to choose from (<see cref="DesignerChoice.Color"/>), the tabs of the pages
    /// (<see cref="DesignerControl.Tabs"/>), the sides a docked control is sized by (<see cref="DesignerControl.Handles"/>) and that a form is in no project
    /// (<see cref="DesignerShowResult.IsOutsideProject"/>).
    /// </summary>
    public const int Format = 4;

    /// <summary>
    /// The version of a language server whose designer lays out a form: it shows the panels without a name (<see cref="DesignerControlName.Panel"/>), says
    /// where dragged controls can go (<c>rdcore/designer/drop</c>), copies controls (<c>rdcore/designer/copy</c>), and makes the edits
    /// <see cref="DesignerActionKind.Move"/>, <see cref="DesignerActionKind.Step"/>, <see cref="DesignerActionKind.Arrange"/> and
    /// <see cref="DesignerActionKind.Paste"/>.
    /// </summary>
    public const int Layout = 5;

    /// <summary>
    /// The version the language server serves: <see cref="Preview"/>, <see cref="Edits"/>, <see cref="Code"/>, <see cref="Format"/> or
    /// <see cref="Layout"/>. A later version answers the requests of the earlier ones.
    /// </summary>
    /// <remarks>
    /// A client that does not see the <c>initialize</c> result reads it in <see cref="DesignerToolboxResult.DesignerVersion"/>.
    /// </remarks>
    public int Version { get; init; }
}

/// <summary>
/// What a control of a form is known by: its name, and its index in a control array; or, for a panel without a name, its number.
/// </summary>
/// <remarks>
/// The form itself has none: where a message has one of these, <see langword="null"/> is the form.
/// </remarks>
public sealed record class DesignerControlName
{
    /// <summary>
    /// The name of the control; empty for a panel without a name (<see cref="Panel"/>).
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The index of the control in its control array; <see langword="null"/> outside one.
    /// </summary>
    public int? Index { get; init; }

    /// <summary>
    /// For a panel without a name, its number among those of the document, from 0 in the order the document writes them; <see langword="null"/> for a control
    /// that has a name.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The number is good for the text that was sent, and no other: a client sends an action that has one only for the text it read the number from, and
    /// forgets the panels that were selected when the text changes. After an edit of its own, it selects what <see cref="DesignerEditResult.Select"/> says.
    /// </para>
    /// <para>
    /// The panel that is the own area of the form or of a control, in which the controls directly in it are laid out, is not counted: the form or the control
    /// stands for it. The own area of a page is counted, because no message names a page as a control.
    /// </para>
    /// <para>
    /// A <see cref="DesignerActionKind.Set"/> of the property <c>Name</c> gives the panel a name. The requests <c>rdcore/designer/events</c>,
    /// <c>rdcore/designer/handler</c> and <c>rdcore/designer/rename</c> answer a problem for a panel without one. A language server sends such a panel only to
    /// a client whose request says <see cref="DesignerServerCapability.Layout"/> or later (<see cref="DesignerShowParams.DesignerVersion"/>).
    /// </para>
    /// </remarks>
    public int? Panel { get; init; }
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

    /// <summary>
    /// Whether the user looks at the picture in a dark theme, in which a form whose <c>Theme</c> is <c>System</c> is drawn dark; <see langword="false"/>, which
    /// a client that does not know the member sends by leaving it out, draws it light. A form whose <c>Theme</c> is <c>Light</c> or <c>Dark</c> is drawn as
    /// it says.
    /// </summary>
    public bool IsDark { get; init; }

    /// <summary>
    /// The version of the designer the client was made for (<see cref="DesignerServerCapability.Version"/>); 0, which a client made for a version before
    /// <see cref="DesignerServerCapability.Layout"/> sends by leaving it out.
    /// </summary>
    /// <remarks>
    /// The language server answers a client of a version before <see cref="DesignerServerCapability.Layout"/> without the panels that have no name: the
    /// <see cref="DesignerControl.Parent"/> of a control in one is the nearest control around it that has a name, or the form, and its
    /// <see cref="DesignerControl.Page"/> is the page of that parent.
    /// </remarks>
    public int DesignerVersion { get; init; }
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
    /// The form itself, then its controls in the order they are drawn: back to front, a container before what it holds. The panels without a name are among
    /// them (<see cref="DesignerControlName.Panel"/>).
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

    /// <summary>
    /// What to offer the user when the document is in an earlier format than the one a new form is written in; <see langword="null"/> when there is nothing
    /// to offer. The client makes the upgrade with a <see cref="DesignerActionKind.Upgrade"/>.
    /// </summary>
    public DesignerUpgrade? Upgrade { get; init; }

    /// <summary>
    /// Whether the form can be added to a project of the workspace, none of which has it. The client offers to add it, and does so by telling the language
    /// server of the form's module as a file that was created (<see cref="DesignerFilesParams.Created"/>).
    /// </summary>
    public bool IsOutsideProject { get; init; }
}

/// <summary>
/// The offer to bring a form's document to the current format (<see cref="DesignerShowResult.Upgrade"/>).
/// </summary>
/// <remarks>
/// Every upgrade rounds places and sizes to whole pixels. The notes do not say so: the text of the client's offer does.
/// </remarks>
public sealed record class DesignerUpgrade
{
    /// <summary>
    /// What can look or run differently once the form is upgraded, for the user to check; none when nothing can.
    /// </summary>
    public IReadOnlyList<DesignerUpgradeNote> Notes { get; init; } = [];
}

/// <summary>
/// One thing to check in a form that is upgraded.
/// </summary>
public sealed record class DesignerUpgradeNote
{
    /// <summary>
    /// The address of the file the note is about: the form's document, its module, or another module of the project whose code uses the form.
    /// <see langword="null"/> for a note about the form as a whole.
    /// </summary>
    public Uri? Uri { get; init; }

    /// <summary>
    /// The line of that file, from 0 as in <see cref="SourcePosition"/>; <see langword="null"/> for a note about no line of its own.
    /// </summary>
    public int? Line { get; init; }

    /// <summary>
    /// What is different, in the language of the user interface. It names neither the file nor the line.
    /// </summary>
    public string Text { get; init; } = string.Empty;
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
    /// For a panel without a name, what a list of the controls shows for it: its class and the first controls in it, as <c>(StackPanel: cmdOK, cmdCancel)</c>.
    /// <see langword="null"/> for a control that has a name, and for the form.
    /// </summary>
    public string? Label { get; init; }

    /// <summary>
    /// The control it is in, which can be a panel without a name; <see langword="null"/> for the form, and for a control that is directly on it.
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
    /// For a container, the part of the picture its controls can show in: inside its border, below its caption, beside its tabs, and no more of it than the
    /// containers around it and the form show. Its four numbers are 0 where they show none of it. <see langword="null"/> for the others, for the form,
    /// whose <see cref="Bounds"/> are that part, and where it is not known.
    /// </summary>
    public DesignerBounds? Client { get; init; }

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
    /// Whether it is a panel, with or without a name: a click where it has no control is a click on what holds it.
    /// </summary>
    public bool IsPanel { get; init; }

    /// <summary>
    /// For a container, whether it decides the place of every control in it, as a StackPanel and a WrapPanel do: nothing in it is lined up on a grid.
    /// <see langword="false"/> for one that has a place where the user lets a control go, such as a cell or the middle of a DockPanel.
    /// </summary>
    public bool PlacesControls { get; init; }

    /// <summary>
    /// For the form or a container that has rows and columns, its cells in the picture, one row after the other: a control in one is lined up from the cell's
    /// corner, and not the container's. None for any other control, and for one that has pages: the panel that is the own area of a page has the page's cells.
    /// </summary>
    /// <remarks>
    /// An empty cell or panel is drawn larger than it is when the form runs, where it would be too small to take the mouse. The rectangles are as drawn, here
    /// and in <see cref="Bounds"/>, <see cref="Client"/> and <see cref="DesignerDropSlot.Zone"/>.
    /// </remarks>
    public IReadOnlyList<DesignerBounds> Cells { get; init; } = [];

    /// <summary>
    /// The cell it is in, from 0 in the <see cref="Cells"/> of the control or the form that directly holds it; <see langword="null"/> outside a cell.
    /// </summary>
    public int? Cell { get; init; }

    /// <summary>
    /// Whether the user can move it to any place, with a <see cref="DesignerActionKind.Place"/>.
    /// </summary>
    public bool CanMove { get; init; }

    /// <summary>
    /// Whether its container decides its place, as a StackPanel does, and as a control's own <c>Dock</c> does. <see cref="CanMove"/> is then
    /// <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// The user can still drag it to one of the slots <c>rdcore/designer/drop</c> answers. An arrow key is a <see cref="DesignerActionKind.Step"/>, and the
    /// client does not offer to bring it to the front or send it to the back.
    /// </remarks>
    public bool IsPlaced { get; init; }

    /// <summary>
    /// Whether the user can change its size.
    /// </summary>
    public bool CanResize { get; init; }

    /// <summary>
    /// The sides the user can drag to change its size, where <see cref="CanResize"/> is <see langword="true"/>: one for a docked control, whose other sides
    /// its container decides. None when every side and every corner can be dragged.
    /// </summary>
    public IReadOnlyList<DesignerSide> Handles { get; init; } = [];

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
    /// Where the tab of each of its <see cref="Pages"/> is in the picture, in the same order. The four numbers of a tab the picture does not show are 0. None
    /// for a control without pages, and where it is not known.
    /// </summary>
    /// <remarks>
    /// A client shows the page of a tab the user clicks by asking for the picture again (<see cref="DesignerShowParams.Pages"/>). A TabStrip has none: its
    /// tabs change nothing in the form.
    /// </remarks>
    public IReadOnlyList<DesignerBounds> Tabs { get; init; } = [];

    /// <summary>
    /// The page the picture shows, from 0; <see langword="null"/> for a control without pages.
    /// </summary>
    public int? SelectedPage { get; init; }

    /// <summary>
    /// Why a box with its name stands for it in the picture; <see langword="null"/> when the control itself is drawn.
    /// </summary>
    public string? StandIn { get; init; }

    /// <summary>
    /// Its place in the tab order, the number the form runs with, which is not always the number the document writes: a tie or a gap is settled.
    /// <see langword="null"/> where its class has none.
    /// </summary>
    public int? TabIndex { get; init; }

    /// <summary>
    /// Whether the Tab key stops at it: a designer that shows the tab order shows <see cref="TabIndex"/> beside each control that does.
    /// </summary>
    public bool IsTabStop { get; init; }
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

    /// <summary>
    /// The version of the designer the client was made for (<see cref="DesignerServerCapability.Version"/>); 0, which a client made for a version before
    /// <see cref="DesignerServerCapability.Format"/> sends by leaving it out.
    /// </summary>
    /// <remarks>
    /// The language server answers with the editors of that version only. It sends <see cref="DesignerEditor.Text"/> in place of a later one whose value can
    /// be typed, as <see cref="DesignerEditor.Sides"/> and <see cref="DesignerEditor.Picture"/>, and <see cref="DesignerEditor.None"/> in place of any other,
    /// for the columns of a <see cref="DesignerEditor.Items"/> too.
    /// </remarks>
    public int DesignerVersion { get; init; }

    /// <summary>
    /// Whether the user looks at the form in a dark theme, as <see cref="DesignerShowParams.IsDark"/> has it: it decides the
    /// <see cref="DesignerChoice.Color"/> of a system color.
    /// </summary>
    public bool IsDark { get; init; }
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
/// Written by name on the wire (<c>"yesNo"</c>), unlike most enumerations of the protocol. A name that is not one of these is read as <see cref="None"/>,
/// so that a client can list every property a later language server sends, and shows the value only of one it cannot edit.
/// </remarks>
[JsonConverter(typeof(DesignerEditorJsonConverter))]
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

    /// <summary>
    /// Four switches, one for each side a control can hold on to, as <c>Anchor</c> has them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The property's choices (<see cref="DesignerProperty.Choices"/>) are the four sides: <c>Left</c>, <c>Top</c>, <c>Right</c> and <c>Bottom</c>. The value
    /// is those that are on, in that order, with a comma and a space between them (<c>Left, Top</c>), or <c>None</c> when all are off.
    /// </para>
    /// <para>
    /// When the controls that are selected differ, the value is <see langword="null"/> and the switches show neither on nor off. The first one the user
    /// turns on sets the property of every control to that side alone.
    /// </para>
    /// </remarks>
    [JsonStringEnumMemberName("sides")]
    Sides = 7,

    /// <summary>
    /// The path of a picture file, which the user types or chooses in a dialog (<see cref="DesignerProperty.PictureFiles"/>).
    /// </summary>
    /// <remarks>
    /// The value is the path from the project's folder, with <c>/</c> between its parts: <c>assets/app.ico</c>. It is empty where there is no picture, and
    /// where the document holds the picture itself, which <see cref="DesignerProperty.Display"/> then says.
    /// </remarks>
    [JsonStringEnumMemberName("picture")]
    Picture = 8,

    /// <summary>
    /// A collection, such as the items of a list, which the user changes in a dialog with a row for each item (<see cref="DesignerProperty.Items"/>).
    /// </summary>
    /// <remarks>
    /// The value is empty, and <see cref="DesignerProperty.Display"/> says how many items there are. When the controls that are selected have different
    /// items, the value is <see langword="null"/> and the property cannot be changed.
    /// </remarks>
    [JsonStringEnumMemberName("items")]
    Items = 9,
}

/// <summary>
/// A side of a control.
/// </summary>
/// <remarks>
/// Written by name on the wire (<c>"left"</c>), unlike most enumerations of the protocol. A name that is not one of these is read as <see cref="Unknown"/>.
/// </remarks>
[JsonConverter(typeof(DesignerSideJsonConverter))]
public enum DesignerSide
{
    /// <summary>
    /// No side, or one this version does not have.
    /// </summary>
    [JsonStringEnumMemberName("unknown")]
    Unknown = 0,

    /// <summary>
    /// The left side.
    /// </summary>
    [JsonStringEnumMemberName("left")]
    Left = 1,

    /// <summary>
    /// The top side.
    /// </summary>
    [JsonStringEnumMemberName("top")]
    Top = 2,

    /// <summary>
    /// The right side.
    /// </summary>
    [JsonStringEnumMemberName("right")]
    Right = 3,

    /// <summary>
    /// The bottom side.
    /// </summary>
    [JsonStringEnumMemberName("bottom")]
    Bottom = 4,
}

/// <summary>
/// Reads and writes an enumeration by name, and reads a name or a number this version does not have as one value of it, so that the rest of the message is read.
/// </summary>
/// <typeparam name="TEnum">The enumeration.</typeparam>
/// <param name="unknown">The value that is read for a name or a number this version does not have.</param>
internal abstract class LenientEnumJsonConverter<TEnum>(TEnum unknown) : JsonConverter<TEnum> where TEnum : struct, Enum
{
    private static readonly JsonConverter<TEnum> ByName =
        (JsonConverter<TEnum>)new JsonStringEnumConverter<TEnum>().CreateConverter(typeof(TEnum), JsonSerializerOptions.Default);

    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            var value = ByName.Read(ref reader, typeToConvert, options);
            return Enum.IsDefined(value) ? value : unknown;
        }
        catch (JsonException) when (reader.TokenType is JsonTokenType.String)
        {
            return unknown;
        }
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) => ByName.Write(writer, value, options);
}

/// <summary>
/// Reads an editor this version does not have as <see cref="DesignerEditor.None"/>.
/// </summary>
internal sealed class DesignerEditorJsonConverter() : LenientEnumJsonConverter<DesignerEditor>(DesignerEditor.None);

/// <summary>
/// Reads an action this version does not have as <see cref="DesignerActionKind.Unknown"/>.
/// </summary>
internal sealed class DesignerActionKindJsonConverter() : LenientEnumJsonConverter<DesignerActionKind>(DesignerActionKind.Unknown);

/// <summary>
/// Reads a side this version does not have as <see cref="DesignerSide.Unknown"/>.
/// </summary>
internal sealed class DesignerSideJsonConverter() : LenientEnumJsonConverter<DesignerSide>(DesignerSide.Unknown);

/// <summary>
/// Reads an arrangement this version does not have as <see cref="DesignerArrangement.Unknown"/>.
/// </summary>
internal sealed class DesignerArrangementJsonConverter() : LenientEnumJsonConverter<DesignerArrangement>(DesignerArrangement.Unknown);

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
    /// <remarks>
    /// A value that starts with a brace is here without the <c>{}</c> the document writes before it: <c>{draft}</c> for <c>{}{draft}</c>.
    /// </remarks>
    public string? Value { get; init; }

    /// <summary>
    /// The text to show for the value, in the language of the user interface, as <c>MS Sans Serif, 8.25 pt, bold</c> for a font;
    /// <see langword="null"/> where <see cref="Value"/> reads well as it is, or is <see langword="null"/>.
    /// </summary>
    public string? Display { get; init; }

    /// <summary>
    /// Whether none of the controls that are selected sets the property: the value is the class's default, or is inherited
    /// (<see cref="IsInherited"/>). A property that is set to a value equal to either is not at its default, and a list offers to reset it.
    /// </summary>
    public bool IsDefault { get; init; }

    /// <summary>
    /// Whether the value comes from what holds the control, such as the form's font, for each of the controls that are selected. <see cref="IsDefault"/> is
    /// <see langword="true"/> too. A font is inherited where the control sets no part of it.
    /// </summary>
    public bool IsInherited { get; init; }

    /// <summary>
    /// What the property is edited with.
    /// </summary>
    public DesignerEditor Editor { get; init; }

    /// <summary>
    /// The values to choose from: every value of a <see cref="DesignerEditor.Choice"/> and of a <see cref="DesignerEditor.YesNo"/>, the colors that have a
    /// name for a <see cref="DesignerEditor.Color"/>, which takes others too, and the four sides of a <see cref="DesignerEditor.Sides"/>. None for any other
    /// editor.
    /// </summary>
    public IReadOnlyList<DesignerChoice> Choices { get; init; } = [];

    /// <summary>
    /// Whether the property cannot be changed here.
    /// </summary>
    public bool IsReadOnly { get; init; }

    /// <summary>
    /// The font, for a <see cref="DesignerEditor.Font"/>; <see langword="null"/> when the controls that are selected differ, and for any other editor.
    /// </summary>
    public DesignerFont? Font { get; init; }

    /// <summary>
    /// For a <see cref="DesignerEditor.Picture"/>, the files the user can choose, also when the controls that are selected differ. <see langword="null"/>
    /// for any other editor, and for a form that is in no project: the client then offers no file to choose.
    /// </summary>
    public DesignerPictureFiles? PictureFiles { get; init; }

    /// <summary>
    /// For a <see cref="DesignerEditor.Items"/>, the items; <see langword="null"/> when the controls that are selected differ, and for any other editor.
    /// </summary>
    public DesignerItems? Items { get; init; }
}

/// <summary>
/// The items of a property that is a collection (<see cref="DesignerProperty.Items"/>), as the table that a dialog shows: a row for each item, and a column
/// for each value an item can have.
/// </summary>
public sealed record class DesignerItems
{
    /// <summary>
    /// The columns, in the order a dialog shows them. Each is what a property list has for one property: the name, the description, the editor and what the
    /// editor needs. Its <see cref="DesignerProperty.Value"/> is the one an item has where it is given none.
    /// </summary>
    /// <remarks>
    /// A client that has no field for the editor of one of the columns that can be changed shows the value of the property only, and no dialog.
    /// </remarks>
    public IReadOnlyList<DesignerProperty> Columns { get; init; } = [];

    /// <summary>
    /// The items, in their order.
    /// </summary>
    public IReadOnlyList<DesignerItem> Rows { get; init; } = [];

    /// <summary>
    /// The highest <see cref="DesignerItem.Level"/> an item can have: 0 where no item is under another. A client that has no way to change the level of an
    /// item shows the value of the property only when it is more.
    /// </summary>
    public int MaxLevel { get; init; }

    /// <summary>
    /// What the dialog says above the items, in the language of the user interface, as that the list is sorted when the form runs;
    /// <see langword="null"/> for nothing.
    /// </summary>
    public string? Note { get; init; }
}

/// <summary>
/// An item of a collection, as a property has it (<see cref="DesignerItems.Rows"/>) and as an action sets it (<see cref="DesignerAction.Items"/>).
/// </summary>
public sealed record class DesignerItem
{
    /// <summary>
    /// The number of the item's row in <see cref="DesignerItems.Rows"/>, from 0, whatever its level; <see langword="null"/> for one that the user adds.
    /// </summary>
    /// <remarks>
    /// The client sends it back with the item, wherever the item goes, and the language server keeps what the document says of the item and no column shows.
    /// An action has a number once at most.
    /// The number is good for the items that were answered: a client whose text changed since then asks for the property again, and sends the action only when
    /// the items are the same.
    /// </remarks>
    public int? From { get; init; }

    /// <summary>
    /// How deep the item is: 0 for one that is under no other, and one more than the item it is under, which is the nearest one before it of a lower level.
    /// </summary>
    public int Level { get; init; }

    /// <summary>
    /// The values of the item by the name of their column, each as <see cref="DesignerProperty.Value"/> has it; <see langword="null"/> for a value that the
    /// item is not given, which is not the same as an empty one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An answer has every column. In an action, a column that is left out, or that has the value that was answered, stays as the document has it, and an
    /// item that the user adds is not given the value of a column that is left out.
    /// </para>
    /// <para>
    /// A value that the user clears is sent as <see langword="null"/>. An empty one is sent only where it was answered.
    /// </para>
    /// <para>
    /// For a <see cref="DesignerEditor.Picture"/>, an empty value is a picture that the document itself holds.
    /// </para>
    /// <para>
    /// A <c>Name</c> column that is read-only holds names that code can use. The user types one for an item they add, and an action has it; an item that was
    /// answered gets a new name by a <see cref="DesignerRenameParams"/> request, as a control does.
    /// </para>
    /// </remarks>
    public IReadOnlyDictionary<string, string?> Values { get; init; } = new Dictionary<string, string?>();
}

/// <summary>
/// The files that can be the picture of a property, and where they go in the project (<see cref="DesignerProperty.PictureFiles"/>).
/// </summary>
/// <remarks>
/// The client sets the property to the path of the file the user chose, from <see cref="ProjectFolder"/>. It copies a file from outside that folder to
/// <see cref="CopyFolder"/> first, under a name no file there has, and deletes its copy when the language server refuses the change.
/// </remarks>
public sealed record class DesignerPictureFiles
{
    /// <summary>
    /// The address of the project's folder, which the path of a picture starts from.
    /// </summary>
    public Uri? ProjectFolder { get; init; }

    /// <summary>
    /// The address of the folder, in the project's, that a file from outside the project is copied to. The client creates it when it does not exist.
    /// </summary>
    public Uri? CopyFolder { get; init; }

    /// <summary>
    /// The extensions of the files the property takes, without a dot: <c>ico</c> and <c>cur</c> for an icon.
    /// </summary>
    public IReadOnlyList<string> Extensions { get; init; } = [];
}

/// <summary>
/// A font, as a property has it (<see cref="DesignerProperty.Font"/>) and as an action sets it (<see cref="DesignerAction.Font"/>): the whole of it.
/// </summary>
public sealed record class DesignerFont
{
    /// <summary>
    /// The name of the font: <c>Arial</c>.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The size, in points.
    /// </summary>
    public double Size { get; init; }

    /// <summary>
    /// The weight: 400 is normal and 700 is bold.
    /// </summary>
    public int Weight { get; init; } = 400;

    /// <summary>
    /// Whether the font is bold, which a <see cref="Weight"/> of 700 or more is. The language server reads <see cref="Weight"/> of a font it is sent: a
    /// client that turns bold on or off sends the weight that agrees, 700 or 400.
    /// </summary>
    public bool IsBold { get; init; }

    /// <summary>
    /// Whether the font is italic.
    /// </summary>
    public bool IsItalic { get; init; }

    /// <summary>
    /// Whether the text is underlined.
    /// </summary>
    public bool IsUnderline { get; init; }

    /// <summary>
    /// Whether the text is struck through.
    /// </summary>
    public bool IsStrikethrough { get; init; }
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

    /// <summary>
    /// For a color, what a list shows beside its label, written <c>#RRGGBB</c>; <see langword="null"/> for any other value.
    /// </summary>
    /// <remarks>
    /// The system colors are those of the light theme or of the dark one, as the request says (<see cref="DesignerPropertiesParams.IsDark"/>). A value of
    /// the property (<see cref="DesignerProperty.Value"/>) that is one of its choices has the color of that choice.
    /// </remarks>
    public string? Color { get; init; }
}

/// <summary>
/// Request <c>rdcore/designer/toolbox</c> (<see cref="RDCorePlatformProtocol.DesignerToolbox"/>): asks the language server for the controls that can be added
/// to a form, answered a <see cref="DesignerToolboxResult"/>.
/// </summary>
public record class DesignerToolboxParams
{
    /// <summary>
    /// The address of the <c>.xaml</c> document of the form the controls are for, whose project can have classes of controls of its own;
    /// <see langword="null"/>, which a client that does not know the member sends by leaving it out, for the classes that every form can have.
    /// </summary>
    /// <remarks>
    /// The classes are those of one project at the time of the request: a client that sends the address asks for each form it shows.
    /// </remarks>
    public Uri? Uri { get; init; }

    /// <summary>
    /// The version of the designer the client was made for (<see cref="DesignerServerCapability.Version"/>); 0, which a client made for a version before
    /// <see cref="DesignerServerCapability.Layout"/> sends by leaving it out.
    /// </summary>
    /// <remarks>
    /// The language server leaves the panels out of its answer to a client of a version before <see cref="DesignerServerCapability.Layout"/>: a panel is
    /// added without a name, and that client could neither show it nor delete it.
    /// </remarks>
    public int DesignerVersion { get; init; }
}

/// <summary>
/// The controls that can be added to a form, which the language server answers a <see cref="DesignerToolboxParams"/> with.
/// </summary>
public sealed record class DesignerToolboxResult
{
    /// <summary>
    /// The classes, in the order a toolbox shows them.
    /// </summary>
    public IReadOnlyList<DesignerClass> Classes { get; init; } = [];

    /// <summary>
    /// The version of the designer the language server serves, the same as <see cref="DesignerServerCapability.Version"/>, for a client that does not see the
    /// <c>initialize</c> result; 0 from a language server of a version before <see cref="DesignerServerCapability.Format"/>.
    /// </summary>
    public int DesignerVersion { get; init; }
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

    /// <summary>
    /// The icon a toolbox shows beside <see cref="Label"/>: SVG path data in a box of 16 by 16, or empty for no icon.
    /// </summary>
    /// <remarks>
    /// The text is the value of the <c>d</c> attribute of an SVG <c>path</c> element, without markup. A client fills it by the nonzero rule, in
    /// the color of its own theme, and keeps the box's size and proportions. A server that sends no icons leaves this empty.
    /// </remarks>
    public string Icon { get; init; } = string.Empty;
}

/// <summary>
/// What a <see cref="DesignerAction"/> does.
/// </summary>
/// <remarks>
/// Written by name on the wire (<c>"place"</c>), unlike most enumerations of the protocol.
/// </remarks>
[JsonConverter(typeof(DesignerActionKindJsonConverter))]
public enum DesignerActionKind
{
    /// <summary>
    /// An action this version does not have. A language server refuses it (<see cref="DesignerEditResult.Problem"/>), and no client sends it.
    /// </summary>
    [JsonStringEnumMemberName("unknown")]
    Unknown = -1,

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

    /// <summary>
    /// Brings controls to the front, or sends them to the back (<see cref="DesignerAction.ToFront"/>), each among the controls of its own container. Several
    /// controls of one container keep their order among themselves.
    /// </summary>
    /// <remarks>
    /// A client sends it to a language server of version <see cref="DesignerServerCapability.Format"/> or later.
    /// </remarks>
    [JsonStringEnumMemberName("order")]
    Order = 4,

    /// <summary>
    /// Brings the document to the current format, as <see cref="DesignerShowResult.Upgrade"/> offers. It reads no other member of the action.
    /// </summary>
    /// <remarks>
    /// The edits are of the form's document only, and the client applies them as one change, which one Undo takes back.
    /// </remarks>
    [JsonStringEnumMemberName("upgrade")]
    Upgrade = 5,

    /// <summary>
    /// Moves controls to a slot of a container (<see cref="DesignerAction.Slot"/>), which <c>rdcore/designer/drop</c> answered for the same text and the same
    /// controls.
    /// </summary>
    /// <remarks>
    /// A client sends it, and each of the later kinds, to a language server of version <see cref="DesignerServerCapability.Layout"/> or later.
    /// </remarks>
    [JsonStringEnumMemberName("move")]
    Move = 6,

    /// <summary>
    /// Moves controls that their container places (<see cref="DesignerControl.IsPlaced"/>) to the next place in a direction
    /// (<see cref="DesignerAction.Direction"/>), as an arrow key does.
    /// </summary>
    [JsonStringEnumMemberName("step")]
    Step = 7,

    /// <summary>
    /// Aligns controls, gives them the same size, or spaces them evenly (<see cref="DesignerAction.Arrangement"/>). The last of
    /// <see cref="DesignerAction.Controls"/> is the one the others follow.
    /// </summary>
    /// <remarks>
    /// Only the controls that are directly in the same container as the last one are aligned or spaced; the size of every control is changed. A control
    /// that cannot follow stays as it is, and the action is refused when none can. <see cref="DesignerEditResult.Select"/> has the controls in the order they
    /// were sent.
    /// </remarks>
    [JsonStringEnumMemberName("arrange")]
    Arrange = 8,

    /// <summary>
    /// Adds the controls of a text (<see cref="DesignerAction.Elements"/>), such as one <c>rdcore/designer/copy</c> answered, whichever form it is of.
    /// </summary>
    /// <remarks>
    /// A control whose name the form already has gets a new name, and none becomes an element of a control array.
    /// <see cref="DesignerEditResult.Select"/> has the controls that were added. A text that is not of controls the container can hold is refused, and
    /// nothing is added.
    /// </remarks>
    [JsonStringEnumMemberName("paste")]
    Paste = 9,
}

/// <summary>
/// How a <see cref="DesignerActionKind.Arrange"/> places or sizes controls: each value but the last two follows one control, the last one of the action.
/// </summary>
/// <remarks>
/// Written by name on the wire (<c>"lefts"</c>), unlike most enumerations of the protocol. A name that is not one of these is read as <see cref="Unknown"/>.
/// </remarks>
[JsonConverter(typeof(DesignerArrangementJsonConverter))]
public enum DesignerArrangement
{
    /// <summary>
    /// None, or one this version does not have. A language server refuses it (<see cref="DesignerEditResult.Problem"/>).
    /// </summary>
    [JsonStringEnumMemberName("unknown")]
    Unknown = 0,

    /// <summary>
    /// Aligns the left edges.
    /// </summary>
    [JsonStringEnumMemberName("lefts")]
    Lefts = 1,

    /// <summary>
    /// Aligns the centers, one above the other.
    /// </summary>
    [JsonStringEnumMemberName("centers")]
    Centers = 2,

    /// <summary>
    /// Aligns the right edges.
    /// </summary>
    [JsonStringEnumMemberName("rights")]
    Rights = 3,

    /// <summary>
    /// Aligns the top edges.
    /// </summary>
    [JsonStringEnumMemberName("tops")]
    Tops = 4,

    /// <summary>
    /// Aligns the middles, side by side.
    /// </summary>
    [JsonStringEnumMemberName("middles")]
    Middles = 5,

    /// <summary>
    /// Aligns the bottom edges.
    /// </summary>
    [JsonStringEnumMemberName("bottoms")]
    Bottoms = 6,

    /// <summary>
    /// Gives the controls the same width.
    /// </summary>
    [JsonStringEnumMemberName("widths")]
    Widths = 7,

    /// <summary>
    /// Gives the controls the same height.
    /// </summary>
    [JsonStringEnumMemberName("heights")]
    Heights = 8,

    /// <summary>
    /// Gives the controls the same width and the same height.
    /// </summary>
    [JsonStringEnumMemberName("sizes")]
    Sizes = 9,

    /// <summary>
    /// Makes the gaps between the controls equal from left to right. The two at the ends stay, so it takes three controls.
    /// </summary>
    [JsonStringEnumMemberName("spaceAcross")]
    SpaceAcross = 10,

    /// <summary>
    /// Makes the gaps between the controls equal from top to bottom. The two at the ends stay, so it takes three controls.
    /// </summary>
    [JsonStringEnumMemberName("spaceDown")]
    SpaceDown = 11,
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
    /// For <see cref="DesignerActionKind.Add"/> and <see cref="DesignerActionKind.Paste"/>, the control to add in; for <see cref="DesignerActionKind.Move"/>,
    /// the control to move to; <see langword="null"/> for the form.
    /// </summary>
    public DesignerControlName? Container { get; init; }

    /// <summary>
    /// The page of <see cref="Container"/>, from 0; <see langword="null"/> for a container without pages.
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Move"/>, the slot of the container the controls go to (<see cref="DesignerDropSlot.Slot"/>). For
    /// <see cref="DesignerActionKind.Add"/>, the slot the control goes to; <see langword="null"/> to add it after the others. A
    /// <see cref="DesignerActionKind.Move"/> has one also when the slot is free, and is refused without one.
    /// </summary>
    /// <remarks>
    /// A slot is good for the text <c>rdcore/designer/drop</c> was sent, and no other: the client sends the action for that text, or not at all.
    /// </remarks>
    public int? Slot { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the left edge of the control in the picture. For <see cref="DesignerActionKind.Move"/> to a free slot
    /// (<see cref="DesignerDropSlot.IsFree"/>), the left edge of the box around all the controls, which keep their distances.
    /// </summary>
    public double Left { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Add"/>, the top edge of the control in the picture. For <see cref="DesignerActionKind.Move"/> to a free slot, the top
    /// edge of the box around all the controls.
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
    /// for the form itself; for <see cref="DesignerActionKind.Order"/>, the controls to bring to the front or send to the back; for
    /// <see cref="DesignerActionKind.Move"/> and <see cref="DesignerActionKind.Step"/>, the controls to move; for <see cref="DesignerActionKind.Arrange"/>,
    /// the controls to arrange, the one the others follow last.
    /// </summary>
    public IReadOnlyList<DesignerControlName> Controls { get; init; } = [];

    /// <summary>
    /// For <see cref="DesignerActionKind.Order"/>, <see langword="true"/> to bring the controls to the front and <see langword="false"/> to send them to the
    /// back.
    /// </summary>
    public bool ToFront { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Set"/>, the name of the property.
    /// </summary>
    public string? Property { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Set"/>, the value, as the document writes it; <see langword="null"/> to go back to the inherited value or the class's
    /// default, and for a property that is a font or a collection, which is set by <see cref="Font"/> or <see cref="Items"/>.
    /// </summary>
    /// <remarks>
    /// A value that starts with a brace is sent as it is: the language server writes the <c>{}</c> the document needs before it.
    /// </remarks>
    public string? Value { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Set"/> of a property that is a font, the whole font; the language server writes in the document only what it needs
    /// of it. <see langword="null"/>, with <see cref="Value"/> <see langword="null"/> too, to go back to the inherited font or the default.
    /// </summary>
    public DesignerFont? Font { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Set"/> of a property that is a collection, all of its items in their new order, none to remove them all: an item of
    /// the document that is not among them is removed. <see langword="null"/>, with <see cref="Value"/> <see langword="null"/> too, to go back to the default.
    /// </summary>
    /// <remarks>
    /// The items are set as one change, or refused as one (<see cref="DesignerEditResult.Problem"/>), as when two have the same name: a client keeps its dialog
    /// open until the answer. The language server names an item that needs a name and is given none.
    /// </remarks>
    public IReadOnlyList<DesignerItem>? Items { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Step"/>, the side the controls move towards.
    /// </summary>
    public DesignerSide Direction { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Arrange"/>, how the controls are arranged.
    /// </summary>
    public DesignerArrangement Arrangement { get; init; }

    /// <summary>
    /// For <see cref="DesignerActionKind.Paste"/>, the text the controls are in, as the clipboard has it (<see cref="DesignerCopyResult.Elements"/>).
    /// </summary>
    public string? Elements { get; init; }
}

/// <summary>
/// The new place of a control, in the picture.
/// </summary>
public sealed record class DesignerMove
{
    /// <summary>
    /// The control; <see langword="null"/> for the form itself, whose width and height count only, and in a <see cref="DesignerDropSlot.Place"/> for the control
    /// that is added, which has no name yet.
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
/// Request <c>rdcore/designer/drop</c> (<see cref="RDCorePlatformProtocol.DesignerDrop"/>): asks the language server where controls can go in a container,
/// answered a <see cref="DesignerDropResult"/>.
/// </summary>
/// <remarks>
/// <para>
/// A client asks when the user drags controls, or a class of the toolbox, into a container, and keeps the answer until the text changes, which cancels
/// the drag. It shows the place under the mouse, and sends the slot with a <see cref="DesignerActionKind.Move"/> or a
/// <see cref="DesignerActionKind.Add"/> when the user lets go.
/// </para>
/// <para>
/// The scale and the theme are those of <see cref="DesignerDropResult.Backdrop"/>. The request does not replace a <c>rdcore/designer/show</c> for the same
/// document.
/// </para>
/// </remarks>
public record class DesignerDropParams : DesignerShowParams
{
    /// <summary>
    /// The container; <see langword="null"/> for the form.
    /// </summary>
    public DesignerControlName? Container { get; init; }

    /// <summary>
    /// The page of the container, from 0; <see langword="null"/> for a container without pages.
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// The controls that are dragged; none when one is added (<see cref="ClassName"/>).
    /// </summary>
    public IReadOnlyList<DesignerControlName> Controls { get; init; } = [];

    /// <summary>
    /// The class of the control that is added (<see cref="DesignerClass.ClassName"/>); <see langword="null"/> when <see cref="Controls"/> are dragged.
    /// </summary>
    public string? ClassName { get; init; }
}

/// <summary>
/// Where controls can go in a container.
/// </summary>
public sealed record class DesignerDropResult
{
    /// <summary>
    /// The slots. The first one whose <see cref="DesignerDropSlot.Zone"/> has the mouse in it is the one the user means.
    /// </summary>
    public IReadOnlyList<DesignerDropSlot> Slots { get; init; } = [];

    /// <summary>
    /// The picture of the container without the controls in it, over which a client slides them to their new places; <see langword="null"/> when there is none,
    /// and the client outlines the new places.
    /// </summary>
    /// <remarks>
    /// It covers the container's <see cref="DesignerControl.Client"/>, or the form's <see cref="DesignerControl.Bounds"/>, and its top left corner is the
    /// corner of that rectangle.
    /// </remarks>
    public DesignerPicture? Backdrop { get; init; }

    /// <summary>
    /// Why the controls cannot go in the container, in the language of the user interface; <see langword="null"/> when they can.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// A place in a container where controls can go: between two controls of a panel, in a cell, at an edge, or anywhere in an area.
/// </summary>
public sealed record class DesignerDropSlot
{
    /// <summary>
    /// The number of the slot, which an action sends (<see cref="DesignerAction.Slot"/>). Two entries of <see cref="DesignerDropResult.Slots"/> have the same
    /// one where two zones mean one place, as the end of a line of a WrapPanel and the start of the next.
    /// </summary>
    /// <remarks>
    /// It is good for the text, and the controls or the class, that were sent.
    /// </remarks>
    public int Slot { get; init; }

    /// <summary>
    /// The part of the picture where the mouse means this slot.
    /// </summary>
    /// <remarks>
    /// Together, the zones cover all of the container that the picture shows (<see cref="DesignerControl.Client"/>, or the form's
    /// <see cref="DesignerControl.Bounds"/>), so that the mouse means a slot wherever it is in it.
    /// </remarks>
    public DesignerBounds Zone { get; init; } = new();

    /// <summary>
    /// Whether the controls go where the user lets them go in the zone, as on a form or in a cell, and not to a place the container decides.
    /// </summary>
    public bool IsFree { get; init; }

    /// <summary>
    /// For a free slot, where a control at <c>Left</c> 0 and <c>Top</c> 0 in it is in the picture; <see langword="null"/> for any other.
    /// </summary>
    public DesignerPoint? Origin { get; init; }

    /// <summary>
    /// Where the controls land in the picture, in the order of the request, or where the control that is added does.
    /// </summary>
    /// <remarks>
    /// For a free slot, they are where they are now, each with the size it has once it is let go there: a control that leaves a panel does not keep a
    /// size that the panel gave it. None for a control that is added, which has its class's size.
    /// </remarks>
    public IReadOnlyList<DesignerMove> Place { get; init; } = [];

    /// <summary>
    /// Where the other controls of the container go to make room. None for a free slot, where none moves, and in a container of too many controls, for which a
    /// client shows <see cref="Place"/> only.
    /// </summary>
    public IReadOnlyList<DesignerMove> Moves { get; init; } = [];
}

/// <summary>
/// Request <c>rdcore/designer/copy</c> (<see cref="RDCorePlatformProtocol.DesignerCopy"/>): asks the language server for the text that copies controls,
/// answered a <see cref="DesignerCopyResult"/>.
/// </summary>
/// <remarks>
/// The client puts the text on the clipboard. A cut is a copy, then a <see cref="DesignerActionKind.Delete"/>.
/// </remarks>
public record class DesignerCopyParams
{
    /// <inheritdoc cref="DesignerShowParams.Uri"/>
    public Uri? Uri { get; init; }

    /// <inheritdoc cref="DesignerShowParams.Text"/>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The controls. One that is in another of them is copied once, with it.
    /// </summary>
    public IReadOnlyList<DesignerControlName> Controls { get; init; } = [];
}

/// <summary>
/// The text that copies controls.
/// </summary>
public sealed record class DesignerCopyResult
{
    /// <summary>
    /// The elements of the controls, with all that is in them, in the order the document writes them. Each says the namespace of the document, which is the
    /// format a <see cref="DesignerActionKind.Paste"/> reads it in. Empty when there is a <see cref="Problem"/>.
    /// </summary>
    public string Elements { get; init; } = string.Empty;

    /// <summary>
    /// Why the controls cannot be copied, in the language of the user interface; <see langword="null"/> when they can.
    /// </summary>
    public string? Problem { get; init; }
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
/// <remarks>
/// The procedure is the one the program would call for the control's event, its name matched without regard to case. The module is read as the editor has it,
/// with the changes that are not saved. A procedure that is added is <c>Private</c>, after the last procedure of the module, with the parameters the library
/// declares for the event; that of an element of a control array has <c>Index As Integer</c> first, and that of the form is named <c>Form_</c> and the event.
/// </remarks>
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
    /// The version of the module that <see cref="Position"/> and <see cref="Edit"/> are of, as the client said it last; <see langword="null"/> for a module
    /// the client has not opened, when there is no answer, and from a language server that does not say it.
    /// </summary>
    /// <remarks>
    /// The client does not send the module's text with the request. One whose module has another version by the time of the answer does not apply the edit,
    /// and asks again. The same number is in <see cref="DesignerDocumentVersion.Version"/> for a rename.
    /// </remarks>
    public int? Version { get; init; }

    /// <summary>
    /// Where the caret goes in the module: the first line of the procedure's body, after its indent. When <see cref="Edit"/> is not
    /// <see langword="null"/>, it is the place once the edit is applied. <see langword="null"/> when there is no answer.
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

/// <summary>
/// Request <c>rdcore/designer/events</c> (<see cref="RDCorePlatformProtocol.DesignerEvents"/>): asks the language server for the events of a form or of a
/// control of it, answered a <see cref="DesignerEventsResult"/>.
/// </summary>
public record class DesignerEventsParams
{
    /// <inheritdoc cref="DesignerShowParams.Uri"/>
    public Uri? Uri { get; init; }

    /// <inheritdoc cref="DesignerShowParams.Text"/>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The control; <see langword="null"/> for the form itself.
    /// </summary>
    public DesignerControlName? Control { get; init; }
}

/// <summary>
/// The events of a form or of a control.
/// </summary>
public sealed record class DesignerEventsResult
{
    /// <summary>
    /// The events, by name.
    /// </summary>
    public IReadOnlyList<DesignerEvent> Events { get; init; } = [];

    /// <summary>
    /// Why there are none, in the language of the user interface; <see langword="null"/> when there are.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// One event of a form or of a control.
/// </summary>
public sealed record class DesignerEvent
{
    /// <summary>
    /// The name of the event: <c>Click</c>.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// When the event is raised, in the language of the user interface or in English; empty where there is no description.
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Whether it is the default event of the class, which <c>rdcore/designer/handler</c> takes when it is sent none.
    /// </summary>
    public bool IsDefault { get; init; }

    /// <summary>
    /// Whether the module has the procedure that handles it: <see langword="true"/> exactly where <c>rdcore/designer/handler</c> answers with no edit.
    /// </summary>
    public bool IsHandled { get; init; }
}

/// <summary>
/// Request <c>rdcore/designer/rename</c> (<see cref="RDCorePlatformProtocol.DesignerRename"/>): asks the language server for the edit that renames a form
/// or a control of it, answered a <see cref="DesignerRenameResult"/>. The client applies it.
/// </summary>
/// <remarks>
/// It is the platform's own rename, with its refusals: the handlers, the uses in code and the <c>.xaml</c> document are renamed, and every element of a
/// control array. Renaming the form renames its files, which is refused for a client that cannot rename files.
/// Before it answers, the language server asks the user about a use that can only be found by name, as <c>o.Text1</c> where <c>o</c> is an
/// <c>Object</c>.
/// </remarks>
public record class DesignerRenameParams
{
    /// <inheritdoc cref="DesignerShowParams.Uri"/>
    public Uri? Uri { get; init; }

    /// <summary>
    /// The whole text of the document, which can be newer than the saved file: the edits of the document are of this text.
    /// </summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The control; <see langword="null"/> for the form itself.
    /// </summary>
    public DesignerControlName? Control { get; init; }

    /// <summary>
    /// The new name.
    /// </summary>
    public string NewName { get; init; } = string.Empty;
}

/// <summary>
/// The edit that renames a form or a control of it.
/// </summary>
public sealed record class DesignerRenameResult
{
    /// <summary>
    /// The edit, which the client applies as one change; <see langword="null"/> when the rename is refused, and when the user cancels it, which leaves
    /// <see cref="Problem"/> <see langword="null"/> too.
    /// </summary>
    public DesignerRenameEdit? Edit { get; init; }

    /// <summary>
    /// The control to select once the edit is applied, under its new name; <see langword="null"/> for the form itself, and when there is no edit.
    /// </summary>
    public DesignerControlName? Select { get; init; }

    /// <summary>
    /// Why the rename is refused, in the language of the user interface; <see langword="null"/> when it is not, and when the user cancels it.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// The edit of a rename: a <strong>LSP 3.17</strong> §WorkspaceEdit that has its <c>documentChanges</c>, because a rename can rename files.
/// </summary>
/// <remarks>
/// It has no change annotations.
/// </remarks>
public sealed record class DesignerRenameEdit
{
    /// <summary>
    /// The changes, which a client makes in this order: the edits of a document whose file is renamed before them are of its new address.
    /// </summary>
    public IReadOnlyList<DesignerDocumentChange> DocumentChanges { get; init; } = [];
}

/// <summary>
/// One change of a <see cref="DesignerRenameEdit"/>: the edits of a document (<strong>LSP 3.17</strong> §TextDocumentEdit), or the rename of a file
/// (<strong>LSP 3.17</strong> §RenameFile). <see cref="Kind"/> says which.
/// </summary>
/// <remarks>
/// A member of the other kind is left out of the JSON, as LSP has it, except <see cref="Edits"/>, which a rename of a file writes empty and a reader of
/// LSP ignores.
/// </remarks>
public sealed record class DesignerDocumentChange
{
    /// <summary>
    /// The <see cref="Kind"/> of the rename of a file.
    /// </summary>
    public const string RenameKind = "rename";

    /// <summary>
    /// <see cref="RenameKind"/> for the rename of a file; <see langword="null"/> for the edits of a document.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kind { get; init; }

    /// <summary>
    /// For the edits of a document, the document; <see langword="null"/> for the rename of a file.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DesignerDocumentVersion? TextDocument { get; init; }

    /// <summary>
    /// For the edits of a document, the edits, of ranges of the document as it was before any of them; none for the rename of a file.
    /// </summary>
    public IReadOnlyList<RefactorTextEdit> Edits { get; init; } = [];

    /// <summary>
    /// For the rename of a file, the file; <see langword="null"/> for the edits of a document.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Uri? OldUri { get; init; }

    /// <summary>
    /// For the rename of a file, its new address; <see langword="null"/> for the edits of a document.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Uri? NewUri { get; init; }

    /// <summary>
    /// For the rename of a file, what to do when there is a file at the new address; <see langword="null"/> where LSP's defaults are meant.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DesignerRenameFileOptions? Options { get; init; }
}

/// <summary>
/// The document a <see cref="DesignerDocumentChange"/> edits (<strong>LSP 3.17</strong> §OptionalVersionedTextDocumentIdentifier).
/// </summary>
public sealed record class DesignerDocumentVersion
{
    /// <summary>
    /// The address of the document.
    /// </summary>
    public Uri? Uri { get; init; }

    /// <summary>
    /// The version of the document the edits are of, as the client said it last; <see langword="null"/> for a document the client has not opened,
    /// and for the form's document when the text that was sent is not the one it has open.
    /// </summary>
    public int? Version { get; init; }
}

/// <summary>
/// The options of the rename of a file (<strong>LSP 3.17</strong> §RenameFileOptions). One that is <see langword="null"/> is left out of the JSON, which
/// is not the same as <see langword="false"/> to every client.
/// </summary>
public sealed record class DesignerRenameFileOptions
{
    /// <summary>
    /// Whether to rename over a file that is at the new address.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Overwrite { get; init; }

    /// <summary>
    /// Whether to leave the file as it is, without failing, when there is a file at the new address.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IgnoreIfExists { get; init; }
}

/// <summary>
/// Request <c>rdcore/designer/newForm</c> (<see cref="RDCorePlatformProtocol.DesignerNewForm"/>): asks the language server for the files of a new, empty
/// form, or only for a name for one, answered a <see cref="DesignerNewFormResult"/>.
/// </summary>
/// <remarks>
/// The language server writes nothing: the client creates the files, all of them or none, then reports them created.
/// </remarks>
public record class DesignerNewFormParams
{
    /// <summary>
    /// The address of the folder the form goes in.
    /// </summary>
    public Uri? Folder { get; init; }

    /// <summary>
    /// The name of the form; <see langword="null"/> to be proposed one, and no files.
    /// </summary>
    public string? Name { get; init; }
}

/// <summary>
/// The files of a new form, or a name for one.
/// </summary>
public sealed record class DesignerNewFormResult
{
    /// <summary>
    /// The name that was sent, or else the first that is free: <c>Form1</c>, <c>Form2</c>.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The files to create; none when a name was only proposed, and when there is a <see cref="Problem"/>.
    /// </summary>
    public IReadOnlyList<DesignerNewFile> Files { get; init; } = [];

    /// <summary>
    /// The address of the form's <c>.xaml</c> document, to open once the files are created; <see langword="null"/> where <see cref="Files"/> has none.
    /// </summary>
    public Uri? Open { get; init; }

    /// <summary>
    /// Why there is no form of that name, in the language of the user interface, as a name that is not an identifier, or that a module of the project or a
    /// file of the folder has; <see langword="null"/> when there is no such reason.
    /// </summary>
    public string? Problem { get; init; }
}

/// <summary>
/// A file for the client to create.
/// </summary>
public sealed record class DesignerNewFile
{
    /// <summary>
    /// The address of the file.
    /// </summary>
    public Uri? Uri { get; init; }

    /// <summary>
    /// The whole text of the file, which the client writes in UTF-8.
    /// </summary>
    public string Text { get; init; } = string.Empty;
}

/// <summary>
/// Request <c>rdcore/designer/files</c> (<see cref="RDCorePlatformProtocol.DesignerFiles"/>): tells the language server of the files a client has created
/// and deleted, as the ones of a <see cref="DesignerNewFormResult"/>, answered a <see cref="DesignerFilesResult"/>.
/// </summary>
/// <remarks>
/// It is for a client that cannot send the language server protocol's <c>workspace/didCreateFiles</c> and <c>workspace/didDeleteFiles</c>, and does what they do.
/// The client waits for the answer before it opens a form it created.
/// </remarks>
public record class DesignerFilesParams
{
    /// <summary>
    /// The addresses of the files that were created; empty when none was.
    /// </summary>
    public IReadOnlyList<Uri> Created { get; init; } = [];

    /// <summary>
    /// The addresses of the files that were deleted; empty when none was.
    /// </summary>
    public IReadOnlyList<Uri> Deleted { get; init; } = [];
}

/// <summary>
/// The answer to <see cref="DesignerFilesParams"/>.
/// </summary>
public sealed record class DesignerFilesResult
{
    /// <summary>
    /// Why the project could not be updated, in the language of the user interface; <see langword="null"/> when it was, or when it had nothing to change.
    /// </summary>
    public string? Problem { get; init; }
}
