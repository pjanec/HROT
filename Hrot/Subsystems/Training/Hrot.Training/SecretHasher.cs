using System.Security.Cryptography;
using System.Text;

namespace Hrot.Training;

/// <summary>PBKDF2-SHA256, 600 000 iterations, a fresh 16-byte salt per secret, fixed-time compare (§19 ST-3).</summary>
internal static class SecretHasher
{
    public const string AlgorithmName = "PBKDF2-SHA256";
    public const int Iterations = 600_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    public static (string Salt, string Hash) Create(string pin)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        return (Convert.ToBase64String(salt), Convert.ToBase64String(Derive(pin, salt, Iterations)));
    }

    public static bool Verify(string pin, string saltB64, string hashB64, int iterations)
    {
        byte[] salt, expected;
        try { salt = Convert.FromBase64String(saltB64); expected = Convert.FromBase64String(hashB64); }
        catch (FormatException) { return false; }
        return CryptographicOperations.FixedTimeEquals(Derive(pin, salt, iterations), expected);
    }

    /// <summary>A PIN is at least 6 characters, all digits.</summary>
    public static bool IsAcceptablePin(string? pin)
    {
        if (pin is null || pin.Length < 6) return false;
        foreach (char c in pin) if (!char.IsAsciiDigit(c)) return false;
        return true;
    }

    private static byte[] Derive(string pin, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(pin), salt, iterations, HashAlgorithmName.SHA256, HashBytes);
}
