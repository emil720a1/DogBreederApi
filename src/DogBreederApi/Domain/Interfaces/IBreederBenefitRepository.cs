using DogBreederApi.Domain.Entities;

namespace DogBreederApi.Domain.Interfaces;

public interface IBreederBenefitRepository
{
    Task<BreederBenefit?> GetByBreederIdAsync(Guid breederId, CancellationToken ct = default);
    Task<bool> TryConsumeFreePublishAtomicAsync(Guid breederId, CancellationToken ct = default);
}
