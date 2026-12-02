// Domain Layer (DTOs): request/response records for buying games and order history (E07, E08).
namespace GameStore.DomainLayer.Dtos;

/// <summary>Body of POST /orders. Nullable so a missing list gets our own 400 message, not a generic one.</summary>
public record BuyGamesRequest(List<int>? GameIds);

/// <summary>One order. BalanceAfter is filled only in the purchase response; it is null in the history.</summary>
public record OrderDto(
    int OrderId,
    DateTime OrderedAt,
    decimal TotalAmount,
    List<OrderItemDto> Items,
    decimal? BalanceAfter);

/// <summary>One game inside an order, with the price actually paid. RefundedAt null = not refunded.</summary>
public record OrderItemDto(
    int OrderItemId,
    int GameId,
    string Title,
    decimal UnitPrice,
    DateTime? RefundedAt);
