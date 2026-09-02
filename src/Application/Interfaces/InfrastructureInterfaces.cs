using DID.Domain.Entities;
using DID.Domain.Enums;

namespace DID.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<User?> GetByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken);
    Task<bool> ExistsByBvnAsync(string bvn, CancellationToken cancellationToken);
    Task<bool> ExistsByNinAsync(string nin, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
}

public interface IIdentityVerificationRepository
{
    Task<IdentityVerification?> GetLatestByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task AddAsync(IdentityVerification verification, CancellationToken cancellationToken);
}

public interface ICredentialRepository
{
    Task<Credential?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Credential>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task AddAsync(Credential credential, CancellationToken cancellationToken);
}

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task AddAsync(Document document, CancellationToken cancellationToken);
}

public interface IAuditRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IPinHasher
{
    string Hash(string pin);
    bool Verify(string pin, string hash);
}

public interface IAccessTokenService
{
    AccessTokenResult Create(User user);
}

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAt);

public interface IObjectStorage
{
    Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);
    Task DeleteAsync(string key, CancellationToken cancellationToken);
    string? GetReadUrl(string key);
}

public interface IAuditService
{
    Task WriteAsync(Guid? userId, AuditEventType eventType, object? metadata, string? correlationId, CancellationToken cancellationToken);
}
