using RDCore.SDK.Client;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Platform.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RDCore.Tests.Platform;

/// <summary>
/// The JSON of <c>rdcore/designer/*</c>, which a client that is not .NET writes and reads by hand.
/// </summary>
[TestClass]
public sealed class DesignerMessagesTests
{
    private static readonly DesignerControlName Tabs = new() { Name = "Tabs", Index = 2 };

    private static void AssertJson<T>(T message, string expected)
    {
        var written = JsonSerializer.Serialize(message, RDCorePlatformJson.Options);
        Assert.IsTrue(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(written)), written);

        var read = JsonSerializer.Deserialize<T>(written, RDCorePlatformJson.Options);
        Assert.AreEqual(written, JsonSerializer.Serialize(read, RDCorePlatformJson.Options));
    }

    [TestMethod]
    public void AShowRequest_HasTheTextAndThePagesToShow() => AssertJson(
        new DesignerShowParams
        {
            Uri = new Uri("file:///c:/w/Form1.xaml"),
            Text = "<Form/>",
            Scale = 1.5,
            Pages = [new DesignerPage { Control = Tabs, Page = 1 }],
        },
        """{"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","scale":1.5,"pages":[{"control":{"name":"Tabs","index":2},"page":1}]}""");

    [TestMethod]
    public void AShowAnswer_HasItsPictureInBase64_AndNullForTheForm() => AssertJson(
        new DesignerShowResult
        {
            Picture = new DesignerPicture { Width = 30, Height = 15, Scale = 1.5, Png = [1, 2, 3] },
            Controls =
            [
                new DesignerControl
                {
                    ClassName = "Form", Bounds = new DesignerBounds { Width = 20, Height = 10 }, IsShown = true, IsContainer = true, CanResize = true,
                    Inside = new DesignerPoint { Left = 0, Top = 22 },
                },
                new DesignerControl
                {
                    Control = Tabs, ClassName = "MultiPage", Parent = new DesignerControlName { Name = "Box" }, Page = 0,
                    Bounds = new DesignerBounds { Left = 1, Top = 2, Width = 3, Height = 4.5 }, CanMove = true, Pages = ["A", "B"], SelectedPage = 1,
                    Range = new SourceRange(1, 2, 3, 5), StandIn = "why", TabIndex = 3, IsTabStop = true,
                },
            ],
            Errors = [new DesignerError { Range = new SourceRange(1, 2, 1, 5), Message = "wrong" }],
        },
        """
        {
          "picture": {"width":30,"height":15,"scale":1.5,"png":"AQID"},
          "controls": [
            {"control":null,"className":"Form","parent":null,"page":null,"bounds":{"left":0,"top":0,"width":20,"height":10},"inside":{"left":0,"top":22},
             "range":null,"isShown":true,"isContainer":true,"canMove":false,"canResize":true,"pages":[],"selectedPage":null,"standIn":null,
             "tabIndex":null,"isTabStop":false},
            {"control":{"name":"Tabs","index":2},"className":"MultiPage","parent":{"name":"Box","index":null},"page":0,
             "bounds":{"left":1,"top":2,"width":3,"height":4.5},"inside":null,
             "range":{"start":{"line":1,"character":2},"end":{"line":3,"character":5},"isEmpty":false},
             "isShown":false,"isContainer":false,"canMove":true,"canResize":false,"pages":["A","B"],"selectedPage":1,"standIn":"why",
             "tabIndex":3,"isTabStop":true}
          ],
          "errors": [{"range":{"start":{"line":1,"character":2},"end":{"line":1,"character":5},"isEmpty":false},"message":"wrong"}],
          "problem": null
        }
        """);

    [TestMethod]
    [DataRow(DesignerEditor.None, "none")]
    [DataRow(DesignerEditor.Text, "text")]
    [DataRow(DesignerEditor.Number, "number")]
    [DataRow(DesignerEditor.YesNo, "yesNo")]
    [DataRow(DesignerEditor.Choice, "choice")]
    [DataRow(DesignerEditor.Color, "color")]
    [DataRow(DesignerEditor.Font, "font")]
    public void AProperty_NamesItsEditor(DesignerEditor editor, string name) => AssertJson(
        new DesignerPropertiesResult
        {
            Properties =
            [
                new DesignerProperty
                {
                    Name = "Align", Category = "Layout", Description = "Where.", Value = "1", Display = "Top", IsDefault = true, Editor = editor,
                    Choices = [new DesignerChoice { Value = "1", Label = "1 - Top" }], IsReadOnly = true,
                },
            ],
        },
        $$$"""
        {"properties":[{"name":"Align","category":"Layout","description":"Where.","value":"1","display":"Top","isDefault":true,"editor":"{{{name}}}",
         "choices":[{"value":"1","label":"1 - Top"}],"isReadOnly":true,"font":null}],"problem":null}
        """);

    private const string BoldArial =
        """{"name":"Arial","size":8.25,"weight":700,"isBold":true,"isItalic":true,"isUnderline":true,"isStrikethrough":true}""";

    private static readonly DesignerFont Font = new()
    {
        Name = "Arial", Size = 8.25, Weight = 700, IsBold = true, IsItalic = true, IsUnderline = true, IsStrikethrough = true,
    };

    [TestMethod]
    public void AFontProperty_HasItsFont() => AssertJson(
        new DesignerProperty { Name = "Font", Editor = DesignerEditor.Font, Font = Font },
        $$"""
        {"name":"Font","category":"","description":"","value":null,"display":null,"isDefault":false,"editor":"font","choices":[],"isReadOnly":false,
         "font":{{BoldArial}}}
        """);

    [TestMethod]
    public void AnActionThatSetsAFont_HasTheWholeFont()
    {
        var action = JsonSerializer.Deserialize<DesignerAction>(
            $$"""{"kind":"set","controls":[],"property":"Font","font":{{BoldArial}}}""", RDCorePlatformJson.Options)!;

        Assert.AreEqual(Font, action.Font);
        Assert.IsNull(action.Value);
    }

    [TestMethod]
    public void AFontWithNoWeight_IsOfNormalWeight()
        => Assert.AreEqual(400, JsonSerializer.Deserialize<DesignerFont>("""{"name":"Arial","size":9}""", RDCorePlatformJson.Options)!.Weight);

    [TestMethod]
    public void AnEventsRequest_NamesItsControl() => AssertJson(
        new DesignerEventsParams { Uri = new Uri("file:///c:/w/Form1.xaml"), Text = "<Form/>", Control = Tabs },
        """{"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","control":{"name":"Tabs","index":2}}""");

    [TestMethod]
    public void AnEventsAnswer_SaysWhichAreHandled() => AssertJson(
        new DesignerEventsResult { Events = [new DesignerEvent { Name = "Click", Description = "When.", IsDefault = true, IsHandled = true }] },
        """{"events":[{"name":"Click","description":"When.","isDefault":true,"isHandled":true}],"problem":null}""");

    [TestMethod]
    public void ARenameRequest_HasTheNewName() => AssertJson(
        new DesignerRenameParams { Uri = new Uri("file:///c:/w/Form1.xaml"), Text = "<Form/>", NewName = "Main" },
        """{"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","control":null,"newName":"Main"}""");

    // a client that applies LSP's WorkspaceEdit takes a member that is null for one of the wrong type: those of the other kind of change are left out.
    [TestMethod]
    public void ARenameAnswer_HasTheDocumentChangesOfLsp() => AssertJson(
        new DesignerRenameResult
        {
            Select = Tabs,
            Edit = new DesignerRenameEdit
            {
                DocumentChanges =
                [
                    new DesignerDocumentChange
                    {
                        Kind = DesignerDocumentChange.RenameKind, OldUri = new Uri("file:///c:/w/A.xaml"), NewUri = new Uri("file:///c:/w/B.xaml"),
                        Options = new DesignerRenameFileOptions { Overwrite = false, IgnoreIfExists = false },
                    },
                    new DesignerDocumentChange
                    {
                        Kind = DesignerDocumentChange.RenameKind, OldUri = new Uri("file:///c:/w/A.rdform"), NewUri = new Uri("file:///c:/w/B.rdform"),
                        Options = new DesignerRenameFileOptions { IgnoreIfExists = true },
                    },
                    new DesignerDocumentChange
                    {
                        TextDocument = new DesignerDocumentVersion { Uri = new Uri("file:///c:/w/B.xaml") },
                        Edits = [new RefactorTextEdit { Range = new SourceRange(0, 1, 0, 2), NewText = "B" }],
                    },
                ],
            },
        },
        """
        {"edit":{"documentChanges":[
           {"kind":"rename","oldUri":"file:///c:/w/A.xaml","newUri":"file:///c:/w/B.xaml","options":{"overwrite":false,"ignoreIfExists":false},"edits":[]},
           {"kind":"rename","oldUri":"file:///c:/w/A.rdform","newUri":"file:///c:/w/B.rdform","options":{"ignoreIfExists":true},"edits":[]},
           {"textDocument":{"uri":"file:///c:/w/B.xaml","version":null},
            "edits":[{"range":{"start":{"line":0,"character":1},"end":{"line":0,"character":2},"isEmpty":false},"newText":"B"}]}]},
         "select":{"name":"Tabs","index":2},"problem":null}
        """);

    [TestMethod]
    public void ARefusedRename_HasNoEdit() => AssertJson(
        new DesignerRenameResult { Problem = "why" }, """{"edit":null,"select":null,"problem":"why"}""");

    [TestMethod]
    public void ANewFormRequest_WithoutAName_AsksForOne() => AssertJson(
        new DesignerNewFormParams { Folder = new Uri("file:///c:/w/") }, """{"folder":"file:///c:/w/","name":null}""");

    [TestMethod]
    public void ANewFormAnswer_HasTheFilesToCreate() => AssertJson(
        new DesignerNewFormResult
        {
            Name = "Form1",
            Files = [new DesignerNewFile { Uri = new Uri("file:///c:/w/Form1.xaml"), Text = "<Form/>" }],
            Open = new Uri("file:///c:/w/Form1.xaml"),
        },
        """
        {"name":"Form1","files":[{"uri":"file:///c:/w/Form1.xaml","text":"<Form/>"}],"open":"file:///c:/w/Form1.xaml","problem":null}
        """);

    [TestMethod]
    public void AFilesRequest_HasTheFilesCreatedAndDeleted() => AssertJson(
        new DesignerFilesParams { Created = [new Uri("file:///c:/w/A.xaml"), new Uri("file:///c:/w/A.rdform")], Deleted = [new Uri("file:///c:/w/B.xaml")] },
        """{"created":["file:///c:/w/A.xaml","file:///c:/w/A.rdform"],"deleted":["file:///c:/w/B.xaml"]}""");

    [TestMethod]
    public void AFilesAnswer_HasAProblemOrNone()
    {
        AssertJson(new DesignerFilesResult(), """{"problem":null}""");
        AssertJson(new DesignerFilesResult { Problem = "why" }, """{"problem":"why"}""");
    }

    [TestMethod]
    public void TheToolbox_HasEachClassWithItsDefaultSize() => AssertJson(
        new DesignerToolboxResult { Classes = [new DesignerClass { ClassName = "Label", Label = "Label", Group = "Common", Width = 80, Height = 20, Icon = "M2 2H14V14Z" }] },
        """{"classes":[{"className":"Label","label":"Label","group":"Common","width":80,"height":20,"icon":"M2 2H14V14Z"}]}""");

    [TestMethod]
    public void AClassFromAServerWithoutIcons_HasAnEmptyIcon() => Assert.AreEqual(string.Empty,
        JsonSerializer.Deserialize<DesignerClass>("""{"className":"Label","label":"Label","group":"Common","width":80,"height":20}""", RDCorePlatformJson.Options)!.Icon);

    // what a client writes: the members of the action's own kind, and no other.
    [TestMethod]
    [DataRow("""{"kind":"place","moves":[{"control":{"name":"Tabs","index":2},"left":1,"top":2,"width":3,"height":4}]}""", DesignerActionKind.Place)]
    [DataRow("""{"kind":"add","className":"Label","container":null,"page":null,"left":1,"top":2,"width":null,"height":null}""", DesignerActionKind.Add)]
    [DataRow("""{"kind":"delete","controls":[{"name":"Tabs","index":2}]}""", DesignerActionKind.Delete)]
    [DataRow("""{"kind":"set","controls":[],"property":"Caption","value":null}""", DesignerActionKind.Set)]
    public void AnAction_IsReadWithTheMembersOfItsKindOnly(string json, DesignerActionKind kind)
    {
        var action = JsonSerializer.Deserialize<DesignerAction>(json, RDCorePlatformJson.Options)!;

        Assert.AreEqual(kind, action.Kind);
        Assert.IsNotNull(action.Moves);
        Assert.IsNotNull(action.Controls);
        var written = JsonNode.Parse(JsonSerializer.Serialize(action, RDCorePlatformJson.Options))!.AsObject();
        foreach (var (name, value) in JsonNode.Parse(json)!.AsObject())
        {
            Assert.IsTrue(JsonNode.DeepEquals(value, written[name]), name);
        }
    }

    [TestMethod]
    public void AnEditAnswer_HasTheEditsOfLsp() => AssertJson(
        new DesignerEditResult { Edits = [new RefactorTextEdit { Range = new SourceRange(0, 1, 0, 1), NewText = "x" }], Select = [Tabs] },
        """
        {"edits":[{"range":{"start":{"line":0,"character":1},"end":{"line":0,"character":1},"isEmpty":true},"newText":"x"}],
         "select":[{"name":"Tabs","index":2}],"problem":null}
        """);

    [TestMethod]
    public void AHandlerAnswer_HasTheWorkspaceEditOfLsp() => AssertJson(
        new DesignerHandlerResult
        {
            Uri = new Uri("file:///c:/w/Form1.rdform"),
            Position = new SourcePosition(3, 4),
            Edit = new DesignerWorkspaceEdit
            {
                Changes = new Dictionary<string, IReadOnlyList<RefactorTextEdit>>
                {
                    ["file:///c:/w/Form1.rdform"] = [new RefactorTextEdit { Range = new SourceRange(2, 0, 2, 0), NewText = "x" }],
                },
            },
        },
        """
        {"uri":"file:///c:/w/Form1.rdform","position":{"line":3,"character":4},
         "edit":{"changes":{"file:///c:/w/Form1.rdform":[{"range":{"start":{"line":2,"character":0},"end":{"line":2,"character":0},"isEmpty":true},"newText":"x"}]}},
         "problem":null}
        """);

    [TestMethod]
    public void TheCapability_SaysItsVersion() => AssertJson(new DesignerServerCapability { Version = DesignerServerCapability.Code }, """{"version":3}""");

    [TestMethod]
    [DataRow("Text1:Inner Inner:Outer Outer:", "Inner Outer", DisplayName = "the nearest first")]
    [DataRow("Text1: Outer:", "", DisplayName = "directly on the form")]
    [DataRow("Text1:Inner Outer:", "Inner", DisplayName = "a container that is not in the list")]
    [DataRow("Text1:Inner Inner:Outer Outer:Text1", "Inner Outer", DisplayName = "parents that loop through the control")]
    [DataRow("Text1:Inner Inner:Outer Outer:Inner", "Inner Outer", DisplayName = "parents that loop among themselves")]
    public void TheContainersOfAControl_AreNamedTheNearestFirst(string form, string expected)
    {
        DesignerControl[] controls = [new DesignerControl(), .. form.Split(' ').Select(each => each.Split(':')).Select(each => new DesignerControl
        {
            Control = new DesignerControlName { Name = each[0] },
            Parent = each[1].Length == 0 ? null : new DesignerControlName { Name = each[1] },
        })];

        Assert.AreEqual(expected, string.Join(' ', controls[1].ContainersIn(controls).Select(container => container.Name)));
        Assert.IsEmpty(controls[0].ContainersIn(controls), "the form");
    }
}
