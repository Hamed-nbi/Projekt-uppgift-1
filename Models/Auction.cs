namespace SimpleAuctions.Models;

public record Auction(
    int Id,
    string Name,
    string Description,
    decimal StartPrice,
    DateTimeOffset EndTime,
    int SellerId,
    DateTimeOffset? CancelledAt = null);
