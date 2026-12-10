using Api.DTOs.Auth;
using Api.DTOs.Users;
using Api.Enums;
using Api.Middleware;
using Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class UserService(
    UserManager<AppUser> userManager,
    ILogger<UserService> logger) : IUserService
{
    public async Task<UserDto> CreateUserAsync(
        string name, string email, string password, UserRole role, string? createdById)

    {
        // 1. Email must be unique
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            throw new ConflictException($"A user with email '{email}' already exists.");
        }

        var user = new AppUser
        {
            Name = name,
            Email = email,
            UserName = email,
            CreatedById = createdById
        };

            IdentityResult createResult;
        try
        {
            createResult = await userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException)
        {
            // Two requests may pass the check above at the same moment; the database
            // unique index then rejects the second insert. If the email now exists, it's a duplicate.
            if (await userManager.FindByEmailAsync(email) is not null)
            {
                throw new ConflictException($"A user with email '{email}' already exists.");
            }

            throw; // any other database failure stays a 500
        }

        if (!createResult.Succeeded)
        {
            // e.g. "Passwords must have at least one uppercase ('A'-'Z')."
            var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            throw new BadRequestException(errors);
        }

        // 3. Assign the role
       var roleName = role.ToString();
        try
        {
            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException($"Failed to assign role '{roleName}' to new user.");
            }
        }
        catch (Exception)
        {
            // Failed by result OR by exception: don't leave a user without a role
            await userManager.DeleteAsync(user);
            throw;
        }
        if(logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("User {UserId} ({Email}) created with role {Role} by {CreatedBy}",
                user.Id, email, roleName, createdById ?? "self-registration");
        }

        return new UserDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = email,
            Roles = new List<string> { roleName }
        };
    }
        public async Task<UserProfileDto> GetProfileAsync(string userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        var roles = await userManager.GetRolesAsync(user);

        return new UserProfileDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email ?? string.Empty,
            Roles = roles,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetActiveUsersAsync(CancellationToken cancellationToken)
    {
        return await userManager.Users
            .AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.Name)
            .Select(u => new UserSummaryDto { Id = u.Id, Name = u.Name, Email = u.Email ?? string.Empty })
            .ToListAsync(cancellationToken);
    }
}