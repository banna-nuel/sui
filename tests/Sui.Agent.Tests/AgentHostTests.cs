using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sui.Agent.Configuration;
using Sui.Agent.Tests.TestSupport;

namespace Sui.Agent.Tests;

public class AgentHostTests
{
    [Fact]
    public void Build_RegistersAgentWorker_WithTheConfiguredApi()
    {
        using var folder = new TempFolder();
        using var host = AgentHost.Build(["--Agent:ApiBaseUrl=http://localhost:5025"], folder.Paths);

        Assert.Contains(host.Services.GetServices<IHostedService>(), service => service is AgentWorker);
        Assert.Equal(new Uri("http://localhost:5025/"), host.Services.GetRequiredService<ApiEndpoint>().BaseUri);
    }

    [Fact]
    public void Build_WithPlainHttpToAnotherMachine_RefusesTheConfiguration()
    {
        using var folder = new TempFolder();
        using var host = AgentHost.Build(["--Agent:ApiBaseUrl=http://api.sui.example"], folder.Paths);

        Assert.Throws<AgentConfigurationException>(() => host.Services.GetRequiredService<ApiEndpoint>());
    }
}
