using Microsoft.EntityFrameworkCore;
using DID.Application.Interfaces;
using DID.Domain.Entities;
using DID.Domain.Enums;

namespace DID.Infrastructure.Persistence;

public sealed class EfUserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => db.Users.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    public Task<User?> GetByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken) => db.Users.SingleOrDefaultAsync(x => x.PhoneNumber == phoneNumber, cancellationToken);
    public Task<bool> ExistsByBvnAsync(string bvn, CancellationToken cancellationToken) => db.Users.AnyAsync(x => x.Bvn == bvn, cancellationToken);
    public Task<bool> ExistsByNinAsync(string nin, CancellationToken cancellationToken) => db.Users.AnyAsync(x => x.Nin == nin, cancellationToken);
    public Task AddAsync(User user, CancellationToken cancellationToken) => db.Users.AddAsync(user, cancellationToken).AsTask();
}

public sealed class EfIdentityVerificationRepository(AppDbContext db) : IIdentityVerificationRepository
{
    public Task<IdentityVerification?> GetLatestByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        db.IdentityVerifications.Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);

    public Task AddAsync(IdentityVerification verification, CancellationToken cancellationToken) => db.IdentityVerifications.AddAsync(verification, cancellationToken).AsTask();
}

public sealed class EfCredentialRepository(AppDbContext db) : ICredentialRepository
{
    public Task<Credential?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) => db.Credentials.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
    public async Task<IReadOnlyList<Credential>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken) => await db.Credentials.Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
    public Task AddAsync(Credential credential, CancellationToken cancellationToken) => db.Credentials.AddAsync(credential, cancellationToken).AsTask();
}

public sealed class EfDocumentRepository(AppDbContext db) : IDocumentRepository
{
    public Task<Document?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) => db.Documents.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId && x.Status == DocumentStatus.Active, cancellationToken);
    public async Task<IReadOnlyList<Document>> ListActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken) => await db.Documents.Where(x => x.UserId == userId && x.Status == DocumentStatus.Active).OrderByDescending(x => x.UploadedAt).ToListAsync(cancellationToken);
    public Task AddAsync(Document document, CancellationToken cancellationToken) => db.Documents.AddAsync(document, cancellationToken).AsTask();
}

public sealed class EfAuditRepository(AppDbContext db) : IAuditRepository
{
    public Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken) => db.AuditLogs.AddAsync(auditLog, cancellationToken).AsTask();
}

public sealed class EfUnitOfWork(AppDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
