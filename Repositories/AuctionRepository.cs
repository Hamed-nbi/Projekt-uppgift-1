using SimpleAuctions.DTOs;
using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<AuctionListItemDto>> GetAll(
    string? status,
    string sortBy,
    string sortDirection,
    DateTimeOffset now)
    {
        string orderColumn = sortBy switch
        {
             "name" => "a.name",
             "startPrice" => "a.start_price",
             "currentPrice" => "COALESCE(b.highest_amount, a.start_price)",
             _ => "a.end_time"
        };

        string direction = sortDirection == "desc" ? "DESC" : "ASC";

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand($"""
            SELECT
                a.id,
                a.name,
                a.description,
                a.start_price,
                a.end_time,
                a.seller_id,
                CASE WHEN a.end_time <= @now THEN 1 ELSE 0 END AS ended,
                b.highest_amount
            FROM auctions AS a
            LEFT JOIN (
                 SELECT auction_id, MAX(amount) AS highest_amount
                 FROM bids
                 GROUP BY auction_id
            ) AS b ON b.auction_id = a.id
            WHERE
                @status IS NULL
                OR (@status = 'active' AND a.end_time > @now)
                OR (@status = 'ended' AND a.end_time <= @now)
            ORDER BY {orderColumn} {direction}, a.id ASC;
            """, connection);

        command.Parameters.AddWithValue("@now", now.UtcDateTime);
        command.Parameters.AddWithValue(
             "@status",
             status is null ? DBNull.Value : status);

        await using var reader = await command.ExecuteReaderAsync();

        List<AuctionListItemDto> auctions = [];

        while (await reader.ReadAsync())
        {
            auctions.Add(new AuctionListItemDto(
                reader.GetInt32("id"),
                reader.GetString("name"),
                reader.GetString("description"),
                reader.GetDecimal("start_price"),
                new DateTimeOffset(
                    DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
                reader.GetInt32("seller_id"),
                reader.GetBoolean("ended"),
                reader.IsDBNull(reader.GetOrdinal("highest_amount"))
                    ? null
                    : reader.GetDecimal("highest_amount")));
        }

        return auctions;

    }    

    public async Task<Auction?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, name, description, start_price, end_time, seller_id FROM auctions WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<Auction> Create(string name, string description, decimal startPrice,
    DateTimeOffset endTime, int sellerId)
{
    await using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    await using var command = new MySqlCommand("""
        INSERT INTO auctions (name, description, start_price, end_time, seller_id)
        VALUES (@name, @description, @price, @end, @seller);
        """, connection);
    command.Parameters.AddWithValue("@name", name);
    command.Parameters.AddWithValue("@description", description);
    command.Parameters.AddWithValue("@price", startPrice);
    command.Parameters.AddWithValue("@end", endTime.UtcDateTime);
    command.Parameters.AddWithValue("@seller", sellerId);
    await command.ExecuteNonQueryAsync();
    return new Auction(checked((int)command.LastInsertedId), name, description, startPrice,
        endTime.ToUniversalTime(), sellerId);
}

    private static Auction ReadAuction(MySqlDataReader reader) => new(
    reader.GetInt32("id"), reader.GetString("name"), reader.GetString("description"),
    reader.GetDecimal("start_price"),
    new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
    reader.GetInt32("seller_id"));
}
