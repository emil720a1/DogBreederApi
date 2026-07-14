using System.ComponentModel.DataAnnotations;
using DogBreederApi.Domain.Exceptions;

namespace DogBreederApi.Domain.Entities;

public class BreederBenefit
{
    public Guid BreederId { get; private set; }
    public int FreeLimit { get; private set; }

    [ConcurrencyCheck]
    public int UsedCount { get; private set; }

    public bool HasFreePublishesAvailable => UsedCount < FreeLimit;

    private BreederBenefit() { } // EF Core

    public void ConsumeFreePublish()
    {
        if (!HasFreePublishesAvailable)
            throw new DomainException($"Free publish limit exceeded. Limit: {FreeLimit}, Used: {UsedCount}.");

        UsedCount++;
    }
}
