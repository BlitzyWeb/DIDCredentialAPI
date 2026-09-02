using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DID.Application.Interfaces;

namespace DID.Infrastructure.Cbn;

public sealed class CbnIdentityService(HttpClient httpClient, IOptions<CbnOptions> options, ILogger<CbnIdentityService> logger) : ICbnIdentityService
{
    private readonly CbnOptions settings = options.Value;

    public async Task<CbnIdentityResult> VerifyIdentityAsync(CbnIdentityRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl) || string.IsNullOrWhiteSpace(settings.VerificationPath))
        {
            return new CbnIdentityResult(CbnVerificationOutcome.ProviderUnavailable, null, null, "CBN integration is not configured.");
        }

        using var message = new HttpRequestMessage(HttpMethod.Post, settings.VerificationPath)
        {
            Content = JsonContent.Create(request)
        };
        if (!string.IsNullOrWhiteSpace(settings.ApiKey)) message.Headers.TryAddWithoutValidation("X-API-Key", settings.ApiKey);
        if (!string.IsNullOrWhiteSpace(settings.ClientId)) message.Headers.TryAddWithoutValidation("X-Client-Id", settings.ClientId);
        if (!string.IsNullOrWhiteSpace(settings.ClientSecret)) message.Headers.TryAddWithoutValidation("X-Client-Secret", settings.ClientSecret);

        try
        {
            using var response = await httpClient.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("CBN verification returned HTTP {StatusCode}.", (int)response.StatusCode);
                return response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError
                    ? new CbnIdentityResult(CbnVerificationOutcome.ProviderUnavailable, null, null, "CBN is temporarily unavailable.")
                    : new CbnIdentityResult(CbnVerificationOutcome.InvalidResponse, null, null, "CBN rejected the verification request.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return Parse(document.RootElement);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new CbnIdentityResult(CbnVerificationOutcome.ProviderUnavailable, null, null, "CBN request timed out.");
        }
        catch (HttpRequestException)
        {
            return new CbnIdentityResult(CbnVerificationOutcome.ProviderUnavailable, null, null, "CBN could not be reached.");
        }
        catch (JsonException)
        {
            return new CbnIdentityResult(CbnVerificationOutcome.InvalidResponse, null, null, "CBN returned an invalid response.");
        }
    }

    private static CbnIdentityResult Parse(JsonElement root)
    {
        var reference = StringValue(root, "providerReference", "reference", "transactionId", "id");
        var outcomeText = StringValue(root, "outcome", "status", "message");
        var verified = BoolValue(root, "verified", "isVerified", "success");
        var claims = new CbnIdentityClaims(StringValue(root, "bvn", "BVN"), StringValue(root, "nin", "NIN"), StringValue(root, "fullName", "name"), DateValue(root, "dateOfBirth", "dob"), StringValue(root, "phoneNumber", "phone"));

        if (verified == true || string.Equals(outcomeText, "verified", StringComparison.OrdinalIgnoreCase) || string.Equals(outcomeText, "success", StringComparison.OrdinalIgnoreCase))
            return new CbnIdentityResult(CbnVerificationOutcome.Verified, reference, claims, null);
        if (string.Equals(outcomeText, "not_found", StringComparison.OrdinalIgnoreCase) || string.Equals(outcomeText, "not found", StringComparison.OrdinalIgnoreCase))
            return new CbnIdentityResult(CbnVerificationOutcome.NotFound, reference, claims, "No matching CBN identity record was found.");
        if (verified == false || string.Equals(outcomeText, "mismatch", StringComparison.OrdinalIgnoreCase) || string.Equals(outcomeText, "failed", StringComparison.OrdinalIgnoreCase))
            return new CbnIdentityResult(CbnVerificationOutcome.Mismatch, reference, claims, "The supplied identity details did not match the CBN record.");
        return new CbnIdentityResult(CbnVerificationOutcome.InvalidResponse, reference, null, "CBN response did not contain a recognised verification outcome.");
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

    private static DateOnly? DateValue(JsonElement root, params string[] names)
    {
        var value = StringValue(root, names);
        return DateOnly.TryParse(value, out var date) ? date : null;
    }
}
