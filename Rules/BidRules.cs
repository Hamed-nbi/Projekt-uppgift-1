
namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount)
    {
        if (amount <= 0)
            return "Bid amount must be greater than zero";

        if (decimal.Round(amount, 2) != amount)
            return "Amount can at most have two decimals";

        return null;
    }

    public static string? ValidateFirstBid(decimal amount, decimal startPrice)
    {
        if (amount < startPrice)
        return "Bid must be at least the starting price";

        return null;
    }
}
