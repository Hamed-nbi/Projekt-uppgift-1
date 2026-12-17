
namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount)
    {
        if (amount <= 0)
            return "Bid amount must be greater than zero";

        if (decimal.Round(amount, 2) != amount)
            return "Amount can at most have two decimals";

        if (amount > 9_999_999_999.99m)
            return "Bid amount exceeds the maximum allowed amount";
            
        return null;
    }

    public static string? ValidateSellerBid(int buyerId, int sellerId)
{
    if (buyerId == sellerId)
        return "Seller cannot bid on their own auction";

    return null;
}

    public static string? ValidateFirstBid(decimal amount, decimal startPrice)
    {
        if (amount < startPrice)
        return "Bid must be at least the starting price";

        return null;
    }

    public static string? ValidateNextBid(decimal amount, decimal currentBid)
    {
        if (amount < currentBid + 1m)
            return "Bid must be at least 1 greater than the current bid";

        return null;
    }

    public static string? CheckTime(DateTimeOffset currentTime, DateTimeOffset endTime)
    {
        if (currentTime >= endTime)
            return "Auction has ended";

        return null;
    }

    public static string? LowestBidPossible (decimal bidAmount)
    {
        if (bidAmount < 1m)
            return "Bid amount must be at least 1";

        return null;
    }
}
