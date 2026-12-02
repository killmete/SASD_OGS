// Domain Layer (REST API): store front endpoints - search games and game details (E02, E03). HTTP only.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class GamesController(GameSearchService gameSearchService) : ControllerBase
{
    /// <summary>E02: search OnSale games; every filter is optional, 20 per page ordered by title. UC-01.</summary>
    [HttpGet("games")]
    public async Task<ActionResult<List<GameSummaryDto>>> SearchGames(
        string? search, int? genreId, decimal? minPrice, decimal? maxPrice, int page = 1)
    {
        return await gameSearchService.SearchGamesAsync(search, genreId, minPrice, maxPrice, page);
    }

    /// <summary>E03: details of one OnSale game (404 otherwise). UC-01.</summary>
    [HttpGet("games/{gameId}")]
    public async Task<ActionResult<GameDetailDto>> GetGame(int gameId)
    {
        return await gameSearchService.GetGameAsync(gameId);
    }
}
