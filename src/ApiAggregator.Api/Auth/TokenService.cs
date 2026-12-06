using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
namespace ApiAggregator.Api.Auth;

public sealed class TokenService
{
    private readonly IOptions<JwtOptions> _options;
    private readonly TimeProvider _timeProvider;

    public TokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options;
        _timeProvider = timeProvider;
    }
    public TokenResponse CreateToken(string username)
    {
        var jwt = _options.Value;
        var expiresAt = _timeProvider.GetUtcNow().AddMinutes(jwt.ExpiryMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(
        [
        new Claim(JwtRegisteredClaimNames.Sub, username),
        new Claim(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString())]),
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),SecurityAlgorithms.HmacSha256)
        };
        return new TokenResponse(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}