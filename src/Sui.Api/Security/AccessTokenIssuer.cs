using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sui.Shared.Auth;

namespace Sui.Api.Security;

public sealed record AccessToken(string Value, DateTime ExpiresAt);

/// <summary>Emite los tokens de acceso (JWT de vida corta) para usuarios y PCs.</summary>
public sealed class AccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider time)
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken ForUser(Guid userId, Guid sessionId, ClientType clientType) =>
        Create(new Dictionary<string, object>
        {
            [SuiClaimTypes.Subject] = userId.ToString(),
            [SuiClaimTypes.Actor] = SuiActors.User,
            [SuiClaimTypes.SessionId] = sessionId.ToString(),
            [SuiClaimTypes.Client] = clientType.ToString(),
        });

    public AccessToken ForDevice(Guid deviceId) =>
        Create(new Dictionary<string, object>
        {
            [SuiClaimTypes.Subject] = deviceId.ToString(),
            [SuiClaimTypes.Actor] = SuiActors.Device,
        });

    public static SymmetricSecurityKey CreateSigningKey(string signingKey) =>
        new(Encoding.UTF8.GetBytes(signingKey));

    private AccessToken Create(Dictionary<string, object> claims)
    {
        var jwt = options.Value;
        var now = time.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(jwt.AccessTokenMinutes);

        claims[JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString();

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Claims = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(
                CreateSigningKey(jwt.SigningKey), SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(_handler.CreateToken(descriptor), expiresAt);
    }
}
