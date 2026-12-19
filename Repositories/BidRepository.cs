using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class BidRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Bid>> GetByAuction(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand("""
            SELECT id, amount, time, buyer_id, auction_id
            FROM bids
            WHERE auction_id = @auction
            ORDER BY amount DESC, id;
            """, connection);

        command.Parameters.AddWithValue("@auction", auctionId);

        await using var reader = await command.ExecuteReaderAsync();

        List<Bid> bids = [];

        while (await reader.ReadAsync())
        {
            bids.Add(new Bid(
                reader.GetInt32("id"),
                reader.GetDecimal("amount"),
                new DateTimeOffset(DateTime.SpecifyKind(
                    reader.GetDateTime("time"), DateTimeKind.Utc)),
                reader.GetInt32("buyer_id"),
                reader.GetInt32("auction_id")));
        }

        return bids;
    }

    public async Task<List<Auction>> GetAuctionsByBuyer(int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand("""
            SELECT DISTINCT a.id, a.name, a.description, a.start_price, a.end_time, a.seller_id, a.cancelled_at
            FROM auctions a
            INNER JOIN bids b ON b.auction_id = a.id
            WHERE b.buyer_id = @buyer
            ORDER BY a.id;
            """, connection);

        command.Parameters.AddWithValue("@buyer", buyerId);

        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> auctions = [];

        while (await reader.ReadAsync())
        {
            auctions.Add(new Auction(
                reader.GetInt32("id"),
                reader.GetString("name"),
                reader.GetString("description"),
                reader.GetDecimal("start_price"),
                new DateTimeOffset(DateTime.SpecifyKind(
                    reader.GetDateTime("end_time"), DateTimeKind.Utc)),
                reader.GetInt32("seller_id"),
                reader.IsDBNull(reader.GetOrdinal("cancelled_at"))
                    ? null
                    : new DateTimeOffset(DateTime.SpecifyKind(
                        reader.GetDateTime("cancelled_at"), DateTimeKind.Utc))));
        }

        return auctions;
    }

    public async Task<(Bid? Bid, string? Error, bool Found)> Create(
        int auctionId, decimal amount, int buyerId)
   {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted);

        DateTimeOffset endTime;
        decimal startPrice;
        int sellerId;
        bool isCancelled;

        await using (var command = new MySqlCommand("""
            SELECT end_time, start_price, seller_id, cancelled_at
            FROM auctions
            WHERE id = @id
            FOR UPDATE;
            """, connection, transaction))
        {
            command.Parameters.AddWithValue("@id", auctionId);

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return (null, "Auction not found.", false);

            endTime = new DateTimeOffset(DateTime.SpecifyKind(
                reader.GetDateTime("end_time"), DateTimeKind.Utc));

            startPrice = reader.GetDecimal("start_price");
            sellerId = reader.GetInt32("seller_id");
            isCancelled = !reader.IsDBNull(reader.GetOrdinal("cancelled_at"));
       }

       if (isCancelled)
          return (null, "Auction has been cancelled.", true);

       string? error = BidRules.Validate(amount);

       if (error is not null)
           return (null, error, true);

       error = BidRules.ValidateSellerBid(buyerId, sellerId);

       if (error is not null)
          return (null, error, true);

       decimal? highestBid = null;

       await using (var command = new MySqlCommand("""
           SELECT MAX(amount)
           FROM bids
           WHERE auction_id = @auction;
           """, connection, transaction))
       {
           command.Parameters.AddWithValue("@auction", auctionId);

           var result = await command.ExecuteScalarAsync();

           if (result is not null && result != DBNull.Value)
              highestBid = Convert.ToDecimal(result);
        }

        if (highestBid is null)
        {
            error = BidRules.LowestBidPossible(amount);

            if (error is not null)
              return (null, error, true);

            error = BidRules.ValidateFirstBid(amount, startPrice);
        }
        else
        {
           error = BidRules.ValidateNextBid(amount, highestBid.Value);
        }

        if (error is not null)
           return (null, error, true);

        var now = DateTimeOffset.UtcNow;

        error = BidRules.CheckTime(now, endTime);

        if (error is not null)
           return (null, error, true);

        await using var insert = new MySqlCommand("""
           INSERT INTO bids (amount, time, buyer_id, auction_id)
           VALUES (@amount, @time, @buyer, @auction);
           """, connection, transaction);

        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);

        await insert.ExecuteNonQueryAsync();

        var bid = new Bid(
            checked((int)insert.LastInsertedId),
            amount,
            now,
            buyerId,
            auctionId);

        await transaction.CommitAsync();

        return (bid, null, true);
    }
}