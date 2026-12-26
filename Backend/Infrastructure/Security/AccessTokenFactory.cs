using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DocShare.Application.Abstractions;
using DocShare.Application.Config;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DocShare.Infrastructure.Security;

public sealed class AccessTokenFactory : IAccessTokenFactory
{
    private readonly JwtConfig _jwt;

    public AccessTokenFactory(IOptions<JwtConfig> jwt)
    {
        _jwt = jwt.Value;
    }

    public string Create(IEnumerable<Claim> claims, DateTime expiresUtc)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Expires = expiresUtc,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256Signature)
        };
        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(descriptor));
    }
}
