using System.Net;
using SignalHouse.SDK;
using SignalHouse.SDK.Exceptions;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class VoiceWebhooksTests
{
    private const string Id = "11111111-1111-4111-8111-111111111111";
    private const string Endpoints = "https://example.invalid/voice/api/v1/webhooks/endpoints";
    private const string Deliveries = "https://example.invalid/voice/api/v1/webhooks/deliveries";

    [Fact]
    public async Task Voice_webhook_endpoints_map_to_the_webhooks_routes()
    {
        var (client, handler) = CreateClient();
        var webhooks = client.Voice.Webhooks;
        var endpoint = new Dictionary<string, object?>
        {
            ["name"] = "Call log",
            ["url"] = "https://hooks.example.com/voice",
            ["eventTypes"] = new[] { "call.completed", "call.missed" },
        };

        await webhooks.CreateEndpointAsync(endpoint);
        await webhooks.ListEndpointsAsync();
        await webhooks.GetEndpointAsync(Id);
        await webhooks.UpdateEndpointAsync(Id, new Dictionary<string, object?> { ["enabled"] = false });
        await webhooks.RotateEndpointSecretAsync(Id);
        await webhooks.DeleteEndpointAsync(Id);

        Assert.Collection(handler.Requests,
            r => Assert.Equal(("POST", Endpoints, "{\"name\":\"Call log\",\"url\":\"https://hooks.example.com/voice\",\"eventTypes\":[\"call.completed\",\"call.missed\"]}"), (r.Method, r.Url, r.Body)),
            r => Assert.Equal(("GET", Endpoints, (string?)null), (r.Method, r.Url, r.Body)),
            r => Assert.Equal(("GET", $"{Endpoints}/{Id}", (string?)null), (r.Method, r.Url, r.Body)),
            r => Assert.Equal(("PUT", $"{Endpoints}/{Id}", "{\"enabled\":false}"), (r.Method, r.Url, r.Body)),
            r => Assert.Equal(("POST", $"{Endpoints}/{Id}/rotate-secret", "{}"), (r.Method, r.Url, r.Body)),
            r => Assert.Equal(("DELETE", $"{Endpoints}/{Id}", (string?)null), (r.Method, r.Url, r.Body)));
    }

    [Fact]
    public async Task Update_sends_a_null_failover_url_to_remove_it_and_escapes_the_id()
    {
        var (client, handler) = CreateClient();

        await client.Voice.Webhooks.UpdateEndpointAsync("a/b", new Dictionary<string, object?> { ["failoverUrl"] = null });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(("PUT", $"{Endpoints}/a%2Fb", "{\"failoverUrl\":null}"), (request.Method, request.Url, request.Body));
    }

    [Fact]
    public async Task Voice_webhook_deliveries_send_their_filters_as_snake_case_query_parameters()
    {
        var (client, handler) = CreateClient();
        var webhooks = client.Voice.Webhooks;

        await webhooks.ListDeliveriesAsync();
        await webhooks.ListDeliveriesAsync(endpointId: Id, eventId: "evt-1", page: 2, limit: 50);

        Assert.Collection(handler.Requests,
            r => Assert.Equal(("GET", Deliveries), (r.Method, r.Url)),
            r => Assert.Equal(("GET", $"{Deliveries}?endpoint_id={Id}&event_id=evt-1&page=2&limit=50"), (r.Method, r.Url)));
    }

    [Fact]
    public async Task Voice_webhook_endpoints_require_their_parameters()
    {
        var (client, handler) = CreateClient();
        var webhooks = client.Voice.Webhooks;

        var create = await Assert.ThrowsAsync<ValidationException>(() => webhooks.CreateEndpointAsync(null!));
        Assert.Equal("endpointData", create.ParameterName);
        var get = await Assert.ThrowsAsync<ValidationException>(() => webhooks.GetEndpointAsync(null!));
        Assert.Equal("id", get.ParameterName);
        var update = await Assert.ThrowsAsync<ValidationException>(() => webhooks.UpdateEndpointAsync(Id, null!));
        Assert.Equal("endpointData", update.ParameterName);
        var rotate = await Assert.ThrowsAsync<ValidationException>(() => webhooks.RotateEndpointSecretAsync(null!));
        Assert.Equal("id", rotate.ParameterName);
        await Assert.ThrowsAsync<ValidationException>(() => webhooks.DeleteEndpointAsync(null!));
        Assert.Empty(handler.Requests);
    }

    private static (SignalHouseClient Client, CaptureHandler Handler) CreateClient()
    {
        var handler = new CaptureHandler();
        return (new SignalHouseClient("default-key", "https://example.invalid", httpClient: new HttpClient(handler)), handler);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public List<CapturedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new CapturedRequest(
                request.Method.Method,
                request.RequestUri!.AbsoluteUri,
                request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") };
        }
    }

    private sealed record CapturedRequest(string Method, string Url, string? Body);
}
