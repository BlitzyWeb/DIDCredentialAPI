using DID.Domain.Enums;

namespace DID.Domain.Entities;

public sealed class Credential : Entity
{
    private Credential()
    {
    }

    private Credential(Guid userId, string credentialType, DateTimeOffset now) : this()
    {
        UserId = userId;
        CredentialType = credentialType;
        Status = CredentialStatus.Pending;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid UserId { get; private set; }
    public string CredentialType { get; private set; } = null!;
    public string? CredentialReference { get; private set; }
    public string? IssuerDid { get; private set; }
    public CredentialStatus Status { get; private set; }
    public DateTimeOffset? IssuedAt { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public static Credential CreatePending(Guid userId, string credentialType, DateTimeOffset now) => new(userId, credentialType, now);

    public void SetIssuanceReference(string reference, string? issuerDid, DateTimeOffset now)
    {
        CredentialReference = reference;
        IssuerDid = issuerDid;
        Touch(now);
    }

    public void MarkActive(string credentialReference, string issuerDid, DateTimeOffset now, DateTimeOffset? expiresAt = null)
    {
        CredentialReference = credentialReference;
        IssuerDid = issuerDid;
        Status = CredentialStatus.Active;
        IssuedAt = now;
        ExpiresAt = expiresAt;
        Touch(now);
    }

    public void MarkFailed(DateTimeOffset now)
    {
        Status = CredentialStatus.Failed;
        Touch(now);
    }

    public void MarkRevoked(DateTimeOffset now)
    {
        Status = CredentialStatus.Revoked;
        RevokedAt = now;
        Touch(now);
    }
}
