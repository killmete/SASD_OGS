// Domain Layer (DTOs): response record for a customer (E04).
namespace GameStore.DomainLayer.Dtos;

/// <summary>A customer with the bank account used for payments and the genre ids they are interested in.</summary>
public record CustomerDto(
    int Id,
    string DisplayName,
    string Email,
    string BankAccountNo,
    List<int> InterestGenreIds);
