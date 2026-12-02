// Domain Layer (DTOs): request/response records for the Game List (E09, E10).
namespace GameStore.DomainLayer.Dtos;

/// <summary>One owned game. RefundDeadline = AddedAt + 14 days; IsRefundable is the refund rule checked right now.</summary>
public record GameListEntryDto(
    int GameId,
    string Title,
    DateTime AddedAt,
    int PlaytimeMinutes,
    DateTime RefundDeadline,
    bool IsRefundable);

/// <summary>Body of POST game-list/{gameId}:play. Nullable so a missing value gets our own 400 message.</summary>
public record PlayRequest(int? Minutes);
