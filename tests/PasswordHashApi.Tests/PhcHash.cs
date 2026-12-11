using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace PasswordHashApi.Tests;

internal sealed record PhcParts(
    string Algorithm,
    int Version,
    int MemorySize,
    int Iterations,
    int Parallelism,
    byte[] Salt,
    byte[] Hash);

/// <summary>
/// Auxiliar de teste para separar e decodificar um valor PHC Argon2id e
/// verificar o hash de forma independente do serviço sob teste.
/// </summary>
internal static class PhcHash
{
    public static PhcParts Parse(string phc)
    {
        ArgumentException.ThrowIfNullOrEmpty(phc);

        var segments = phc.Split('$');
        if (segments.Length != 6)
        {
            throw new ArgumentException(
                $"Formato PHC inesperado: {segments.Length} segmentos.", nameof(phc));
        }

        var algorithm = segments[1];
        var version = int.Parse(segments[2].AsSpan(2));
        var parameters = segments[3].Split(',');
        var memorySize = int.Parse(parameters[0].AsSpan(2));
        var iterations = int.Parse(parameters[1].AsSpan(2));
        var parallelism = int.Parse(parameters[2].AsSpan(2));

        return new PhcParts(
            algorithm,
            version,
            memorySize,
            iterations,
            parallelism,
            DecodeBase64(segments[4]),
            DecodeBase64(segments[5]));
    }

    public static bool Verify(string phc, string password)
    {
        var parts = Parse(phc);

        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = parts.Salt,
            DegreeOfParallelism = parts.Parallelism,
            Iterations = parts.Iterations,
            MemorySize = parts.MemorySize,
        };

        var derived = argon2.GetBytes(parts.Hash.Length);
        return CryptographicOperations.FixedTimeEquals(derived, parts.Hash);
    }

    private static byte[] DecodeBase64(string value)
    {
        var remainder = value.Length % 4;
        var padded = remainder == 0 ? value : value + new string('=', 4 - remainder);
        return Convert.FromBase64String(padded);
    }
}
