// Domain Layer (service): a customer sets the genres they are interested in (UC-06, E05).
using GameStore.DataAccessLayer;
using GameStore.DataAccessLayer.Entities;
using GameStore.DomainLayer.Dtos;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DomainLayer.Services;

/// <summary>Customer interests (customer_interests). They are the input of the recommendations (D9).</summary>
public class InterestService(GameStoreDbContext db)
{
    /// <summary>Replaces the customer's interests with exactly these genre ids and returns them as genres ordered by id (E05).</summary>
    public async Task<List<GenreDto>> SetInterestsAsync(int customerId, SetInterestsRequest request)
    {
        // UC-06 extension 1a/4a: unknown customer -> 404.
        bool customerExists = await db.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists)
        {
            throw ApiException.NotFound($"Customer {customerId} not found");
        }

        List<GenreDto> genres = await ValidateGenreIdsAsync(request.GenreIds);
        List<int> wantedIds = genres.Select(g => g.Id).ToList();

        // Replace-all (UC-06 step 3): remove rows that are not wanted any more, add the new ones.
        // Rows that stay the same are left alone, so EF never deletes and re-inserts the same key.
        var current = await db.CustomerInterests
            .Where(ci => ci.CustomerId == customerId)
            .ToListAsync();
        foreach (CustomerInterest interest in current)
        {
            if (!wantedIds.Contains(interest.GenreId))
            {
                db.CustomerInterests.Remove(interest);
            }
        }
        foreach (int genreId in wantedIds)
        {
            bool alreadyThere = current.Any(ci => ci.GenreId == genreId);
            if (!alreadyThere)
            {
                db.CustomerInterests.Add(new CustomerInterest { CustomerId = customerId, GenreId = genreId });
            }
        }

        // One SaveChanges = one database transaction: the old set and the new set are never mixed.
        await db.SaveChangesAsync();
        return genres;
    }

    // UC-06 extension 2a: missing, duplicate or unknown genre ids are invalid input (400). Returns the genres ordered by id.
    private async Task<List<GenreDto>> ValidateGenreIdsAsync(List<int>? genreIds)
    {
        if (genreIds == null)
        {
            throw ApiException.BadRequest("genreIds is required (use [] to clear all interests)");
        }
        if (genreIds.Distinct().Count() != genreIds.Count)
        {
            throw ApiException.BadRequest("genreIds must not contain duplicates");
        }

        var genres = await db.Genres.AsNoTracking()
            .Where(g => genreIds.Contains(g.Id))
            .OrderBy(g => g.Id)
            .Select(g => new GenreDto(g.Id, g.Name))
            .ToListAsync();
        foreach (int id in genreIds)
        {
            // Unknown genre id is invalid input (400), not 404: the URL itself is fine (same as seller games).
            if (!genres.Any(g => g.Id == id))
            {
                throw ApiException.BadRequest($"Genre {id} does not exist");
            }
        }
        return genres;
    }
}
