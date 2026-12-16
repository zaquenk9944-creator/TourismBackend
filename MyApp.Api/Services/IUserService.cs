using MyApp.Api.Contracts;

namespace MyApp.Api.Services;

public interface IUserService
{
    Task<UserResponse> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken);

    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<bool> LogoutAsync(Guid sessionId, Guid userId, CancellationToken cancellationToken);

    Task<UserResponse> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<UserResponse>> SearchUsersAsync(
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
