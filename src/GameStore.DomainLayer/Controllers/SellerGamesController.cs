// Domain Layer (REST API): seller game management and sales (E13-E18). HTTP only; rules are in SellerGameService / SellerSalesService.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class SellerGamesController(SellerGameService sellerGameService, SellerSalesService sellerSalesService) : ControllerBase
{
    /// <summary>E13: all games of the seller in every status. UC-11, UC-12.</summary>
    [HttpGet("sellers/{sellerId}/games")]
    public async Task<ActionResult<List<SellerGameDto>>> GetSellerGames(int sellerId)
    {
        return await sellerGameService.GetGamesAsync(sellerId);
    }

    /// <summary>E14: add a new game as Draft. 201 Created. UC-11.</summary>
    [HttpPost("sellers/{sellerId}/games")]
    public async Task<ActionResult<SellerGameDto>> AddGame(int sellerId, SaveGameRequest request)
    {
        SellerGameDto game = await sellerGameService.AddGameAsync(sellerId, request);
        // There is no "get one seller game" endpoint, so Location points to the seller's game list that contains it.
        return Created($"/api/sellers/{sellerId}/games", game);
    }

    /// <summary>E15: edit a game's data and genres; status does not change. UC-12.</summary>
    [HttpPut("sellers/{sellerId}/games/{gameId}")]
    public async Task<ActionResult<SellerGameDto>> EditGame(int sellerId, int gameId, SaveGameRequest request)
    {
        return await sellerGameService.EditGameAsync(sellerId, gameId, request);
    }

    /// <summary>E16: Draft/Unlisted -> OnSale. UC-12.</summary>
    [HttpPost("sellers/{sellerId}/games/{gameId}:publish")]
    public async Task<ActionResult<SellerGameDto>> PublishGame(int sellerId, int gameId)
    {
        return await sellerGameService.PublishAsync(sellerId, gameId);
    }

    /// <summary>E17: OnSale -> Unlisted. UC-12.</summary>
    [HttpPost("sellers/{sellerId}/games/{gameId}:unlist")]
    public async Task<ActionResult<SellerGameDto>> UnlistGame(int sellerId, int gameId)
    {
        return await sellerGameService.UnlistAsync(sellerId, gameId);
    }

    /// <summary>E18: units sold, units refunded and revenue per game. UC-13.</summary>
    [HttpGet("sellers/{sellerId}/sales")]
    public async Task<ActionResult<List<GameSalesDto>>> GetSales(int sellerId)
    {
        return await sellerSalesService.GetSalesAsync(sellerId);
    }
}
