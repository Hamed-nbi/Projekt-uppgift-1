using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SimpleAuctions.Tests.Integration;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SimpleAuctions.Models;

namespace SimpleAuctions.Tests.Api;

[Collection("Database")]
public class AuthApiTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Password = "DemoPassword123!";

    public Task InitializeAsync() => TestDatabase.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<(HttpClient Client, int UserId)> RegisterAndLogin(string email)
    {
        var client = factory.CreateClient();
        var register = await client.PostAsJsonAsync("/api/users", new { email, password = Password });
        register.EnsureSuccessStatusCode();
        int id = (await register.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        (await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }))
            .EnsureSuccessStatusCode();
        return (client, id);
    }

    [Fact] // G-01
    public async Task Register_ValidUser_Returns201WithoutPasswordHash()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/users",
            new { email = "ny@example.test", password = Password });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("ny@example.test", body);
        Assert.DoesNotContain("hash", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact] // F-04
    public async Task Register_DuplicateEmail_Returns409()
    {
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/users", new { email = "ny@example.test", password = Password });

        var response = await client.PostAsJsonAsync("/api/users",
            new { email = "ny@example.test", password = Password });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact] // B-10
    public async Task Register_PasswordShorterThan8Characters_Returns400()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/users",
            new { email = "ny@example.test", password = "kort123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // F-03
    public async Task Login_WrongPassword_Returns401()
    {
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/users", new { email = "ny@example.test", password = Password });

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "ny@example.test", password = "FelLosenord1!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact] // F-05
    public async Task CheckLogin_NotLoggedIn_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/auth/login");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact] // G-02, G-03, G-10
    public async Task Login_ThenLogout_CheckLoginGoesFrom200To401()
    {
        var (client, _) = await RegisterAndLogin("ny@example.test");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/login")).StatusCode);

        var logout = await client.DeleteAsync("/api/auth/login");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/login")).StatusCode);
    }

    [Fact] // G-09
    public async Task GetOwnUser_LoggedIn_Returns200()
    {
        var (client, id) = await RegisterAndLogin("ny@example.test");

        var response = await client.GetAsync($"/api/users/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact] // F-09
    public async Task GetOtherUser_LoggedIn_Returns403()
    {
        var (client, _) = await RegisterAndLogin("ny@example.test");

        var response = await client.GetAsync("/api/users/1"); // seed-användaren seller@example.test

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetUser_NotLoggedIn_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/users/1");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_SeedUserWithMockedHasher_Returns200()
    {
        // Seed-användarna har ogiltiga hashar. Lösenordskontrollen ersätts med en mock,
        // så att inloggningslogiken testas isolerat från den riktiga hashningen.
        var hasher = new Mock<IPasswordHasher<User>>();
        hasher.Setup(h => h.VerifyHashedPassword(
                It.IsAny<User>(), "seed-not-a-real-hash", "valfritt-losenord"))
            .Returns(PasswordVerificationResult.Success);

        var client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services => services.AddSingleton(hasher.Object)))
            .CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "seller@example.test", password = "valfritt-losenord" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        hasher.Verify(h => h.VerifyHashedPassword(
            It.IsAny<User>(), "seed-not-a-real-hash", "valfritt-losenord"), Times.Once);
    }
}