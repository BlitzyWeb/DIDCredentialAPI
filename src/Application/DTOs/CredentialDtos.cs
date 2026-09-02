namespace DID.Application.DTOs;

public sealed record IssueCredentialRequest(string CredentialType);

public sealed record CredentialResponse(
    Guid Id,
    string CredentialType,
    string? CredentialReference,
    string? OfferUri,
    string? IssuerDid,
    string Status,
    DateTimeOffset? IssuedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? RevokedAt);
