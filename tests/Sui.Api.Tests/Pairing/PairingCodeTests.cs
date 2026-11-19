using Sui.Api.Pairing;

namespace Sui.Api.Tests.Pairing;

public class PairingCodeTests
{
    [Fact]
    public void Alphabet_HasNoAmbiguousCharacters()
    {
        Assert.Equal(31, PairingCode.Alphabet.Length);
        Assert.DoesNotContain(PairingCode.Alphabet, c => "0O1IL".Contains(c));
    }

    [Fact]
    public void Generate_ReturnsEightCharactersFromTheAlphabet()
    {
        for (var i = 0; i < 500; i++)
        {
            var code = PairingCode.Generate();

            Assert.Equal(PairingCode.Length, code.Length);
            Assert.All(code, c => Assert.Contains(c, PairingCode.Alphabet));
        }
    }

    [Theory]
    [InlineData("ABCD-2345", "ABCD2345")]
    [InlineData("abcd-2345", "ABCD2345")]
    [InlineData(" abcd 2345 ", "ABCD2345")]
    [InlineData("ABCD2345", "ABCD2345")]
    public void TryNormalize_AcceptsWhatPeopleType(string input, string expected)
    {
        Assert.True(PairingCode.TryNormalize(input, out var code));
        Assert.Equal(expected, code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ABCD-234")]
    [InlineData("ABCD-23456")]
    [InlineData("ABCD-234O")]
    [InlineData("ABCD-2340")]
    [InlineData("ABCD-2341")]
    [InlineData("ABCD-234I")]
    [InlineData("ABCD-234L")]
    public void TryNormalize_RejectsInvalidCodes(string? input)
    {
        Assert.False(PairingCode.TryNormalize(input, out _));
    }

    [Fact]
    public void Format_And_DeepLink_HaveTheExpectedShape()
    {
        Assert.Equal("ABCD-2345", PairingCode.Format("ABCD2345"));
        Assert.Equal("sui://pair?c=ABCD2345", PairingCode.ToDeepLink("ABCD2345"));
    }
}
