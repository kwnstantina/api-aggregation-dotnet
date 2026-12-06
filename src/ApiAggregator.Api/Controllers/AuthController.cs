using ApiAggregator.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
namespace ApiAggregator.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly TokenService _tokenService;
    private readonly IOptions<JwtOptions> _options;

    public AuthController(TokenService tokenService, IOptions<JwtOptions> options)
    {
        _tokenService = tokenService;
        _options = options;
    }
    /// <summary>Exchanges the demo credentials for a JWT bearer token. </summary>
    [HttpPost("token")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<TokenResponse> CreateToken(LoginRequest request)
    {
        var jwt = _options.Value;
        if (request.Username != jwt.DemoUser || request.Password != jwt.DemoPassword)
        {
            return Unauthorized();
        }
        return Ok(_tokenService.CreateToken(request.Username));
    }
}