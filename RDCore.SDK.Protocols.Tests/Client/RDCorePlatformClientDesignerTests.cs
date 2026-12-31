using RDCore.SDK.Client;
using RDCore.SDK.Platform.Protocol;
using System.Text.Json;

namespace RDCore.Tests.Client;

/// <summary>
/// The method and the parameters each of the client's designer requests sends.
/// </summary>
[TestClass]
public sealed class RDCorePlatformClientDesignerTests
{
    private static readonly Uri Form = new("file:///c:/w/Form1.xaml");

    [TestMethod]
    public async Task EachDesignerRequest_SendsItsMethodAndItsParameters()
    {
        var channel = new Channel();
        var client = new RDCorePlatformClient(channel);

        await client.DesignerShowAsync(new DesignerShowParams { Uri = Form, Text = "a" }, CancellationToken.None);
        await client.DesignerPropertiesAsync(new DesignerPropertiesParams { Uri = Form, Text = "b" }, CancellationToken.None);
        await client.DesignerToolboxAsync(CancellationToken.None);
        await client.DesignerEditAsync(new DesignerEditParams { Uri = Form, Text = "c" }, CancellationToken.None);
        await client.DesignerHandlerAsync(new DesignerHandlerParams { Uri = Form, Text = "d" }, CancellationToken.None);

        await client.DesignerEventsAsync(new DesignerEventsParams { Uri = Form, Text = "e" }, CancellationToken.None);
        await client.DesignerRenameAsync(new DesignerRenameParams { Uri = Form, Text = "f" }, CancellationToken.None);
        await client.DesignerNewFormAsync(new DesignerNewFormParams { Folder = Form }, CancellationToken.None);
        await client.DesignerFilesAsync(new DesignerFilesParams { Created = [Form] }, CancellationToken.None);
        await client.DesignerToolboxAsync(new DesignerToolboxParams { DesignerVersion = 5 }, CancellationToken.None);
        await client.DesignerDropAsync(new DesignerDropParams { Uri = Form, Text = "g" }, CancellationToken.None);
        await client.DesignerCopyAsync(new DesignerCopyParams { Uri = Form, Text = "h" }, CancellationToken.None);

        Assert.AreEqual(
            "rdcore/designer/show a, rdcore/designer/properties b, rdcore/designer/toolbox {}, rdcore/designer/edit c, rdcore/designer/handler d, "
            + "rdcore/designer/events e, rdcore/designer/rename f, rdcore/designer/newForm {\"folder\":\"file:///c:/w/Form1.xaml\",\"name\":null}, "
            + "rdcore/designer/files {\"created\":[\"file:///c:/w/Form1.xaml\"],\"deleted\":[]}, "
            + "rdcore/designer/toolbox {\"uri\":null,\"designerVersion\":5}, rdcore/designer/drop g, rdcore/designer/copy h",
            string.Join(", ", channel.Sent));
    }

    // Keeps what is sent: the method, with the document's text, or the whole of the parameters where they have none. Answers an empty result.
    private sealed class Channel : IRDCorePlatformChannel
    {
        public List<string> Sent { get; } = [];

        public Task<JsonElement?> SendRequestAsync(string method, JsonElement? parameters, CancellationToken token)
        {
            var sent = parameters is not { } p ? "nothing" : p.TryGetProperty("text", out var text) ? text.GetString() : p.GetRawText();
            Sent.Add($"{method} {sent}");
            return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(new { }));
        }

        public Task SendNotificationAsync(string method, JsonElement? parameters, CancellationToken token) => throw new NotSupportedException();

        public IDisposable OnRequest(string method, Func<JsonElement?, CancellationToken, Task<JsonElement?>> handler) => throw new NotSupportedException();

        public IDisposable OnNotification(string method, Func<JsonElement?, CancellationToken, Task> handler) => throw new NotSupportedException();
    }
}
