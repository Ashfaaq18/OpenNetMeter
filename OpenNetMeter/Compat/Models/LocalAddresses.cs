using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace OpenNetMeter.Models
{
    /// <summary>
    /// The tracked adapter's own addresses, as the packet filter needs them: every unicast address the adapter has
    /// (with IPv6 that is several: a link-local one, a public one and usually temporary ones) and the broadcast
    /// address of each of its IPv4 subnets. Immutable, so the capture thread reads it without a lock, and a lookup
    /// allocates nothing.
    /// </summary>
    internal sealed class LocalAddresses : IEquatable<LocalAddresses>
    {
        public static readonly LocalAddresses None = new(Array.Empty<uint>(), Array.Empty<UInt128>(), Array.Empty<uint>());

        private const uint LimitedBroadcast = 0xFFFFFFFF; // 255.255.255.255

        // Sorted and without duplicates, so two sets with the same addresses compare equal.
        private readonly uint[] v4;
        private readonly UInt128[] v6;
        private readonly uint[] v4Broadcast;

        private LocalAddresses(uint[] v4, UInt128[] v6, uint[] v4Broadcast)
        {
            this.v4 = v4;
            this.v6 = v6;
            this.v4Broadcast = v4Broadcast;
        }

        /// <summary>Addresses without subnet masks (no directed broadcast address is known for them).</summary>
        public static LocalAddresses From(params IPAddress[] addresses)
        {
            var list = new List<(IPAddress, IPAddress?)>(addresses.Length);
            foreach (var address in addresses)
                list.Add((address, null));
            return From(list);
        }

        /// <summary>
        /// Builds the set from an adapter's unicast addresses. The mask (IPv4 only) gives the subnet's broadcast
        /// address. The unspecified addresses (0.0.0.0 and ::) are left out.
        /// </summary>
        public static LocalAddresses From(IEnumerable<(IPAddress Address, IPAddress? Mask)> addresses)
        {
            var v4 = new SortedSet<uint>();
            var v6 = new SortedSet<UInt128>();
            var broadcast = new SortedSet<uint>();

            foreach (var (address, mask) in addresses)
            {
                if (TryKeyV4(address, out uint key4))
                {
                    if (key4 == 0)
                        continue;

                    v4.Add(key4);

                    // A /31 or /32 (point-to-point links, some VPNs) has no broadcast address.
                    if (mask != null && TryKeyV4(mask, out uint maskKey) && maskKey != 0 && (~maskKey) > 1)
                        broadcast.Add(key4 | ~maskKey);
                }
                else if (TryKeyV6(address, out UInt128 key6) && key6 != UInt128.Zero)
                {
                    v6.Add(key6);
                }
            }

            if (v4.Count == 0 && v6.Count == 0)
                return None;

            return new LocalAddresses(ToArray(v4), ToArray(v6), ToArray(broadcast));
        }

        /// <summary>True if <paramref name="ip"/> is one of the adapter's own addresses.</summary>
        public bool Contains(IPAddress ip)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
                return TryKeyV4(ip, out uint key4) && v4.AsSpan().Contains(key4);

            return TryKeyV6(ip, out UInt128 key6) && v6.AsSpan().Contains(key6);
        }

        /// <summary>
        /// True if <paramref name="ip"/> is an IPv4 broadcast address: 255.255.255.255 or the broadcast address of
        /// one of the adapter's subnets.
        /// </summary>
        public bool IsBroadcast(IPAddress ip) =>
            TryKeyV4(ip, out uint key) && (key == LimitedBroadcast || v4Broadcast.AsSpan().Contains(key));

        public bool Equals(LocalAddresses? other) =>
            other != null &&
            v4.AsSpan().SequenceEqual(other.v4) &&
            v6.AsSpan().SequenceEqual(other.v6) &&
            v4Broadcast.AsSpan().SequenceEqual(other.v4Broadcast);

        public override bool Equals(object? obj) => Equals(obj as LocalAddresses);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var address in v4) hash.Add(address);
            foreach (var address in v6) hash.Add(address);
            foreach (var address in v4Broadcast) hash.Add(address);
            return hash.ToHashCode();
        }

        private static bool TryKeyV4(IPAddress ip, out uint key)
        {
            key = 0;
            if (ip.AddressFamily != AddressFamily.InterNetwork)
                return false;

            Span<byte> bytes = stackalloc byte[4];
            if (!ip.TryWriteBytes(bytes, out _))
                return false;

            key = BinaryPrimitives.ReadUInt32BigEndian(bytes);
            return true;
        }

        // The scope id of a link-local address is not part of the key: captured packets don't carry one.
        private static bool TryKeyV6(IPAddress ip, out UInt128 key)
        {
            key = UInt128.Zero;
            if (ip.AddressFamily != AddressFamily.InterNetworkV6)
                return false;

            Span<byte> bytes = stackalloc byte[16];
            if (!ip.TryWriteBytes(bytes, out _))
                return false;

            key = BinaryPrimitives.ReadUInt128BigEndian(bytes);
            return true;
        }

        private static T[] ToArray<T>(SortedSet<T> set)
        {
            var array = new T[set.Count];
            set.CopyTo(array);
            return array;
        }
    }
}
