using System.Text.Json;
using DID.Application.DTOs;
using DID.Application.Exceptions;
using DID.Application.Interfaces;
using DID.Application.Validators;
using DID.Domain.Entities;
using DID.Domain.Enums;

namespace DID.Application.Services;

public sealed class RegistrationService(
    IUserRepository users,
    IIdentityVerificationRepository verifications,
    IUnitOfWork unitOfWork,
    IPinHasher pinHasher,
    IIdentityVerificationService verificationService,
    IAuditService audit,
    IClock clock) : IRegistrationService
{
    public async Task<RegistrationResponse> RegisterAsync(RegisterCustomerRequest request, string? correlationId, CancellationToken cancellationToken)
    {
        var errors = RegistrationValidator.Validate(request);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var phone = request.PhoneNumber.Trim();
        if (await users.GetByPhoneNumberAsync(phone, cancellationToken) is not null ||
            await users.ExistsByBvnAsync(request.Bvn, cancellationToken) ||
            await users.ExistsByNinAsync(request.Nin, cancellationToken))
        {
            throw new ConflictException("An account already exists for one or more supplied identity details.");
        }

        var now = clock.UtcNow;
        var user = User.Register(phone, request.FullName.Trim(), request.DateOfBirth, request.Bvn, request.Nin, pinHasher.Hash(request.Pin));
        var verification = IdentityVerification.CreatePending(user.Id, "CBN");

        await users.AddAsync(user, cancellationToken);
        await verifications.AddAsync(verification, cancellationToken);
        await audit.WriteAsync(user.Id, AuditEventType.RegistrationStarted, new { user.Id }, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var status = await verificationService.VerifyAsync(user.Id, correlationId, cancellationToken);
        await audit.WriteAsync(user.Id, AuditEventType.RegistrationCompleted, new { status.Status }, correlationId, cancellationToken);

        return new RegistrationResponse(ToProfile(user), status);
    }

    private static CustomerProfileResponse ToProfile(User user) => new(
        user.Id,
        user.PhoneNumber,
        user.FullName,
        user.DateOfBirth,
        Mask(user.Bvn),
        Mask(user.Nin),
        user.Status.ToString());

    internal static string Mask(string value) => value.Length <= 4 ? new string('*', value.Length) : $"{new string('*', value.Length - 4)}{value[^4..]}";
}

public sealed class AuthenticationService(
    IUserRepository users,
    IPinHasher pinHasher,
    IAccessTokenService tokens,
    IUnitOfWork unitOfWork,
    IAuditService audit,
    IClock clock) : IAuthenticationService
{
    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? correlationId, CancellationToken cancellationToken)
    {
        var user = await users.GetByPhoneNumberAsync(request.PhoneNumber.Trim(), cancellationToken);
        if (user is null || !pinHasher.Verify(request.Pin, user.PinHash) || user.Status is AccountStatus.Suspended or AccountStatus.Locked)
        {
            await audit.WriteAsync(user?.Id, AuditEventType.LoginFailed, null, correlationId, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationException();
        }

        var token = tokens.Create(user);
        await audit.WriteAsync(user.Id, AuditEventType.LoginSucceeded, null, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AuthResponse(token.Token, token.ExpiresAt, ToProfile(user));
    }

    public async Task ChangePinAsync(Guid userId, ChangePinRequest request, string? correlationId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User was not found.");
        if (!pinHasher.Verify(request.CurrentPin, user.PinHash))
        {
            throw new AuthenticationException();
        }

        if (string.IsNullOrWhiteSpace(request.NewPin) || request.NewPin.Length is < 4 or > 12 || request.NewPin.Any(c => !char.IsDigit(c)))
        {
            throw new ValidationException(new[] { "PIN must contain 4 to 12 digits." });
        }

        user.ChangePinHash(pinHasher.Hash(request.NewPin), clock.UtcNow);
        await audit.WriteAsync(user.Id, AuditEventType.PinChanged, null, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static CustomerProfileResponse ToProfile(User user) => new(
        user.Id,
        user.PhoneNumber,
        user.FullName,
        user.DateOfBirth,
        RegistrationService.Mask(user.Bvn),
        RegistrationService.Mask(user.Nin),
        user.Status.ToString());
}

public sealed class IdentityVerificationService(
    IUserRepository users,
    IIdentityVerificationRepository verifications,
    ICbnIdentityService cbn,
    IUnitOfWork unitOfWork,
    IAuditService audit,
    IClock clock) : IIdentityVerificationService
{
    public async Task<VerificationStatusResponse> VerifyAsync(Guid userId, string? correlationId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User was not found.");
        var verification = await verifications.GetLatestByUserIdAsync(userId, cancellationToken);
        if (verification is null)
        {
            verification = IdentityVerification.CreatePending(userId, "CBN");
            await verifications.AddAsync(verification, cancellationToken);
        }

        var now = clock.UtcNow;
        verification.MarkPending(null, now);
        await audit.WriteAsync(userId, AuditEventType.CbnVerificationStarted, null, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var result = await cbn.VerifyIdentityAsync(new CbnIdentityRequest(user.Bvn, user.Nin, user.FullName, user.DateOfBirth, user.PhoneNumber), cancellationToken);
        switch (result.Outcome)
        {
            case CbnVerificationOutcome.Verified when Matches(user, result.Claims):
                verification.MarkVerified(result.ProviderReference, clock.UtcNow);
                user.Activate(clock.UtcNow);
                break;
            case CbnVerificationOutcome.Mismatch:
            case CbnVerificationOutcome.NotFound:
                verification.MarkFailed(result.FailureReason ?? "The identity data did not match the provider record.", result.ProviderReference, clock.UtcNow);
                break;
            case CbnVerificationOutcome.ProviderUnavailable:
                verification.MarkPending(result.FailureReason ?? "The provider is temporarily unavailable. Retry verification.", clock.UtcNow);
                break;
            default:
                verification.MarkRequiresReview(result.FailureReason ?? "The provider response requires review.", result.ProviderReference, clock.UtcNow);
                break;
        }

        await audit.WriteAsync(userId, AuditEventType.CbnVerificationCompleted, new { verification.Status }, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(verification);
    }

    public async Task<VerificationStatusResponse> GetStatusAsync(Guid userId, CancellationToken cancellationToken)
    {
        _ = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User was not found.");
        var verification = await verifications.GetLatestByUserIdAsync(userId, cancellationToken) ?? throw new NotFoundException("Verification status was not found.");
        return ToResponse(verification);
    }

    private static bool Matches(User user, CbnIdentityClaims? claims)
    {
        if (claims is null || string.IsNullOrWhiteSpace(claims.FullName) || claims.DateOfBirth is null)
        {
            return false;
        }

        return Normalize(user.FullName) == Normalize(claims.FullName) &&
               user.DateOfBirth == claims.DateOfBirth.Value &&
               (string.IsNullOrWhiteSpace(claims.PhoneNumber) || Normalize(user.PhoneNumber) == Normalize(claims.PhoneNumber)) &&
               (string.IsNullOrWhiteSpace(claims.Bvn) || claims.Bvn == user.Bvn) &&
               (string.IsNullOrWhiteSpace(claims.Nin) || claims.Nin == user.Nin);
    }

    private static string Normalize(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
    private static VerificationStatusResponse ToResponse(IdentityVerification verification) => new(verification.Id, verification.Provider, verification.Status.ToString(), verification.ProviderReference, verification.FailureReason, verification.VerifiedAt);
}

public sealed class CredentialService(
    IUserRepository users,
    IIdentityVerificationRepository verifications,
    ICredentialRepository credentials,
    ISsiService ssi,
    IUnitOfWork unitOfWork,
    IAuditService audit,
    IClock clock) : ICredentialService
{
    public async Task<CredentialResponse> IssueAsync(Guid userId, IssueCredentialRequest request, string? correlationId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User was not found.");
        var verification = await verifications.GetLatestByUserIdAsync(userId, cancellationToken);
        if (user.Status != AccountStatus.Active || verification?.Status != IdentityVerificationStatus.Verified)
        {
            throw new BusinessRuleException("Only a verified customer can start credential issuance.");
        }

        if (string.IsNullOrWhiteSpace(request.CredentialType))
        {
            throw new ValidationException(new[] { "Credential type is required." });
        }

        await audit.WriteAsync(userId, AuditEventType.CredentialIssuanceStarted, new { request.CredentialType }, correlationId, cancellationToken);
        var session = await ssi.CreateCredentialOfferAsync(new VerifiedIdentityClaims(user.Id, user.Bvn, user.Nin, user.FullName, user.DateOfBirth, user.PhoneNumber, request.CredentialType.Trim()), cancellationToken);
        var credential = Credential.CreatePending(userId, request.CredentialType.Trim(), clock.UtcNow);
        if (!string.IsNullOrWhiteSpace(session.Reference))
        {
            credential.SetIssuanceReference(session.Reference, session.IssuerDid, clock.UtcNow);
        }
        if (session.State == IssuanceState.Completed && !string.IsNullOrWhiteSpace(session.Reference))
        {
            credential.MarkActive(session.Reference, session.IssuerDid ?? string.Empty, clock.UtcNow);
        }
        else if (session.State == IssuanceState.Failed)
        {
            credential.MarkFailed(clock.UtcNow);
        }

        await credentials.AddAsync(credential, cancellationToken);
        await audit.WriteAsync(userId, AuditEventType.CredentialIssuanceCompleted, new { credential.Status, credential.Id }, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(credential, session.OfferUri);
    }

    public async Task<CredentialResponse> RefreshAsync(Guid userId, Guid credentialId, string? correlationId, CancellationToken cancellationToken)
    {
        var credential = await credentials.GetByIdAsync(credentialId, userId, cancellationToken) ?? throw new NotFoundException("Credential was not found.");
        if (string.IsNullOrWhiteSpace(credential.CredentialReference))
        {
            throw new BusinessRuleException("This credential does not have an issuance reference to refresh.");
        }

        var status = await ssi.GetIssuanceStatusAsync(credential.CredentialReference, cancellationToken);
        if (status.State == IssuanceState.Completed && !string.IsNullOrWhiteSpace(status.CredentialReference))
        {
            credential.MarkActive(status.CredentialReference, credential.IssuerDid ?? string.Empty, clock.UtcNow);
        }
        else if (status.State == IssuanceState.Failed)
        {
            credential.MarkFailed(clock.UtcNow);
        }

        await audit.WriteAsync(userId, AuditEventType.CredentialIssuanceCompleted, new { credential.Id, credential.Status }, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(credential, null);
    }

    public async Task<IReadOnlyList<CredentialResponse>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        (await credentials.ListByUserIdAsync(userId, cancellationToken)).Select(c => ToResponse(c, null)).ToArray();

    public async Task<CredentialResponse> GetAsync(Guid userId, Guid credentialId, CancellationToken cancellationToken)
    {
        var credential = await credentials.GetByIdAsync(credentialId, userId, cancellationToken) ?? throw new NotFoundException("Credential was not found.");
        return ToResponse(credential, null);
    }

    public async Task<CredentialResponse> RevokeAsync(Guid userId, Guid credentialId, string? correlationId, CancellationToken cancellationToken)
    {
        var credential = await credentials.GetByIdAsync(credentialId, userId, cancellationToken) ?? throw new NotFoundException("Credential was not found.");
        if (credential.Status != CredentialStatus.Active || string.IsNullOrWhiteSpace(credential.CredentialReference))
        {
            throw new BusinessRuleException("Only an active issued credential can be revoked.");
        }

        await ssi.RevokeCredentialAsync(credential.CredentialReference, cancellationToken);
        credential.MarkRevoked(clock.UtcNow);
        await audit.WriteAsync(userId, AuditEventType.CredentialRevoked, new { credential.Id }, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(credential, null);
    }

    private static CredentialResponse ToResponse(Credential credential, string? offerUri) => new(credential.Id, credential.CredentialType, credential.CredentialReference, offerUri, credential.IssuerDid, credential.Status.ToString(), credential.IssuedAt, credential.ExpiresAt, credential.RevokedAt);
}

public sealed class DocumentService(
    IDocumentRepository documents,
    IObjectStorage storage,
    IUnitOfWork unitOfWork,
    IAuditService audit,
    IClock clock,
    DocumentOptions options) : IDocumentService
{
    public async Task<DocumentResponse> UploadAsync(Guid userId, Stream content, string fileName, string contentType, long length, string documentType, string? correlationId, CancellationToken cancellationToken)
    {
        if (length <= 0 || length > options.MaxFileSizeBytes)
        {
            throw new ValidationException(new[] { $"Document size must be between 1 byte and {options.MaxFileSizeBytes} bytes." });
        }

        if (!options.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            throw new ValidationException(new[] { "The document content type is not allowed." });
        }

        var extension = contentType.ToLowerInvariant() switch
        {
            "application/pdf" => ".pdf",
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            _ => ".bin"
        };
        var key = $"users/{userId:D}/documents/{Guid.NewGuid():N}{extension}";
        await storage.PutAsync(key, content, contentType, cancellationToken);
        var document = Document.Create(userId, string.IsNullOrWhiteSpace(documentType) ? "Other" : documentType.Trim(), key, contentType, length, clock.UtcNow);
        await documents.AddAsync(document, cancellationToken);
        await audit.WriteAsync(userId, AuditEventType.DocumentUploaded, new { document.Id, document.DocumentType }, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(document);
    }

    public async Task<IReadOnlyList<DocumentResponse>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        (await documents.ListActiveByUserIdAsync(userId, cancellationToken)).Select(ToResponse).ToArray();

    public async Task DeleteAsync(Guid userId, Guid documentId, string? correlationId, CancellationToken cancellationToken)
    {
        var document = await documents.GetByIdAsync(documentId, userId, cancellationToken) ?? throw new NotFoundException("Document was not found.");
        await storage.DeleteAsync(document.StorageKey, cancellationToken);
        document.MarkDeleted(clock.UtcNow);
        await audit.WriteAsync(userId, AuditEventType.DocumentDeleted, new { document.Id }, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static DocumentResponse ToResponse(Document document) => new(document.Id, document.DocumentType, document.ContentType, document.SizeBytes, document.Status.ToString(), document.UploadedAt, document.DeletedAt);
}

public sealed class DocumentOptions
{
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
    public string[] AllowedContentTypes { get; set; } = ["application/pdf", "image/jpeg", "image/png"];
}
