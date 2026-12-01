using Microsoft.Extensions.Options;
using Sui.Agent.Api;
using Sui.Agent.Configuration;
using Sui.Agent.Hosting;
using Sui.Agent.Lifecycle;
using Sui.Agent.Realtime;
using Sui.Agent.State;

namespace Sui.Agent;

/// <summary>
/// Construye el host del agente. Está separado de Program.cs para poder probarlo.
/// </summary>
public static class AgentHost
{
    public const string WindowsServiceName = "Sui Agent";

    /// <summary>Con valor 1, la página de vinculación se escribe en claim-url.txt en vez de abrirse.</summary>
    public const string NoBrowserVariable = "SUI_AGENT_NO_BROWSER";

    public static IHost Build(string[] args, AgentPaths? paths = null)
    {
        paths ??= AgentPaths.FromEnvironment();
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            // Se puede lanzar desde cualquier carpeta: su configuración está junto al ejecutable.
            ContentRootPath = AppContext.BaseDirectory,
        });

        // Como servicio de Windows se integra con el administrador de servicios; como proceso
        // normal (modo de la v1, oculto en la sesión del usuario) esta llamada no hace nada.
        builder.Services.AddWindowsService(options => options.ServiceName = WindowsServiceName);
        builder.Logging.AddProvider(new FileLoggerProvider(paths.LogDirectory, TimeProvider.System));

        builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection(AgentOptions.SectionName));
        builder.Services.AddSingleton(paths);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(services =>
            ApiEndpoint.Parse(services.GetRequiredService<IOptions<AgentOptions>>().Value.ApiBaseUrl));
        builder.Services.AddSingleton<IAgentApi>(services =>
            new SuiApiClient(CreateHttpClient(services.GetRequiredService<ApiEndpoint>())));
        builder.Services.AddSingleton<DeviceTokenSource>();
        builder.Services.AddSingleton<ISecretProtector, DpapiSecretProtector>();
        builder.Services.AddSingleton<AgentStateStore>();
        builder.Services.AddSingleton<IPresenceChannelFactory>(services =>
            new SignalRPresenceChannelFactory(services.GetRequiredService<ApiEndpoint>()));
        builder.Services.AddSingleton<IClaimUrlOpener>(Environment.GetEnvironmentVariable(NoBrowserVariable) == "1"
            ? new FileClaimUrlOpener(paths)
            : new ShellClaimUrlOpener());
        builder.Services.AddSingleton<IAgentDelay, TimeProviderDelay>();
        builder.Services.AddSingleton(JitterSource.Random);
        builder.Services.AddSingleton<AgentLifecycle>();
        builder.Services.AddHostedService<AgentWorker>();

        return builder.Build();
    }

    private static HttpClient CreateHttpClient(ApiEndpoint endpoint) =>
        new(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            // Una redirección indica una dirección mal configurada; seguirla perdería la cabecera
            // Authorization y el 401 resultante haría que el agente se registrara de nuevo.
            AllowAutoRedirect = false,
        })
        {
            BaseAddress = endpoint.BaseUri,
            Timeout = TimeSpan.FromSeconds(30),
        };
}
