using DID.Domain.Enums;

namespace DID.Domain.Entities;

public sealed class Document : Entity
{
    private Document()
    {
    }

    private Document(Guid userId, string documentType, string storageKey, string contentType, long sizeBytes, DateTimeOffset now) : this()
    {
        UserId = userId;
        DocumentType = documentType;
        StorageKey = storageKey;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        Status = DocumentStatus.Active;
        UploadedAt = now;
    }

    public Guid UserId { get; private set; }
    public string DocumentType { get; private set; } = null!;
    public string StorageKey { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public DocumentStatus Status { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public static Document Create(Guid userId, string documentType, string storageKey, string contentType, long sizeBytes, DateTimeOffset now) =>
        new(userId, documentType, storageKey, contentType, sizeBytes, now);

    public void MarkDeleted(DateTimeOffset now)
    {
        Status = DocumentStatus.Deleted;
        DeletedAt = now;
        Touch(now);
    }
}
