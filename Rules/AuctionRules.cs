namespace SimpleAuctions.Rules;

public static class AuctionRules
{
    public const decimal MaxPrice = 9_999_999_999.99m;

    public static string? Validate(
        string? name, string? description, decimal startPrice,
        DateTimeOffset endTime, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return "Name must be 1–200 characters.";

        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 1000)
            return "Description must be 1–1000 characters.";

        if (startPrice <= 0 || startPrice > MaxPrice || decimal.Round(startPrice, 2) != startPrice)
            return "Start price must be greater than 0, at most 9 999 999 999.99 and have at most two decimals.";

        if (endTime <= now)
            return "End time must be in the future.";

        return null;
    }

    // Endast pågående auktioner kan avbrytas (AuctionRules.md, avsnitt 6).
    public static string? ValidateCancel(
        DateTimeOffset endTime, DateTimeOffset? cancelledAt, DateTimeOffset now)
    {
        if (cancelledAt.HasValue)
            return "Auction is already cancelled.";

        if (endTime <= now)
            return "Auction has already ended.";

        return null;
    }
}
