using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Interfaces;

namespace DogBreederApi.Infrastructure.Persistence.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _db;

    public AuditLogRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(AuditLog entry, CancellationToken ct = default)
    {
        await _db.AuditLogs.AddAsync(entry, ct);
    }
}
