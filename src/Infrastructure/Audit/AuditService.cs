using System.Text.Json;
using DID.Application.Interfaces;
using DID.Domain.Entities;
using DID.Domain.Enums;

namespace DID.Infrastructure.Audit;

public sealed class AuditService(IAuditRepository audits, IClock clock) : IAuditService
{
    public async Task WriteAsync(Guid? userId, AuditEventType eventType, object? metadata, string? correlationId, CancellationToken cancellationToken)
    {
        var metadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata);
        await audits.AddAsync(AuditLog.Create(userId, eventType, metadataJson, correlationId, clock.UtcNow), cancellationToken);
    }
}
