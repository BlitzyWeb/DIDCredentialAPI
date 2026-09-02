using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DID.Application.Interfaces;

namespace DID.Infrastructure.Ssi;

public sealed class WaltIdSsiService(HttpClient httpClient, IOptions<SsiOptions> options, ILogger<WaltIdSsiService> logger) : ISsiService
{
    private readonly SsiOptions settings = options.Value;

    public async Task<IssuanceSession> CreateCredentialOfferAsync(VerifiedIdentityClaims claims, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl) || string.IsNullOrWhiteSpace(settings.CredentialOfferPath))
            return new IssuanceSession(null, null, settings.IssuerDid, IssuanceState.Failed, "walt.id Issuer2 is not configured.");

        try
        {
            using var response = await httpClient.PostAsJsonAsync(settings.CredentialOfferPath, new
            {
                credentialType = claims.CredentialType,
                subject = new { claims.UserId, claims.Bvn, claims.Nin, claims.FullName, claims.DateOfBirth, claims.PhoneNumber }
            }, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("walt.id issuance returned HTTP {StatusCode}.", (int)response.StatusCode);
                return new IssuanceSession(null, null, settings.IssuerDid, IssuanceState.Failed, "walt.id could not create a credential offer.");
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var root = document.RootElement;
            var reference = StringValue(root, "issuanceReference", "reference", "credentialReference", "id");
            var offerUri = StringValue(root, "offerUri", "credentialOffer", "uri");
            var issuerDid = StringValue(root, "issuerDid", "issuer") ?? settings.IssuerDid;
            var state = StringValue(root, "state", "status");
            var issuanceState = string.Equals(state, "completed", StringComparison.OrdinalIgnoreCase) || string.Equals(state, "active", StringComparison.OrdinalIgnoreCase) ? IssuanceState.Completed : IssuanceState.Pending;
            return new IssuanceSession(reference, offerUri, issuerDid, issuanceState, null);
        }
        catch (HttpRequestException)
        {
            return new IssuanceSession(null, null, settings.IssuerDid, IssuanceState.Failed, "walt.id could not be reached.");
        }
    }

    public async Task<IssuanceStatus> GetIssuanceStatusAsync(string issuanceReference, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.IssuanceStatusPathTemplate)) return new IssuanceStatus(issuanceReference, IssuanceState.Pending, null, "Issuance status endpoint is not configured.");
        using var response = await httpClient.GetAsync(string.Format(settings.IssuanceStatusPathTemplate, Uri.EscapeDataString(issuanceReference)), cancellationToken);
        if (!response.IsSuccessStatusCode) return new IssuanceStatus(issuanceReference, IssuanceState.Failed, null, "walt.id could not return issuance status.");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var state = StringValue(document.RootElement, "state", "status");
        var credentialReference = StringValue(document.RootElement, "credentialReference", "credentialId", "id");
        return new IssuanceStatus(issuanceReference, string.Equals(state, "completed", StringComparison.OrdinalIgnoreCase) ? IssuanceState.Completed : IssuanceState.Pending, credentialReference, null);
    }

    public async Task<VerificationResult> VerifyPresentationAsync(string presentationRequestOrReference, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.PresentationVerificationPath)) return new VerificationResult(false, null, "walt.id Verifier2 is not configured.");
        using var response = await httpClient.PostAsJsonAsync(settings.PresentationVerificationPath, new { presentation = presentationRequestOrReference }, cancellationToken);
        if (!response.IsSuccessStatusCode) return new VerificationResult(false, null, "The presentation could not be verified.");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var root = document.RootElement;
        var valid = BoolValue(root, "valid", "verified", "success") == true;
        return new VerificationResult(valid, StringValue(root, "credentialReference", "credentialId"), valid ? null : "The presentation is invalid.");
    }

    public async Task RevokeCredentialAsync(string credentialReference, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.RevocationPath)) throw new InvalidOperationException("walt.id revocation endpoint is not configured.");
        using var response = await httpClient.PostAsJsonAsync(settings.RevocationPath, new { credentialReference }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static string? StringValue(JsonElement root, params string[] names)
    {
        foreach (var name in names)
            if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String) return value.GetString();
        return null;
    }

    private static bool? BoolValue(JsonElement root, params string[] names)
    {
        foreach (var name in names)
            if (root.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False) return value.GetBoolean();
        return null;
    }
}
