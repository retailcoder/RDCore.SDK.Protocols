using RDCore.SDK.Assistant;
using System.Globalization;
using System.IO.Pipelines;
using System.Text;
using System.Text.Json.Nodes;

namespace RDCore.Tests.Assistant;

/// <summary>
/// An assistant's host speaks MCP to the bridge, one JSON-RPC message a line, and the bridge passes the language server's tools and results through as
/// they are: these sessions run a <see cref="McpToolServer"/> over a pair of pipes, as a host runs one over a process's standard input and output. A call
/// of a tool that runs code is put to the person first, through the host (<c>elicitation/create</c>), when the host can ask.
/// </summary>
[TestClass]
public sealed class McpToolServerTests
{
    private const string RunTool = "run_procedure";
    private const string StartTool = "debug_start";
    private const string StepTool = "debug_step";

    private static readonly McpServerInfo Server = new()
    {
        Name = "rdcore", Title = "RDCore", Version = "0.1.5", Instructions = "Lines and columns are 1-based.",
    };

    private static readonly ToolDescriptor References = new()
    {
        Name = CoreAssistantTools.References,
        Description = "The names that refer to the symbol at a position.",
        InputSchema = new JsonObject { ["type"] = "object", ["required"] = new JsonArray("path") },
        Annotations = new ToolAnnotations { ReadOnlyHint = true },
    };

    private static readonly ToolDescriptor Run = new()
    {
        Name = RunTool,
        Annotations = new ToolAnnotations { DestructiveHint = true, RunsCodeHint = true },
    };

    private static readonly ToolsListResult Catalog = new() { Tools = [References] };

    private static readonly ToolsListResult RunCatalog = new() { Tools = [References, Run] };

    // a tool that starts a debug session, and one that continues it: it requires the session the start answered with. Both run code.
    private static readonly ToolsListResult DebugCatalog = new()
    {
        Tools =
        [
            Run,
            new ToolDescriptor { Name = StartTool, Annotations = new ToolAnnotations { RunsCodeHint = true } },
            new ToolDescriptor
            {
                Name = StepTool,
                InputSchema = new JsonObject { ["type"] = "object", ["required"] = new JsonArray("session") },
                Annotations = new ToolAnnotations { RunsCodeHint = true },
            },
        ],
    };

    private const string Initialize =
        """{"jsonrpc":"2.0","id":1,"method":"initialize","params":"""
        + """{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"host","version":"1"}}}""";

    private static readonly string Eliciting = InitializeWith("""{"elicitation":{}}""");

    private static readonly string NotEliciting = InitializeWith("{}");

