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

    [Fact] // G-05
    public async Task ListAuctions_NotLoggedIn_Returns200()
    {
        var response = await factory.CreateClient().GetAsync("/api/auctions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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
}