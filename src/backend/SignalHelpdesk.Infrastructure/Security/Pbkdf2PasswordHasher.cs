using System.Security.Cryptography;
using SignalHelpdesk.Application.Abstractions.Security;

namespace SignalHelpdesk.Infrastructure.Security;

/// <summary>
/// Native .NET PBKDF2-SHA256 password hasher (100,000 iterations, 128-bit random salt, 256-bit derived key).
/// Uses <see cref="CryptographicOperations.FixedTimeEquals"/> to prevent timing attacks and avoids native
/// C/C++ dependencies across Linux/Docker containers. Format: <c>{iterations}.{saltHex}.{hashHex}</c>.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, HashSize);

        return $"{Iterations}.{Convert.ToHexString(salt)}.{Convert.ToHexString(hash)}";
    }

    public bool Verify(string password, string passwordHash)
    {
        var parts = passwordHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromHexString(parts[1]);
            var expectedHash = Convert.FromHexString(parts[2]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, Algorithm, expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
