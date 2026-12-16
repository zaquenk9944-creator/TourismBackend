namespace MyApp.Api.Contracts;

 public sealed record LoginResponse(
     string AccessToken,
     DateTimeOffset ExpiresAtUtc,
     UserResponse User,
     IReadOnlyList<string> Roles);
