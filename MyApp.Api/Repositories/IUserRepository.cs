using MyApp.Api.Models;

namespace MyApp.Api.Repositories;

public interface IUserRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<Role?> FindRoleByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken);

    Task AddUserAsync(User user, Role role, CancellationToken cancellationToken);

    Task<User?> FindUserByEmailAsync(string email, CancellationToken cancellationToken);

    Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveUserChangesAsync(CancellationToken cancellationToken);

    Task<(IReadOnlyList<User> Users, int TotalCount)> SearchUsersAsync(
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task AddSessionAsync(UserSession session, CancellationToken cancellationToken);

    Task<UserSession?> FindSessionByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task<bool> RevokeSessionAsync(Guid sessionId, Guid userId, DateTimeOffset revokedAtUtc, CancellationToken cancellationToken);
}
