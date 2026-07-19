using DogBreederApi.Application.DTOs;
using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Enums;
using DogBreederApi.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DogBreederApi.Infrastructure.Persistence.Repositories;

public class LitterRepository : ILitterRepository
{
    private readonly AppDbContext _db;

    public LitterRepository(AppDbContext db) => _db = db;

    public async Task<Litter?> GetByIdAsync(Guid litterId, CancellationToken ct = default)
    {
        return await _db.Litters.FirstOrDefaultAsync(l => l.Id == litterId, ct);
    }

    public async Task<bool> TryPublishAtomicAsync(Guid litterId, Guid breederId, CancellationToken ct = default)
    {
        var updatedRows = await _db.Litters
            .Where(l => l.Id == litterId && l.BreederId == breederId && l.Status == LitterStatus.Approved)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, LitterStatus.Published), ct);
            
        return updatedRows > 0;
    }

    public async Task<IReadOnlyList<LitterDto>> GetLittersProjectedAsync(
        Guid breederId, LitterStatus? statusFilter,
        int pageNumber, int pageSize,
        CancellationToken ct = default)
    {
        return await BuildFilteredQuery(breederId, statusFilter)
            .AsNoTracking()
            .OrderByDescending(l => l.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new LitterDto(l.Id, l.BreederId, l.Status, l.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<int> CountByBreederIdAsync(
        Guid breederId, LitterStatus? statusFilter,
        CancellationToken ct = default)
    {
        return await BuildFilteredQuery(breederId, statusFilter).CountAsync(ct);
    }

    private IQueryable<Litter> BuildFilteredQuery(Guid breederId, LitterStatus? statusFilter)
    {
        IQueryable<Litter> query = _db.Litters.Where(l => l.BreederId == breederId);

        if (statusFilter.HasValue)
            query = query.Where(l => l.Status == statusFilter.Value);

        return query;
    }
}
