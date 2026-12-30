using System.Security.Cryptography;
using System.Text;
using FoodCaoLanh.Application.Interfaces;
using Konscious.Security.Cryptography;

namespace FoodCaoLanh.Infrastructure.Security;

/// <summary>
/// Mã hoá mật khẩu bằng Argon2id theo đúng tham số chuẩn CodeLab IN4211 Chương 5 & BTL:
/// MemorySize = 65536 KB (64 MiB), Iterations = 3, DegreeOfParallelism = 2, 16-byte random salt,
/// so khớp hằng thời gian bằng CryptographicOperations.FixedTimeEquals.
/// </summary>
public sealed class Argon2PasswordHasher : IPasswordHasher
{
    public const int DefaultMemoryKb = 65536; // 64 MiB
    public const int DefaultIterations = 3;
    public const int DefaultParallelism = 2;

    private const int SaltSize = 16;
    private const int HashSize = 32;

    private readonly int _memoryKb;
    private readonly int _iterations;
    private readonly int _parallelism;

    public Argon2PasswordHasher(
        int memoryKb = DefaultMemoryKb,
        int iterations = DefaultIterations,
        int parallelism = DefaultParallelism)
    {
        _memoryKb = memoryKb;
        _iterations = iterations;
        _parallelism = parallelism;
    }

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = ComputeArgon2id(password, salt, _memoryKb, _iterations, _parallelism, HashSize);
        return $"$argon2id$v=19$m={_memoryKb},t={_iterations},p={_parallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash)) return false;

        if (storedHash.StartsWith("$argon2id$", StringComparison.Ordinal))
        {
            var parts = storedHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 5) return false;

            var paramMap = parts[2].Split(',')
                .Select(kv => kv.Split('='))
                .Where(kv => kv.Length == 2 && int.TryParse(kv[1], out _))
                .ToDictionary(kv => kv[0], kv => int.Parse(kv[1]));

            if (!paramMap.TryGetValue("m", out var mem)
                || !paramMap.TryGetValue("t", out var iter)
                || !paramMap.TryGetValue("p", out var para))
                return false;

            var salt = Convert.FromBase64String(parts[3]);
            var expected = Convert.FromBase64String(parts[4]);
            var actual = ComputeArgon2id(password, salt, mem, iter, para, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        // Legacy PBKDF2 fallback
        var legacy = storedHash.Split('.');
        if (legacy.Length == 3 && int.TryParse(legacy[0], out var pbkdf2Iter))
        {
            var salt = Convert.FromBase64String(legacy[1]);
            var expected = Convert.FromBase64String(legacy[2]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, pbkdf2Iter, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        return false;
    }

    private static byte[] ComputeArgon2id(string password, byte[] salt, int memoryKb, int iterations, int parallelism, int length)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = parallelism,
            Iterations = iterations,
            MemorySize = memoryKb
        };
        return argon2.GetBytes(length);
    }
}
