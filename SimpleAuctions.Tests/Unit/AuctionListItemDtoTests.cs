using SimpleAuctions.DTOs;
using Xunit;

namespace SimpleAuctions.Tests.Unit;

public class AuctionListItemDtoTests
{
    [Fact]
    public void Status_WhenCancelled_ReturnsCancelled()
    {
        var auction = new AuctionListItemDto(
            Id: 1,
            Name: "Testauktion",
            Description: "Test",
            StartPrice: 100m,
            EndTime: DateTimeOffset.UtcNow.AddDays(1),
            SellerId: 1,
            Ended: false,
            CurrentPrice: null,
            CancelledAt: DateTimeOffset.UtcNow);

        Assert.Equal("cancelled", auction.Status);
    }

    [Fact]
    public void Status_WhenCancelledAndEnded_ReturnsCancelled()
    {
        var auction = new AuctionListItemDto(
            Id: 2,
            Name: "Testauktion",
            Description: "Test",
            StartPrice: 100m,
            EndTime: DateTimeOffset.UtcNow.AddDays(-1),
            SellerId: 1,
            Ended: true,
            CurrentPrice: 150m,
            CancelledAt: DateTimeOffset.UtcNow.AddDays(-2));

        Assert.Equal("cancelled", auction.Status);
    }
}