using System.Text;
using SignalHouse.SDK.Exceptions;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class CnpCampaignsTests
{
    private const string BaseUrl = "https://example.invalid";

    [Fact]
    public async Task Get_group_cnp_campaigns_reads_the_group_page()
    {
        var (client, handler) = CreateClient();

        await client.Campaigns.GetGroupCnpCampaignsAsync("G0000001", page: 2, limit: 50);
        await client.Campaigns.GetGroupCnpCampaignsAsync("G/1");

        Assert.Equal(
            new[] { $"GET {BaseUrl}/campaign/cnp/group/G0000001?page=2&limit=50", $"GET {BaseUrl}/campaign/cnp/group/G%2F1" },
            handler.Requests);
        Assert.Equal(new string?[] { null, null }, handler.Bodies);
    }

    [Fact]
    public async Task Get_group_cnp_campaigns_rejects_a_missing_group_before_sending()
    {
        var (client, handler) = CreateClient();

        Assert.Equal("groupId", (await Assert.ThrowsAsync<ValidationException>(() => client.Campaigns.GetGroupCnpCampaignsAsync(null!))).ParameterName);
        Assert.Empty(handler.Requests);
    }

    private static (SignalHouseClient Client, CaptureHandler Handler) CreateClient()
    {
        var handler = new CaptureHandler();
        return (new SignalHouseClient("default-key", BaseUrl, httpClient: new HttpClient(handler)), handler);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        public List<string?> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.OriginalString}");
            Bodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            };
        }
    }
}
