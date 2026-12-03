// Domain Layer (DTOs): request/response records for the simulated bank endpoints (E19, E20).
using GameStore.DataAccessLayer.Entities;

namespace GameStore.DomainLayer.Dtos;

/// <summary>Body of :deposit (demo only). Amount must be &gt; 0 with at most 2 decimals and at most 1000000.00 (D21).</summary>
public record DepositRequest(decimal Amount);

/// <summary>A bank account with its balance and the 10 latest transactions.</summary>
public record BankAccountDto(
    string AccountNo,
    string OwnerName,
    decimal Balance,
    bool IsFrozen,
    List<BankTransactionDto> RecentTransactions);

/// <summary>One money movement; Type is sent as "Debit" or "Credit".</summary>
public record BankTransactionDto(
    int Id,
    BankTransactionType Type,
    decimal Amount,
    string Reference,
    DateTime CreatedAt);
