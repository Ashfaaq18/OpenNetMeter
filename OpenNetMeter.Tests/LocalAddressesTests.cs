using System.Net;
using OpenNetMeter.Models;

namespace OpenNetMeter.Tests;

public class LocalAddressesTests
{
    [Fact]
    public void Contains_EveryAddressOfTheAdapter()
    {
        var addresses = LocalAddresses.From(
            IPAddress.Parse("192.168.1.50"),
            IPAddress.Parse("2001:db8::10"),
            IPAddress.Parse("2001:db8::abcd"),
            IPAddress.Parse("fe80::1234"));

        Assert.True(addresses.Contains(IPAddress.Parse("192.168.1.50")));
        Assert.True(addresses.Contains(IPAddress.Parse("2001:db8::10")));
        Assert.True(addresses.Contains(IPAddress.Parse("2001:db8::abcd")));
        Assert.True(addresses.Contains(IPAddress.Parse("fe80::1234")));

        Assert.False(addresses.Contains(IPAddress.Parse("192.168.1.51")));
        Assert.False(addresses.Contains(IPAddress.Parse("2001:db8::11")));
    }

    [Fact]
    public void Contains_IgnoresTheScopeOfALinkLocalAddress()
    {
        // The adapter reports its link-local address with a scope id; a captured packet has none.
        var addresses = LocalAddresses.From(IPAddress.Parse("fe80::1234%7"));

        Assert.True(addresses.Contains(IPAddress.Parse("fe80::1234")));
    }

    [Fact]
    public void From_LeavesOutUnspecifiedAddresses()
    {
        var addresses = LocalAddresses.From(IPAddress.Any, IPAddress.IPv6Any);

        Assert.Same(LocalAddresses.None, addresses);
        Assert.False(addresses.Contains(IPAddress.Any));
        Assert.False(addresses.Contains(IPAddress.IPv6Any));
    }

    [Fact]
    public void IsBroadcast_KnowsTheSubnetsOwnBroadcastAddress()
    {
        var addresses = LocalAddresses.From(new (IPAddress, IPAddress?)[]
        {
            (IPAddress.Parse("203.0.113.70"), IPAddress.Parse("255.255.255.192")),
        });

        Assert.True(addresses.IsBroadcast(IPAddress.Parse("203.0.113.127")));
        Assert.True(addresses.IsBroadcast(IPAddress.Broadcast));
        Assert.False(addresses.IsBroadcast(IPAddress.Parse("203.0.113.255")));
        Assert.False(addresses.IsBroadcast(IPAddress.Parse("203.0.113.70")));
    }

    [Theory]
    [InlineData("255.255.255.255")] // a single address
    [InlineData("255.255.255.254")] // a point-to-point link
    [InlineData("0.0.0.0")]         // no mask known
    public void IsBroadcast_NoSubnetBroadcastWithoutARealSubnet(string mask)
    {
        var addresses = LocalAddresses.From(new (IPAddress, IPAddress?)[]
        {
            (IPAddress.Parse("10.8.0.2"), IPAddress.Parse(mask)),
        });

        Assert.False(addresses.IsBroadcast(IPAddress.Parse("10.8.0.2")));
        Assert.False(addresses.IsBroadcast(IPAddress.Parse("10.8.0.3")));
        Assert.True(addresses.IsBroadcast(IPAddress.Broadcast));
    }

    [Fact]
    public void Equals_SameAddressesInAnyOrder()
    {
        var one = LocalAddresses.From(IPAddress.Parse("192.168.1.50"), IPAddress.Parse("2001:db8::10"), IPAddress.Parse("fe80::1"));
        var other = LocalAddresses.From(IPAddress.Parse("fe80::1"), IPAddress.Parse("2001:db8::10"), IPAddress.Parse("192.168.1.50"), IPAddress.Parse("192.168.1.50"));
        var changed = LocalAddresses.From(IPAddress.Parse("192.168.1.50"), IPAddress.Parse("2001:db8::11"), IPAddress.Parse("fe80::1"));

        Assert.Equal(one, other);
        Assert.Equal(one.GetHashCode(), other.GetHashCode());
        Assert.NotEqual(one, changed);
        Assert.NotEqual(one, LocalAddresses.None);
    }
}
