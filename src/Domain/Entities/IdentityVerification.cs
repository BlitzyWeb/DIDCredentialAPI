using DID.Domain.Enums;

namespace DID.Domain.Entities;

public sealed class IdentityVerification : Entity
{
    private IdentityVerification()
    {
    }

    private IdentityVerification(Guid userId, string provider) : this()
    {
        UserId = userId;
        Provider = provider;
        Status = IdentityVerificationStatus.Pending;
    }

    public Guid UserId { get; private set; }
    public string Provider { get; private set; } = null!;
    public string? ProviderReference { get; private set; }
    public IdentityVerificationStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset? VerifiedAt { get; private set; }

    public static IdentityVerification CreatePending(Guid userId, string provider) => new(userId, provider);

    public void MarkVerified(string? providerReference, DateTimeOffset now)
    {
        ProviderReference = providerReference;
        Status = IdentityVerificationStatus.Verified;
        FailureReason = null;
        VerifiedAt = now;
        Touch(now);
    }

    public void MarkFailed(string reason, string? providerReference, DateTimeOffset now)
    {
        ProviderReference = providerReference;
        Status = IdentityVerificationStatus.Failed;
        FailureReason = reason;
        VerifiedAt = null;
        Touch(now);
    }

    public void MarkRequiresReview(string reason, string? providerReference, DateTimeOffset now)
    {
        ProviderReference = providerReference;
        Status = IdentityVerificationStatus.RequiresReview;
        FailureReason = reason;
        VerifiedAt = null;
        Touch(now);
    }

    public void MarkPending(string? reason, DateTimeOffset now)
    {
        Status = IdentityVerificationStatus.Pending;
        FailureReason = reason;
        VerifiedAt = null;
        Touch(now);
    }
}
