using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Api.Pairing;
using Sui.Api.Security;
using Sui.Shared.Auth;

namespace Sui.Api.Auth;

/// <summary>Resultado de login y refresh. El endpoint decide si el refresh token va en el cuerpo o en una cookie.</summary>
public sealed record AuthResult(
    AccessToken AccessToken,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserSession Session);

/// <summary>Registro, inicio de sesión, renovación de tokens y cierre de sesión.</summary>
public sealed class AuthService(
    SuiDbContext db,
    IPasswordHasher<User> passwordHasher,
    SecretHasher hasher,
    AccessTokenIssuer tokens,
    LinkService links,
    AuditTrail audit,
    TimeProvider time,
    IOptions<JwtOptions> jwtOptions)
{
    // Cuando el email no existe se verifica igualmente contra este hash, para que la respuesta
    // tarde lo mismo y no revele qué emails están registrados.
    private static readonly User DummyUser = new() { Email = "", PasswordHash = "" };
    private static readonly Lazy<string> DummyPasswordHash =
        new(() => new PasswordHasher<User>().HashPassword(DummyUser, "sui-dummy-password"));

    public async Task<UserDto> RegisterAsync(RegisterRequest request)
    {
        var email = NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            throw Errors.EmailTaken();
        }

        var user = new User { Id = Guid.CreateVersion7(), Email = email, PasswordHash = "", CreatedAt = Now };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        audit.Record(AuditEvents.UserRegistered, user.Id);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Dos registros simultáneos con el mismo email: el índice único rechaza el segundo.
            throw Errors.EmailTaken();
        }

        return user.ToDto();
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);

        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash.Value, request.Password);
            await RecordFailedLoginAsync(userId: null, "unknown_email");
            throw Errors.InvalidCredentials();
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            await RecordFailedLoginAsync(user.Id, "wrong_password");
            throw Errors.InvalidCredentials();
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        var session = new UserSession
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            User = user,
            ClientType = request.Client,
            CreatedAt = Now,
        };
        db.UserSessions.Add(session);

        var (refreshToken, storedToken) = AddRefreshToken(session);
        audit.Record(AuditEvents.LoginSucceeded, user.Id, $"client={request.Client}");
        await db.SaveChangesAsync();

        return BuildResult(session, refreshToken, storedToken);
    }

    /// <summary>
    /// Rotación: el refresh token usado queda marcado y se entrega uno nuevo.
    /// Reusar un token ya rotado se trata como robo y revoca la sesión, salvo un reintento de red
    /// (ver HandleReusedTokenAsync).
    /// </summary>
    public async Task<AuthResult> RefreshAsync(string refreshToken)
    {
        var hash = hasher.Hash(refreshToken);
        var stored = await db.RefreshTokens
            .Include(t => t.Session)
            .ThenInclude(s => s.User)
            .SingleOrDefaultAsync(t => t.TokenHash == hash);

        // Un token descartado por un reintento ya no sirve, pero tampoco es señal de robo.
        if (stored is null || stored.Session.IsRevoked || stored.RevokedAt is not null)
        {
            throw Errors.InvalidRefreshToken();
        }

        if (stored.UsedAt is not null)
        {
            return await HandleReusedTokenAsync(stored);
        }

        if (stored.ExpiresAt <= Now)
        {
            throw Errors.InvalidRefreshToken();
        }

        stored.UsedAt = Now;
        return await RotateAsync(stored);
    }

    /// <summary>
    /// Se presentó un token que ya se había rotado. Si es el inmediatamente anterior, llega dentro de
    /// la ventana de tolerancia de su cliente (Jwt:RefreshReuseLeewaySeconds:Web o :Mobile) y su sucesor todavía no se usó, es un
    /// reintento de red: se descarta el sucesor y se emite un par nuevo. En cualquier otro caso se
    /// asume robo y se revoca la sesión entera.
    /// </summary>
    private async Task<AuthResult> HandleReusedTokenAsync(RefreshToken stored)
    {
        var successor = stored.ReplacedByTokenId is { } successorId
            ? await db.RefreshTokens.SingleOrDefaultAsync(t => t.Id == successorId)
            : null;
        var leeway = jwtOptions.Value.RefreshReuseLeewaySeconds.For(stored.Session.ClientType);
        var isNetworkRetry = successor is { UsedAt: null, RevokedAt: null } && Now - stored.UsedAt!.Value <= leeway;

        if (!isNetworkRetry)
        {
            audit.Record(AuditEvents.RefreshReuseDetected, stored.Session.UserId, $"session={stored.SessionId}");
            await RevokeSessionAsync(stored.Session, "refresh_reuse");
            throw Errors.InvalidRefreshToken();
        }

        successor!.RevokedAt = Now;
        audit.Record(AuditEvents.RefreshRetryAccepted, stored.Session.UserId, $"session={stored.SessionId}");
        return await RotateAsync(stored);
    }

    /// <summary>Emite el sucesor del token y guarda todo junto.</summary>
    private async Task<AuthResult> RotateAsync(RefreshToken stored)
    {
        var (newRefreshToken, newStoredToken) = AddRefreshToken(stored.Session);
        stored.ReplacedByTokenId = newStoredToken.Id;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra petición rotó (o descartó) este mismo token en el mismo instante: solo una gana.
            throw Errors.InvalidRefreshToken();
        }

        return BuildResult(stored.Session, newRefreshToken, newStoredToken);
    }

    /// <summary>La cuenta y la sesión del token de acceso. Falla si la sesión ya se cerró.</summary>
    public async Task<MeResponse> GetMeAsync(Guid userId, Guid sessionId)
    {
        var session = await db.UserSessions
            .Include(s => s.User)
            .SingleOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);

        if (session is null || session.IsRevoked)
        {
            throw Errors.SessionRevoked();
        }

        return new MeResponse(session.User.ToDto(), session.Id, session.ClientType, session.CreatedAt);
    }

    /// <summary>Cierra la sesión del refresh token indicado. Repetirlo no da error.</summary>
    public async Task LogoutAsync(string refreshToken)
    {
        var hash = hasher.Hash(refreshToken);
        var stored = await db.RefreshTokens
            .Include(t => t.Session)
            .SingleOrDefaultAsync(t => t.TokenHash == hash);

        if (stored is null || stored.Session.IsRevoked)
        {
            return;
        }

        audit.Record(AuditEvents.Logout, stored.Session.UserId);
        await RevokeSessionAsync(stored.Session, "logout");
    }

    /// <summary>Revocar la sesión también desconecta el celular si esa sesión tenía un enlace.</summary>
    private async Task RevokeSessionAsync(UserSession session, string reason)
    {
        session.RevokedAt = Now;
        session.RevokedReason = reason;
        await db.SaveChangesAsync();

        await links.RevokeAllForSessionAsync(session.UserId, session.Id, reason);
    }

    private (string Token, RefreshToken Stored) AddRefreshToken(UserSession session)
    {
        var token = RandomTokens.Create();
        var now = Now;
        var stored = new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            SessionId = session.Id,
            Session = session,
            TokenHash = hasher.Hash(token),
            CreatedAt = now,
            ExpiresAt = now.AddDays(jwtOptions.Value.RefreshTokenDays),
        };

        db.RefreshTokens.Add(stored);
        return (token, stored);
    }

    private AuthResult BuildResult(UserSession session, string refreshToken, RefreshToken stored)
    {
        var accessToken = tokens.ForUser(session.UserId, session.Id, session.ClientType);
        return new AuthResult(accessToken, refreshToken, stored.ExpiresAt, session);
    }

    private async Task RecordFailedLoginAsync(Guid? userId, string reason)
    {
        audit.Record(AuditEvents.LoginFailed, userId, reason);
        await db.SaveChangesAsync();
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private DateTime Now => time.GetUtcNow().UtcDateTime;
}
