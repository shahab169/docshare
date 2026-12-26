using System.Security.Claims;

namespace DocShare.Application.Abstractions;

public interface IAccessTokenFactory
{
    string Create(IEnumerable<Claim> claims, DateTime expiresUtc);
}
