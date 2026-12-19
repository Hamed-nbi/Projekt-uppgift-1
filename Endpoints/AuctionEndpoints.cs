using SimpleAuctions.Rules;
using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (
            string? status,
            string? sortBy,
            string? sortDirection,
            AuctionRepository repository) =>
        {
            status = string.IsNullOrWhiteSpace(status)
                ? null
                : status.Trim().ToLowerInvariant();

            sortBy = string.IsNullOrWhiteSpace(sortBy)
                ? "endTime"
                : sortBy.Trim();

            sortDirection = string.IsNullOrWhiteSpace(sortDirection)
                ? "asc"
                : sortDirection.Trim().ToLowerInvariant();

            if (status is not null && status is not ("active" or "ended" or "cancelled"))
            {
                return Results.BadRequest(new
                {
                    message = "status must be 'active', 'ended', or 'cancelled'."
                });
            }

            if (sortBy is not ("endTime" or "startPrice" or "currentPrice" or "name"))
            {
                return Results.BadRequest(new
                {
                    message = "sortBy must be 'endTime', 'startPrice', 'currentPrice', or 'name'."
                });
            }

            if (sortDirection is not ("asc" or "desc"))
            {
                return Results.BadRequest(new
                {
                    message = "sortDirection must be 'asc' or 'desc'."
                });
            }

            var auctions = await repository.GetAll(
                status,
                sortBy,
                sortDirection,
                DateTimeOffset.UtcNow);

            return Results.Ok(auctions);
        });

        group.MapGet("/mine", async (HttpContext context, AuctionRepository repository) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null)
                return Results.Unauthorized();

            return Results.Ok(await repository.GetAll(
                null, "endTime", "asc", DateTimeOffset.UtcNow, sellerId.Value));
        });

        group.MapGet("/my-bids", async (HttpContext context, BidRepository bids) =>
        {
            int? buyerId = context.Session.GetInt32("UserId");
            if (buyerId is null)
                return Results.Unauthorized();

            return Results.Ok(await bids.GetAuctionsByBuyer(buyerId.Value));
        });
        group.MapGet("/{id:int}", async (
           int id,
           AuctionRepository auctions,
           BidRepository bids) =>
        {
           var auction = await auctions.GetById(id);
           if (auction is null) return Results.NotFound();

           var history = await bids.GetByAuction(id);
           bool ended = DateTimeOffset.UtcNow >= auction.EndTime;
           bool cancelled = auction.CancelledAt.HasValue;
           var highest = history.FirstOrDefault();

           return Results.Ok(new
           {
               auction.Id,
               auction.Name,
               auction.Description,
               auction.StartPrice,
               auction.EndTime,
               auction.SellerId,
               auction.CancelledAt,
               ended,
               status = cancelled ? "cancelled" : ended ? "ended" : "active",
               currentPrice = highest?.Amount,
               winnerId = ended && !cancelled ? highest?.BuyerId : null,
               bids = history
            });
        });
        group.MapPost("/{id:int}/cancel", async (
            int id,
            HttpContext context,
            UserRepository users,
            AuctionRepository auctions) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();

            var user = await users.GetById(userId.Value);
            if (user is null || !user.IsAdmin) return Results.StatusCode(403);

            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();

            var now = DateTimeOffset.UtcNow;
            string? error = AuctionRules.ValidateCancel(auction.EndTime, auction.CancelledAt, now);
            if (error is not null) return Results.Conflict(new { message = error });

            // Cancel() kontrollerar villkoren igen i databasen, ifall något ändrats sedan GetById.
            if (!await auctions.Cancel(id, now))
                return Results.Conflict(new { message = "Auction could not be cancelled." });

            return Results.Ok(new { auction.Id, status = "cancelled", cancelledAt = now });
        });
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionRepository repository) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            string? error = AuctionRules.Validate(
            data.Name, data.Description, data.StartPrice, data.EndTime, DateTimeOffset.UtcNow);
            if (error is not null) return Results.BadRequest(new { message = error });
            var auction = await repository.Create(
                data.Name.Trim(), data.Description.Trim(), data.StartPrice, data.EndTime, sellerId.Value);
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        });
    }
}
