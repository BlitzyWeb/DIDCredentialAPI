namespace DID.Application.Interfaces;

public interface ISsiService
{
    Task<IssuanceSession> CreateCredentialOfferAsync(VerifiedIdentityClaims claims, CancellationToken cancellationToken);
    Task<IssuanceStatus> GetIssuanceStatusAsync(string issuanceReference, CancellationToken cancellationToken);
    Task<VerificationResult> VerifyPresentationAsync(string presentationRequestOrReference, CancellationToken cancellationToken);
    Task RevokeCredentialAsync(string credentialReference, CancellationToken cancellationToken);
}

public sealed record VerifiedIdentityClaims(
    Guid UserId,
    string Bvn,
    string Nin,
    string FullName,
    DateOnly DateOfBirth,
    string PhoneNumber,
    string CredentialType);

public enum IssuanceState
{
    Pending = 1,
    Completed = 2,
    Failed = 3
}

public sealed record IssuanceSession(
    string? Reference,
    string? OfferUri,
    string? IssuerDid,
    IssuanceState State,
    string? FailureReason);

public sealed record IssuanceStatus(string Reference, IssuanceState State, string? CredentialReference, string? FailureReason);

public sealed record VerificationResult(bool IsValid, string? CredentialReference, string? FailureReason);
