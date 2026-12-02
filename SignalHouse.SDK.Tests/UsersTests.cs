using System.Text;
using Xunit;

namespace SignalHouse.SDK.Tests;

public sealed class UsersTests
{
    private const string BaseUrl = "https://example.invalid";

    private const string Filters = "groupIds=G1&groupIds=G2&subgroupIds=S1&status=active&status=inactive";

    [Fact]
    public async Task Get_users_sends_each_list_filter_value_as_its_own_key()
    {
        var (client, handler) = CreateClient();

        await client.Users.Admin!.GetUsersWithFiltersAsync(groupIds: ["G1", "G2"], subgroupIds: ["S1"], status: ["active", "inactive"]);
        await client.Users.GetUsersWithFiltersAsync(groupIds: ["G1", "G2"], subgroupIds: ["S1"], status: ["active", "inactive"]);

        Assert.Equal(new[] { $"{BaseUrl}/user?{Filters}", $"{BaseUrl}/user?{Filters}" }, handler.Urls);
    }

    [Fact]
    public async Task Get_users_without_list_filters_is_unchanged()
    {
        var (client, handler) = CreateClient();

        await client.Users.Admin!.GetUsersWithFiltersAsync(email: "a@b.co", groupIds: []);
        await client.Users.GetUsersAsync(groupId: "G0000001");

        Assert.Equal(new[] { $"{BaseUrl}/user?email=a%40b.co", $"{BaseUrl}/user?groupId=G0000001" }, handler.Urls);
    }

    [Fact]
    public async Task Get_user_filter_options_sends_search_and_limit()
    {
        var (client, handler) = CreateClient();

        await client.Users.Admin!.GetUserFilterOptionsAsync(search: "acme", limit: 50);
        await client.Users.Admin!.GetUserFilterOptionsAsync();

        Assert.Equal(
            new[] { $"{BaseUrl}/user/filter-options?search=acme&limit=50", $"{BaseUrl}/user/filter-options" },
            handler.Urls);
    }

    private static (SignalHouseClient Client, CaptureHandler Handler) CreateClient()
    {
        var handler = new CaptureHandler();
        return (new SignalHouseClient("default-key", BaseUrl, enableAdmin: true, httpClient: new HttpClient(handler)), handler);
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
