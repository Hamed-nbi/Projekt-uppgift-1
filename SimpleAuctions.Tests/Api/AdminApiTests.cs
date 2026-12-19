using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SimpleAuctions.Tests.Integration;

namespace SimpleAuctions.Tests.Api;

// Admin kan avbryta pågående auktioner (Rules/AuctionRules.md, avsnitt 5 och 6).
[Collection("Database")]
public class AdminApiTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Password = "DemoPassword123!";

    public Task InitializeAsync() => TestDatabase.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpClient> LoggedInClient(string email, bool admin = false)
    {
        var client = factory.CreateClient();
        (await client.PostAsJsonAsync("/api/users", new { email, password = Password })).EnsureSuccessStatusCode();
        if (admin)
            await TestDatabase.MakeAdminAsync(email);
        (await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password })).EnsureSuccessStatusCode();
        return client;
    }

    [Fact] // AD-01
    public async Task Cancel_NotLoggedIn_Returns401()
    {
        var response = await factory.CreateClient().PostAsync("/api/auctions/1/cancel", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact] // AD-02
    public async Task Cancel_LoggedInNotAdmin_Returns403()
    {
        var client = await LoggedInClient("vanlig@example.test");

        var response = await client.PostAsync("/api/auctions/1/cancel", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var auction = await client.GetFromJsonAsync<JsonElement>("/api/auctions/1");
        Assert.Equal("active", auction.GetProperty("status").GetString());
    }

    [Fact] // AD-03
    public async Task Cancel_AdminOngoingAuction_Returns200AndStatusCancelled()
    {
        var client = await LoggedInClient("admin2@example.test", admin: true);

        var response = await client.PostAsync("/api/auctions/2/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auction = await client.GetFromJsonAsync<JsonElement>("/api/auctions/2");
        Assert.Equal("cancelled", auction.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, auction.GetProperty("winnerId").ValueKind);
        Assert.Equal(2, auction.GetProperty("bids").GetArrayLength());
    }

    [Fact] // AD-04
    public async Task Cancel_AdminAlreadyCancelled_Returns409()
    {
        var client = await LoggedInClient("admin2@example.test", admin: true);
        (await client.PostAsync("/api/auctions/1/cancel", null)).EnsureSuccessStatusCode();

        var response = await client.PostAsync("/api/auctions/1/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact] // AD-05
    public async Task Cancel_AdminEndedAuction_Returns409()
    {
        var client = await LoggedInClient("admin2@example.test", admin: true);

        var response = await client.PostAsync("/api/auctions/3/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact] // AD-06
    public async Task Cancel_AdminUnknownAuction_Returns404()
    {
        var client = await LoggedInClient("admin2@example.test", admin: true);

        var response = await client.PostAsync("/api/auctions/99999/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // AD-07
    public async Task PlaceBid_CancelledAuction_Returns400()
    {
        var admin = await LoggedInClient("admin2@example.test", admin: true);
        (await admin.PostAsync("/api/auctions/1/cancel", null)).EnsureSuccessStatusCode();
        var buyer = await LoggedInClient("kopare@example.test");

        var response = await buyer.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 100 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var bids = await buyer.GetFromJsonAsync<JsonElement>("/api/auctions/1/bids");
        Assert.Equal(0, bids.GetArrayLength());
    }
}
