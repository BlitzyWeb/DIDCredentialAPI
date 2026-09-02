using DID.Domain.Enums;

namespace DID.Domain.Entities;

public sealed class AuditLog : Entity
{
    private AuditLog()
    {
    }

    private AuditLog(Guid? userId, AuditEventType eventType, string? metadataJson, string? correlationId, DateTimeOffset now) : this()
    {
        UserId = userId;
        EventType = eventType;
        MetadataJson = metadataJson;
        CorrelationId = correlationId;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid? UserId { get; private set; }
    public AuditEventType EventType { get; private set; }
    public string? MetadataJson { get; private set; }
    public string? CorrelationId { get; private set; }

    public static AuditLog Create(Guid? userId, AuditEventType eventType, string? metadataJson, string? correlationId, DateTimeOffset now) =>
        new(userId, eventType, metadataJson, correlationId, now);
}
