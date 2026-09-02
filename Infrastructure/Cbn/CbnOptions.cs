namespace DID.Infrastructure.Cbn;

public sealed class CbnOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string VerificationPath { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public int TimeoutSeconds { get; set; } = 15;
}
