// Domain Layer (DTOs): response records for genres and the store front (E01-E03).
namespace GameStore.DomainLayer.Dtos;

/// <summary>A genre (id is fixed by seed data, D8).</summary>
public record GenreDto(int Id, string Name);

/// <summary>One row of the search result: an on-sale game with its genre names and seller name.</summary>
public record GameSummaryDto(
    int Id,
    string Title,
    decimal Price,
    List<string> Genres,
    string SellerName);

/// <summary>Full details of an on-sale game.</summary>
public record GameDetailDto(
    int Id,
    string Title,
    string? Description,
    decimal Price,
    DateOnly? ReleaseDate,
    List<GenreDto> Genres,
    int SellerId,
    string SellerName);
