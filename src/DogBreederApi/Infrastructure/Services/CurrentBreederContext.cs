using DogBreederApi.Application.Interfaces;

namespace DogBreederApi.Infrastructure.Services;

public class CurrentBreederContext : ICurrentBreederContext
{
    public Guid BreederId { get; set; }
}
