
using Api.DTOs.Auth;
using Api.DTOs.Users;
using Api.Enums;

namespace Api.Services;

public interface IUserService
{
    Task<UserDto> CreateUserAsync(string name, string email, string password, UserRole role, string? createdById);
    Task<UserProfileDto> GetProfileAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserSummaryDto>> GetActiveUsersAsync(CancellationToken cancellationToken);
}
