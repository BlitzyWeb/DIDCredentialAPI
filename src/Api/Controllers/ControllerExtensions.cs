using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using DID.Application.Exceptions;

namespace DID.Api.Controllers;

internal static class ControllerExtensions
{
    public static Guid UserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : throw new AuthenticationException();
    }

    public static string? CorrelationId(this ControllerBase controller) =>
        controller.HttpContext.Items.TryGetValue("X-Correlation-ID", out var value) ? value?.ToString() : controller.HttpContext.TraceIdentifier;
}
