// Domain Layer (REST API): buy games and order history (E07, E08). HTTP only; rules are in PurchaseService / OrderHistoryService.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class OrdersController(PurchaseService purchaseService, OrderHistoryService orderHistoryService) : ControllerBase
{
    /// <summary>E07: buy one or more games (debit + order + Game List, all-or-nothing). 201 Created. UC-02.</summary>
    [HttpPost("customers/{customerId}/orders")]
    public async Task<ActionResult<OrderDto>> BuyGames(int customerId, BuyGamesRequest request)
    {
        OrderDto order = await purchaseService.BuyGamesAsync(customerId, request);
        // There is no "get one order" endpoint, so Location points to the order history that contains it.
        return Created($"/api/customers/{customerId}/orders", order);
    }

    /// <summary>E08: order history, newest first. UC-07.</summary>
    [HttpGet("customers/{customerId}/orders")]
    public async Task<ActionResult<List<OrderDto>>> GetOrders(int customerId)
    {
        return await orderHistoryService.GetOrdersAsync(customerId);
    }
}
