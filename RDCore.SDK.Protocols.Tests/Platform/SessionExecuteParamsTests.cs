using System.Text.Json;
using RDCore.SDK.Client;
using RDCore.SDK.Platform.Protocol;

namespace RDCore.Tests.Platform;

/// <summary>
/// The members a request to run a procedure writes on the wire.
/// </summary>
[TestClass]
public sealed class SessionExecuteParamsTests
{
    [TestMethod]
    [DataRow("source", true)]
    [DataRow("moduleName", true)]
    [DataRow("entryPoint", true)]
    [DataRow("debug", true)]
    [DataRow("sessionModule", true)]
    [DataRow("immediate", false, DisplayName = "no immediate: a statement at a stop is rdcore/session/debug/execute")]
    public void ARunRequest_WritesItsMembers(string member, bool written)
    {
        var wire = JsonSerializer.SerializeToElement(new SessionExecuteParams(), RDCorePlatformJson.Options);

        Assert.AreEqual(written, wire.TryGetProperty(member, out _));
    }
}
