using DogBreederApi.Application.DTOs;
using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Enums;

namespace DogBreederApi.Domain.Interfaces;

public interface ILitterRepository
{
    Task<Litter?> GetByIdAsync(Guid litterId, CancellationToken ct = default);
    Task<bool> TryPublishAtomicAsync(Guid litterId, Guid breederId, CancellationToken ct = default);

    Task<IReadOnlyList<LitterDto>> GetLittersProjectedAsync(
        Guid breederId, LitterStatus? statusFilter,
        int pageNumber, int pageSize,
        CancellationToken ct = default);

    Task<int> CountByBreederIdAsync(
        Guid breederId, LitterStatus? statusFilter,
        CancellationToken ct = default);
}
