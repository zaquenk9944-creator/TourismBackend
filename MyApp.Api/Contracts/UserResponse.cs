namespace MyApp.Api.Contracts;

public sealed record UserResponse(
    Guid UserId,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    DateTimeOffset CreatedAtUtc);
