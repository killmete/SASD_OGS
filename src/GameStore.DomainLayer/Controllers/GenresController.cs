// Domain Layer (REST API): genre list endpoint (E01). HTTP only; logic is in GameSearchService.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class GenresController(GameSearchService gameSearchService) : ControllerBase
{
    /// <summary>E01: all genres ordered by id. UC-01, UC-06, UC-11.</summary>
    [HttpGet("genres")]
    public async Task<ActionResult<List<GenreDto>>> GetGenres()
    {
        return await gameSearchService.GetGenresAsync();
    }
}
