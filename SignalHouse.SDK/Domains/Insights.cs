using SignalHouse.SDK.Exceptions;
using SignalHouse.SDK.Models;

namespace SignalHouse.SDK.Domains;

/// <summary>
/// AI Insights reads on /insights: reports, what replies were about, and the AI read of one message. Rates in every
/// response are percentages, unrounded. responseRate is replies per 100 sends, so it goes above 100 when replies
/// outnumber sends. Text with emphasis is { text, highlights }, each highlight a
/// { start, end } range counted in Unicode code points (end exclusive), not UTF-16 chars, so slice it by rune. The
/// routes return 404 until AI Insights is enabled on the API.
/// </summary>
public sealed class InsightsDomain
{
    private readonly HttpClientWrapper _client;

    internal InsightsDomain(HttpClientWrapper client)
    {
        _client = client;
    }

    /// <summary>
    /// Get the AI Insights report for one campaign, brand, subgroup or the whole account, over 1, 7 or 30 days: the
    /// last ones, or your own dates with startDate and endDate. status is ready with figures, collecting while the
    /// scope has too little traffic or history, and disabled when AI Insights are off for the group. Without startDate
    /// and endDate, figures come from the hourly report (UTC days); generatedAt says when they were computed. With
    /// them, figures are read for your own dates and kept for 1 minute; if they are not read within 3 seconds, the
    /// server is too busy to read them, or the read fails, the hourly report comes back instead, with its own window
    /// and UTC trend days. With no hourly report yet, a collecting report comes back on your dates.
    /// Roles: api, admin, developer, billing, user. <c>GET /insights</c>
    /// </summary>
    /// <param name="level">What the report covers: "account", "subgroup", "brand" or "campaign". Required.</param>
    /// <param name="groupId">The Group ID.</param>
    /// <param name="id">The subgroup, brand or campaign ID. Required below the account level; null for account.</param>
    /// <param name="windowDays">The period in days: 1, 7 or 30. Null: 7. With startDate and endDate, the length they must span, give or take an hour: send 1 or 30 for a range of that length.</param>
    /// <param name="startDate">Start of the period on your own dates (ISO-8601 date or timestamp), not in the future. Send it with endDate, or neither. A date names a whole UTC day; for your own day, send timestamps with your UTC offset and dateBounds "exact".</param>
    /// <param name="endDate">End of the period, inclusive (ISO-8601 date or timestamp): no later than the end of today, and in "exact" mode not a midnight (end at 23:59:59.999). In "exact" mode its UTC offset sets the days of the daily trend.</param>
    /// <param name="dateBounds">"day" (each date widened to its whole UTC day) or "exact" (each timestamp as sent). Null: "day". Only with startDate and endDate.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>The report: level, id, name, registrationType, window, generatedAt, nextRefreshAt, status, collecting,
    /// outlook, confidence, volume, metrics, sentimentSeries, lead, summary, working, hurting, drivers, recommendations,
    /// templates, campaignsToWatch.</returns>
    /// <exception cref="ValidationException">level is null.</exception>
    public async Task<SignalHouseResponse> GetInsightReportAsync(
        string level,
        string? groupId = null,
        string? id = null,
        int? windowDays = null,
        string? startDate = null,
        string? endDate = null,
        string? dateBounds = null,
        RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "level", level } });

        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "level", level },
            { "id", id },
            { "windowDays", windowDays?.ToString() },
            { "startDate", startDate },
            { "endDate", endDate },
            { "dateBounds", dateBounds },
        });
        return await _client.RequestAsync($"/insights{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Get what the replies in a date range were about, with the same filters as GetAnalyticsAsync: counts, reply
    /// sentiment, themes by intent and up to 3 notable items, read live on every request. status is ready from 200
    /// scored replies, collecting below that, and disabled when AI Insights are off for the group.
    /// subgroupId, brandId, campaignId, phoneNumber and channel each accept a single value or a comma-separated list;
    /// carrier takes one name per entry. Roles: api, admin, developer, billing, user. <c>GET /insights/replies</c>
    /// </summary>
    /// <param name="groupId">The Group ID.</param>
    /// <param name="startDate">Start of the range (ISO-8601 date or timestamp). Required by the API.</param>
    /// <param name="endDate">End of the range (ISO-8601 date or timestamp). Required by the API. The range is at most 31 days.</param>
    /// <param name="dateBounds">"day" (each date widened to its whole UTC day) or "exact" (each timestamp as sent). Null: "day".</param>
    /// <param name="subgroupId">Filter by subgroup.</param>
    /// <param name="brandId">Filter by brand.</param>
    /// <param name="campaignId">Filter by campaign.</param>
    /// <param name="phoneNumber">Filter by your sending number.</param>
    /// <param name="carrier">Filter replies by carrier. Each name is sent as its own key, because a comma is read as part of the carrier name.</param>
    /// <param name="channel">Filter by channel: tenDLC, virtualLongCode, alphanumeric, tollFree, shortCode or p2p.</param>
    /// <param name="region">Filter by region, as on GetAnalyticsAsync.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>The summary: range, generatedAt, status, scope, replies, responses, optOuts, scoredReplies, sentiment,
    /// themes, notable.</returns>
    public async Task<SignalHouseResponse> GetReplyInsightsAsync(
        string? groupId = null,
        string? startDate = null,
        string? endDate = null,
        string? dateBounds = null,
        string? subgroupId = null,
        string? brandId = null,
        string? campaignId = null,
        string? phoneNumber = null,
        IEnumerable<string>? carrier = null,
        string? channel = null,
        string? region = null,
        RequestOptions? options = null)
    {
        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "startDate", startDate },
            { "endDate", endDate },
            { "dateBounds", dateBounds },
            { "subgroupId", subgroupId },
            { "brandId", brandId },
            { "campaignId", campaignId },
            { "phoneNumber", phoneNumber },
            { "channel", channel },
            { "region", region },
        }, new Dictionary<string, IEnumerable<string>?> { { "carrier", carrier } });
        return await _client.RequestAsync($"/insights/replies{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Get the AI read of one message, made live on every request. A reply gets its intent and, when matched, the
    /// message it answered; a sent message gets its template's figures for the last 7 days and the traits that work
    /// for or against it. status is ready or disabled. Roles: api, admin, developer, billing, user.
    /// <c>GET /insights/message</c>
    /// </summary>
    /// <param name="id">The message's _id. Required.</param>
    /// <param name="groupId">The Group ID.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>The read: messageId, direction, status, campaignId, campaignName, registrationType, intent, inReplyTo,
    /// template, traits.</returns>
    /// <exception cref="ValidationException">id is null.</exception>
    public async Task<SignalHouseResponse> GetMessageInsightAsync(
        string id,
        string? groupId = null,
        RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "id", id } });

        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "id", id },
        });
        return await _client.RequestAsync($"/insights/message{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Get what needs attention on a group's calls in a period, against the period before it: alerts, worst first, and a
    /// short AI summary of them. status is ready, collecting while the period has fewer than minCalls calls, and disabled
    /// when voice insights are off for the group. Roles: api, admin, developer, billing, user.
    /// <c>GET /insights/voice</c>
    /// </summary>
    /// <param name="groupId">The Group ID.</param>
    /// <param name="startDate">Start of the period (ISO-8601 date or timestamp). Required by the API. A timestamp is used as sent; a date names its whole UTC day.</param>
    /// <param name="endDate">End of the period, inclusive (ISO-8601 date or timestamp). Required by the API.</param>
    /// <param name="previousStartDate">Start of the period to compare with. Send it with previousEndDate, or neither. Null: the same length of time just before startDate.</param>
    /// <param name="previousEndDate">End of the period to compare with, inclusive; before startDate.</param>
    /// <param name="direction">Only "INBOUND" or "OUTBOUND" calls. Null: both.</param>
    /// <param name="callSource">Filter by call source, a comma-separated list like "AI_VOICE,WEBRTC".</param>
    /// <param name="subgroupId">Filter by subgroup.</param>
    /// <param name="number">Filter by phone number: matches part of either side of the call.</param>
    /// <param name="carrier">Filter by carrier.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>The read: status, groupId, range, generatedAt, totalCalls, minCalls, compared, summary, alerts.</returns>
    public async Task<SignalHouseResponse> GetVoiceInsightsAsync(
        string? groupId = null,
        string? startDate = null,
        string? endDate = null,
        string? previousStartDate = null,
        string? previousEndDate = null,
        string? direction = null,
        string? callSource = null,
        string? subgroupId = null,
        string? number = null,
        string? carrier = null,
        RequestOptions? options = null)
    {
        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "startDate", startDate },
            { "endDate", endDate },
            { "previousStartDate", previousStartDate },
            { "previousEndDate", previousEndDate },
            { "direction", direction },
            { "callSource", callSource },
            { "subgroupId", subgroupId },
            { "number", number },
            { "carrier", carrier },
        });
        return await _client.RequestAsync($"/insights/voice{qs}", HttpMethod.Get, options: options);
    }
}
