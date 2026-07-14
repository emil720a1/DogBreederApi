using DogBreederApi.Domain.Enums;
using DogBreederApi.Domain.Exceptions;

namespace DogBreederApi.Domain.Entities;

public class Litter
{
    public Guid Id { get; private set; }
    public Guid BreederId { get; private set; }
    public LitterStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Litter() { } // EF Core

    public static Litter Create(Guid breederId, TimeProvider timeProvider)
    {
        return new Litter
        {
            Id = Guid.NewGuid(),
            BreederId = breederId,
            Status = LitterStatus.Draft,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };
    }

    public void Publish()
    {
        if (Status != LitterStatus.Approved)
            throw new DomainException($"Litter must be in 'Approved' status to publish. Current status: '{Status}'.");

        Status = LitterStatus.Published;
    }

    public void EnsureOwnedBy(Guid breederId)
    {
        if (BreederId != breederId)
            throw new ForbiddenException("You do not have permission to publish this litter.");
    }
}
