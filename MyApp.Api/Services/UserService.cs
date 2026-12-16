using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.WebUtilities;
using MyApp.Api.Contracts;
using MyApp.Api.Models;
using MyApp.Api.Repositories;

namespace MyApp.Api.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IPasswordHasher<User> passwordHasher,
    ILogger<UserService> logger) : IUserService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private const int MaxFailedAttempts = 5;

    public async Task<UserResponse> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (firstName.Length < 3 || lastName.Length < 3)
        {
            throw new ValidationException("First name and last name must contain at least 3 non-whitespace characters.");
        }

        if (await userRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new UserAlreadyExistsException();
        }

        var customerRole = await userRepository.FindRoleByNormalizedNameAsync("CUSTOMER", cancellationToken)
            ?? throw new InvalidOperationException("The default Customer role is missing. Apply the database migrations and role seed data.");

        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            Email = email
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        try
        {
            await userRepository.AddUserAsync(user, customerRole, cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            if (await userRepository.EmailExistsAsync(email, cancellationToken))
            {
                logger.LogInformation("Rejected concurrent registration for an existing email address");
                throw new UserAlreadyExistsException();
            }

            throw;
        }

        logger.LogInformation("Registered user {UserId}", user.UserId);

        return ToResponse(user);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userRepository.FindUserByEmailAsync(email, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        if (user is null || !user.IsActive)
        {
            logger.LogWarning("Login rejected for an unknown or inactive account");
            throw new InvalidCredentialsException();
        }

        if (user.LockoutEndUtc is { } lockoutEndUtc && lockoutEndUtc > now)
        {
            logger.LogWarning("Login rejected for locked user {UserId}", user.UserId);
            throw new UserLockedOutException();
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= MaxFailedAttempts)
            {
                user.AccessFailedCount = 0;
                user.LockoutEndUtc = now.Add(LockoutDuration);
                await userRepository.SaveUserChangesAsync(cancellationToken);
                logger.LogWarning("User {UserId} locked out after repeated failed logins", user.UserId);
                throw new UserLockedOutException();
            }

            await userRepository.SaveUserChangesAsync(cancellationToken);
            logger.LogWarning("Invalid login attempt for user {UserId}", user.UserId);
            throw new InvalidCredentialsException();
        }

        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        await userRepository.SaveUserChangesAsync(cancellationToken);

        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var expiresAtUtc = now.Add(SessionLifetime);
        await userRepository.AddSessionAsync(new UserSession
        {
            UserId = user.UserId,
            TokenHash = HashToken(token),
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc
        }, cancellationToken);

        logger.LogInformation("User {UserId} logged in", user.UserId);
        var roles = user.UserRoles.Select(userRole => userRole.Role.Name).ToArray();
        return new LoginResponse(token, expiresAtUtc, ToResponse(user), roles);
    }

    public async Task<bool> LogoutAsync(Guid sessionId, Guid userId, CancellationToken cancellationToken)
    {
        var revoked = await userRepository.RevokeSessionAsync(
            sessionId,
            userId,
            DateTimeOffset.UtcNow,
            cancellationToken);

        if (revoked)
        {
            logger.LogInformation("User {UserId} logged out", userId);
        }

        return revoked;
    }

    public async Task<UserResponse> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.FindUserByIdAsync(userId, cancellationToken)
            ?? throw new UserNotFoundException();

        return ToResponse(user);
    }

    public async Task<PagedResult<UserResponse>> SearchUsersAsync(
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var (users, totalCount) = await userRepository.SearchUsersAsync(query, page, pageSize, cancellationToken);
        return new PagedResult<UserResponse>(users.Select(ToResponse).ToArray(), page, pageSize, totalCount);
    }

    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static UserResponse ToResponse(User user) => new(
        user.UserId,
        user.FirstName,
        user.LastName,
        user.Email,
        user.PhoneNumber,
        user.CreatedAtUtc);
}
