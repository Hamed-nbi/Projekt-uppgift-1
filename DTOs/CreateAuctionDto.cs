namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(string Name, string Description, decimal StartPrice, DateTimeOffset EndTime);
