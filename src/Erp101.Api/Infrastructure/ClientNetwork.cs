using System.Net;
using System.Net.Sockets;

namespace Erp101.Api.Infrastructure;

/// <summary>
/// What counts as one client for the sign-in limits: an IPv4 address, or the /64 network of an IPv6 address (one subscriber
/// holds a whole /64 and could otherwise use a new address for every guess).
/// </summary>
internal static class ClientNetwork
{
    public static string KeyOf(HttpContext http)
    {
        var address = http.Connection.RemoteIpAddress;
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }
}
