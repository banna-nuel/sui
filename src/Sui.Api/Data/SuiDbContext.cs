using Microsoft.EntityFrameworkCore;
using Sui.Api.Data.Entities;

namespace Sui.Api.Data;

/// <summary>
/// Base de datos de Sui. Todo el mapeo está en este archivo.
/// Regla: nada de funciones SQL específicas de SQLite, para poder pasar a PostgreSQL
/// cambiando solo el proveedor y la cadena de conexión.
/// </summary>
public sealed class SuiDbContext(DbContextOptions<SuiDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<PairingSession> PairingSessions => Set<PairingSession>();
    public DbSet<Link> Links => Set<Link>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<CommandRecord> CommandRecords => Set<CommandRecord>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        // Los enums se guardan como texto ("Active", "Revoked"): legible y portable.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUsers(modelBuilder);
        ConfigureSessions(modelBuilder);
        ConfigureDevices(modelBuilder);
        ConfigurePairing(modelBuilder);
        ConfigureChatAndCommands(modelBuilder);
        ConfigureAudit(modelBuilder);
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.Property(u => u.Email).HasMaxLength(254);
        user.Property(u => u.PasswordHash).HasMaxLength(512);
        user.HasIndex(u => u.Email).IsUnique();
    }

    private static void ConfigureSessions(ModelBuilder modelBuilder)
    {
        var session = modelBuilder.Entity<UserSession>();
        session.Property(s => s.RevokedReason).HasMaxLength(64);
        session.HasOne(s => s.User)
            .WithMany(u => u.Sessions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        var token = modelBuilder.Entity<RefreshToken>();
        token.Property(t => t.TokenHash).HasMaxLength(64);
        token.HasIndex(t => t.TokenHash).IsUnique();
        // Si dos peticiones rotan el mismo token a la vez, solo una gana.
        token.Property(t => t.UsedAt).IsConcurrencyToken();
        // Dos reintentos simultáneos dentro de la ventana de tolerancia: solo uno descarta al sucesor.
        token.Property(t => t.RevokedAt).IsConcurrencyToken();
        token.HasOne(t => t.Session)
            .WithMany(s => s.RefreshTokens)
            .HasForeignKey(t => t.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureDevices(ModelBuilder modelBuilder)
    {
        var device = modelBuilder.Entity<Device>();
        device.Property(d => d.Name).HasMaxLength(100);
        device.Property(d => d.SecretHash).HasMaxLength(64);
        device.Property(d => d.ClaimTokenHash).HasMaxLength(64);
        device.HasIndex(d => d.ClaimTokenHash).IsUnique();
        // Si dos personas usan el mismo enlace de vinculación a la vez, solo una lo logra:
        // las dos leen UserId = null y solo la primera actualización encuentra ese valor.
        device.Property(d => d.UserId).IsConcurrencyToken();
        device.HasOne(d => d.User)
            .WithMany(u => u.Devices)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePairing(ModelBuilder modelBuilder)
    {
        var pairing = modelBuilder.Entity<PairingSession>();
        pairing.Property(p => p.CodeHash).HasMaxLength(64);
        // Si dos celulares canjean el mismo código a la vez, solo uno lo logra.
        pairing.Property(p => p.Status).IsConcurrencyToken();
        pairing.HasIndex(p => p.CodeHash);
        pairing.HasIndex(p => new { p.DeviceId, p.Status });
        pairing.HasOne(p => p.Device)
            .WithMany()
            .HasForeignKey(p => p.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);

        var link = modelBuilder.Entity<Link>();
        link.Property(l => l.RevokedReason).HasMaxLength(64);
        link.HasIndex(l => new { l.DeviceId, l.Status });
        link.HasIndex(l => new { l.MobileSessionId, l.Status });
        link.HasOne(l => l.Device)
            .WithMany()
            .HasForeignKey(l => l.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);
        link.HasOne(l => l.MobileSession)
            .WithMany()
            .HasForeignKey(l => l.MobileSessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureChatAndCommands(ModelBuilder modelBuilder)
    {
        var message = modelBuilder.Entity<ChatMessage>();
        message.HasIndex(m => new { m.LinkId, m.CreatedAt });
        message.HasOne(m => m.Link)
            .WithMany()
            .HasForeignKey(m => m.LinkId)
            .OnDelete(DeleteBehavior.Cascade);

        var command = modelBuilder.Entity<CommandRecord>();
        command.Property(c => c.ToolName).HasMaxLength(100);
        command.HasIndex(c => new { c.LinkId, c.CreatedAt });
        command.HasOne(c => c.Link)
            .WithMany()
            .HasForeignKey(c => c.LinkId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureAudit(ModelBuilder modelBuilder)
    {
        // Sin clave foránea a User: el registro de auditoría se conserva aunque se borre la cuenta.
        var audit = modelBuilder.Entity<AuditLog>();
        audit.Property(a => a.EventType).HasMaxLength(64);
        audit.Property(a => a.Detail).HasMaxLength(1024);
        audit.Property(a => a.IpAddress).HasMaxLength(64);
        audit.HasIndex(a => new { a.UserId, a.CreatedAt });
    }
}
