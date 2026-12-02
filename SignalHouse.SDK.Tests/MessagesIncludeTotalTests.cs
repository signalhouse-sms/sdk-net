using System.Text;
using SignalHouse.SDK.Domains;
using SignalHouse.SDK.Models;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class MessagesIncludeTotalTests
{
    private const string BaseUrl = "https://example.invalid";

    [Fact]
    public async Task IncludeTotal_overloads_send_it_and_the_original_overloads_do_not()
    {
        var (client, handler) = CreateClient();

        await client.Messages.GetMessagesAsync(groupId: "G1");
        await client.Messages.GetMessagesAsync(includeTotal: true, groupId: "G1");
        await client.Messages.GetMessagesAsync(includeTotal: false, groupId: "G1");
        await client.Messages.GetDncRecordsAsync(groupId: "G1");
        await client.Messages.GetDncRecordsAsync(includeTotal: true, groupId: "G1");

        Assert.Equal(
            new[]
            {
                $"{BaseUrl}/message?groupId=G1",
                $"{BaseUrl}/message?groupId=G1&includeTotal=true",
                $"{BaseUrl}/message?groupId=G1",
                $"{BaseUrl}/message/dnc?groupId=G1",
                $"{BaseUrl}/message/dnc?groupId=G1&includeTotal=true",
            },
            handler.Urls);
    }

    [Fact]
    public void The_original_signatures_stay_for_compiled_callers()
    {
        var s = typeof(string);
        var i = typeof(int?);
        var o = typeof(RequestOptions);
        Type[] messages =
        [
            s, s, s, s, s, s, s, s, s, s, s, s, s, s, s, s, i, i, s, s, o,
            s, s, s, s, s, s, i, s, s, s, s, typeof(bool?),
        ];
        Type[] dncRecords = [s, s, s, s, s, s, s, s, i, i, s, s, s, o, s, s, s, s];

        Assert.NotNull(typeof(MessagesDomain).GetMethod(nameof(MessagesDomain.GetMessagesAsync), messages));
        Assert.NotNull(typeof(MessagesDomain).GetMethod(nameof(MessagesDomain.GetDncRecordsAsync), dncRecords));
    }

    private static (SignalHouseClient Client, CaptureHandler Handler) CreateClient()
    {
        var handler = new CaptureHandler();
        return (new SignalHouseClient("default-key", BaseUrl, httpClient: new HttpClient(handler)), handler);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Urls.Add(request.RequestUri!.OriginalString);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            });
        }
    }
}
