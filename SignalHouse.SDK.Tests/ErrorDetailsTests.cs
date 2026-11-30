using System.Net;
using System.Text;
using SignalHouse.SDK;
using SignalHouse.SDK.Models;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class ErrorDetailsTests
{
    [Fact]
    public async Task Cap_exceeded_429_surfaces_details()
    {
        const string body = "{\"error\":\"Connector cap exceeded\",\"details\":{\"code\":\"CONNECTOR_CAP_EXCEEDED\",\"cap\":\"hourly\",\"limit\":100,\"retryAfterSeconds\":1800}}";

        var response = await Send(HttpStatusCode.TooManyRequests, body);

        Assert.False(response.Success);
        Assert.Equal(429, response.Status);
        Assert.Equal("Connector cap exceeded", response.Error);
        Assert.NotNull(response.Details);
        Assert.Equal("CONNECTOR_CAP_EXCEEDED", response.Details!.Value.GetProperty("code").GetString());
        Assert.Equal(1800, response.Details!.Value.GetProperty("retryAfterSeconds").GetInt32());
    }

    [Fact]
    public async Task Cap_unavailable_503_surfaces_details()
    {
        const string body = "{\"error\":\"Cap check unavailable\",\"details\":{\"code\":\"CONNECTOR_CAP_UNAVAILABLE\",\"retryAfterSeconds\":30}}";

        var response = await Send(HttpStatusCode.ServiceUnavailable, body);

        Assert.Equal(503, response.Status);
        Assert.Equal("Cap check unavailable", response.Error);
        Assert.NotNull(response.Details);
        Assert.Equal("CONNECTOR_CAP_UNAVAILABLE", response.Details!.Value.GetProperty("code").GetString());
        Assert.Equal(30, response.Details!.Value.GetProperty("retryAfterSeconds").GetInt32());
    }

    [Fact]
    public async Task Error_body_without_details_leaves_details_null()
    {
        var response = await Send(HttpStatusCode.BadRequest, "{\"error\":\"Bad thing\"}");

        Assert.Equal("Bad thing", response.Error);
        Assert.Null(response.Details);
    }

    private static async Task<SignalHouseResponse> Send(HttpStatusCode status, string body)
    {
        var client = new SignalHouseClient("default-key", "https://example.invalid", httpClient: new HttpClient(new FixedHandler(status, body)));
        return await client.Voice.PushCredentials.ListAsync();
    }

    private sealed class FixedHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
