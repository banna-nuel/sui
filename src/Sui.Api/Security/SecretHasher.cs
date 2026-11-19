using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Sui.Api.Security;

/// <summary>
/// Calcula hashes HMAC-SHA256 de valores secretos (refresh tokens, secretos de PC,
/// tokens de vinculación y códigos de emparejamiento). Nada de eso se guarda en claro.
/// </summary>
public sealed class SecretHasher(IOptions<SecurityOptions> options)
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(options.Value.HashingKey);

    /// <summary>Hash en base64url (43 caracteres).</summary>
    public string Hash(string value)
    {
        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(value));
        return Base64Url.EncodeToString(hash);
    }

    /// <summary>Compara en tiempo constante para no filtrar información por el tiempo de respuesta.</summary>
    public bool Matches(string value, string expectedHash)
    {
        var actual = Encoding.UTF8.GetBytes(Hash(value));
        var expected = Encoding.UTF8.GetBytes(expectedHash);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

public static class RandomTokens
{
    /// <summary>256 bits aleatorios en base64url. Para refresh tokens, secretos y tokens de vinculación.</summary>
    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
}
