using Sui.Agent.Configuration;

namespace Sui.Agent.Tests;

public class SafeUrlTests
{
    [Theory]
    [InlineData("https://api.sui.example", "https://api.sui.example/")]
    [InlineData("https://api.sui.example/base", "https://api.sui.example/base/")]
    [InlineData("http://localhost:5025", "http://localhost:5025/")]
    [InlineData("http://127.0.0.1:5025/", "http://127.0.0.1:5025/")]
    [InlineData("http://[::1]:5025", "http://[::1]:5025/")]
    public void ApiAddress_HttpsOrLocalHttp_IsAccepted(string value, string expected)
    {
        Assert.Equal(new Uri(expected), ApiEndpoint.Parse(value).BaseUri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("api.sui.example")]
    [InlineData("http://api.sui.example")]
    [InlineData("http://192.168.1.20:5025")]
    [InlineData("ftp://api.sui.example")]
    [InlineData("https://usuario:clave@api.sui.example")]
    [InlineData("https://api.sui.example/?x=1")]
    public void ApiAddress_InsecureOrMalformed_IsRefused(string value)
    {
        Assert.Throws<AgentConfigurationException>(() => ApiEndpoint.Parse(value));
    }

    [Fact]
    public void HubAddress_IsUnderTheApiBase()
    {
        Assert.Equal(new Uri("https://api.sui.example/hubs/presence"), ApiEndpoint.Parse("https://api.sui.example").HubUri);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("http://sui.example/vincular?d=abc")]
    public void ClaimPage_OnlyOpensSafeWebAddresses(string value)
    {
        Assert.Throws<AgentConfigurationException>(() => SafeUrl.Parse(value, "La página de vinculación"));
    }

    [Fact]
    public void ClaimPage_WithItsToken_IsAccepted_AndErrorsNeverEchoTheAddress()
    {
        Assert.Equal("d=abc", SafeUrl.Parse("https://sui.example/vincular?d=abc", "x").Query.TrimStart('?'));

        var error = Assert.Throws<AgentConfigurationException>(() => SafeUrl.Parse("http://sui.example/vincular?d=secreto", "x"));
        Assert.DoesNotContain("secreto", error.Message);
    }
}
