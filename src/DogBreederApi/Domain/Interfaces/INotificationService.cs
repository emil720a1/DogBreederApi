namespace DogBreederApi.Domain.Interfaces;

public interface INotificationService
{
    Task SendPublishedEmailAsync(Guid breederId, Guid litterId, CancellationToken ct = default);
}
