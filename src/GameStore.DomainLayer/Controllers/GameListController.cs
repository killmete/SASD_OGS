// Domain Layer (REST API): the customer's Game List and simulated play (E09, E10). HTTP only; rules are in GameListService.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class GameListController(GameListService gameListService) : ControllerBase
{
    /// <summary>E09: games the customer owns, newest purchase first, with refund deadline and status. UC-03.</summary>
    [HttpGet("customers/{customerId}/game-list")]
    public async Task<ActionResult<List<GameListEntryDto>>> GetGameList(int customerId)
    {
        return await gameListService.GetGameListAsync(customerId);
    }

    /// <summary>E10: play an owned game (simulated) by adding 1-1440 minutes of playtime. UC-04.</summary>
    [HttpPost("customers/{customerId}/game-list/{gameId}:play")]
    public async Task<ActionResult<GameListEntryDto>> PlayGame(int customerId, int gameId, PlayRequest request)
    {
        return await gameListService.PlayAsync(customerId, gameId, request);
    }
}
