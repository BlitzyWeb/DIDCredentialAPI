using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using DID.Application.DTOs;
using DID.Application.Interfaces;

namespace DID.Api.Controllers;

[ApiController]
[Route("api/verification")]
[Authorize]
[EnableRateLimiting("sensitive")]
public sealed class VerificationController(IIdentityVerificationService verification) : ControllerBase
{
    [HttpGet("status")]
    public async Task<ActionResult<VerificationStatusResponse>> GetStatus(CancellationToken cancellationToken) =>
        Ok(await verification.GetStatusAsync(User.UserId(), cancellationToken));

    [HttpPost("retry")]
    public async Task<ActionResult<VerificationStatusResponse>> Retry(CancellationToken cancellationToken) =>
        Ok(await verification.VerifyAsync(User.UserId(), this.CorrelationId(), cancellationToken));
}
