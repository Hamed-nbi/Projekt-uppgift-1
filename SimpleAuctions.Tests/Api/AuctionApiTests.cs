using SimpleAuctions.Repositories;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SimpleAuctions.Tests.Integration;

namespace SimpleAuctions.Tests.Api;

[Collection("Database")]
public class AuctionApiTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Password = "DemoPassword123!";
    private static readonly object ValidAuction = new
    {
        name = "Gammal synt", description = "Fungerar fint", startPrice = 500,
        endTime = "2030-01-01T12:00:00Z"
    };

    public Task InitializeAsync() => TestDatabase.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpClient> LoggedInClient(string email)
    {
        var client = factory.CreateClient();
        (await client.PostAsJsonAsync("/api/users", new { email, password = Password })).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password })).EnsureSuccessStatusCode();
        return client;
    }

    [Fact] // AB-01
    public async Task ListAuctions_StatusCancelled_ReturnsCancelledAuction()
    {
        var repository = new AuctionRepository(TestDatabase.Configuration);

        bool cancelled = await repository.Cancel(1, DateTimeOffset.UtcNow);
        Assert.True(cancelled);

        var client = factory.CreateClient();
        var auctions = await client.GetFromJsonAsync<JsonElement>(
            "/api/auctions?status=cancelled");

        var auction = Assert.Single(auctions.EnumerateArray().ToArray());

        Assert.Equal(1, auction.GetProperty("id").GetInt32());
        Assert.Equal("cancelled", auction.GetProperty("status").GetString());
    }

    [Fact] // G-05
    public async Task ListAuctions_NotLoggedIn_Returns200()
    {
        var response = await factory.CreateClient().GetAsync("/api/auctions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ListAuctions_StatusActive_ReturnsOnlyActiveAuctions()
   {
        var response = await factory.CreateClient()
            .GetAsync("/api/auctions?status=active");

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var auctions = json.EnumerateArray().ToArray();

        Assert.NotEmpty(auctions);
        Assert.All(auctions, auction =>
        {
            Assert.Equal("active", auction.GetProperty("status").GetString());
            Assert.False(auction.GetProperty("ended").GetBoolean());
        });
    }

    [Fact]
    public async Task ListAuctions_StatusEnded_ReturnsOnlyEndedAuctions()
    {
        var response = await factory.CreateClient()
            .GetAsync("/api/auctions?status=ended");

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var auctions = json.EnumerateArray().ToArray();

        Assert.NotEmpty(auctions);
        Assert.All(auctions, auction =>
        {
            Assert.Equal("ended", auction.GetProperty("status").GetString());
            Assert.True(auction.GetProperty("ended").GetBoolean());
        });
    }

    [Fact]
    public async Task ListAuctions_SortByStartPriceDescending_ReturnsHighestPriceFirst()
    {
        var response = await factory.CreateClient()
            .GetAsync("/api/auctions?sortBy=startPrice&sortDirection=desc");

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        var prices = json.EnumerateArray()
            .Select(auction => auction.GetProperty("startPrice").GetDecimal())
            .ToArray();

        Assert.Equal(new[] { 100m, 100m, 50m, 50m }, prices);
    }

    [Fact]
    public async Task ListAuctions_InvalidStatus_Returns400()
    {
        var response = await factory.CreateClient()
            .GetAsync("/api/auctions?status=unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // F-01
    public async Task CreateAuction_NotLoggedIn_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auctions", ValidAuction);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact] // G-04
    public async Task CreateAuction_LoggedIn_Returns201AndCanBeFetched()
    {
        var client = await LoggedInClient("seller2@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions", ValidAuction);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        int id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var fetched = await client.GetFromJsonAsync<JsonElement>($"/api/auctions/{id}");
        Assert.Equal("Fungerar fint", fetched.GetProperty("description").GetString());
        Assert.Equal(500m, fetched.GetProperty("startPrice").GetDecimal());
    }

    [Fact] // F-02
    public async Task PlaceBid_NotLoggedIn_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auctions/1/bids", new { amount = 100 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact] // G-07, G-06
    public async Task PlaceBid_LoggedIn_Returns201AndUpdatesCurrentPrice()
    {
        var client = await LoggedInClient("buyer3@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 100 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auction = await client.GetFromJsonAsync<JsonElement>("/api/auctions/1");
        Assert.Equal(100m, auction.GetProperty("currentPrice").GetDecimal());
    }

    [Fact] // F-08
    public async Task PlaceBid_UnknownAuction_Returns404()
    {
        var client = await LoggedInClient("buyer3@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/99999/bids", new { amount = 100 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // X-06 (AV-06)
    public async Task PlaceBid_AfterEndTime_Returns400()
    {
        var client = await LoggedInClient("buyer3@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/3/bids", new { amount = 300 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // V-01
    public async Task GetAuction_EndedWithBids_ReturnsHighestBidderAsWinner()
    {
        var auction = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/auctions/3");

        Assert.True(auction.GetProperty("ended").GetBoolean());
        Assert.Equal(200m, auction.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(2, auction.GetProperty("winnerId").GetInt32());
    }

    [Fact] // V-02
    public async Task GetAuction_EndedWithoutBids_HasNoWinner()
    {
        var auction = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/auctions/4");

        Assert.True(auction.GetProperty("ended").GetBoolean());
        Assert.Equal(JsonValueKind.Null, auction.GetProperty("winnerId").ValueKind);
    }

    [Fact] // V-03
    public async Task GetAuction_OngoingWithBids_HasNoWinnerYet()
    {
        var auction = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/auctions/2");

        Assert.False(auction.GetProperty("ended").GetBoolean());
        Assert.Equal(150m, auction.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(JsonValueKind.Null, auction.GetProperty("winnerId").ValueKind);
    }

    [Fact] // D-03
    public async Task MyBids_NotLoggedIn_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/auctions/my-bids");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
