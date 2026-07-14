using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Enums;

namespace DogBreederApi.Application.DTOs;

public record LitterDto(
    Guid Id,
    Guid BreederId,
    LitterStatus Status,
    DateTime CreatedAt
)
{
    public static LitterDto FromEntity(Litter litter) =>
        new(litter.Id, litter.BreederId, litter.Status, litter.CreatedAt);
}