    private static string InitializeWith(string capabilities)
        => new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = 1,
            ["method"] = "initialize",
            ["params"] = new JsonObject { ["protocolVersion"] = "2025-06-18", ["capabilities"] = JsonNode.Parse(capabilities) },
        }.ToJsonString();

    private static string Call(int id, string tool, JsonObject? arguments = null)
        => new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["method"] = "tools/call",
            ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = arguments ?? new JsonObject { ["procedure"] = "Module1.Add" } },
        }.ToJsonString();

    private static string Answer(JsonNode? id, string result) => $$"""{"jsonrpc":"2.0","id":{{id!.ToJsonString()}},"result":{{result}}}""";

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Initialize_IsAnsweredAtOnce_WhileThePlatformIsNotReady()
    {
        var tools = new Tools { Ready = new TaskCompletionSource().Task };
        await using var session = Session.Start(tools);

        await session.SendAsync(Initialize);
        var answer = await session.NextAsync();

        Assert.AreEqual(1, (int)answer["id"]!);
        var result = answer["result"]!.AsObject();
        Assert.AreEqual(McpToolServer.ProtocolVersion, (string)result["protocolVersion"]!);
        Assert.IsFalse((bool)result["capabilities"]!["tools"]!["listChanged"]!);
        Assert.AreEqual("""{"name":"rdcore","title":"RDCore","version":"0.1.5"}""", result["serverInfo"]!.ToJsonString());
        Assert.AreEqual(Server.Instructions, (string)result["instructions"]!);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ToolsList_PassesTheCatalogThroughInItsShape()
    {
        await using var session = Session.Start(new Tools());

        await session.SendAsync("""{"jsonrpc":"2.0","id":"a","method":"tools/list","params":{}}""");
        var answer = await session.NextAsync();

        Assert.AreEqual("a", (string)answer["id"]!);
        Assert.AreEqual(
            """{"tools":[{"name":"references","description":"The names that refer to the symbol at a position.","inputSchema":"""
            + """{"type":"object","required":["path"]},"annotations":"""
            + """{"readOnlyHint":true,"destructiveHint":false,"idempotentHint":false,"openWorldHint":false}}]}""",
            answer["result"]!.ToJsonString());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ToolsCall_PassesTheArgumentsAndTheResultThrough()
    {
        var tools = new Tools { Answer = ToolCallResult.Of("2 references.", new JsonObject { ["count"] = 2 }) };
        await using var session = Session.Start(tools);

        await session.SendAsync(
            """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":"""
            + """{"name":"references","arguments":{"path":"Module1.bas","line":3,"column":5},"_meta":{"progressToken":1}}}""");
        var answer = await session.NextAsync();

        Assert.AreEqual(
            """{"content":[{"type":"text","text":"2 references."}],"structuredContent":{"count":2},"isError":false}""",
            answer["result"]!.ToJsonString());
        var call = tools.Calls.Single();
        Assert.AreEqual("references", call.Name);
        Assert.AreEqual("""{"path":"Module1.bas","line":3,"column":5}""", call.Arguments!.ToJsonString());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ToolsCall_ARefusalOfTheTool_IsAResultThatIsAnError()
    {
        await using var session = Session.Start(new Tools { Answer = ToolCallResult.Refusal("No such document.") });

        await session.SendAsync("""{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"references","arguments":{}}}""");
        var answer = await session.NextAsync();

        Assert.IsNull(answer["error"]);
        Assert.IsTrue((bool)answer["result"]!["isError"]!);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ToolsCall_ThatNamesNoTool_IsInvalidParams()
    {
        var tools = new Tools();
        await using var session = Session.Start(tools);

        await session.SendAsync("""{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"arguments":{}}}""");
        var answer = await session.NextAsync();

        Assert.AreEqual(McpToolServer.InvalidParams, (int)answer["error"]!["code"]!);
        Assert.IsEmpty(tools.Calls);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ToolsRequests_FailWithInternalError_WhenThePlatformIsNotReadyInTime()
    {
        var tools = new Tools { Ready = new TaskCompletionSource().Task };
        await using var session = Session.Start(tools, new McpLimits { ReadyTimeout = TimeSpan.Zero });

        await session.SendAsync("""{"jsonrpc":"2.0","id":5,"method":"tools/list"}""");
        var answer = await session.NextAsync();

        Assert.AreEqual(McpToolServer.InternalError, (int)answer["error"]!["code"]!);
        Assert.IsFalse(string.IsNullOrEmpty((string)answer["error"]!["message"]!));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ACancelledCall_IsCancelledAndNotAnswered()
    {
        var tools = new Tools { Hold = true };
        await using var session = Session.Start(tools);

        await session.SendAsync("""{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"references"}}""");
        await tools.Started.Task;
        await session.SendAsync("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":7,"reason":"the user stopped it"}}""");
        await tools.Cancelled.Task;
        await session.SendAsync("""{"jsonrpc":"2.0","id":8,"method":"ping"}""");
        var answers = await session.EndAsync();

        Assert.AreEqual("""{"jsonrpc":"2.0","id":8,"result":{}}""", answers.Single().ToJsonString());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task TheEndOfInput_CancelsTheCallsStillRunning()
    {
        var tools = new Tools { Hold = true };
        await using var session = Session.Start(tools);

        await session.SendAsync("""{"jsonrpc":"2.0","id":9,"method":"tools/call","params":{"name":"references"}}""");
        await tools.Started.Task;
        var answers = await session.EndAsync();

        Assert.IsEmpty(answers);
        Assert.IsTrue(tools.Cancelled.Task.IsCompleted);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task AFailureOfTheSource_IsAnInternalErrorWithItsMessage()
    {
        await using var session = Session.Start(new Tools { Failure = new InvalidOperationException("The language server has stopped.") });

        await session.SendAsync("""{"jsonrpc":"2.0","id":10,"method":"tools/call","params":{"name":"references"}}""");
        var answer = await session.NextAsync();

        Assert.AreEqual("""{"code":-32603,"message":"The language server has stopped."}""", answer["error"]!.ToJsonString());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task MessagesThatAreNotRequests_AreAnsweredWithTheirError_AndTheSessionGoesOn()
    {
        await using var session = Session.Start(new Tools(), new McpLimits { MaxMessageLength = 200 });

        await session.SendAsync("{not json");
        await session.SendAsync("""[{"jsonrpc":"2.0","id":11,"method":"ping"}]""");
        await session.SendAsync("""{"jsonrpc":"2.0","id":12,"method":"resources/list"}""");
        await session.SendAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
        await session.SendAsync("{\"jsonrpc\":\"2.0\",\"id\":13,\"method\":\"ping\",\"params\":{\"padding\":\"" + new string('x', 300) + "\"}}");
        await session.SendAsync("""{"jsonrpc":"2.0","id":14,"result":{}}""");
        await session.SendAsync("""{"jsonrpc":"2.0","id":15,"method":"ping"}""");
        var answers = await session.EndAsync();

        CollectionAssert.AreEqual(
            new[] { "null:-32700", "null:-32600", "12:-32601", "null:-32600", "15:ok" },
            answers.Select(answer => $"{answer["id"]?.ToJsonString() ?? "null"}:{(answer["error"] is { } error ? error["code"]!.ToJsonString() : "ok")}")
                .ToArray());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task LinesEndedWithACarriageReturn_AndBlankLines_AreRead()
    {
        await using var session = Session.Start(new Tools());

        await session.SendRawAsync("\r\n\n{\"jsonrpc\":\"2.0\",\"id\":16,\"method\":\"ping\"}\r\n");
        var answer = await session.NextAsync();

        Assert.AreEqual(16, (int)answer["id"]!);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Errors_AreWordedInTheLanguageOfTheUserInterface()
    {
        var culture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-CA");
            await using var session = Session.Start(new Tools());

            await session.SendAsync("""{"jsonrpc":"2.0","id":17,"method":"resources/list"}""");
            var answer = await session.NextAsync();

            Assert.AreEqual("Le serveur n'a aucune méthode « resources/list ».", (string)answer["error"]!["message"]!);
        }
        finally
        {
            CultureInfo.CurrentUICulture = culture;
        }
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [DataRow("decline")]
    [DataRow("cancel")]
    public async Task ARunThePersonDeclines_IsRefused_AndNeverReachesTheSource(string action)
    {
        var tools = new Tools { Listed = RunCatalog };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        var asked = await session.AskedAsync();
        await session.SendAsync(Answer(asked["id"], new JsonObject { ["action"] = action }.ToJsonString()));
        var answer = await session.NextAsync();

        StringAssert.Contains((string?)asked["params"]!["message"], "Module1.Add");
        Assert.AreEqual(2, (int)answer["id"]!);
        Assert.IsTrue((bool)answer["result"]!["isError"]!);
        Assert.IsEmpty(tools.Calls);
    }

    // "allow for this session" holds for every later run of the session: none is put to the person again.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ARunAllowedForTheSession_RunsAndIsNotAskedAgain()
    {
        var tools = new Tools { Listed = RunCatalog };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        var asked = await session.AskedAsync();
        await session.SendAsync(Answer(asked["id"], """{"action":"accept","content":{"allowForSession":true}}"""));
        var first = await session.NextAsync();
        await session.SendAsync(Call(3, RunTool));
        var second = await session.NextAsync();

        Assert.AreEqual((2, "ok"), ((int)first["id"]!, (string?)first["result"]!["content"]![0]!["text"]));
        Assert.AreEqual((3, "ok"), ((int)second["id"]!, (string?)second["result"]!["content"]![0]!["text"]));
        Assert.HasCount(2, tools.Calls);
    }

    // an accept that does not allow the session allows that run alone: the next one is put to the person again.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [DataRow("""{"action":"accept"}""")]
    [DataRow("""{"action":"accept","content":{"allowForSession":false}}""")]
    public async Task ARunAcceptedOnce_RunsAndTheNextIsAskedAgain(string accepted)
    {
        var tools = new Tools { Listed = RunCatalog };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        await session.SendAsync(Answer((await session.AskedAsync())["id"], accepted));
        var first = await session.NextAsync();
        await session.SendAsync(Call(3, RunTool));
        var askedAgain = await session.AskedAsync();

        Assert.AreEqual((2, "ok"), ((int)first["id"]!, (string?)first["result"]!["content"]![0]!["text"]));
        Assert.HasCount(1, tools.Calls);
        Assert.IsNotNull(askedAgain["id"]);
    }

    // the approval is for a run: a step of the debug session the person allowed is not put to them again. A step of another session, a tool that
    // starts a run (whatever its arguments say), and a new debug session are.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ADebugRunAllowed_ItsStepsAreNotAskedAgain_ANewRunIs()
    {
        // the start answers d1, the step d2: a step's own answer starts no run, so a step of d2 is still put to the person.
        var tools = new Tools
        {
            Listed = DebugCatalog,
            Answering = call => ToolCallResult.Of("ok", new JsonObject { ["session"] = call.Name == StartTool ? "d1" : "d2" }),
        };
        await using var session = await Session.InitializedAsync(tools, Eliciting);
        const string Declined = """{"action":"decline"}""";

        await session.SendAsync(Call(2, StartTool));
        await session.SendAsync(Answer((await session.AskedAsync())["id"], """{"action":"accept"}"""));
        var started = await session.NextAsync();
        await session.SendAsync(Call(3, StepTool, new JsonObject { ["session"] = "d1" }));
        var stepped = await session.NextAsync();
        await session.SendAsync(Call(4, StepTool, new JsonObject { ["session"] = "d2" }));
        await session.SendAsync(Answer((await session.AskedAsync())["id"], Declined));
        var otherStep = await session.NextAsync();
        await session.SendAsync(Call(5, RunTool, new JsonObject { ["session"] = "d1" }));
        await session.SendAsync(Answer((await session.AskedAsync())["id"], Declined));
        var run = await session.NextAsync();
        await session.SendAsync(Call(6, StartTool));
        var askedAgain = await session.AskedAsync();

        Assert.AreEqual((2, "ok"), ((int)started["id"]!, (string?)started["result"]!["content"]![0]!["text"]));
        Assert.AreEqual((3, "ok"), ((int)stepped["id"]!, (string?)stepped["result"]!["content"]![0]!["text"]));
        Assert.AreEqual((4, true), ((int)otherStep["id"]!, (bool)otherStep["result"]!["isError"]!));
        Assert.AreEqual((5, true), ((int)run["id"]!, (bool)run["result"]!["isError"]!));
        CollectionAssert.AreEqual(new[] { StartTool, StepTool }, tools.Calls.Select(call => call.Name).ToArray());
        Assert.IsNotNull(askedAgain["id"]);
    }

    // a tool the session's catalog did not have when it was listed, such as one an extension added since, is still put to the person.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ARunToolListedAfterTheSessionsList_IsStillPutToThePerson()
    {
        var tools = new Tools();
        await using var session = await Session.InitializedAsync(tools, Eliciting);
        await session.SendAsync(Call(2, CoreAssistantTools.References));
        await session.NextAsync();

        tools.Listed = RunCatalog;
        await session.SendAsync(Call(3, RunTool));
        var asked = await session.AskedAsync();

        StringAssert.Contains((string?)asked["params"]!["message"], "Module1.Add");
        Assert.HasCount(1, tools.Calls);
    }

    // a tool the source does not list even when listed again is refused as unknown, to a host that asks: it is neither put to the person nor called.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task AToolTheSourceDoesNotList_IsRefusedAsUnknown()
    {
        var tools = new Tools { Listed = RunCatalog };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, "run_tests"));
        var answer = await session.NextAsync();

        Assert.AreEqual((2, (int?)McpToolServer.InvalidParams), ((int)answer["id"]!, (int?)answer["error"]?["code"]), answer.ToJsonString());
        StringAssert.Contains((string?)answer["error"]!["message"], "run_tests");
        Assert.IsEmpty(tools.Calls);
    }

    // a call the host cancels while the person is asked withdraws the question: the host is told, and the call is not answered.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ARunCancelledWhileThePersonIsAsked_WithdrawsTheQuestion()
    {
        var tools = new Tools { Listed = RunCatalog };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        var asked = await session.AskedAsync();
        await session.SendAsync("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":2}}""");
        var withdrawn = await session.NextAsync();
        var answers = await session.EndAsync();

        Assert.AreEqual("notifications/cancelled", (string?)withdrawn["method"], withdrawn.ToJsonString());
        Assert.IsTrue(JsonNode.DeepEquals(asked["id"], withdrawn["params"]!["requestId"]), withdrawn.ToJsonString());
        Assert.IsEmpty(answers);
        Assert.IsEmpty(tools.Calls);
    }

    // a host that cannot ask the person, and a tool that runs no code, are not put to the person: the call goes through as it comes.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task OnlyARunToAHostThatAsks_IsPutToThePerson()
    {
        var readTools = new Tools { Listed = RunCatalog };
        var runTools = new Tools { Listed = RunCatalog };
        await using var eliciting = await Session.InitializedAsync(readTools, Eliciting);
        await using var notEliciting = await Session.InitializedAsync(runTools, NotEliciting);

        await eliciting.SendAsync(Call(2, CoreAssistantTools.References));
        var read = await eliciting.NextAsync();
        await notEliciting.SendAsync(Call(2, RunTool));
        var run = await notEliciting.NextAsync();

        Assert.AreEqual((2, "ok"), ((int)read["id"]!, (string?)read["result"]!["content"]![0]!["text"]));
        Assert.AreEqual((2, "ok"), ((int)run["id"]!, (string?)run["result"]!["content"]![0]!["text"]));
        Assert.HasCount(1, readTools.Calls);
        Assert.HasCount(1, runTools.Calls);
    }

    // a host that fails to ask has not had the run allowed: it is refused, naming what the host said.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ARunTheHostFailsToAskAbout_IsRefused()
    {
        var tools = new Tools { Listed = RunCatalog };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        var asked = await session.AskedAsync();
        await session.SendAsync(new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = asked["id"]!.DeepClone(),
            ["error"] = new JsonObject { ["code"] = -32601, ["message"] = "no dialogs here" },
        }.ToJsonString());
        var answer = await session.NextAsync();

        Assert.IsTrue((bool)answer["result"]!["isError"]!);
        StringAssert.Contains((string?)answer["result"]!["content"]![0]!["text"], "no dialogs here");
        Assert.IsEmpty(tools.Calls);
    }

    // a crash of a library the run calls in the serving process ends the run: the person asked to allow it sees which, on a line of their own.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ARunThatCallsLibrariesInProcess_NamesThem_WhenThePersonIsAsked()
    {
        var tools = new Tools { Listed = RunCatalog, InProcess = ["mylib", "other"] };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        var message = (string)(await session.AskedAsync())["params"]!["message"]!;

        var lines = message.Split('\n');
        Assert.HasCount(2, lines);
        StringAssert.Contains(lines[0], "Module1.Add");
        StringAssert.Contains(lines[1], "mylib, other");
        CollectionAssert.AreEqual(new[] { RunTool }, tools.InProcessAsked);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [DataRow(false, DisplayName = "a source that runs none in process")]
    [DataRow(true, DisplayName = "a source that leaves the method to the interface")]
    public async Task ARunThatCallsNoLibraryInProcess_IsAskedAboutOnOneLine(bool interfaceDefault)
    {
        var tools = new Tools { Listed = RunCatalog };
        await using var session = await Session.InitializedAsync(interfaceDefault ? new WithoutInProcessLibraries(tools) : tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        var message = (string)(await session.AskedAsync())["params"]!["message"]!;

        StringAssert.Contains(message, "Module1.Add");
        Assert.DoesNotContain("\n", message);
    }

    // only a call put to the person asks the source which libraries it runs in process: a read is not, nor a run the session allowed.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task OnlyACallPutToThePerson_AsksWhichLibrariesRunInProcess()
    {
        var tools = new Tools { Listed = RunCatalog, InProcess = ["mylib"] };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, CoreAssistantTools.References));
        await session.NextAsync();
        await session.SendAsync(Call(3, RunTool));
        await session.SendAsync(Answer((await session.AskedAsync())["id"], """{"action":"accept","content":{"allowForSession":true}}"""));
        await session.NextAsync();
        await session.SendAsync(Call(4, RunTool));
        await session.NextAsync();

        CollectionAssert.AreEqual(new[] { RunTool }, tools.InProcessAsked);
        Assert.HasCount(3, tools.Calls);
    }

    // a source that cannot say which libraries a run calls in process fails the call: the person is not asked about a run they cannot see whole.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task ASourceThatCannotSayWhichLibrariesRunInProcess_FailsTheCall_AndNothingRuns()
    {
        var tools = new Tools { Listed = RunCatalog, InProcessFailure = new InvalidOperationException("no answer from the platform") };
        await using var session = await Session.InitializedAsync(tools, Eliciting);

        await session.SendAsync(Call(2, RunTool));
        var answer = await session.NextAsync();

        Assert.AreEqual((2, -32603), ((int)answer["id"]!, (int)answer["error"]!["code"]!), answer.ToJsonString());
        StringAssert.Contains((string?)answer["error"]!["message"], "no answer from the platform");
        Assert.IsEmpty(tools.Calls);
    }

    private sealed class Tools : IAssistantToolSource
    {
        public Task Ready { get; init; } = Task.CompletedTask;
        public ToolsListResult Listed { get; set; } = Catalog;
        public ToolCallResult Answer { get; init; } = ToolCallResult.Of("ok");
        public Func<ToolCallParams, ToolCallResult>? Answering { get; init; }
        public Exception? Failure { get; init; }
        public bool Hold { get; init; }
        public List<ToolCallParams> Calls { get; } = [];
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task WaitForReadyAsync(CancellationToken cancellationToken) => Ready.WaitAsync(cancellationToken);

        public Task<ToolsListResult> ListAsync(CancellationToken cancellationToken) => Task.FromResult(Listed);

        public IReadOnlyList<string> InProcess { get; init; } = [];
        public Exception? InProcessFailure { get; init; }
        public List<string> InProcessAsked { get; } = [];

        public Task<InProcessLibrariesResult> InProcessLibrariesAsync(ToolCallParams call, CancellationToken cancellationToken)
        {
            lock (InProcessAsked)
            {
                InProcessAsked.Add(call.Name);
            }

            return InProcessFailure is { } failure ? Task.FromException<InProcessLibrariesResult>(failure)
                : Task.FromResult(new InProcessLibrariesResult { Libraries = InProcess });
        }

        public async Task<ToolCallResult> CallAsync(ToolCallParams call, CancellationToken cancellationToken)
        {
            lock (Calls)
            {
                Calls.Add(call);
            }

            if (Failure is not null)
            {
                throw Failure;
            }

            if (Hold)
            {
                Started.TrySetResult();
                try
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                finally
                {
                    Cancelled.TrySetResult();
                }
            }

            return Answering?.Invoke(call) ?? Answer;
        }
    }

    // a source that leaves InProcessLibrariesAsync to the interface: one written before it existed.
    private sealed class WithoutInProcessLibraries(Tools inner) : IAssistantToolSource
    {
        public Task WaitForReadyAsync(CancellationToken cancellationToken) => inner.WaitForReadyAsync(cancellationToken);

        public Task<ToolsListResult> ListAsync(CancellationToken cancellationToken) => inner.ListAsync(cancellationToken);

        public Task<ToolCallResult> CallAsync(ToolCallParams call, CancellationToken cancellationToken) => inner.CallAsync(call, cancellationToken);
    }

    // a host on one end of two pipes, the server on the other. The pipes are in memory, so a read waits without holding a thread: an anonymous pipe is
    // synchronous on Windows, and sessions run in parallel, each holding a thread of the pool on a read, starve the pool until the reads time out.
    private sealed class Session : IAsyncDisposable
    {
        private static readonly TimeSpan HangGuard = TimeSpan.FromSeconds(30);
        private readonly Pipe _toServerPipe = new();
        private readonly Pipe _fromServerPipe = new();
        private readonly Stream _toServer;
        private readonly Stream _serverInput;
        private readonly Stream _serverOutput;
        private readonly StreamReader _answers;
        private readonly Task _run;
        private bool _ended;

        private Session(IAssistantToolSource tools, McpLimits? limits)
        {
            _toServer = _toServerPipe.Writer.AsStream();
            _serverInput = _toServerPipe.Reader.AsStream();
            _serverOutput = _fromServerPipe.Writer.AsStream();
            _answers = new StreamReader(_fromServerPipe.Reader.AsStream(), new UTF8Encoding(false));
            var server = new McpToolServer(tools, Server, limits);
            _run = Task.Run(async () =>
            {
                try
                {
                    await server.RunAsync(_serverInput, _serverOutput, CancellationToken.None);
                }
                finally
                {
                    _serverOutput.Dispose();
                }
            });
        }

        public static Session Start(IAssistantToolSource tools, McpLimits? limits = null) => new(tools, limits);

        // a session the host has initialized with the message given, its answer read.
        public static async Task<Session> InitializedAsync(IAssistantToolSource tools, string initialize)
        {
            var session = Start(tools);
            await session.SendAsync(initialize);
            await session.NextAsync();
            return session;
        }

        public Task SendAsync(string message) => SendRawAsync(message + "\n");

        public async Task SendRawAsync(string text)
        {
            await _toServer.WriteAsync(Encoding.UTF8.GetBytes(text));
            await _toServer.FlushAsync();
        }

        public async Task<JsonObject> NextAsync()
            => JsonNode.Parse(await _answers.ReadLineAsync().WaitAsync(HangGuard) ?? throw new AssertFailedException("the server ended"))!.AsObject();

        // the next message, which must be the server putting the call to the person through the host.
        public async Task<JsonObject> AskedAsync()
        {
            var next = await NextAsync();
            Assert.AreEqual("elicitation/create", (string?)next["method"], next.ToJsonString());
            return next;
        }

        // closes the host's end, waits for the server to stop, and reads every answer it had not read yet.
        public async Task<IReadOnlyList<JsonObject>> EndAsync()
        {
            _ended = true;
            _toServer.Dispose();
            await _run.WaitAsync(HangGuard);
            var answers = new List<JsonObject>();
            while (await _answers.ReadLineAsync().WaitAsync(HangGuard) is { } line)
            {
                answers.Add(JsonNode.Parse(line)!.AsObject());
            }

            return answers;
        }

        public async ValueTask DisposeAsync()
        {
            if (!_ended)
            {
                _toServer.Dispose();
                await _run.WaitAsync(HangGuard);
            }

            _answers.Dispose();
            _serverInput.Dispose();
        }
    }
}
