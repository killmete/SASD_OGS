// Domain Layer (service): the customer's order history (UC-07). Read-only; buying is in PurchaseService.
using GameStore.DataAccessLayer;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>Lists past orders with the price actually paid and the refund time of each item.</summary>
public class OrderHistoryService(GameStoreDbContext db)
{
    /// <summary>Order history of the customer, newest first, with the price paid and refund time of each item (E08).</summary>
    public async Task<List<OrderDto>> GetOrdersAsync(int customerId)
    {
        bool customerExists = await db.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists)
        {
            throw ApiException.NotFound($"Customer {customerId} not found");
        }

        return await db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.OrderedAt)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderDto(
                o.Id,
                o.OrderedAt,
                o.TotalAmount,
                o.Items.OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.GameId, i.Game!.Title, i.UnitPrice, i.RefundedAt))
                    .ToList(),
                null)) // balanceAfter is only shown right after a purchase
            .ToListAsync();
    }
}
