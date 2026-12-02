// Domain Layer (REST API): customer interests and recommended games (E05, E06, UC-06). HTTP only.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class CustomerInterestsController(
    InterestService interestService,
    RecommendationService recommendationService) : ControllerBase
{
    /// <summary>E05: replaces the customer's interests with the given genre ids; returns the genres. UC-06.</summary>
    [HttpPut("customers/{customerId}/interests")]
    public async Task<ActionResult<List<GenreDto>>> SetInterests(int customerId, SetInterestsRequest request)
    {
        return await interestService.SetInterestsAsync(customerId, request);
    }

    /// <summary>E06: up to 10 on-sale, not-owned games matching the customer's interests (D9). UC-06.</summary>
    [HttpGet("customers/{customerId}/recommended-games")]
    public async Task<ActionResult<List<GameSummaryDto>>> GetRecommendedGames(int customerId)
    {
        return await recommendationService.GetRecommendedGamesAsync(customerId);
    }
}
