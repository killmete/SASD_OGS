// Domain Layer (REST API): the customer's Game List, simulated play and refund (E09, E10, E11). HTTP only; rules are in GameListService / RefundService.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class GameListController(GameListService gameListService, RefundService refundService) : ControllerBase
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

    /// <summary>E11: refund an owned game (bought at most 14 days ago and played less than 120 minutes). UC-05.</summary>
    [HttpPost("customers/{customerId}/game-list/{gameId}:refund")]
    public async Task<ActionResult<RefundResultDto>> RefundGame(
        int customerId,
        int gameId,
        // The reason is optional, so an empty body is allowed too (it arrives as null).
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefundRequest? request)
    {
        return await refundService.RefundAsync(customerId, gameId, request);
    }
}
