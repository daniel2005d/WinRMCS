using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace WinRMCS
{
    public static class Utils
    {
        public static IEnumerable<string> GetIpAddress(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                yield break;

            var entries = input.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            

            foreach (var entry in entries)
            {
                if (entry.Contains('/'))
                {
                    // CIDR case: e.g., 192.168.1.0/29
                    foreach (var ip in ParseCidr(entry))
                        yield return ip.ToString();
                }
                else if (entry.Contains('-'))
                {
                    // Range case: e.g., 10.0.0.1-10.0.0.20
                    foreach (var ip in ParseRange(entry))
                        yield return ip.ToString();
                }
                else
                {
                    // Single IP case: e.g., 172.16.0.5
                    yield return IPAddress.Parse(entry).ToString();
                }
            }
        }

        private static IEnumerable<IPAddress> ParseCidr(string cidr)
        {
            var parts = cidr.Split('/');
            if (parts.Length != 2)
                throw new ArgumentException($"Invalid CIDR: {cidr}");

            uint ipAsUint = IpToUint(IPAddress.Parse(parts[0]));
            int prefixLength = int.Parse(parts[1]);

            if (prefixLength < 0 || prefixLength > 32)
                throw new ArgumentOutOfRangeException(nameof(cidr), "Prefix length must be between 0 and 32.");

            uint mask = prefixLength == 0 ? 0 : uint.MaxValue << (32 - prefixLength);
            uint startIp = ipAsUint & mask;
            uint endIp = startIp | ~mask;

            foreach (var ip in GenerateRange(startIp, endIp))
                yield return ip;
        }

        private static IEnumerable<IPAddress> ParseRange(string range)
        {
            var parts = range.Split('-');
            if (parts.Length != 2)
                throw new ArgumentException($"Invalid range: {range}");

            uint startIp = IpToUint(IPAddress.Parse(parts[0].Trim()));
            uint endIp = IpToUint(IPAddress.Parse(parts[1].Trim()));

            if (startIp > endIp)
                throw new ArgumentException($"Start IP is greater than end IP in: {range}");

            foreach (var ip in GenerateRange(startIp, endIp))
                yield return ip;
        }

        private static IEnumerable<IPAddress> GenerateRange(uint startIp, uint endIp)
        {
            for (uint current = startIp; current <= endIp; current++)
            {
                yield return UintToIp(current);
                if (current == uint.MaxValue) break;
            }
        }

        private static uint IpToUint(IPAddress ip)
        {
            if (ip.AddressFamily != AddressFamily.InterNetwork)
                throw new NotSupportedException("Only IPv4 is supported.");

            byte[] bytes = ip.GetAddressBytes();
            if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
            return BitConverter.ToUInt32(bytes, 0);
        }

        private static IPAddress UintToIp(uint ipUint)
        {
            byte[] bytes = BitConverter.GetBytes(ipUint);
            if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
            return new IPAddress(bytes);
        }

    }
}
