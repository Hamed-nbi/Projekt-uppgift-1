namespace SimpleAuctions.DTOs;

public sealed record AuctionListItemDto(
    int Id,
    string Name,
    string Description,
    decimal StartPrice,
    DateTimeOffset EndTime,
    int SellerId,
    bool Ended,
    decimal? CurrentPrice,
    DateTimeOffset? CancelledAt = null)
{
    public string Status => CancelledAt.HasValue
        ? "cancelled"
        : Ended ? "ended" : "active";
}