// Domain Layer (DTOs): request/response records for seller game management and sales (E13-E18).
using GameStore.DataAccessLayer.Entities;

namespace GameStore.DomainLayer.Dtos;

/// <summary>
/// Body of POST and PUT seller games. Title and GenreIds are nullable so a missing value gets our own 400 message.
/// A missing genreIds means "no genres" (allowed for a Draft; publishing needs at least one, D12); an OnSale game must keep at least one genre (D22).
/// </summary>
public record SaveGameRequest(
    string? Title,
    string? Description,
    decimal Price,
    DateOnly? ReleaseDate,
    List<int>? GenreIds);

/// <summary>A game as its seller sees it, in any status; Status is sent as "Draft", "OnSale" or "Unlisted".</summary>
public record SellerGameDto(
    int Id,
    string Title,
    string? Description,
    decimal Price,
    GameStatus Status,
    DateOnly? ReleaseDate,
    List<int> GenreIds,
    DateTime CreatedAt);

/// <summary>Sales of one game: all items sold, items refunded, and revenue = sum of unit_price not refunded (D18).</summary>
public record GameSalesDto(
    int GameId,
    string Title,
    GameStatus Status,
    int UnitsSold,
    int UnitsRefunded,
    decimal Revenue);
