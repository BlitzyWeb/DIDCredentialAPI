using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using DID.Application.Interfaces;
using DID.Application.Services;
using DID.Infrastructure.Authentication;
using DID.Infrastructure.Audit;
using DID.Infrastructure.Cbn;
using DID.Infrastructure.Persistence;
using DID.Infrastructure.Ssi;
using DID.Infrastructure.Storage;
using DID.Infrastructure.Storage;

namespace DID.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.Configure<CbnOptions>(configuration.GetSection("Cbn"));
        services.Configure<SsiOptions>(configuration.GetSection("Ssi"));
        services.Configure<StorageOptions>(configuration.GetSection("Storage"));

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<AppDbContext>(options =>
        {
            if (string.IsNullOrWhiteSpace(connectionString)) options.UseInMemoryDatabase("did-api");
            else options.UseNpgsql(connectionString);
        });

        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<IIdentityVerificationRepository, EfIdentityVerificationRepository>();
        services.AddScoped<ICredentialRepository, EfCredentialRepository>();
        services.AddScoped<IDocumentRepository, EfDocumentRepository>();
        services.AddScoped<IAuditRepository, EfAuditRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPinHasher, PinHasher>();
        services.AddScoped<IAccessTokenService, JwtTokenService>();
        services.AddScoped<IAuditService, AuditService>();

        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IIdentityVerificationService, IdentityVerificationService>();
        services.AddScoped<ICredentialService, CredentialService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddSingleton(configuration.GetSection("Documents").Get<DocumentOptions>() ?? new DocumentOptions());

        services.AddHttpClient<ICbnIdentityService, CbnIdentityService>((provider, client) =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<CbnOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl)) client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
        services.AddHttpClient<ISsiService, WaltIdSsiService>((provider, client) =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<SsiOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl)) client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        var storage = configuration.GetSection("Storage").Get<StorageOptions>() ?? new StorageOptions();
        services.AddSingleton<IObjectStorage>(_ => string.Equals(storage.Provider, "Spaces", StringComparison.OrdinalIgnoreCase)
            ? new SpacesObjectStorage(storage)
            : new LocalObjectStorage(storage));

        var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };
        });
        services.AddAuthorization();
        return services;
    }
}
