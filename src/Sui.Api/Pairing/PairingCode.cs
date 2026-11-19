using System.Security.Cryptography;

namespace Sui.Api.Pairing;

/// <summary>
/// Códigos de emparejamiento: 8 caracteres de un alfabeto sin caracteres que se confundan.
/// 31 símbolos ^ 8 posiciones = unos 852 mil millones de combinaciones.
/// </summary>
public static class PairingCode
{
    /// <summary>Sin 0/O ni 1/I/L.</summary>
    public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public const int Length = 8;

    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, Length);

    /// <summary>"ABCD2345" pasa a "ABCD-2345" para mostrarlo.</summary>
    public static string Format(string code) => $"{code[..4]}-{code[4..]}";

    /// <summary>Contenido del QR: enlace profundo que abre la app móvil.</summary>
    public static string ToDeepLink(string code) => $"sui://pair?c={code}";

    /// <summary>
    /// Acepta lo que escribe el usuario: minúsculas, guion y espacios. Devuelve false si,
    /// después de limpiarlo, no tiene 8 caracteres del alfabeto.
    /// </summary>
    public static bool TryNormalize(string? input, out string code)
    {
        code = "";
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var cleaned = new string(input.Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray())
            .ToUpperInvariant();

        if (cleaned.Length != Length || cleaned.Any(c => !Alphabet.Contains(c)))
        {
            return false;
        }

        code = cleaned;
        return true;
    }
}
