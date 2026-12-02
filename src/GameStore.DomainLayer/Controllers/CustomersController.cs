// Domain Layer (REST API): customer profile endpoints (E04; E05, E06, E12 come in later slices). HTTP only.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class CustomersController(GameSearchService gameSearchService) : ControllerBase
{
    /// <summary>E04: customer with bank account number and interest genre ids. UC-06.</summary>
    [HttpGet("customers/{customerId}")]
    public async Task<ActionResult<CustomerDto>> GetCustomer(int customerId)
    {
        return await gameSearchService.GetCustomerAsync(customerId);
    }
}
