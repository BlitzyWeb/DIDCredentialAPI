namespace DID.Infrastructure.Ssi;

public sealed class SsiOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string CredentialOfferPath { get; set; } = string.Empty;
    public string IssuanceStatusPathTemplate { get; set; } = string.Empty;
    public string PresentationVerificationPath { get; set; } = string.Empty;
    public string RevocationPath { get; set; } = string.Empty;
    public string IssuerDid { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 20;
}
