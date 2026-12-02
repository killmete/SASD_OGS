// Domain Layer (DTOs): request/response records for refunds (E11, E12).
using GameStore.DataAccessLayer.Entities;

namespace GameStore.DomainLayer.Dtos;

/// <summary>Body of POST game-list/{gameId}:refund. Reason is optional (max 500 characters); the body itself may be left out.</summary>
public record RefundRequest(string? Reason);

/// <summary>Result of an approved refund. Amount = the price actually paid; BalanceAfter = bank balance after the credit.</summary>
public record RefundResultDto(
    int RefundRequestId,
    RefundStatus Status,
    decimal Amount,
    string DecisionNote,
    decimal BalanceAfter);

/// <summary>One refund attempt in the history, approved or rejected. PlaytimeMinutes is the snapshot taken at request time (D7).</summary>
public record RefundRequestDto(
    int Id,
    int GameId,
    string Title,
    DateTime RequestedAt,
    string? Reason,
    int PlaytimeMinutes,
    RefundStatus Status,
    string DecisionNote);
