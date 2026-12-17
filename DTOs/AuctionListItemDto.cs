namespace SimpleAuctions.DTOs;

public sealed record AuctionListItemDto(
    int Id,
    string Name,
    string Description,
    decimal StartPrice,
    DateTimeOffset EndTime,
    int SellerId,
    bool Ended,
    decimal? CurrentPrice)
{
    public string Status => Ended ? "ended" : "active";
}