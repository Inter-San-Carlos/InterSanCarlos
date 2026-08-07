using System.Security.Cryptography;
using System.Text;

namespace InterSanCarlos.Infrastructure.Authentication;

internal static class SessionTokenService
{
    public static string GenerateToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }

    public static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }

    public static string? HashOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : Hash(value.Trim());
    }
}
