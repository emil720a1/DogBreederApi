using DogBreederApi.Domain.Interfaces;

namespace DogBreederApi.Infrastructure.Services;

public class MockNotificationService : INotificationService
{
    private readonly ILogger<MockNotificationService> _logger;

    public MockNotificationService(ILogger<MockNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendPublishedEmailAsync(Guid breederId, Guid litterId, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "[MockEmail] Would send 'Litter Published' email to breeder {BreederId} for litter {LitterId}",
            breederId, litterId);

        return Task.CompletedTask;
    }
}
