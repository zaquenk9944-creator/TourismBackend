using Microsoft.EntityFrameworkCore;
using MyApp.Api.Dal;
using MyApp.Api.Models;

namespace MyApp.Api.Repositories;

public sealed class UserRepository(MyAppDbContext dbContext) : IUserRepository
{
    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);

    public Task<Role?> FindRoleByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken) =>
        dbContext.Roles.SingleOrDefaultAsync(role => role.NormalizedName == normalizedName, cancellationToken);

    public async Task AddUserAsync(User user, Role role, CancellationToken cancellationToken)
    {
        user.UserRoles.Add(new UserRole
        {
            UserId = user.UserId,
            RoleId = role.RoleId
        });

        await dbContext.Users.AddAsync(user, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<User?> FindUserByEmailAsync(string email, CancellationToken cancellationToken) =>
        dbContext.Users
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

    public Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.UserId == userId, cancellationToken);

    public Task SaveUserChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<(IReadOnlyList<User> Users, int TotalCount)> SearchUsersAsync(
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var usersQuery = dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            usersQuery = usersQuery.Where(user =>
                user.FirstName.Contains(term) ||
                user.LastName.Contains(term) ||
                user.Email.Contains(term));
        }

        var totalCount = await usersQuery.CountAsync(cancellationToken);
        var users = await usersQuery
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ThenBy(user => user.UserId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (users, totalCount);
    }

    public async Task AddSessionAsync(UserSession session, CancellationToken cancellationToken)
    {
        await dbContext.UserSessions.AddAsync(session, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<UserSession?> FindSessionByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.UserSessions
            .AsNoTracking()
            .Include(session => session.User)
            .ThenInclude(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

    public async Task<bool> RevokeSessionAsync(
        Guid sessionId,
        Guid userId,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.UserSessions.SingleOrDefaultAsync(
            candidate => candidate.UserSessionId == sessionId && candidate.UserId == userId,
            cancellationToken);

        if (session is null || session.RevokedAtUtc is not null)
        {
            return false;
        }

        session.RevokedAtUtc = revokedAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
