using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DogBreederApi.Infrastructure.Persistence.Repositories;

public class BreederBenefitRepository : IBreederBenefitRepository
{
    private readonly AppDbContext _db;

    public BreederBenefitRepository(AppDbContext db) => _db = db;

    public async Task<BreederBenefit?> GetByBreederIdAsync(Guid breederId, CancellationToken ct = default)
    {
        return await _db.BreederBenefits.FirstOrDefaultAsync(b => b.BreederId == breederId, ct);
    }
}
