using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SimpleAuctions.Models;
using SimpleAuctions.Tests.Integration;

namespace SimpleAuctions.Tests.Api;

// Se egna auktioner, inklusive avslutade med eller utan bud (Rules/AuctionRules.md, avsnitt 5).
[Collection("Database")]
public class MyAuctionsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Password = "DemoPassword123!";

    public Task InitializeAsync() => TestDatabase.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    // Seed-säljaren (id 1) äger alla fyra seed-auktioner men har en ogiltig hash.
    // Lösenordskontrollen ersätts därför med en mock, så att säljaren kan logga in.
    private async Task<HttpClient> SeedSellerClient()
    {
        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(PasswordVerificationResult.Success);

        var client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services => services.AddSingleton(hasher.Object)))
            .CreateClient();

        (await client.PostAsJsonAsync("/api/auth/login",
            new { email = "seller@example.test", password = "valfritt-losenord" })).EnsureSuccessStatusCode();
        return client;
    }

    [Fact] // EA-01
    public async Task MyAuctions_NotLoggedIn_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/auctions/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact] // EA-02
    public async Task MyAuctions_Seller_ReturnsOngoingAndEndedWithAndWithoutBids()
    {
        var client = await SeedSellerClient();

        var auctions = (await client.GetFromJsonAsync<JsonElement>("/api/auctions/mine"))
            .EnumerateArray().ToArray();

        Assert.Equal(new[] { 1, 2, 3, 4 },
            auctions.Select(a => a.GetProperty("id").GetInt32()).Order().ToArray());
        Assert.Equal(2, auctions.Count(a => a.GetProperty("status").GetString() == "ended"));
        Assert.Equal(2, auctions.Count(a => a.GetProperty("status").GetString() == "active"));
    }

    [Fact] // EA-03
    public async Task MyAuctions_OtherUser_ReturnsOnlyOwnAuctions()
    {
        var client = factory.CreateClient();
        (await client.PostAsJsonAsync("/api/users", new { email = "ny-saljare@example.test", password = Password }))
            .EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/auth/login", new { email = "ny-saljare@example.test", password = Password }))
            .EnsureSuccessStatusCode();
        var created = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "Egen auktion", description = "Skapad i testet", startPrice = 10,
            endTime = "2030-01-01T12:00:00Z"
        });
        int id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var auctions = (await client.GetFromJsonAsync<JsonElement>("/api/auctions/mine"))
            .EnumerateArray().ToArray();

        var auction = Assert.Single(auctions);
        Assert.Equal(id, auction.GetProperty("id").GetInt32());
    }
}
