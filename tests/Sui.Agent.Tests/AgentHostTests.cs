using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Sui.Agent.Tests;

public class AgentHostTests
{
    [Fact]
    public void Build_RegistersAgentWorker()
    {
        using var host = AgentHost.Build([]);

        var hostedServices = host.Services.GetServices<IHostedService>();

        Assert.Contains(hostedServices, service => service is AgentWorker);
    }
}
