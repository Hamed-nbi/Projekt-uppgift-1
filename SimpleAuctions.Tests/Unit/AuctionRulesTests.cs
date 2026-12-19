using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests.Unit;

public class AuctionRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Future = Now.AddDays(7);

    private static string? Validate(
        string? name = "Gammal synt", string? description = "Fungerar fint",
        decimal startPrice = 100m, DateTimeOffset? endTime = null)
        => AuctionRules.Validate(name, description, startPrice, endTime ?? Future, Now);

    [Fact]
    public void Validate_ValidAuction_ReturnsNull()
    {
        Assert.Null(Validate());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingName_ReturnsError(string? name)
    {
        Assert.NotNull(Validate(name: name));
    }

    [Fact]
    public void Validate_Name200Characters_ReturnsNull()
    {
        Assert.Null(Validate(name: new string('a', 200)));
    }

    [Fact]
    public void Validate_Name201Characters_ReturnsError()
    {
        Assert.NotNull(Validate(name: new string('a', 201)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingDescription_ReturnsError(string? description)
    {
        Assert.NotNull(Validate(description: description));
    }

    [Fact]
    public void Validate_Description1000Characters_ReturnsNull()
    {
        Assert.Null(Validate(description: new string('a', 1000)));
    }

    [Fact]
    public void Validate_Description1001Characters_ReturnsError()
    {
        Assert.NotNull(Validate(description: new string('a', 1001)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.555)]
    [InlineData(10000000000)]
    public void Validate_InvalidStartPrice_ReturnsError(decimal startPrice)
    {
        Assert.NotNull(Validate(startPrice: startPrice));
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(1)]
    [InlineData(9999999999.99)]
    public void Validate_ValidStartPrice_ReturnsNull(decimal startPrice)
    {
        Assert.Null(Validate(startPrice: startPrice));
    }

    [Fact]
    public void Validate_EndTimeExactlyNow_ReturnsError()
    {
        Assert.NotNull(Validate(endTime: Now));
    }

    [Fact]
    public void Validate_EndTimeOneSecondAhead_ReturnsNull()
    {
        Assert.Null(Validate(endTime: Now.AddSeconds(1)));
    }

    [Fact] // AD-03
    public void ValidateCancel_OngoingAuction_ReturnsNull()
    {
        Assert.Null(AuctionRules.ValidateCancel(Future, null, Now));
    }

    [Fact] // AD-04
    public void ValidateCancel_AlreadyCancelled_ReturnsError()
    {
        Assert.NotNull(AuctionRules.ValidateCancel(Future, Now.AddHours(-1), Now));
    }

    [Theory] // AD-05
    [InlineData(0)]  // exakt vid sluttiden
    [InlineData(-1)] // efter sluttiden
    public void ValidateCancel_EndedAuction_ReturnsError(int minutesFromNow)
    {
        Assert.NotNull(AuctionRules.ValidateCancel(Now.AddMinutes(minutesFromNow), null, Now));
    }
}
