using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using DID.Application.DTOs;
using DID.Application.Interfaces;

namespace DID.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("sensitive")]
public sealed class AuthController(IRegistrationService registration, IAuthenticationService authentication) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<RegistrationResponse>> Register(RegisterCustomerRequest request, CancellationToken cancellationToken) =>
        Ok(await registration.RegisterAsync(request, this.CorrelationId(), cancellationToken));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await authentication.LoginAsync(request, this.CorrelationId(), cancellationToken));

    [HttpPost("change-pin")]
    [Authorize]
    public async Task<IActionResult> ChangePin(ChangePinRequest request, CancellationToken cancellationToken)
    {
        await authentication.ChangePinAsync(User.UserId(), request, this.CorrelationId(), cancellationToken);
        return NoContent();
    }
}
