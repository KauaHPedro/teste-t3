using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace PasswordHashApi.Passwords;

public static class PasswordHasher
{
    private const string Algorithm = "argon2id";
    private const int Version = 19; // 0x13
    private const int MemorySize = 65536; // KiB (64 MiB)
    private const int Iterations = 3;
    private const int DegreeOfParallelism = 1;
    private const int SaltSize = 16; // bytes
    private const int HashSize = 32; // bytes

    public static string Hash(string senha)
    {
        ArgumentNullException.ThrowIfNull(senha);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);

        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(senha))
        {
            Salt = salt,
            DegreeOfParallelism = DegreeOfParallelism,
            Iterations = Iterations,
            MemorySize = MemorySize,
        };

        var hash = argon2.GetBytes(HashSize);

        var saltBase64 = Convert.ToBase64String(salt).TrimEnd('=');
        var hashBase64 = Convert.ToBase64String(hash).TrimEnd('=');

        return $"${Algorithm}$v={Version}$m={MemorySize},t={Iterations},p={DegreeOfParallelism}${saltBase64}${hashBase64}";
    }
}
