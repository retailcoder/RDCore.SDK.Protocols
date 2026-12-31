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

    private static readonly DesignerControlName Panel = new() { Panel = 0 };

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
            IsDark = true,
            DesignerVersion = DesignerServerCapability.Layout,
        },
        """
        {"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","scale":1.5,"pages":[{"control":{"name":"Tabs","index":2,"panel":null},"page":1}],"isDark":true,
         "designerVersion":5}
        """);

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
                    Client = new DesignerBounds { Left = 1.5, Top = 3, Width = 2, Height = 3.5 },
                    Range = new SourceRange(1, 2, 3, 5), StandIn = "why", TabIndex = 3, IsTabStop = true,
                    Handles = [DesignerSide.Right], Tabs = [new DesignerBounds { Left = 1, Top = 2, Width = 1.5, Height = 1 }, new DesignerBounds()],
                },
            ],
            Errors = [new DesignerError { Range = new SourceRange(1, 2, 1, 5), Message = "wrong" }],
            IsOutsideProject = true,
        },
        """
        {
          "picture": {"width":30,"height":15,"scale":1.5,"png":"AQID"},
          "controls": [
            {"control":null,"className":"Form","label":null,"parent":null,"page":null,"bounds":{"left":0,"top":0,"width":20,"height":10},"inside":{"left":0,"top":22},"client":null,
             "range":null,"isShown":true,"isContainer":true,"isPanel":false,"placesControls":false,"cells":[],"cell":null,"canMove":false,"isPlaced":false,"canResize":true,"handles":[],"pages":[],"tabs":[],"selectedPage":null,"standIn":null,
             "tabIndex":null,"isTabStop":false},
            {"control":{"name":"Tabs","index":2,"panel":null},"className":"MultiPage","label":null,"parent":{"name":"Box","index":null,"panel":null},"page":0,
             "bounds":{"left":1,"top":2,"width":3,"height":4.5},"inside":null,"client":{"left":1.5,"top":3,"width":2,"height":3.5},
             "range":{"start":{"line":1,"character":2},"end":{"line":3,"character":5},"isEmpty":false},
             "isShown":false,"isContainer":false,"isPanel":false,"placesControls":false,"cells":[],"cell":null,"canMove":true,"isPlaced":false,"canResize":false,"handles":["right"],"pages":["A","B"],
             "tabs":[{"left":1,"top":2,"width":1.5,"height":1},{"left":0,"top":0,"width":0,"height":0}],"selectedPage":1,"standIn":"why",
             "tabIndex":3,"isTabStop":true}
          ],
          "errors": [{"range":{"start":{"line":1,"character":2},"end":{"line":1,"character":5},"isEmpty":false},"message":"wrong"}],
          "problem": null,
          "upgrade": null,
          "isOutsideProject": true
        }
        """);

    [TestMethod]
    public void APanelWithoutAName_IsKnownByItsNumber_AlsoAsAParent() => AssertJson(
        new DesignerControl
        {
            Control = Panel, ClassName = "GridPanel", Label = "(GridPanel: cmdOK)", Parent = new DesignerControlName { Panel = 1 }, IsContainer = true,
            IsPanel = true, PlacesControls = true, Cells = [new DesignerBounds { Width = 5, Height = 6 }, new DesignerBounds { Left = 5, Width = 7, Height = 6 }], Cell = 1, IsPlaced = true,
        },
        """
        {"control":{"name":"","index":null,"panel":0},"className":"GridPanel","label":"(GridPanel: cmdOK)","parent":{"name":"","index":null,"panel":1},"page":null,
         "bounds":{"left":0,"top":0,"width":0,"height":0},"inside":null,"client":null,"range":null,"isShown":false,"isContainer":true,"isPanel":true,"placesControls":true,
         "cells":[{"left":0,"top":0,"width":5,"height":6},{"left":5,"top":0,"width":7,"height":6}],"cell":1,"canMove":false,"isPlaced":true,"canResize":false,
         "handles":[],"pages":[],"tabs":[],"selectedPage":null,"standIn":null,"tabIndex":null,"isTabStop":false}
        """);

    [TestMethod]
    public void ADropRequest_HasTheFormAndWhatIsDragged() => AssertJson(
        new DesignerDropParams
        {
            Uri = new Uri("file:///c:/w/Form1.xaml"), Text = "<Form/>", Scale = 1.5, DesignerVersion = DesignerServerCapability.Layout,
            Container = Tabs, Page = 1, Controls = [Panel], ClassName = "Label",
        },
        """
        {"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","scale":1.5,"pages":[],"isDark":false,"designerVersion":5,
         "container":{"name":"Tabs","index":2,"panel":null},"page":1,"controls":[{"name":"","index":null,"panel":0}],"className":"Label"}
        """);

    [TestMethod]
    public void ADropAnswer_HasTheSlotsInOrder_AndTheBackdrop() => AssertJson(
        new DesignerDropResult
        {
            Slots =
            [
                new DesignerDropSlot
                {
                    Slot = 3, Zone = new DesignerBounds { Left = 1, Top = 2, Width = 3, Height = 4 },
                    Place = [new DesignerMove { Left = 5, Top = 6, Width = 7, Height = 8 }],
                    Moves = [new DesignerMove { Control = Tabs, Left = 9, Top = 10, Width = 11, Height = 12 }],
                },
                new DesignerDropSlot { Slot = 0, IsFree = true, Origin = new DesignerPoint { Left = 1, Top = 2 } },
            ],
            Backdrop = new DesignerPicture { Width = 2, Height = 1, Png = [1, 2, 3] },
        },
        """
        {"slots":[
          {"slot":3,"zone":{"left":1,"top":2,"width":3,"height":4},"isFree":false,"origin":null,
           "place":[{"control":null,"left":5,"top":6,"width":7,"height":8}],
           "moves":[{"control":{"name":"Tabs","index":2,"panel":null},"left":9,"top":10,"width":11,"height":12}]},
          {"slot":0,"zone":{"left":0,"top":0,"width":0,"height":0},"isFree":true,"origin":{"left":1,"top":2},"place":[],"moves":[]}],
         "backdrop":{"width":2,"height":1,"scale":1,"png":"AQID"},"problem":null}
        """);

    [TestMethod]
    public void ADropThatIsRefused_HasNoSlots() => AssertJson(
        new DesignerDropResult { Problem = "why" }, """{"slots":[],"backdrop":null,"problem":"why"}""");

    [TestMethod]
    public void ACopyRequest_NamesItsControls() => AssertJson(
        new DesignerCopyParams { Uri = new Uri("file:///c:/w/Form1.xaml"), Text = "<Form/>", Controls = [Tabs, Panel] },
        """
        {"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","controls":[{"name":"Tabs","index":2,"panel":null},{"name":"","index":null,"panel":0}]}
        """);

    [TestMethod]
    public void ACopyAnswer_HasTheElementsOrAProblem()
    {
        AssertJson(new DesignerCopyResult { Elements = "<Label/>" }, """{"elements":"<Label/>","problem":null}""");
        AssertJson(new DesignerCopyResult { Problem = "why" }, """{"elements":"","problem":"why"}""");
    }

    [TestMethod]
    public void AToolboxRequest_SaysItsFormAndTheVersionOfItsClient() => AssertJson(
        new DesignerToolboxParams { Uri = new Uri("file:///c:/w/Form1.xaml"), DesignerVersion = DesignerServerCapability.Layout },
        """{"uri":"file:///c:/w/Form1.xaml","designerVersion":5}""");

    [TestMethod]
    [DataRow(DesignerArrangement.Unknown, "unknown")]
    [DataRow(DesignerArrangement.Lefts, "lefts")]
    [DataRow(DesignerArrangement.Centers, "centers")]
    [DataRow(DesignerArrangement.Rights, "rights")]
    [DataRow(DesignerArrangement.Tops, "tops")]
    [DataRow(DesignerArrangement.Middles, "middles")]
    [DataRow(DesignerArrangement.Bottoms, "bottoms")]
    [DataRow(DesignerArrangement.Widths, "widths")]
    [DataRow(DesignerArrangement.Heights, "heights")]
    [DataRow(DesignerArrangement.Sizes, "sizes")]
    [DataRow(DesignerArrangement.SpaceAcross, "spaceAcross")]
    [DataRow(DesignerArrangement.SpaceDown, "spaceDown")]
    public void AnArrangement_IsWrittenByName(DesignerArrangement arrangement, string name) => AssertJson(arrangement, $"\"{name}\"");

    [TestMethod]
    public void AnArrangementThisVersionDoesNotHave_IsReadAsUnknown() => Assert.AreEqual(DesignerArrangement.Unknown,
        JsonSerializer.Deserialize<DesignerAction>("""{"kind":"arrange","arrangement":"spiral"}""", RDCorePlatformJson.Options)!.Arrangement);

    [TestMethod]
    public void AShowAnswer_OffersTheUpgrade_WithWhatToCheck() => AssertJson(
        new DesignerShowResult
        {
            Upgrade = new DesignerUpgrade
            {
                Notes =
                [
                    new DesignerUpgradeNote { Uri = new Uri("file:///c:/w/Form1.rdform"), Line = 11, Text = "this" },
                    new DesignerUpgradeNote { Text = "that" },
                ],
            },
        },
        """
        {"picture":null,"controls":[],"errors":[],"problem":null,
         "upgrade":{"notes":[{"uri":"file:///c:/w/Form1.rdform","line":11,"text":"this"},{"uri":null,"line":null,"text":"that"}]},"isOutsideProject":false}
        """);

    [TestMethod]
    public void APropertiesRequest_SaysTheVersionOfItsClient() => AssertJson(
        new DesignerPropertiesParams
        {
            Uri = new Uri("file:///c:/w/Form1.xaml"), Text = "<Form/>", Controls = [Tabs], DesignerVersion = DesignerServerCapability.Format,
            IsDark = true,
        },
        """{"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","controls":[{"name":"Tabs","index":2,"panel":null}],"designerVersion":4,"isDark":true}""");

    [TestMethod]
    [DataRow(DesignerEditor.None, "none")]
    [DataRow(DesignerEditor.Text, "text")]
    [DataRow(DesignerEditor.Number, "number")]
    [DataRow(DesignerEditor.YesNo, "yesNo")]
    [DataRow(DesignerEditor.Choice, "choice")]
    [DataRow(DesignerEditor.Color, "color")]
    [DataRow(DesignerEditor.Font, "font")]
    [DataRow(DesignerEditor.Sides, "sides")]
    [DataRow(DesignerEditor.Picture, "picture")]
    [DataRow(DesignerEditor.Items, "items")]
    public void AProperty_NamesItsEditor(DesignerEditor editor, string name) => AssertJson(
        new DesignerPropertiesResult
        {
            Properties =
            [
                new DesignerProperty
                {
                    Name = "Align", Category = "Layout", Description = "Where.", Value = "1", Display = "Top", IsDefault = true,
                    IsInherited = true, Editor = editor,
                    Choices = [new DesignerChoice { Value = "1", Label = "1 - Top" }], IsReadOnly = true,
                },
            ],
        },
        $$$"""
        {"properties":[{"name":"Align","category":"Layout","description":"Where.","value":"1","display":"Top","isDefault":true,"isInherited":true,
         "editor":"{{{name}}}","choices":[{"value":"1","label":"1 - Top","color":null}],"isReadOnly":true,"font":null,"pictureFiles":null,"items":null}],"problem":null}
        """);

    [TestMethod]
    public void AColorToChoose_SaysWhatItLooksLike() => AssertJson(
        new DesignerChoice { Value = "Window", Label = "Window background", Color = "#1E1E1E" },
        """{"value":"Window","label":"Window background","color":"#1E1E1E"}""");

    [TestMethod]
    [DataRow(DesignerSide.Unknown, "unknown")]
    [DataRow(DesignerSide.Left, "left")]
    [DataRow(DesignerSide.Top, "top")]
    [DataRow(DesignerSide.Right, "right")]
    [DataRow(DesignerSide.Bottom, "bottom")]
    public void ASide_IsWrittenByName(DesignerSide side, string name) => AssertJson(side, $"\"{name}\"");

    [TestMethod]
    public void ASideThisVersionDoesNotHave_IsReadAsUnknown_AndTheOthersAreRead()
        => Assert.AreSequenceEqual([DesignerSide.Unknown, DesignerSide.Bottom],
            JsonSerializer.Deserialize<DesignerControl>("""{"handles":["corner","bottom"]}""", RDCorePlatformJson.Options)!.Handles);

    [TestMethod]
    public void AContainerFromAServerWithoutClientAreas_HasNone() => Assert.IsNull(
        JsonSerializer.Deserialize<DesignerControl>("""{"className":"Frame","inside":{"left":1,"top":2},"isContainer":true}""", RDCorePlatformJson.Options)!.Client);

    // what a client of this version reads from a later language server: "knobs" stands for an editor no version has.
    [TestMethod]
    public void AnEditorThisVersionDoesNotHave_ShowsItsValueOnly_AndTheOtherPropertiesAreRead()
    {
        var read = JsonSerializer.Deserialize<DesignerPropertiesResult>(
            """{"properties":[{"name":"A","value":"1","editor":"knobs","knobs":{"count":2}},{"name":"B","value":"2","editor":"number"}]}""",
            RDCorePlatformJson.Options)!;

        Assert.AreEqual("A 1 None, B 2 Number", string.Join(", ", read.Properties.Select(property => $"{property.Name} {property.Value} {property.Editor}")));
    }

    [TestMethod]
    [DataRow("\"dock\"")]
    [DataRow("99")]
    public void AnActionThisVersionDoesNotHave_IsReadAsUnknown_AndNotAsAnother(string kind)
    {
        var read = JsonSerializer.Deserialize<DesignerAction>($$"""{"kind":{{kind}},"side":"left"}""", RDCorePlatformJson.Options)!;

        Assert.AreEqual(DesignerActionKind.Unknown, read.Kind);
    }

    [TestMethod]
    public void APictureProperty_SaysWhichFilesItTakes_AndWhereTheyGo() => AssertJson(
        new DesignerProperty
        {
            Name = "Icon", Value = "assets/app.ico", Editor = DesignerEditor.Picture,
            PictureFiles = new DesignerPictureFiles
            {
                ProjectFolder = new Uri("file:///c:/w/"), CopyFolder = new Uri("file:///c:/w/assets/"), Extensions = ["ico", "cur"],
            },
        },
        """
        {"name":"Icon","category":"","description":"","value":"assets/app.ico","display":null,"isDefault":false,"isInherited":false,"editor":"picture",
         "choices":[],"isReadOnly":false,"font":null,
         "pictureFiles":{"projectFolder":"file:///c:/w/","copyFolder":"file:///c:/w/assets/","extensions":["ico","cur"]},"items":null}
        """);

    // the names of the columns are the document's, and no naming policy of JSON changes them.
    [TestMethod]
    public void AnItemsProperty_HasItsColumnsAndARowForEachItem() => AssertJson(
        new DesignerProperty
        {
            Name = "Items", Value = "", Display = "2 items", Editor = DesignerEditor.Items,
            Items = new DesignerItems
            {
                Columns = [new DesignerProperty { Name = "Text", Value = "", Editor = DesignerEditor.Text }],
                Rows =
                [
                    new DesignerItem { From = 0, Values = new Dictionary<string, string?> { ["Text"] = "{Ch\u00eane}\n\"1\"", ["Value"] = "" } },
                    new DesignerItem { From = 1, Level = 1, Values = new Dictionary<string, string?> { ["Text"] = "", ["Value"] = null } },
                ],
                MaxLevel = 1,
                Note = "sorted",
            },
        },
        """
        {"name":"Items","category":"","description":"","value":"","display":"2 items","isDefault":false,"isInherited":false,"editor":"items","choices":[],
         "isReadOnly":false,"font":null,"pictureFiles":null,
         "items":{
           "columns":[{"name":"Text","category":"","description":"","value":"","display":null,"isDefault":false,"isInherited":false,"editor":"text",
             "choices":[],"isReadOnly":false,"font":null,"pictureFiles":null,"items":null}],
           "rows":[{"from":0,"level":0,"values":{"Text":"{Ch\u00eane}\n\"1\"","Value":""}},{"from":1,"level":1,"values":{"Text":"","Value":null}}],
           "maxLevel":1,"note":"sorted"}}
        """);

    // a value that is not given, an empty one, and a column that is left out are three things.
    [TestMethod]
    public void AnActionThatSetsItems_TellsAnAddedItemAndAValueThatIsNotGiven()
    {
        var items = JsonSerializer.Deserialize<DesignerAction>(
            """{"kind":"set","controls":[],"property":"Items","items":[{"from":3,"values":{"Text":"","Value":null}},{"values":{"Text":"Oak"}}]}""",
            RDCorePlatformJson.Options)!.Items!;

        Assert.AreEqual("3 [Text=, Value=null] | new [Text=Oak]", string.Join(" | ", items.Select(item =>
            $"{item.From?.ToString() ?? "new"} [{string.Join(", ", item.Values.Select(value => $"{value.Key}={value.Value ?? "null"}"))}]")));
    }

    [TestMethod]
    [DataRow("""{"kind":"set","property":"Items"}""", null, DisplayName = "back to the default")]
    [DataRow("""{"kind":"set","property":"Items","items":[]}""", 0, DisplayName = "every item removed")]
    public void AnActionWithoutItems_IsNotOneThatRemovesThemAll(string json, int? count)
        => Assert.AreEqual(count, JsonSerializer.Deserialize<DesignerAction>(json, RDCorePlatformJson.Options)!.Items?.Count);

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
        {"name":"Font","category":"","description":"","value":null,"display":null,"isDefault":false,"isInherited":false,"editor":"font","choices":[],
         "isReadOnly":false,"font":{{BoldArial}},"pictureFiles":null,"items":null}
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
        """{"uri":"file:///c:/w/Form1.xaml","text":"<Form/>","control":{"name":"Tabs","index":2,"panel":null}}""");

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
         "select":{"name":"Tabs","index":2,"panel":null},"problem":null}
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
        new DesignerToolboxResult
        {
            Classes = [new DesignerClass { ClassName = "Label", Label = "Label", Group = "Common", Width = 80, Height = 20, Icon = "M2 2H14V14Z" }],
            DesignerVersion = 4,
        },
        """{"classes":[{"className":"Label","label":"Label","group":"Common","width":80,"height":20,"icon":"M2 2H14V14Z"}],"designerVersion":4}""");

    [TestMethod]
    public void AClassFromAServerWithoutIcons_HasAnEmptyIcon() => Assert.AreEqual(string.Empty,
        JsonSerializer.Deserialize<DesignerClass>("""{"className":"Label","label":"Label","group":"Common","width":80,"height":20}""", RDCorePlatformJson.Options)!.Icon);

    // what a client writes: the members of the action's own kind, and no other.
    [TestMethod]
    [DataRow("""{"kind":"place","moves":[{"control":{"name":"Tabs","index":2,"panel":null},"left":1,"top":2,"width":3,"height":4}]}""", DesignerActionKind.Place)]
    [DataRow("""{"kind":"add","className":"Label","container":null,"page":null,"left":1,"top":2,"width":null,"height":null}""", DesignerActionKind.Add)]
    [DataRow("""{"kind":"delete","controls":[{"name":"Tabs","index":2,"panel":null}]}""", DesignerActionKind.Delete)]
    [DataRow("""{"kind":"set","controls":[],"property":"Caption","value":null}""", DesignerActionKind.Set)]
    [DataRow("""{"kind":"order","controls":[{"name":"Tabs","index":2,"panel":null}],"toFront":true}""", DesignerActionKind.Order)]
    [DataRow("""{"kind":"upgrade"}""", DesignerActionKind.Upgrade)]
    [DataRow("""{"kind":"add","className":"Label","container":{"name":"","index":null,"panel":0},"slot":2}""", DesignerActionKind.Add)]
    [DataRow("""{"kind":"move","controls":[{"name":"","index":null,"panel":0}],"container":null,"page":1,"slot":2,"left":3,"top":4}""", DesignerActionKind.Move)]
    [DataRow("""{"kind":"step","controls":[{"name":"Tabs","index":2,"panel":null}],"direction":"left"}""", DesignerActionKind.Step)]
    [DataRow("""{"kind":"arrange","controls":[{"name":"Tabs","index":2,"panel":null}],"arrangement":"spaceDown"}""", DesignerActionKind.Arrange)]
    [DataRow("""{"kind":"paste","container":null,"page":1,"elements":"<Label/>"}""", DesignerActionKind.Paste)]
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
         "select":[{"name":"Tabs","index":2,"panel":null}],"problem":null}
        """);

    [TestMethod]
    public void AHandlerAnswer_HasTheWorkspaceEditOfLsp() => AssertJson(
        new DesignerHandlerResult
        {
            Uri = new Uri("file:///c:/w/Form1.rdform"),
            Version = 7,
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
        {"uri":"file:///c:/w/Form1.rdform","version":7,"position":{"line":3,"character":4},
         "edit":{"changes":{"file:///c:/w/Form1.rdform":[{"range":{"start":{"line":2,"character":0},"end":{"line":2,"character":0},"isEmpty":true},"newText":"x"}]}},
         "problem":null}
        """);

    [TestMethod]
    public void TheCapability_SaysItsVersion() => AssertJson(new DesignerServerCapability { Version = DesignerServerCapability.Format }, """{"version":4}""");

    // the messages of version 3 that later versions add to, whole. A client or a server of this version reads them, and what it writes back is them
    // again: a member it adds has a value that says nothing, and none is renamed, left out or of another type, which a client or a server of version 3
    // would not read.
    [TestMethod]
    [DataRow(typeof(DesignerShowResult), """{"picture":null,"controls":[],"errors":[],"problem":"why"}""", "upgrade: null, isOutsideProject: false")]
    [DataRow(typeof(DesignerPropertiesParams), """{"uri":"file:///c:/w/A.xaml","text":"<Form/>","controls":[]}""", "designerVersion: 0, isDark: false")]
    [DataRow(typeof(DesignerShowParams), """{"uri":"file:///c:/w/A.xaml","text":"<Form/>","scale":1.5,"pages":[]}""", "isDark: false, designerVersion: 0")]
    [DataRow(typeof(DesignerControlName), """{"name":"Tabs","index":2}""", "panel: null")]
    [DataRow(typeof(DesignerToolboxParams), "{}", "uri: null, designerVersion: 0")]
    [DataRow(typeof(DesignerControl), """
        {"control":null,"className":"Frame","parent":null,"page":1,"bounds":{"left":1,"top":2,"width":3,"height":4},"inside":{"left":1,"top":2},"range":null,
         "isShown":true,"isContainer":true,"canMove":true,"canResize":true,"pages":["A"],"selectedPage":0,"standIn":"why","tabIndex":3,"isTabStop":true}
        """, "label: null, client: null, isPanel: false, placesControls: false, cells: [], cell: null, isPlaced: false, handles: [], tabs: []")]
    [DataRow(typeof(DesignerChoice), """{"value":"1","label":"1 - Top"}""", "color: null")]
    [DataRow(typeof(DesignerProperty), """
        {"name":"Font","category":"c","description":"d","value":"v","display":"e","isDefault":true,"editor":"font","choices":[],"isReadOnly":true,"font":null}
        """, "isInherited: false, pictureFiles: null, items: null")]
    [DataRow(typeof(DesignerToolboxResult), """{"classes":[]}""", "designerVersion: 0")]
    [DataRow(typeof(DesignerAction), """
        {"kind":"set","moves":[],"className":null,"container":null,"page":null,"left":0,"top":0,"width":null,"height":null,"controls":[],
         "property":"Left","value":"1","font":null}
        """, "slot: null, toFront: false, items: null, direction: \"unknown\", arrangement: \"unknown\", elements: null")]
    [DataRow(typeof(DesignerHandlerResult), """{"uri":"file:///c:/w/A.rdform","position":{"line":3,"character":4},"edit":null,"problem":null}""", "version: null")]
    public void AMessageOfVersion3_IsReadAndWrittenAsItWas_WithMembersThatSayNothing(Type type, string json, string added)
    {
        var before = JsonNode.Parse(json)!.AsObject();

        var message = JsonSerializer.Deserialize(json, type, RDCorePlatformJson.Options);
        var after = JsonSerializer.SerializeToNode(message, type, RDCorePlatformJson.Options)!.AsObject();

        foreach (var (name, value) in before)
        {
            Assert.IsTrue(after.ContainsKey(name) && JsonNode.DeepEquals(value, after[name]), name);
        }

        var others = after.Where(member => !before.ContainsKey(member.Key)).Select(member => $"{member.Key}: {member.Value?.ToJsonString() ?? "null"}");
        Assert.AreEqual(added, string.Join(", ", others));
    }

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

    [TestMethod]
    public void TheContainersOfAControl_InPanelsWithoutANameInOneAnother_AreEachPanel()
    {
        DesignerControlName outer = new() { Panel = 0 }, inner = new() { Panel = 1 };
        DesignerControl[] controls = [new() { Control = outer }, new() { Control = inner, Parent = outer }, new() { Control = Tabs, Parent = inner }];

        Assert.AreSequenceEqual([inner, outer], controls[2].ContainersIn(controls));
    }
}
