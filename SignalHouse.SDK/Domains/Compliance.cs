using System.Net.Http.Headers;
using SignalHouse.SDK.Exceptions;
using SignalHouse.SDK.Models;

namespace SignalHouse.SDK.Domains;

/// <summary>
/// Compliance cases on /compliance. Signal House opens a case when a carrier suspends one of your objects, a carrier
/// escalates a message, or Signal House needs something from you. You read your cases, answer their requirements and
/// upload files; only Signal House opens, works and closes them.
/// </summary>
public sealed class ComplianceDomain
{
    private readonly HttpClientWrapper _client;

    internal ComplianceDomain(HttpClientWrapper client)
    {
        _client = client;
    }

    /// <summary>
    /// List the compliance cases you can see, newest first. counts.waitingOnYou is the open cases with requirements
    /// still to answer. Null arguments are left out of the query. Roles: api, admin, developer, billing, user.
    /// </summary>
    /// <param name="groupId">A group you can view; null uses your active group.</param>
    /// <param name="status">OPEN, LIFT_REQUESTED or CLOSED.</param>
    /// <param name="stage">new, customer, ready, lift_requested or closed.</param>
    /// <param name="objectType">CAMPAIGN, BRAND, NUMBER, RCS_AGENT or SUBGROUP.</param>
    /// <param name="objectId">The object's ID.</param>
    /// <param name="subgroupId">Only cases in this subgroup.</param>
    /// <param name="suspended">true for cases with an open suspension, false for the rest.</param>
    /// <param name="from">Opened on or after this ISO 8601 time.</param>
    /// <param name="to">Opened on or before this ISO 8601 time.</param>
    /// <param name="sort">createdAt (the default), fixBy or severity.</param>
    /// <param name="page">Page number, from 1.</param>
    /// <param name="limit">Cases per page, 1-200.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>{ data, total, page, limit, totalPages, counts: { open, waitingOnYou } }.</returns>
    public async Task<SignalHouseResponse> GetCasesAsync(
        string? groupId = null,
        string? status = null,
        string? stage = null,
        string? objectType = null,
        string? objectId = null,
        string? subgroupId = null,
        bool? suspended = null,
        string? from = null,
        string? to = null,
        string? sort = null,
        int? page = null,
        int? limit = null,
        RequestOptions? options = null)
    {
        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "status", status },
            { "stage", stage },
            { "objectType", objectType },
            { "objectId", objectId },
            { "subgroupId", subgroupId },
            { "suspended", suspended?.ToString().ToLowerInvariant() },
            { "from", from },
            { "to", to },
            { "sort", sort },
            { "page", page?.ToString() },
            { "limit", limit?.ToString() },
        });
        return await _client.RequestAsync($"/compliance/cases{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Get one compliance case: its stage, suspensions, tickets and requirements.
    /// Roles: api, admin, developer, billing, user.
    /// </summary>
    /// <param name="caseId">The case ID (e.g. "CASE-…").</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>The case.</returns>
    /// <exception cref="ValidationException">caseId is null.</exception>
    public async Task<SignalHouseResponse> GetCaseAsync(
        string caseId,
        RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "caseId", caseId } });

        var safeCaseId = Uri.EscapeDataString(caseId);
        return await _client.RequestAsync($"/compliance/cases/{safeCaseId}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Answer one requirement with a note, files, or both. A RECORDS requirement needs a file or a note. Null
    /// arguments are left out of the body. Roles: api, admin, developer, user.
    /// </summary>
    /// <param name="caseId">The case ID (e.g. "CASE-…").</param>
    /// <param name="requirementId">The requirement ID (e.g. "CASE-…-n").</param>
    /// <param name="answer">What you did, up to 2,000 characters.</param>
    /// <param name="fileIds">Up to 10 fileIds from <see cref="UploadFileAsync"/>, on this case.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>The case.</returns>
    /// <exception cref="ValidationException">caseId or requirementId is null.</exception>
    public async Task<SignalHouseResponse> AnswerRequirementAsync(
        string caseId,
        string requirementId,
        string? answer = null,
        List<string>? fileIds = null,
        RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?>
        {
            { "caseId", caseId },
            { "requirementId", requirementId },
        });

        var body = new Dictionary<string, object?>();
        if (answer is not null)
        {
            body["answer"] = answer;
        }
        if (fileIds is not null)
        {
            body["fileIds"] = fileIds;
        }

        var safeCaseId = Uri.EscapeDataString(caseId);
        var safeRequirementId = Uri.EscapeDataString(requirementId);
        return await _client.RequestAsync($"/compliance/cases/{safeCaseId}/requirements/{safeRequirementId}", HttpMethod.Put, body, options);
    }

    /// <summary>
    /// Upload a file to a compliance case (multipart/form-data): CSV, XLSX, PDF, PNG, JPG or TXT, up to 10 MB. Pass
    /// the returned fileId in fileIds when you answer the requirement. Roles: api, admin, developer, user.
    /// </summary>
    /// <param name="caseId">The case the file answers.</param>
    /// <param name="file">The file stream to upload.</param>
    /// <param name="fileName">Filename for the upload. Defaults to the name of a FileStream, or "file" for any other stream. The API recognizes CSV and TXT files by the ".csv" or ".txt" extension.</param>
    /// <param name="requirementId">The requirement the file answers; null leaves it out.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>{ fileId, fileName, mimeType, size }.</returns>
    /// <exception cref="ValidationException">caseId or file is null.</exception>
    public async Task<SignalHouseResponse> UploadFileAsync(
        string caseId,
        Stream file,
        string? fileName = null,
        string? requirementId = null,
        RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?>
        {
            { "caseId", caseId },
            { "file", file },
        });

        var content = new MultipartFormDataContent();
        content.Add(new StringContent(caseId), "caseId");
        if (!string.IsNullOrEmpty(requirementId))
        {
            content.Add(new StringContent(requirementId), "requirementId");
        }
        var streamContent = new StreamContent(file);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(streamContent, "file", fileName ?? (file is FileStream fileStream ? Path.GetFileName(fileStream.Name) : "file"));

        return await _client.MultipartRequestAsync("/compliance/files", HttpMethod.Post, content, options);
    }

    /// <summary>
    /// Download a compliance file. The API sends the file's bytes with its MIME type.
    /// Roles: api, admin, developer, billing, user.
    /// </summary>
    /// <param name="fileId">The fileId <see cref="UploadFileAsync"/> returned.</param>
    /// <param name="options">Additional request options.</param>
    /// <exception cref="ValidationException">fileId is null.</exception>
    /// <returns>The file's exact bytes in Data, or a normalized API error.</returns>
    public async Task<SignalHouseFileResponse> GetFileAsync(
        string fileId,
        RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?> { { "fileId", fileId } });

        var safeFileId = Uri.EscapeDataString(fileId);
        return await _client.FileRequestAsync($"/compliance/files/{safeFileId}", options);
    }

    /// <summary>
    /// Get one entity's compliance measures for a range: counts, the period before, each measure against Signal
    /// House's lines, the 7-day health, the standing and, for your group, the open items. Null arguments are left out
    /// of the query. Roles: api, admin, developer, billing, user.
    /// </summary>
    /// <param name="groupId">A group you can view; null uses your active group.</param>
    /// <param name="scope">group (the default), subgroup, brand, campaign or number.</param>
    /// <param name="id">The subgroup, brand, campaign or number; required unless scope is group.</param>
    /// <param name="days">today, 7 (the default), 30 or 90; each counts today.</param>
    /// <param name="children">Also break the entity down by subgroup, brand, campaign or number.</param>
    /// <param name="options">Additional request options.</param>
    /// <param name="childrenSortBy">With children: name, standing, outbound, spamReportedNumbers, optOutRate, carrierFilteringRate, flaggedRate or optOutSends.</param>
    /// <param name="childrenSortOrder">Direction of childrenSortBy: asc or desc (the API default).</param>
    /// <param name="includeCallingTables">When true, also return calling: the numbers that placed calls, riskiest first, and the same calls per subgroup.</param>
    /// <returns>{ scope, id, groupId, days, window, updatedAt, entity, messaging, voice, health, standing, openItems?, children?, calling? }.</returns>
    public async Task<SignalHouseResponse> GetMeasuresAsync(
        string? groupId = null,
        string? scope = null,
        string? id = null,
        string? days = null,
        string? children = null,
        RequestOptions? options = null,
        string? childrenSortBy = null,
        string? childrenSortOrder = null,
        bool? includeCallingTables = null)
    {
        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "scope", scope },
            { "id", id },
            { "days", days },
            { "children", children },
            { "childrenSortBy", childrenSortBy },
            { "childrenSortOrder", childrenSortOrder },
            { "includeCallingTables", includeCallingTables?.ToString().ToLowerInvariant() },
        });
        return await _client.RequestAsync($"/compliance/measures{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Get daily message counts for one entity and its group, for a trend chart, with the entity's suspensions in the
    /// range. Null arguments are left out of the query. Roles: api, admin, developer, billing, user.
    /// </summary>
    /// <param name="groupId">A group you can view; null uses your active group.</param>
    /// <param name="scope">group (the default), subgroup, brand, campaign or number.</param>
    /// <param name="id">The subgroup, brand, campaign or number; required unless scope is group.</param>
    /// <param name="days">14, 30 (the default) or 90.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>{ scope, id, days, points, lines, suspensions }.</returns>
    public async Task<SignalHouseResponse> GetMeasureSeriesAsync(
        string? groupId = null,
        string? scope = null,
        string? id = null,
        string? days = null,
        RequestOptions? options = null)
    {
        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "scope", scope },
            { "id", id },
            { "days", days },
        });
        return await _client.RequestAsync($"/compliance/measures/series{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Get the compliance standing of each item on one page of a list, from one request. Numbers also return
    /// calls: { places, blocked, labels }. Roles: api, admin, developer, billing, user.
    /// </summary>
    /// <param name="level">subgroup, brand, campaign or number.</param>
    /// <param name="ids">Up to 100 ids of that level, sent as one comma-separated value.</param>
    /// <param name="groupId">A group you can view; null uses your active group.</param>
    /// <param name="days">today, 7 (the default), 30 or 90.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>{ days, statuses }, keyed by id.</returns>
    /// <exception cref="ValidationException">level or ids is null.</exception>
    public async Task<SignalHouseResponse> GetStatusesAsync(
        string level,
        List<string> ids,
        string? groupId = null,
        string? days = null,
        RequestOptions? options = null)
    {
        HttpClientWrapper.Require(new Dictionary<string, object?>
        {
            { "level", level },
            { "ids", ids },
        });

        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "level", level },
            { "ids", string.Join(",", ids) },
            { "days", days },
        });
        return await _client.RequestAsync($"/compliance/statuses{qs}", HttpMethod.Get, options: options);
    }

    /// <summary>
    /// Get the messages Signal House's content check stopped before sending, newest first. The recipient shows only
    /// its last 4 digits. Null arguments are left out of the query. Roles: api, admin, developer, billing, user.
    /// </summary>
    /// <param name="groupId">A group you can view; null uses your active group.</param>
    /// <param name="days">today, 7 (the default), 30 or 90.</param>
    /// <param name="category">Only this reason, for example Phishing.</param>
    /// <param name="page">Page number, from 1.</param>
    /// <param name="limit">Messages per page, 1-100.</param>
    /// <param name="options">Additional request options.</param>
    /// <returns>{ data, total, page, limit, totalPages, categories, counts }.</returns>
    public async Task<SignalHouseResponse> GetFlaggedMessagesAsync(
        string? groupId = null,
        string? days = null,
        string? category = null,
        int? page = null,
        int? limit = null,
        RequestOptions? options = null)
    {
        var qs = HttpClientWrapper.GetQueryString(new Dictionary<string, string?>
        {
            { "groupId", groupId },
            { "days", days },
            { "category", category },
            { "page", page?.ToString() },
            { "limit", limit?.ToString() },
        });
        return await _client.RequestAsync($"/compliance/flagged{qs}", HttpMethod.Get, options: options);
    }
}
