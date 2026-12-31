using RDCore.SDK.Client;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Platform.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RDCore.Tests.Platform;

/// <summary>
/// The JSON of a build's result, which a client that is not .NET reads by hand.
/// </summary>
[TestClass]
public sealed class BuildResultTests
{
    [TestMethod]
    public void AResult_HasItsErrors_WithAndWithoutAPlace()
    {
        var result = new BuildResult
        {
            Reason = BuildReason.CompileErrors, Folder = "c:/w/bin", Messages = ["Nothing was built."],
            Errors = [new BuildError { File = "c:/w/A.bas", Range = new SourceRange(1, 2, 1, 5), Code = "VBC00013", Message = "wrong" }, new BuildError { Message = "none" }],
        };

        var written = JsonSerializer.Serialize(result, RDCorePlatformJson.Options);

        Assert.IsTrue(JsonNode.DeepEquals(JsonNode.Parse("""
            {"succeeded":false,"reason":"compileErrors","folder":"c:/w/bin","program":null,"messages":["Nothing was built."],"errors":[
             {"file":"c:/w/A.bas","range":{"start":{"line":1,"character":2},"end":{"line":1,"character":5},"isEmpty":false},"code":"VBC00013","message":"wrong"},
             {"file":null,"range":null,"code":"","message":"none"}]}
            """), JsonNode.Parse(written)), written);
        Assert.AreEqual(written, JsonSerializer.Serialize(JsonSerializer.Deserialize<BuildResult>(written, RDCorePlatformJson.Options), RDCorePlatformJson.Options));
    }

    [TestMethod]
    [DataRow("""{"reason":"built","program":"c:/w/bin/A.exe"}""", BuildReason.Built, true)]
    [DataRow("""{"reason":"compileErrors"}""", BuildReason.CompileErrors, false)]
    [DataRow("""{"reason":"programInUse"}""", BuildReason.ProgramInUse, false)]
    [DataRow("""{"reason":"refused"}""", BuildReason.Refused, false)]
    [DataRow("""{"reason":"failed"}""", BuildReason.Failed, false)]
    [DataRow("""{"reason":"later","succeeded":true}""", BuildReason.Failed, false, DisplayName = "a reason this version does not have")]
    [DataRow("{}", BuildReason.Failed, false, DisplayName = "no reason")]
    public void AReason_IsReadByName_AndOnlyBuiltIsASuccess(string json, BuildReason reason, bool succeeded)
    {
        var result = JsonSerializer.Deserialize<BuildResult>(json, RDCorePlatformJson.Options)!;

        Assert.AreEqual((reason, succeeded), (result.Reason, result.Succeeded));
        Assert.IsEmpty(result.Errors);
    }
}
