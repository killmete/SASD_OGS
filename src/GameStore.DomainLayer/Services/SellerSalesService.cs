// Domain Layer (service): sales report per game for a seller (UC-13). Read-only; revenue is computed, never paid out (D18).
using GameStore.DataAccessLayer;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>Counts sales from order_items. An item with refunded_at set is a refunded sale.</summary>
public class SellerSalesService(GameStoreDbContext db)
{
    /// <summary>
    /// One row per game of the seller (every status, also games never sold), ordered by game id (E18):
    /// unitsSold = all order items, unitsRefunded = items with refunded_at, revenue = sum of unit_price of items not refunded.
    /// </summary>
    public async Task<List<GameSalesDto>> GetSalesAsync(int sellerId)
    {
        bool sellerExists = await db.Sellers.AnyAsync(s => s.Id == sellerId);
        if (!sellerExists)
        {
            throw ApiException.NotFound($"Seller {sellerId} not found");
        }

        return await db.Games.AsNoTracking()
            .Where(g => g.SellerId == sellerId)
            .OrderBy(g => g.Id)
            .Select(g => new GameSalesDto(
                g.Id,
                g.Title,
                g.Status,
                db.OrderItems.Count(i => i.GameId == g.Id),
                db.OrderItems.Count(i => i.GameId == g.Id && i.RefundedAt != null),
                // unit_price = price actually paid (D11), so a later price change does not alter past revenue.
                // SUM of no rows is NULL in SQL, hence the nullable cast and "?? 0".
                db.OrderItems.Where(i => i.GameId == g.Id && i.RefundedAt == null).Sum(i => (decimal?)i.UnitPrice) ?? 0m))
            .ToListAsync();
    }
}
