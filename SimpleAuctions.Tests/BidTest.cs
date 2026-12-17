using SimpleAuctions.Rules;
using Xunit;

namespace SimpleAuctions.Tests;

public class BidTests
{
    [Theory]
    [InlineData(7, 7, true)]
    [InlineData(8, 7, false)]
    public void ValidateSellerBid_ReturnsExpectedResult(
        int buyerId, int sellerId, bool shouldReturnError)
    {
        var result = BidRules.ValidateSellerBid(buyerId, sellerId);

        if (shouldReturnError)
            Assert.NotNull(result);
        else
            Assert.Null(result);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Validate_InvalidAmount_ReturnsError(decimal amount)
    {
        var result = BidRules.Validate(amount);

        Assert.NotNull(result);
    }

    [Fact]
    public void Validate_AboveMaximumAmount_ReturnsError()
    {
        var result = BidRules.Validate(10_000_000_000m);

        Assert.NotNull(result);
    }

    [Fact]
    public void Validate_MaximumAmount_ReturnsNull()
    {
        var result = BidRules.Validate(9_999_999_999.99m);

        Assert.Null(result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(100.50)]
    [InlineData(999.99)]
    public void Validate_ValidAmount_ReturnsNull(decimal amount)
    {
        var result = BidRules.Validate(amount);

        Assert.Null(result);
    }

    [Theory]
    [InlineData(10.123)]
    [InlineData(99.999)]
    [InlineData(1.2345)]
    public void Validate_TooManyDecimals_ReturnsError(decimal amount)
    {
        var result = BidRules.Validate(amount);

        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(10.10)]
    [InlineData(10.99)]
    [InlineData(100.01)]
    public void Validate_TwoDecimals_ReturnsNull(decimal amount)
    {
        var result = BidRules.Validate(amount);

        Assert.Null(result);
    }
    
    [Theory]
    [InlineData(100, 100)]
    [InlineData(150, 100)]
    public void ValidateFirstBid_ValidAmount_ReturnsNull(decimal amount, decimal startPrice)
    {
        var result = BidRules.ValidateFirstBid(amount, startPrice);
        Assert.Null(result);
    }

    [Fact]
    public void ValidateFirstBid_BelowStartPrice_ReturnsError()
    {
        var result = BidRules.ValidateFirstBid(90, 100);
        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(110, 100)]
    [InlineData(101, 100)]
    public void ValidateNextBid_HigherAmount_ReturnsNull(decimal amount, decimal highestBid)
    {
        var result = BidRules.ValidateNextBid(amount, highestBid);
        Assert.Null(result);
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(90, 100)]
    [InlineData(100.99, 100)]
    public void ValidateNextBid_NotHigherAmount_ReturnsError(decimal amount, decimal highestBid)
    {
        var result = BidRules.ValidateNextBid(amount, highestBid);
        Assert.NotNull(result);
    }

    [Fact]
    public void CheckTime_BeforeEndTime_ReturnsNull()
    {
        var now = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var endTime = now.AddHours(1);

        var result = BidRules.CheckTime(now, endTime);
        Assert.Null(result);
    }

    [Fact]
    public void CheckTime_AtEndTime_ReturnsError()
    {
        var endTime = new DateTimeOffset(2026, 12, 9, 11, 0, 0, TimeSpan.Zero);

        var result = BidRules.CheckTime(endTime, endTime);
        Assert.NotNull(result);
    }

    [Fact]
    public void CheckTime_AfterEndTime_ReturnsError()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var endTime = new DateTimeOffset(2026, 12, 9, 11, 0, 0, TimeSpan.Zero);

        var result = BidRules.CheckTime(now, endTime);
        Assert.NotNull(result);
    }
    
    [Theory]
    [InlineData(99.99, 100)]
    [InlineData(50, 100)]
    [InlineData(0, 100)]
    public void FirstBid_TooLow_ReturnsError(decimal amount, decimal startPrice)
    {
        var result = BidRules.ValidateFirstBid(amount, startPrice);

    Assert.NotNull(result);
    }

    [Fact]
    public void FirstBid_JustAboveStart_ReturnsNull()
    {
        var result = BidRules.ValidateFirstBid(100.01m, 100);

        Assert.Null(result);
    }

    [Fact]
    public void NextBid_JustBelow_ReturnsError()
    {
        var result = BidRules.ValidateNextBid(99.99m, 100);

        Assert.NotNull(result);
    }

    [Fact]
    public void NextBid_MuchHigher_ReturnsNull()
    {
        var result = BidRules.ValidateNextBid(1000, 100);

        Assert.Null(result);
    }

    [Fact]
    public void Time_BeforeEnd_ReturnsNull()
    {
        var endTime = new DateTimeOffset(2026, 12, 9, 11, 0, 0, TimeSpan.Zero);
        var now = endTime.AddTicks(-1);

        var result = BidRules.CheckTime(now, endTime);

        Assert.Null(result);
    }

    [Fact]
    public void Time_AfterEnd_ReturnsError()
    {
        var endTime = new DateTimeOffset(2026, 12, 9, 11, 0, 0, TimeSpan.Zero);
        var now = endTime.AddTicks(1);

        var result = BidRules.CheckTime(now, endTime);

        Assert.NotNull(result);
    }

    [Fact]
    public void Time_SameMoment_ReturnsError()
    {
        var endTime = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.FromHours(1));
        var now = new DateTimeOffset(2026, 12, 9, 11, 0, 0, TimeSpan.Zero);

        var result = BidRules.CheckTime(now, endTime);

        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.50)]
    [InlineData(0.99)]
    public void LowestBidPossible_InvalidAmount_ReturnsError(decimal amount)
    {
        var result = BidRules.LowestBidPossible(amount);

        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.50)]
    [InlineData(1.99)]
    [InlineData(100)]
    public void LowestBidPossible_ValidAmount_ReturnsNull(decimal amount)
    {
        var result = BidRules.LowestBidPossible(amount);

        Assert.Null(result);
    }
}


