using SignalHouse.SDK.Models;

namespace SignalHouse.SDK.Domains.Voice;

/// <summary>
/// Voice webhooks — the endpoints the Voice service sends call, recording and
/// conference events to. Events cover every call on the account, however the
/// number is routed (softphone, forwarding, call flows, programmable call control).
/// Each delivery is signed exactly like the messaging API's webhooks:
/// <c>X-SignalHouse-Signature</c> is the hex HMAC-SHA256 of
/// <c>"&lt;X-SignalHouse-Timestamp&gt;.&lt;raw body&gt;"</c>, keyed with the endpoint's
/// signing secret. Calls the Voice service mounted under /voice. Accessed via
/// <c>client.Voice.Webhooks</c>.
/// </summary>
public sealed class VoiceWebhooksDomain
{
    private readonly HttpClientWrapper _client;

    internal VoiceWebhooksDomain(HttpClientWrapper client)
    {
        _client = client;
    }

    /// <summary>
    /// Register an endpoint. The response includes its signing secret, shown only here
    /// and on <see cref="RotateEndpointSecretAsync"/>. Keys (camelCase): <c>name</c>
    /// (a label, 1–255 characters), <c>url</c> (where to send events: a public http(s)
    /// URL), <c>failoverUrl</c> (optional; tried when <c>url</c> doesn't accept an event,
    /// and a delivery there counts as delivered), <c>eventTypes</c> (the events to send,
    /// e.g. <c>["call.completed", "call.missed", "recording.ready"]</c>; call events are
    /// call.ringing, call.answered, call.completed, call.failed, call.busy,
    /// call.no_answer, call.canceled and call.missed, plus gather.ended,
    /// recording.ready, recording.completed, transcription.completed,
    /// conference.created, conference.participant.joined,
    /// conference.participant.left and conference.ended), <c>timeoutSeconds</c>
    /// (optional; seconds to wait for a response, 1–60, default 30; at most 10 are
    /// used per attempt).
    /// Returns <c>{ success, data: { id, name, url, failoverUrl, eventTypes, enabled, timeoutSeconds, signingSecret, createdAt, updatedAt } }</c> (201).
    /// <c>POST /voice/api/v1/webhooks/endpoints</c>.
    /// </summary>
    public async Task<SignalHouseResponse> CreateEndpointAsync(IDictionary<string, object?> endpointData, RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "endpointData", endpointData } });
        return await _client.RequestAsync("/voice/api/v1/webhooks/endpoints", HttpMethod.Post, endpointData, options);
    }

    /// <summary>
    /// List the account's endpoints (without signing secrets).
    /// Returns <c>{ success, data: [{ id, name, url, failoverUrl, eventTypes, enabled, timeoutSeconds, deliveryCount, createdAt, updatedAt }] }</c>.
    /// <c>GET /voice/api/v1/webhooks/endpoints</c>.
    /// </summary>
    public async Task<SignalHouseResponse> ListEndpointsAsync(RequestOptions? options = null)
        => await _client.RequestAsync("/voice/api/v1/webhooks/endpoints", HttpMethod.Get, options: options);

    /// <summary>
    /// Get one endpoint and its 20 most recent delivery attempts (without its signing secret).
    /// Returns <c>{ success, data: { ...endpoint, deliveries: [{ id, eventId, attempt, responseStatus, deliveredAt }] } }</c>.
    /// <c>GET /voice/api/v1/webhooks/endpoints/:id</c>.
    /// </summary>
    public async Task<SignalHouseResponse> GetEndpointAsync(string id, RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "id", id } });
        var safeId = Uri.EscapeDataString(id);
        return await _client.RequestAsync($"/voice/api/v1/webhooks/endpoints/{safeId}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Change an endpoint. Only the fields given change. Keys (camelCase, all optional):
    /// <c>name</c>, <c>url</c>, <c>failoverUrl</c> (a new failover URL, or null to remove
    /// it), <c>eventTypes</c> (replaces the list), <c>enabled</c> (false stops deliveries
    /// without deleting the endpoint), <c>timeoutSeconds</c> (1–60).
    /// Returns <c>{ success, data: { ...endpoint } }</c>.
    /// <c>PUT /voice/api/v1/webhooks/endpoints/:id</c>.
    /// </summary>
    public async Task<SignalHouseResponse> UpdateEndpointAsync(string id, IDictionary<string, object?> endpointData, RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "id", id }, { "endpointData", endpointData } });
        var safeId = Uri.EscapeDataString(id);
        return await _client.RequestAsync($"/voice/api/v1/webhooks/endpoints/{safeId}", HttpMethod.Put, endpointData, options);
    }

    /// <summary>
    /// Delete an endpoint and its delivery history.
    /// Returns <c>{ success, data: { deleted: true } }</c>.
    /// <c>DELETE /voice/api/v1/webhooks/endpoints/:id</c>.
    /// </summary>
    public async Task<SignalHouseResponse> DeleteEndpointAsync(string id, RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "id", id } });
        var safeId = Uri.EscapeDataString(id);
        return await _client.RequestAsync($"/voice/api/v1/webhooks/endpoints/{safeId}", HttpMethod.Delete, options: options);
    }

    /// <summary>
    /// Replace an endpoint's signing secret. The old secret stops working immediately.
    /// Sends an empty JSON body. Returns <c>{ success, data: { id, name, signingSecret } }</c>.
    /// <c>POST /voice/api/v1/webhooks/endpoints/:id/rotate-secret</c>.
    /// </summary>
    public async Task<SignalHouseResponse> RotateEndpointSecretAsync(string id, RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "id", id } });
        var safeId = Uri.EscapeDataString(id);
        return await _client.RequestAsync($"/voice/api/v1/webhooks/endpoints/{safeId}/rotate-secret", HttpMethod.Post, EmptyBody(), options);
    }

    /// <summary>
    /// List delivery attempts, newest first: the request sent and the response received.
    /// Every filter is optional and sent as a snake_case query parameter; unset ones are left out.
    /// Returns <c>{ success, data: [{ id, webhookEndpointId, eventId, attempt, requestHeaders, requestBody, responseStatus, responseBody, deliveredAt, webhookEndpoint }], page, limit, total }</c>.
    /// <c>GET /voice/api/v1/webhooks/deliveries</c>.
    /// </summary>
    /// <param name="endpointId">Only deliveries to this endpoint (sent as <c>endpoint_id</c>).</param>
    /// <param name="eventId">Only attempts for this event, the <c>meta.event_id</c> of a delivery (sent as <c>event_id</c>).</param>
    /// <param name="page">Page number, from 1.</param>
    /// <param name="limit">Page size, 1–100 (default 20).</param>
    /// <param name="options">Authentication and additional request headers.</param>
    public async Task<SignalHouseResponse> ListDeliveriesAsync(
        string? endpointId = null,
        string? eventId = null,
        int? page = null,
        int? limit = null,
        RequestOptions? options = null)
    {
        var parameters = new Dictionary<string, string?>
        {
            ["endpoint_id"] = string.IsNullOrEmpty(endpointId) ? null : endpointId,
            ["event_id"] = string.IsNullOrEmpty(eventId) ? null : eventId,
            ["page"] = page?.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["limit"] = limit?.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        var qs = HttpClientWrapper.GetQueryString(parameters);
        return await _client.RequestAsync($"/voice/api/v1/webhooks/deliveries{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// The empty JSON object <see cref="RotateEndpointSecretAsync"/> sends, as the
    /// input-less voice POSTs do: the Voice service rejects a request that declares
    /// JSON but has no body.
    /// </summary>
    private static Dictionary<string, object?> EmptyBody() => new();
}
