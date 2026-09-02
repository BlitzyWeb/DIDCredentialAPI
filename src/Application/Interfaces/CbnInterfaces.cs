namespace DID.Application.Interfaces;

public interface ICbnIdentityService
{
    Task<CbnIdentityResult> VerifyIdentityAsync(CbnIdentityRequest request, CancellationToken cancellationToken);
}

public sealed record CbnIdentityRequest(
    string Bvn,
    string Nin,
    string FullName,
    DateOnly DateOfBirth,
    string PhoneNumber);

public enum CbnVerificationOutcome
{
    Verified = 1,
    NotFound = 2,
    Mismatch = 3,
    RequiresReview = 4,
    ProviderUnavailable = 5,
    InvalidResponse = 6
}

public sealed record CbnIdentityClaims(
    string? Bvn,
    string? Nin,
    string? FullName,
    DateOnly? DateOfBirth,
    string? PhoneNumber);

public sealed record CbnIdentityResult(
    CbnVerificationOutcome Outcome,
    string? ProviderReference,
    CbnIdentityClaims? Claims,
    string? FailureReason);
