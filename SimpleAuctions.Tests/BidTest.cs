using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;
using Xunit;

namespace SimpleAuctions.Tests;

public class BidTests
{
    private readonly BidRepository _repository;

    public BidTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] =
                    "Server=localhost;Port=3306;Database=simpleauctions_test;User ID=root;Password=kurslosenord;"
            })
            .Build();

        _repository = new BidRepository(configuration);
    }

    [Fact]
    public async Task Create_ValidBid_ReturnsCreatedBid()
    {
        int auctionId = 1;
        int buyerId = 1;
        decimal amount = 100;

        var result = await _repository.Create(auctionId, amount, buyerId);

        Assert.NotNull(result.Bid);
        Assert.Null(result.Error);
        Assert.True(result.Found);
        Assert.Equal(amount, result.Bid.Amount);
        Assert.Equal(auctionId, result.Bid.AuctionId);
        Assert.Equal(buyerId, result.Bid.BuyerId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Validate_InvalidAmount_ReturnsError(decimal amount)
    {
        var result = BidRules.Validate(amount);

        Assert.NotNull(result);
    }

    [Fact]
    public async Task GetByAuction_ReturnsBidsForCorrectAuction()
    {
        int auctionId = 1;

        var result = await _repository.GetByAuction(auctionId);

        Assert.NotNull(result);

        Assert.All(result, bid =>
            Assert.Equal(auctionId, bid.AuctionId));
    }
}