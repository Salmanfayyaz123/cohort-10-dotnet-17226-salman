using Api.DTOs.Auth;
using Api.DTOs.Users;
using Api.Enums;
using Api.Extensions;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]   // logged in; admin-only endpoints say so below
public class UsersController(IUserService userService) : ControllerBase
{
    // POST /api/users  (Admin creates an Admin or a User)
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request)
    {
        // The logged-in admin's Id, read from the JWT
        var currentUser = User.GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var user = await userService.CreateUserAsync(
            request.Name, request.Email, request.Password, request.Role, currentUser.Id);

        return StatusCode(StatusCodes.Status201Created, user);
    }

    // GET /api/users  (Admin: list of active users, for assigning tasks)
    [HttpGet]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await userService.GetActiveUsersAsync(cancellationToken));
    }

    // GET /api/users/me  (any logged-in user: their own profile)
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken)
    {
        var currentUser = User.GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        return Ok(await userService.GetProfileAsync(currentUser.Id, cancellationToken));
    }
}