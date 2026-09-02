using DID.Application.DTOs;

namespace DID.Application.Interfaces;

public interface IRegistrationService
{
    Task<RegistrationResponse> RegisterAsync(RegisterCustomerRequest request, string? correlationId, CancellationToken cancellationToken);
}

public interface IAuthenticationService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, string? correlationId, CancellationToken cancellationToken);
    Task ChangePinAsync(Guid userId, ChangePinRequest request, string? correlationId, CancellationToken cancellationToken);
}

public interface IIdentityVerificationService
{
    Task<VerificationStatusResponse> VerifyAsync(Guid userId, string? correlationId, CancellationToken cancellationToken);
    Task<VerificationStatusResponse> GetStatusAsync(Guid userId, CancellationToken cancellationToken);
}

public interface ICredentialService
{
    Task<CredentialResponse> IssueAsync(Guid userId, IssueCredentialRequest request, string? correlationId, CancellationToken cancellationToken);
    Task<CredentialResponse> RefreshAsync(Guid userId, Guid credentialId, string? correlationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<CredentialResponse>> ListAsync(Guid userId, CancellationToken cancellationToken);
    Task<CredentialResponse> GetAsync(Guid userId, Guid credentialId, CancellationToken cancellationToken);
    Task<CredentialResponse> RevokeAsync(Guid userId, Guid credentialId, string? correlationId, CancellationToken cancellationToken);
}

public interface IDocumentService
{
    Task<DocumentResponse> UploadAsync(Guid userId, Stream content, string fileName, string contentType, long length, string documentType, string? correlationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<DocumentResponse>> ListAsync(Guid userId, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, Guid documentId, string? correlationId, CancellationToken cancellationToken);
}
