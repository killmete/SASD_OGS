// Domain Layer (REST API): customer profile, interests, recommendations and refund history (E04, E05, E06, E12). HTTP only.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class CustomersController(
    GameSearchService gameSearchService,
    InterestService interestService,
    RecommendationService recommendationService,
    RefundService refundService) : ControllerBase
{
    /// <summary>E04: customer with bank account number and interest genre ids. UC-06.</summary>
    [HttpGet("customers/{customerId}")]
    public async Task<ActionResult<CustomerDto>> GetCustomer(int customerId)
    {
        return await gameSearchService.GetCustomerAsync(customerId);
    }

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

    /// <summary>E12: the customer's refund attempts (approved and rejected), newest first. UC-05.</summary>
    [HttpGet("customers/{customerId}/refund-requests")]
    public async Task<ActionResult<List<RefundRequestDto>>> GetRefundRequests(int customerId)
    {
        return await refundService.GetRefundRequestsAsync(customerId);
    }
}
