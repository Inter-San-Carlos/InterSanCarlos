using System.Net;

namespace InterSanCarlos.Infrastructure.Authentication;

internal static class ClientSecurityData
{
    public static string? MaskIpAddress(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress) ||
            !IPAddress.TryParse(ipAddress, out var parsedAddress))
        {
            return null;
        }

        var bytes = parsedAddress.GetAddressBytes();

        if (parsedAddress.AddressFamily ==
            System.Net.Sockets.AddressFamily.InterNetwork)
        {
            bytes[3] = 0;
            return new IPAddress(bytes).ToString();
        }

        for (var index = 8; index < bytes.Length; index++)
        {
            bytes[index] = 0;
        }

        return new IPAddress(bytes).ToString();
    }
}
