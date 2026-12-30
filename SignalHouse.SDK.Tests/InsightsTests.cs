using System.Text;
using SignalHouse.SDK.Exceptions;
using SignalHouse.SDK.Models;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class InsightsTests
{
    private const string BaseUrl = "https://example.invalid";

    [Fact]
    public async Task Get_insight_report_sends_level_id_and_window()
    {
        var (client, handler) = CreateClient();

        await client.Insights.GetInsightReportAsync("campaign", groupId: "G0000001", id: "CABC123", windowDays: 30, options: new RequestOptions { Token = "session" });
        await client.Insights.GetInsightReportAsync("account", groupId: "G0000001");
        await client.Insights.GetInsightReportAsync("account", groupId: "G0000001", windowDays: 7, startDate: "2026-12-01", endDate: "2026-12-07", dateBounds: "day");

        Assert.Equal(
            new[]
            {
                $"{BaseUrl}/insights?groupId=G0000001&level=campaign&id=CABC123&windowDays=30",
                $"{BaseUrl}/insights?groupId=G0000001&level=account",
                $"{BaseUrl}/insights?groupId=G0000001&level=account&windowDays=7&startDate=2026-12-01&endDate=2026-12-07&dateBounds=day",
            },
            handler.Urls);
        Assert.All(handler.Methods, method => Assert.Equal(HttpMethod.Get, method));
        Assert.Equal("Bearer session", handler.Authorizations[0]);
    }

    [Fact]
    public async Task Get_insight_report_needs_level()
    {
        var (client, handler) = CreateClient();

        var error = await Assert.ThrowsAsync<ValidationException>(() => client.Insights.GetInsightReportAsync(null!, groupId: "G0000001"));

        Assert.Equal("level", error.ParameterName);
        Assert.Empty(handler.Urls);
    }

    [Fact]
    public async Task Get_reply_insights_joins_filter_lists_and_sends_each_carrier_as_its_own_key()
    {
        var (client, handler) = CreateClient();

        await client.Insights.GetReplyInsightsAsync(
            groupId: "G0000001",
            startDate: "2026-12-01",
            endDate: "2026-12-07",
            dateBounds: "exact",
            subgroupId: "S0000001",
            brandId: "BABC123",
            campaignId: "CABC123,CDEF456",
            phoneNumber: "+15555550100",
            carrier: ["AT&T Wireless", "Carrier, Inc."],
            channel: "tenDLC,tollFree",
            region: "US");

        Assert.Equal(
            $"{BaseUrl}/insights/replies?groupId=G0000001&startDate=2026-12-01&endDate=2026-12-07&dateBounds=exact"
                + "&subgroupId=S0000001&brandId=BABC123&campaignId=CABC123%2CCDEF456&phoneNumber=%2B15555550100"
                + "&channel=tenDLC%2CtollFree&region=US&carrier=AT%26T%20Wireless&carrier=Carrier%2C%20Inc.",
            Assert.Single(handler.Urls));
        Assert.Equal(HttpMethod.Get, Assert.Single(handler.Methods));
    }

    [Fact]
    public async Task Get_message_insight_sends_id_and_needs_it()
    {
        var (client, handler) = CreateClient();

        await client.Insights.GetMessageInsightAsync("6750f1c2a1b2c3d4e5f60718", groupId: "G0000001");
        var error = await Assert.ThrowsAsync<ValidationException>(() => client.Insights.GetMessageInsightAsync(null!, groupId: "G0000001"));

        Assert.Equal($"{BaseUrl}/insights/message?groupId=G0000001&id=6750f1c2a1b2c3d4e5f60718", Assert.Single(handler.Urls));
        Assert.Equal(HttpMethod.Get, Assert.Single(handler.Methods));
        Assert.Equal("id", error.ParameterName);
    }

    [Fact]
    public async Task Get_voice_insights_sends_its_periods_and_filters()
    {
        var (client, handler) = CreateClient();

        await client.Insights.GetVoiceInsightsAsync(
            groupId: "G0000001",
            startDate: "2026-12-08",
            endDate: "2026-12-14",
            previousStartDate: "2026-12-01",
            previousEndDate: "2026-12-07",
            direction: "OUTBOUND",
            callSource: "AI_VOICE",
            subgroupId: "S0000001",
            number: "15555550100",
            carrier: "Verizon");

        Assert.Equal(
            $"{BaseUrl}/insights/voice?groupId=G0000001&startDate=2026-12-08&endDate=2026-12-14&previousStartDate=2026-12-01"
            + "&previousEndDate=2026-12-07&direction=OUTBOUND&callSource=AI_VOICE&subgroupId=S0000001&number=15555550100&carrier=Verizon",
            Assert.Single(handler.Urls));
        Assert.Equal(HttpMethod.Get, Assert.Single(handler.Methods));
    }

    private static (SignalHouseClient Client, CaptureHandler Handler) CreateClient()
    {
        var handler = new CaptureHandler();
        return (new SignalHouseClient("default-key", BaseUrl, httpClient: new HttpClient(handler)), handler);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];

        public List<HttpMethod> Methods { get; } = [];

        public List<string?> Authorizations { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Urls.Add(request.RequestUri!.OriginalString);
            Methods.Add(request.Method);
            Authorizations.Add(request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            });
        }
    }
}
