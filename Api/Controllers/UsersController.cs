using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DID.Application.DTOs;
using DID.Application.Exceptions;
using DID.Application.Interfaces;

namespace DID.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(IUserRepository users) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<CustomerProfileResponse>> GetMe(CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(User.UserId(), cancellationToken) ?? throw new NotFoundException("User was not found.");
        return Ok(new CustomerProfileResponse(user.Id, user.PhoneNumber, user.FullName, user.DateOfBirth, Mask(user.Bvn), Mask(user.Nin), user.Status.ToString()));
    }

    private static string Mask(string value) => value.Length <= 4 ? new string('*', value.Length) : $"{new string('*', value.Length - 4)}{value[^4..]}";
}
