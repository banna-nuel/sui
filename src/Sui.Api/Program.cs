using System.Text.Json.Serialization;
using Sui.Api.Activity;
using Sui.Api.Auth;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Devices;
using Sui.Api.Pairing;
using Sui.Api.Realtime;
using Sui.Api.Security;
using Sui.Api.Setup;
using Sui.Shared.Realtime;

var builder = WebApplication.CreateBuilder(args);

// --- Configuración (se valida al arrancar: si falta algo, la API no arranca y dice qué falta) ---
builder.Services.AddOptions<WebAppOptions>()
    .BindConfiguration(WebAppOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<PairingOptions>()
    .BindConfiguration(PairingOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<DeviceOptions>()
    .BindConfiguration(DeviceOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();

// --- Infraestructura ---
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddSuiDatabase();
builder.Services.AddSuiSecurity();
builder.Services.AddSuiCors();
builder.Services.AddSuiRateLimiting();
builder.Services.AddSuiOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<SuiExceptionHandler>();

// Los enums viajan como texto ("Mobile", "Active") en la API REST y en SignalR.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR().AddJsonProtocol(options =>
    options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// --- Servicios de Sui ---
builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddSingleton<FailedAttemptTracker>();
builder.Services.AddSingleton<IPresenceNotifier, PresenceNotifier>();
builder.Services.AddScoped<AuditTrail>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<DeviceService>();
builder.Services.AddScoped<PairingService>();
builder.Services.AddScoped<LinkService>();
builder.Services.AddScoped<ActivityService>();

var app = builder.Build();

// --- Pipeline HTTP ---
app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    // TLS obligatorio fuera de desarrollo.
    app.UseHsts();
    app.UseHttpsRedirection();
}

// En desarrollo, http://localhost:5025 responde sin redirigir: el agente lo usa sin depender del
// certificado de desarrollo. Una redirección quitaría su cabecera Authorization (y daría 401).
app.UseCors(CorsSetup.PolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapSuiOpenApi();
}

app.MapAuthEndpoints();
app.MapDeviceEndpoints();
app.MapPairingEndpoints();
app.MapActivityEndpoints();
app.MapHub<PresenceHub>(HubPaths.Presence);

await app.ApplyMigrationsIfEnabledAsync();
await app.RunAsync();

/// <summary>Visible para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
