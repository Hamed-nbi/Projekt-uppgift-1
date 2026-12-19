using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Integration;

// Budgivning och avbrytning direkt mot repositoryt och testdatabasen (AV-09).
[Collection("Database")]
public class ConcurrencyTests : IAsyncLifetime
{
    private readonly AuctionRepository auctions = new(TestDatabase.Configuration);
    private readonly BidRepository bids = new(TestDatabase.Configuration);

    public Task InitializeAsync() => TestDatabase.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact] // AB-03
    public async Task PlaceBid_ConcurrentEqualBids_OnlyOneSucceeds()
    {
        // Auktion 1 pågår och saknar bud. Köpare 2 och 3 budar 100 samtidigt.
        var first = bids.Create(1, 100m, 2);
        var second = bids.Create(1, 100m, 3);

        var results = await Task.WhenAll(first, second);

        Assert.Single(results, result => result.Bid is not null);
        Assert.Single(results, result => result.Error is not null);
        Assert.Single(await bids.GetByAuction(1));
    }

    [Fact] // AB-04
    public async Task Create_CancelledAuction_ReturnsErrorWithoutSaving()
    {
        Assert.True(await auctions.Cancel(1, DateTimeOffset.UtcNow));

        var result = await bids.Create(1, 100m, 2);

        Assert.Null(result.Bid);
        Assert.Equal("Auction has been cancelled.", result.Error);
        Assert.Empty(await bids.GetByAuction(1));
    }
}
