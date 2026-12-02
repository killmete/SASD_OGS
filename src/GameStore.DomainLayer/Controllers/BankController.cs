// Domain Layer (REST API): demo-only simulated bank endpoints (E19, E20). HTTP only; logic is in BankDemoService.
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Controllers;

[ApiController]
[Route("api")]
public class BankController(BankDemoService bankDemoService) : ControllerBase
{
    /// <summary>E19: balance and the 10 latest transactions. UC-02 (demo support).</summary>
    [HttpGet("bank/accounts/{accountNo}")]
    public async Task<ActionResult<BankAccountDto>> GetAccount(string accountNo)
    {
        return await bankDemoService.GetAccountAsync(accountNo);
    }

    /// <summary>E20: put money into a simulated account. UC-02 (demo support).</summary>
    [HttpPost("bank/accounts/{accountNo}:deposit")]
    public async Task<ActionResult<BankAccountDto>> Deposit(string accountNo, DepositRequest request)
    {
        return await bankDemoService.DepositAsync(accountNo, request);
    }
}
