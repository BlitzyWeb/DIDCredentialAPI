namespace DID.Application.DTOs;

public sealed record DocumentResponse(
    Guid Id,
    string DocumentType,
    string ContentType,
    long SizeBytes,
    string Status,
    DateTimeOffset UploadedAt,
    DateTimeOffset? DeletedAt);
