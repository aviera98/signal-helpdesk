using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Application.Features.Auth.DemoLogin;
using SignalHelpdesk.Application.Features.Auth.GetCurrentUser;
using SignalHelpdesk.Application.Features.Auth.Login;
using SignalHelpdesk.Application.Features.Auth.Logout;
using SignalHelpdesk.Application.Features.Auth.Refresh;
using SignalHelpdesk.Application.Features.Auth.RegisterOrganization;

namespace SignalHelpdesk.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(
    ICommandHandler<RegisterOrganizationCommand, AuthResponse> registerOrganizationHandler,
    ICommandHandler<LoginCommand, AuthResponse> loginHandler,
    ICommandHandler<DemoLoginCommand, AuthResponse> demoLoginHandler,
    ICommandHandler<RefreshTokenCommand, AuthResponse> refreshTokenHandler,
    ICommandHandler<LogoutCommand> logoutHandler,
    IQueryHandler<GetCurrentUserQuery, AuthenticatedUserDto> getCurrentUserHandler)
    : ControllerBase
{
    [HttpPost("register-organization")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterOrganization(
        [FromBody] RegisterOrganizationCommand command,
        CancellationToken cancellationToken)
    {
        var result = await registerOrganizationHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetMe), result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await loginHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpPost("demo-login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DemoLogin(
        [FromBody] DemoLoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await demoLoginHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenCommand command,
        CancellationToken cancellationToken)
    {
        var result = await refreshTokenHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutCommand command,
        CancellationToken cancellationToken)
    {
        var result = await logoutHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : result.ToProblemDetails(HttpContext);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<AuthenticatedUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var result = await getCurrentUserHandler.HandleAsync(new GetCurrentUserQuery(), cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.ToProblemDetails(HttpContext);
    }
}
