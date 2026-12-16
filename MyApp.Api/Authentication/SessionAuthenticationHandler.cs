using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using MyApp.Api.Models;
using MyApp.Api.Repositories;
using MyApp.Api.Services;

namespace MyApp.Api.Authentication;

public sealed class SessionAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IUserRepository _userRepository;

    public SessionAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IUserRepository userRepository)
        : base(options, logger, encoder)
    {
        _userRepository = userRepository;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authorizationHeader))
        {
            return AuthenticateResult.NoResult();
        }

        var header = authorizationHeader.ToString();
        const string prefix = "Bearer ";
        if (!header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var token = header[prefix.Length..].Trim();
        if (token.Length == 0 || token.Contains(' '))
        {
            return AuthenticateResult.Fail("Invalid bearer token.");
        }

        var session = await _userRepository.FindSessionByTokenHashAsync(
            UserService.HashToken(token),
            Context.RequestAborted);

        if (session is null ||
            session.RevokedAtUtc is not null ||
            session.ExpiresAtUtc <= DateTimeOffset.UtcNow ||
            !session.User.IsActive)
        {
            return AuthenticateResult.Fail("Invalid or expired bearer token.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.User.UserId.ToString()),
            new(ClaimTypes.Name, session.User.Email),
            new(ClaimTypes.Email, session.User.Email),
            new(ClaimTypes.Sid, session.UserSessionId.ToString())
        };

        claims.AddRange(session.User.UserRoles.Select(userRole =>
            new Claim(ClaimTypes.Role, userRole.Role.Name)));

        var identity = new ClaimsIdentity(claims, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }
}
