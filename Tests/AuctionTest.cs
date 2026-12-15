using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

public sealed class AuctionTests : IAsyncLifetime
{
    private readonly string _connectionString;
    private readonly AuctionRepository _repository;
    private readonly string _email = $"auction-test-{Guid.NewGuid():N}@example.test";
    private int _sellerId;
    private Auction? _auction;

    public AuctionTests()
    {
        _connectionString = Environment.GetEnvironmentVariable("AUCTION_TEST_CONNECTION_STRING")
            ?? throw new InvalidOperationException(
                "Set AUCTION_TEST_CONNECTION_STRING to the connection string for the separate test database.");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = _connectionString
            })
            .Build();

        _repository = new AuctionRepository(configuration);
    }

    public async Task InitializeAsync()
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "INSERT INTO users (email, password_hash) VALUES (@email, @hash);", connection);
        command.Parameters.AddWithValue("@email", _email);
        command.Parameters.AddWithValue("@hash", "test-only-hash");
        await command.ExecuteNonQueryAsync();
        _sellerId = checked((int)command.LastInsertedId);

        _auction = await _repository.Create(
            "Testauktion", ToMySqlPrecision(DateTimeOffset.UtcNow.AddDays(1)), _sellerId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        if (_auction is not null)
        {
            await using var deleteAuction = new MySqlCommand(
                "DELETE FROM auctions WHERE id = @id;", connection);
            deleteAuction.Parameters.AddWithValue("@id", _auction.Id);
            await deleteAuction.ExecuteNonQueryAsync();
        }

        if (_sellerId != 0)
        {
            await using var deleteUser = new MySqlCommand(
                "DELETE FROM users WHERE id = @id;", connection);
            deleteUser.Parameters.AddWithValue("@id", _sellerId);
            await deleteUser.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task GetById_ExistingAuction_ReturnsStoredAuction()
    {
        var result = await _repository.GetById(_auction!.Id);

        Assert.NotNull(result);
        Assert.Equal(_auction.Id, result.Id);
        Assert.Equal("Testauktion", result.Name);
        Assert.Equal(_sellerId, result.SellerId);
        Assert.Equal(_auction.EndTime, result.EndTime);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        var result = await _repository.GetById(int.MaxValue);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAll_ContainsAuctionCreatedForTest()
    {
        var result = await _repository.GetAll();

        Assert.Contains(result, auction => auction.Id == _auction!.Id);
    }

    [Fact]
    public async Task Create_PersistsAuctionAndReturnsItsId()
    {
        var endTime = ToMySqlPrecision(DateTimeOffset.UtcNow.AddDays(2));

        var created = await _repository.Create("Ny testauktion", endTime, _sellerId);
        try
        {
            var stored = await _repository.GetById(created.Id);

            Assert.NotNull(stored);
            Assert.Equal(created.Id, stored.Id);
            Assert.Equal("Ny testauktion", stored.Name);
            Assert.Equal(_sellerId, stored.SellerId);
            Assert.Equal(endTime.ToUniversalTime(), stored.EndTime);
        }
        finally
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var command = new MySqlCommand(
                "DELETE FROM auctions WHERE id = @id;", connection);
            command.Parameters.AddWithValue("@id", created.Id);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static DateTimeOffset ToMySqlPrecision(DateTimeOffset value)
    {
        // DATETIME(6) stores microseconds, while DateTimeOffset has 100 ns ticks.
        long ticks = value.UtcTicks - value.UtcTicks % 10;
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}
