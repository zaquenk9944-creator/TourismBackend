using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyApp.Api.Contracts;
using MyApp.Api.Services;

namespace MyApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UserController(IUserService userService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(
        [FromBody] RegisterUserRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var user = await userService.RegisterAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { userId = user.UserId }, user);
        }
        catch (UserAlreadyExistsException)
        {
            return Conflict(CreateProblem(StatusCodes.Status409Conflict, "Account already exists", "An account with this email already exists."));
        }
        catch (ValidationException exception)
        {
            return BadRequest(CreateProblem(StatusCodes.Status400BadRequest, "Invalid registration", exception.Message));
        }
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await userService.LoginAsync(request, cancellationToken));
        }
        catch (InvalidCredentialsException)
        {
            return Unauthorized(CreateProblem(StatusCodes.Status401Unauthorized, "Authentication failed", "The email or password is incorrect."));
        }
        catch (UserLockedOutException)
        {
            return StatusCode(StatusCodes.Status423Locked,
                CreateProblem(StatusCodes.Status423Locked, "Account temporarily locked", "Too many unsuccessful login attempts. Try again later."));
        }
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(User.FindFirstValue(ClaimTypes.Sid), out var sessionId))
        {
            return Unauthorized(CreateProblem(StatusCodes.Status401Unauthorized, "Invalid session", "The authenticated session is invalid."));
        }

        await userService.LogoutAsync(sessionId, userId, cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await userService.GetUserByIdAsync(userId, cancellationToken));
        }
        catch (UserNotFoundException)
        {
            return NotFound(CreateProblem(StatusCodes.Status404NotFound, "User not found", "The requested user does not exist."));
        }
    }

    [Authorize(Roles = "Admin,Employee")]
    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetById(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await userService.GetUserByIdAsync(userId, cancellationToken));
        }
        catch (UserNotFoundException)
        {
            return NotFound(CreateProblem(StatusCodes.Status404NotFound, "User not found", "The requested user does not exist."));
        }
    }

    [Authorize(Roles = "Admin,Employee")]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UserResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserResponse>>> Search(
        [FromQuery, StringLength(100)] string? query,
        [FromQuery, Range(1, 100000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var users = await userService.SearchUsersAsync(query, page, pageSize, cancellationToken);
        return Ok(users);
    }

    private static ProblemDetails CreateProblem(int status, string title, string detail) => new()
    {
        Status = status,
        Title = title,
        Detail = detail
    };
}
