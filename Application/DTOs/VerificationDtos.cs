namespace DID.Application.DTOs;

public sealed record VerificationStatusResponse(
    Guid Id,
    string Provider,
    string Status,
    string? ProviderReference,
    string? FailureReason,
    DateTimeOffset? VerifiedAt);
