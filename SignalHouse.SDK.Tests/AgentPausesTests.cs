using System.Text;
using System.Text.Json;
using SignalHouse.SDK.Domains;
using SignalHouse.SDK.Models;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class AgentPausesTests
{
    private const string BaseUrl = "https://example.invalid";
    private const string Endpoint = "14195550100";
    private const string Contact = "19185550111";
    private const string PauseUrl = $"{BaseUrl}/agent/pauses/sms/{Endpoint}/{Contact}";

    [Fact]
    public async Task Resume_sends_the_expected_subgroup_in_the_query_only_when_set()
    {
        var (client, handler) = CreateClient();

        await client.Agents.ResumeAgentConversationAsync("sms", Endpoint, Contact, expectedSubgroupId: "S0000001");
        await client.Agents.ResumeAgentConversationAsync("sms", Endpoint, Contact);
        await client.Agents.ResumeAgentConversationAsync("sms", Endpoint, Contact, null);
        await client.Agents.ResumeAgentConversationAsync("sms", Endpoint, Contact, options: new RequestOptions());
        // Sent as is, so the API refuses it.
        await client.Agents.ResumeAgentConversationAsync("sms", Endpoint, Contact, expectedSubgroupId: "");

        Assert.Equal(
            new[]
            {
                $"DELETE {PauseUrl}?expectedSubgroupId=S0000001",
                $"DELETE {PauseUrl}",
                $"DELETE {PauseUrl}",
                $"DELETE {PauseUrl}",
                $"DELETE {PauseUrl}?expectedSubgroupId=",
            },
            handler.Requests);
        Assert.All(handler.Bodies, body => Assert.Null(body));
    }

    [Fact]
    public async Task Pause_sends_the_expected_subgroup_in_the_body()
    {
        var (client, handler) = CreateClient();

        await client.Agents.PauseAgentConversationAsync("sms", Endpoint, Contact, new Dictionary<string, object?>
        {
            { "reason", "human_reply" },
            { "expectedSubgroupId", "S0000001" },
        });
        await client.Agents.PauseAgentConversationAsync("sms", Endpoint, Contact);

        Assert.Equal(new[] { $"PUT {PauseUrl}", $"PUT {PauseUrl}" }, handler.Requests);
        using var body = JsonDocument.Parse(handler.Bodies[0]!);
        Assert.Equal("human_reply", body.RootElement.GetProperty("reason").GetString());
        Assert.Equal("S0000001", body.RootElement.GetProperty("expectedSubgroupId").GetString());
        Assert.Equal("{}", handler.Bodies[1]);
    }

    [Fact]
    public void The_original_resume_signature_stays_for_compiled_callers()
    {
        Type[] original = [typeof(string), typeof(string), typeof(string), typeof(RequestOptions)];

        Assert.NotNull(typeof(AgentsDomain).GetMethod(nameof(AgentsDomain.ResumeAgentConversationAsync), original));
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
