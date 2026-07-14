namespace DogBreederApi.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; private set; }
    public Guid EntityId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private AuditLog() { } // EF Core

    public static AuditLog Create(Guid entityId, string action, TimeProvider timeProvider)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityId = entityId,
            Action = action,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };
    }
}
