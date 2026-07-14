using DogBreederApi.Domain.Entities;

namespace DogBreederApi.Domain.Interfaces;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog entry, CancellationToken ct = default);
}
