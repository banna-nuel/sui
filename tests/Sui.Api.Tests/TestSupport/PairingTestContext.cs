using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Sui.Api.Auth;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Api.Devices;
using Sui.Api.Pairing;
using Sui.Api.Realtime;
using Sui.Api.Security;
using Sui.Shared.Auth;
using Sui.Shared.Devices;
using Sui.Shared.Realtime;

namespace Sui.Api.Tests.TestSupport;

/// <summary>
/// Todo lo que necesitan PairingService y LinkService, armado a mano,
/// con una base de datos en memoria y un reloj falso que se puede adelantar.
/// </summary>
public sealed class PairingTestContext : IAsyncDisposable
{
    public static readonly DateTimeOffset StartTime = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

    private int _accountCount;

    private PairingTestContext(TestDatabase database)
    {
        Database = database;
        FailedAttempts = new FailedAttemptTracker(Time, Options.Create(PairingOptions));
    }

    public TestDatabase Database { get; }

    public FakeTimeProvider Time { get; } = new(StartTime);

    public PairingOptions PairingOptions { get; } = new();

    public PresenceTracker Presence { get; } = new();

    public RecordingPresenceNotifier Notifier { get; } = new();

    public FailedAttemptTracker FailedAttempts { get; }

    public SecretHasher Hasher { get; } =
        new(Options.Create(new SecurityOptions { HashingKey = "clave-de-hash-para-pruebas-unitarias-0001" }));

    public static async Task<PairingTestContext> CreateAsync() => new(await TestDatabase.CreateAsync());

    /// <summary>Ejecuta una operación del servicio de emparejamiento con su propio contexto de base de datos.</summary>
    public async Task<T> WithPairingAsync<T>(Func<PairingService, Task<T>> operation)
    {
        await using var db = Database.CreateContext();
        var service = new PairingService(
            db,
            Hasher,
            FailedAttempts,
            Presence,
            Notifier,
            CreateAudit(db),
            Time,
            Options.Create(PairingOptions),
            Options.Create(new WebAppOptions { BaseUrl = "https://sui.test" }));

        return await operation(service);
    }

    /// <summary>Ejecuta una operación del servicio de enlaces con su propio contexto de base de datos.</summary>
    public async Task<T> WithLinksAsync<T>(Func<LinkService, Task<T>> operation)
    {
        await using var db = Database.CreateContext();
        var service = new LinkService(db, Presence, Notifier, CreateAudit(db), Time);
        return await operation(service);
    }

    /// <summary>Ejecuta una operación del servicio de autenticación (tolerancia del refresh: 10 s).</summary>
    public async Task<T> WithAuthAsync<T>(Func<AuthService, Task<T>> operation)
    {
        await using var db = Database.CreateContext();
        var jwt = Options.Create(new JwtOptions
        {
            SigningKey = "clave-jwt-para-pruebas-unitarias-de-32-caracteres",
            RefreshReuseLeewaySeconds = new RefreshReuseLeeway { Web = 10, Mobile = 30 },
        });
        var links = new LinkService(db, Presence, Notifier, CreateAudit(db), Time);
        var service = new AuthService(
            db, new PasswordHasher<User>(), Hasher, new AccessTokenIssuer(jwt, Time), links, CreateAudit(db), Time, jwt);
        return await operation(service);
    }

    /// <summary>Ejecuta una operación del servicio de PCs con su propio contexto de base de datos.</summary>
    public async Task<T> WithDevicesAsync<T>(Func<DeviceService, Task<T>> operation)
    {
        await using var db = Database.CreateContext();
        var tokens = new AccessTokenIssuer(
            Options.Create(new JwtOptions { SigningKey = "clave-jwt-para-pruebas-unitarias-de-32-caracteres" }), Time);
        var service = new DeviceService(
            db,
            Hasher,
            tokens,
            Presence,
            Notifier,
            CreateAudit(db),
            Time,
            Options.Create(new DeviceOptions()),
            Options.Create(new WebAppOptions { BaseUrl = "https://sui.test" }));

        return await operation(service);
    }

