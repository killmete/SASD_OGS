// Domain Layer (DTOs): request record for setting a customer's interests (E05).
namespace GameStore.DomainLayer.Dtos;

/// <summary>
/// Body of PUT interests: the complete new set of genre ids (replace-all). [] clears all interests (UC-06 2b).
/// Nullable so a missing genreIds gets our own 400 message instead of silently clearing everything.
/// </summary>
public record SetInterestsRequest(List<int>? GenreIds);
