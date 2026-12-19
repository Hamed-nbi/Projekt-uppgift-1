using MySqlConnector;

namespace SimpleAuctions.Tests.Integration;

[Collection("Database")]
public class TestDatabaseTests : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Reset_LoadsKnownSeedData()
    {
        var (users, auctions, bids) = await CountRows();

        Assert.Equal(5, users);
        Assert.Equal(4, auctions);
        Assert.Equal(3, bids);
    }

    [Fact]
    public async Task Reset_RemovesDataAddedByEarlierTests()
    {
        await using (var connection = new MySqlConnection(TestDatabase.ConnectionString))
        {
            await connection.OpenAsync();
            await using var insert = new MySqlCommand(
                "INSERT INTO users (email, password_hash) VALUES ('extra@example.test', 'x');", connection);
            await insert.ExecuteNonQueryAsync();
        }

        await TestDatabase.ResetAsync();

        var (users, _, _) = await CountRows();
        Assert.Equal(5, users);
    }

    private static async Task<(long Users, long Auctions, long Bids)> CountRows()
    {
        await using var connection = new MySqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT (SELECT COUNT(*) FROM users), (SELECT COUNT(*) FROM auctions), (SELECT COUNT(*) FROM bids);",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2));
    }
}