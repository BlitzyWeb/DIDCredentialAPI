using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using DID.Application.DTOs;
using DID.Application.Interfaces;

namespace DID.Api.Controllers;

[ApiController]
[Route("api/credentials")]
[Authorize]
[EnableRateLimiting("sensitive")]
public sealed class CredentialsController(ICredentialService credentials) : ControllerBase
{
    [HttpPost("issue")]
    public async Task<ActionResult<CredentialResponse>> Issue(IssueCredentialRequest request, CancellationToken cancellationToken) =>
        Accepted(await credentials.IssueAsync(User.UserId(), request, this.CorrelationId(), cancellationToken));

    [HttpPost("{id:guid}/refresh")]
    public async Task<ActionResult<CredentialResponse>> Refresh(Guid id, CancellationToken cancellationToken) =>
        Ok(await credentials.RefreshAsync(User.UserId(), id, this.CorrelationId(), cancellationToken));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CredentialResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await credentials.ListAsync(User.UserId(), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CredentialResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await credentials.GetAsync(User.UserId(), id, cancellationToken));

    [HttpPost("{id:guid}/revoke")]
    public async Task<ActionResult<CredentialResponse>> Revoke(Guid id, CancellationToken cancellationToken) =>
        Ok(await credentials.RevokeAsync(User.UserId(), id, this.CorrelationId(), cancellationToken));
}