    /// <summary>Crea una cuenta con un PC ya vinculado, una sesión web y una sesión móvil.</summary>
    public async Task<TestAccount> CreateAccountAsync(string name = "ana")
    {
        _accountCount++;
        var now = Time.GetUtcNow().UtcDateTime;

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = $"{name}-{Guid.NewGuid():N}@sui.test",
            PasswordHash = "no-se-usa-en-estas-pruebas",
            CreatedAt = now,
        };
        var webSession = NewSession(user.Id, ClientType.Web, now);
        var mobileSession = NewSession(user.Id, ClientType.Mobile, now);
        var device = new Device
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            Name = $"PC de {name}",
            SecretHash = "no-se-usa-en-estas-pruebas",
            Status = DeviceStatus.Active,
            CreatedAt = now,
        };

        await using var db = Database.CreateContext();
        db.AddRange(user, webSession, mobileSession, device);
        await db.SaveChangesAsync();

        // El caso normal para emparejar: un PC vinculado y con el agente conectado.
        Presence.AddDeviceConnection(device.Id);

        // Cada cuenta usa una IP distinta para que los contadores por IP no se mezclen entre cuentas.
        return new TestAccount(user.Id, device.Id, webSession.Id, mobileSession.Id, $"203.0.113.{_accountCount}");
    }

    /// <summary>Otra sesión móvil de la misma cuenta (otro celular).</summary>
    public async Task<PairingCaller> AddMobileSessionAsync(TestAccount account)
    {
        var session = NewSession(account.UserId, ClientType.Mobile, Time.GetUtcNow().UtcDateTime);

        await using var db = Database.CreateContext();
        db.UserSessions.Add(session);
        await db.SaveChangesAsync();

        return new PairingCaller(account.UserId, session.Id, ClientType.Mobile, account.IpAddress);
    }

    public ValueTask DisposeAsync() => Database.DisposeAsync();

    private AuditTrail CreateAudit(SuiDbContext db) => new(db, new HttpContextAccessor(), Time);

    private static UserSession NewSession(Guid userId, ClientType clientType, DateTime now) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = userId,
        ClientType = clientType,
        CreatedAt = now,
    };
}

public sealed record TestAccount(Guid UserId, Guid DeviceId, Guid WebSessionId, Guid MobileSessionId, string IpAddress)
{
    public PairingCaller Mobile => new(UserId, MobileSessionId, ClientType.Mobile, IpAddress);

    public PairingCaller Web => new(UserId, WebSessionId, ClientType.Web, IpAddress);
}

/// <summary>Guarda los eventos de presencia en listas en lugar de enviarlos por SignalR.</summary>
public sealed class RecordingPresenceNotifier : IPresenceNotifier
{
    private readonly Lock _lock = new();

    public List<LinkStatusEvent> LinkEvents { get; } = [];

    public List<DevicePresenceEvent> DeviceEvents { get; } = [];

    public List<DeviceStatusEvent> StatusEvents { get; } = [];

    public List<DeviceRemovedEvent> RemovedEvents { get; } = [];

    public Task DeviceRemovedAsync(Guid ownerUserId, DeviceRemovedEvent change)
    {
        lock (_lock)
        {
            RemovedEvents.Add(change);
        }

        return Task.CompletedTask;
    }

    public Task DeviceStatusChangedAsync(Guid ownerUserId, DeviceStatusEvent change)
    {
        lock (_lock)
        {
            StatusEvents.Add(change);
        }

        return Task.CompletedTask;
    }

    public Task DevicePresenceChangedAsync(Guid ownerUserId, DevicePresenceEvent change)
    {
        lock (_lock)
        {
            DeviceEvents.Add(change);
        }

        return Task.CompletedTask;
    }

    public Task LinkStatusChangedAsync(Guid ownerUserId, LinkStatusEvent change)
    {
        lock (_lock)
        {
            LinkEvents.Add(change);
        }

        return Task.CompletedTask;
    }
}
