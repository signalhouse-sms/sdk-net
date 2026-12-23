using System.Text;
using SignalHouse.SDK.Models;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class MaxQueueSecondsTests
{
    [Fact]
    public async Task Max_queue_seconds_goes_on_the_wire_only_when_set()
    {
        var handler = new BodyHandler();
        var client = new SignalHouseClient("default-key", "https://example.invalid", httpClient: new HttpClient(handler));
        var to = new List<string> { "15550000002" };

        await client.Messages.SendSmsAsync("15550000001", to, "hi", null, false, false, 120);
        await client.Messages.SendMmsAsync("15550000001", to, "hi", null, null, false, true, false, 120);
        await client.Messages.SendGroupMessageAsync("15550000001", to, "hi", null, null, false, true, false, 120);
        await client.Messages.SendSmsAsync("15550000001", to, "hi", null, false, false);
        await client.Messages.SendMmsAsync("15550000001", to, "hi", null, null, false, true, false);
        await client.Messages.SendGroupMessageAsync("15550000001", to, "hi", null, null, false, true, false);

        Assert.Contains("\"maxQueueSeconds\":120", handler.Bodies[0]);
        Assert.Contains("maxQueueSeconds", handler.Bodies[1]);
        Assert.Contains("maxQueueSeconds", handler.Bodies[2]);
        Assert.All(handler.Bodies.Skip(3), body => Assert.DoesNotContain("maxQueueSeconds", body));
    }

    private sealed class BodyHandler : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            };
        }
    }
}
