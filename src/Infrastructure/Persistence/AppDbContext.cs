using Microsoft.EntityFrameworkCore;
using DID.Domain.Entities;

namespace DID.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<IdentityVerification> IdentityVerifications => Set<IdentityVerification>();
    public DbSet<Credential> Credentials => Set<Credential>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Bvn).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Nin).HasMaxLength(64).IsRequired();
            entity.Property(x => x.PinHash).HasMaxLength(512).IsRequired();
            entity.HasIndex(x => x.PhoneNumber).IsUnique();
            entity.HasIndex(x => x.Bvn).IsUnique();
            entity.HasIndex(x => x.Nin).IsUnique();
        });

        modelBuilder.Entity<IdentityVerification>(entity =>
        {
            entity.ToTable("identity_verifications");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Provider).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ProviderReference).HasMaxLength(256);
            entity.Property(x => x.FailureReason).HasMaxLength(1000);
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
        });

        modelBuilder.Entity<Credential>(entity =>
        {
            entity.ToTable("credentials");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CredentialType).HasMaxLength(128).IsRequired();
            entity.Property(x => x.CredentialReference).HasMaxLength(512);
            entity.Property(x => x.IssuerDid).HasMaxLength(512);
            entity.HasIndex(x => new { x.UserId, x.Status });
        });

        modelBuilder.Entity<Document>(entity =>
        {
            entity.ToTable("documents");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentType).HasMaxLength(128).IsRequired();
            entity.Property(x => x.StorageKey).HasMaxLength(512).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(128).IsRequired();
            entity.HasIndex(x => new { x.UserId, x.Status });
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MetadataJson).HasMaxLength(4000);
            entity.Property(x => x.CorrelationId).HasMaxLength(128);
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
        });
    }
}
