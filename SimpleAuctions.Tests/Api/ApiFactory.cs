using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SimpleAuctions.Tests.Integration;

namespace SimpleAuctions.Tests.Api;

public class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:AuctionDatabase", TestDatabase.ConnectionString);
}