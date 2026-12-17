using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests.Integration;

public class BidRepositoryTests
{
    private readonly BidRepository repository;

    public BidRepositoryTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] =
                    Environment.GetEnvironmentVariable("ConnectionStrings__AuctionDatabase")
                    ?? throw new Exception("Missing database connection.")
            })
            .Build();

        repository = new BidRepository(config);
    }

    [Fact]
    public async Task GetByAuction_ReturnsBids()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) = await CreateTestAuction();

        await repository.Create(auctionId, 100, buyerId);
        await repository.Create(auctionId, 101, buyerId);

        var bids = await repository.GetByAuction(auctionId);

        Assert.Equal(2, bids.Count);
    }

    [Fact]
    public async Task Create_ValidBid_SavesToDatabase()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) = await CreateTestAuction();

        var result = await repository.Create(auctionId, 100, buyerId);

        Assert.NotNull(result.Bid);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task Create_InvalidBid_ReturnsError()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) = await CreateTestAuction();

        var result = await repository.Create(auctionId, 0, buyerId);

        Assert.Null(result.Bid);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Create_EndedAuction_ReturnsError()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) =
            await CreateTestAuction(DateTime.UtcNow.AddDays(-1));

        var result = await repository.Create(auctionId, 100, buyerId);

        Assert.NotNull(result.Error);
    }

    private static async Task<(int BuyerId, int SellerId, int AuctionId)> CreateTestAuction(
        DateTime? endTime = null)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AuctionDatabase")!;

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        var uniqueId = Guid.NewGuid().ToString("N");

        await using var seller = new MySqlCommand("""
            INSERT INTO users (email, password_hash)
            VALUES (@email, 'test-hash');
            """, connection);

        seller.Parameters.AddWithValue("@email", $"seller-{uniqueId}@test.com");
        await seller.ExecuteNonQueryAsync();

        int sellerId = (int)seller.LastInsertedId;

        await using var buyer = new MySqlCommand("""
            INSERT INTO users (email, password_hash)
            VALUES (@email, 'test-hash');
            """, connection);

        buyer.Parameters.AddWithValue("@email", $"buyer-{uniqueId}@test.com");
        await buyer.ExecuteNonQueryAsync();

        int buyerId = (int)buyer.LastInsertedId;

        await using var auction = new MySqlCommand("""
            INSERT INTO auctions (name, description, start_price, end_time, seller_id)
            VALUES (@name, @description, @startPrice, @endTime, @sellerId);
            """, connection);

        auction.Parameters.AddWithValue("@name", $"Test auction {uniqueId}");
        auction.Parameters.AddWithValue("@description", "Test description");
        auction.Parameters.AddWithValue("@startPrice", 100.00m);
        auction.Parameters.AddWithValue("@endTime",
            endTime ?? DateTime.UtcNow.AddDays(1));
        auction.Parameters.AddWithValue("@sellerId", sellerId);

        await auction.ExecuteNonQueryAsync();

        int auctionId = (int)auction.LastInsertedId;

        return (buyerId, sellerId, auctionId);
    }

    [Fact]
    public async Task Create_BidBelowStartPrice_ReturnsError()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) = await CreateTestAuction();

        var result = await repository.Create(auctionId, 99, buyerId);

        Assert.Null(result.Bid);
        Assert.NotNull(result.Error);

        var bids = await repository.GetByAuction(auctionId);

        Assert.Empty(bids);
    }

    [Fact]
    public async Task Create_SellerCannotBidOnOwnAuction_ReturnsError()
    {
        await TestDatabase.ResetAsync();

        var (_, sellerId, auctionId) = await CreateTestAuction();
        var result = await repository.Create(auctionId, 100m, sellerId);

        Assert.Null(result.Bid);
        Assert.NotNull(result.Error);

        var bids = await repository.GetByAuction(auctionId);
        Assert.Empty(bids);
    }

    [Fact]
    public async Task Create_NextBidLessThanOneKrHigher_ReturnsError()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) = await CreateTestAuction();
        var first = await repository.Create(auctionId, 100m, buyerId);
        var next = await repository.Create(auctionId, 100.99m, buyerId);

        Assert.NotNull(first.Bid);
        Assert.Null(next.Bid);
        Assert.NotNull(next.Error);

        var bids = await repository.GetByAuction(auctionId);
        Assert.Single(bids);
    }

    [Fact]
    public async Task Create_NextBidExactlyOneKrHigher_SavesToDatabase()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) = await CreateTestAuction();
        await repository.Create(auctionId, 100m, buyerId);
        var result = await repository.Create(auctionId, 101m, buyerId);

        Assert.NotNull(result.Bid);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task Create_AboveMaximumAmount_ReturnsErrorWithoutSaving()
    {
        await TestDatabase.ResetAsync();

        var (buyerId, _, auctionId) = await CreateTestAuction();
        var result = await repository.Create(auctionId, 10_000_000_000m, buyerId);

        Assert.Null(result.Bid);
        Assert.NotNull(result.Error);

        var bids = await repository.GetByAuction(auctionId);
        Assert.Empty(bids);
    }

    [Fact]
    public async Task GetAuctionsByBuyer()
    {
        await TestDatabase.ResetAsync();

        var auctions = await repository.GetAuctionsByBuyer(2);

        Assert.Equal(2, auctions.Count);
        Assert.Contains(auctions, auction => auction.Id == 2);
        Assert.Contains(auctions, auction =>
            auction.Id == 3 && auction.EndTime < DateTimeOffset.UtcNow);
        Assert.DoesNotContain(auctions, auction =>
            auction.Id == 1 || auction.Id == 4);
    }
}
