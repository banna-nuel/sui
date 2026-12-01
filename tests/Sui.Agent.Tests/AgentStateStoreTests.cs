using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Sui.Agent.State;
using Sui.Agent.Tests.TestSupport;

namespace Sui.Agent.Tests;

public class AgentStateStoreTests
{
    [Fact]
    public void SaveThenLoad_ReturnsTheSameCredentials_AndTheSecretIsEncryptedWithDpapi()
    {
        using var folder = new TempFolder();
        var store = new AgentStateStore(folder.Paths, new DpapiSecretProtector(), NullLogger<AgentStateStore>.Instance);
        var credentials = new StoredCredentials(Guid.NewGuid(), "secreto-del-pc-que-no-debe-verse");

        store.Save(credentials);

        Assert.Equal(credentials, store.Load());
        var onDisk = File.ReadAllText(folder.Paths.StateFile);
        Assert.DoesNotContain("secreto-del-pc", onDisk);
        Assert.DoesNotContain(Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials.DeviceSecret)), onDisk);
        Assert.False(File.Exists(folder.Paths.StateFile + ".tmp"));
        Assert.DoesNotContain(credentials.DeviceSecret, credentials.ToString());
    }

    [Fact]
    public void Load_WithoutAFile_ReturnsNull()
    {
        using var folder = new TempFolder();
        var store = new AgentStateStore(folder.Paths, new DpapiSecretProtector(), NullLogger<AgentStateStore>.Instance);

        Assert.Null(store.Load());
    }

    [Theory]
    [InlineData("{ esto no es json")]
    [InlineData("{\"version\": 99, \"deviceId\": \"6f0c3a52-1d7b-4c55-9f0e-2a4a7f1d9e01\", \"protectedSecret\": \"AAAA\"}")]
    [InlineData("null")]
    public void Load_DamagedFile_ReturnsNullAndDeletesIt(string content)
    {
        using var folder = new TempFolder();
        Directory.CreateDirectory(folder.Paths.DataDirectory);
        File.WriteAllText(folder.Paths.StateFile, content);
        var store = new AgentStateStore(folder.Paths, new DpapiSecretProtector(), NullLogger<AgentStateStore>.Instance);

        Assert.Null(store.Load());
        Assert.False(File.Exists(folder.Paths.StateFile));
    }

    [Fact]
    public void Load_SecretThatCannotBeDecrypted_ReturnsNull()
    {
        using var folder = new TempFolder();
        var store = new AgentStateStore(folder.Paths, new DpapiSecretProtector(), NullLogger<AgentStateStore>.Instance);
        store.Save(new StoredCredentials(Guid.NewGuid(), "secreto"));

        // Simula un estado copiado de otro usuario o de otro equipo: DPAPI no puede descifrarlo.
        var json = JsonNode.Parse(File.ReadAllText(folder.Paths.StateFile))!;
        json["protectedSecret"] = Convert.ToBase64String(new byte[64]);
        File.WriteAllText(folder.Paths.StateFile, json.ToJsonString());

        Assert.Null(store.Load());
        Assert.False(File.Exists(folder.Paths.StateFile));
    }
}
