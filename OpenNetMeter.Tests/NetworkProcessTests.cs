using System;
using System.Net;
using OpenNetMeter.Models;
using OpenNetMeter.Properties;

namespace OpenNetMeter.Tests;

// Changes SettingsManager.Current.NetworkType, which AdapterSwitchTests and others also change: run serially with them.
[Collection(ApplicationDbCollection.Name)]
public class NetworkProcessTests
{
    private static readonly byte[] LocalIPv4 = IPAddress.Parse("192.168.1.50").GetAddressBytes();
    private static readonly byte[] EmptyIPv6 = new byte[16];

    [Fact]
    public void RecvProcess_AccumulatesDownloadPerProcess()
    {
        using var networkType = new NetworkTypeScope(2);
        using var netProc = CreateNetworkProcess();

        netProc.TestInvokeRecvProcess(IPAddress.Parse("93.184.216.34"), IPAddress.Parse("192.168.1.50"), 400, "chrome");
        netProc.TestInvokeRecvProcess(IPAddress.Parse("93.184.216.34"), IPAddress.Parse("192.168.1.50"), 200, "chrome");

        Assert.Equal(600, netProc.CurrentSessionDownloadData);
        Assert.True(netProc.MyProcesses!.TryGetValue("chrome", out var process));
        Assert.NotNull(process);
        Assert.Equal(600, process!.CurrentDataRecv);
        Assert.Equal(0, process.CurrentDataSend);
    }

    [Fact]
    public void SendProcess_TracksUploadForUnnamedTraffic()
    {
        using var networkType = new NetworkTypeScope(2);
        using var netProc = CreateNetworkProcess();

        netProc.TestInvokeSendProcess(IPAddress.Parse("192.168.1.50"), IPAddress.Parse("203.0.113.10"), 1024, "");

        Assert.Equal(1024, netProc.CurrentSessionUploadData);
        Assert.True(netProc.MyProcesses!.TryGetValue("System", out var process));
        Assert.NotNull(process);
        Assert.Equal(1024, process!.CurrentDataSend);
        Assert.Equal(0, process.CurrentDataRecv);
    }

    [Fact]
    public void RecvProcess_PublicOnlyDropsPrivatePeer()
    {
        using var networkType = new NetworkTypeScope(1);
        using var netProc = CreateNetworkProcess();

        netProc.TestInvokeRecvProcess(IPAddress.Parse("192.168.0.10"), IPAddress.Parse("192.168.1.50"), 500, "lan-app");

        Assert.Equal(0, netProc.CurrentSessionDownloadData);
        Assert.Empty(netProc.MyProcesses!);
    }

    [Fact]
    public void RecvProcess_PrivateOnlyAcceptsPrivateTraffic()
    {
        using var networkType = new NetworkTypeScope(0);
        using var netProc = CreateNetworkProcess();

        netProc.TestInvokeRecvProcess(IPAddress.Parse("10.0.0.5"), IPAddress.Parse("192.168.1.50"), 300, "lan");
        netProc.TestInvokeRecvProcess(IPAddress.Parse("93.184.216.34"), IPAddress.Parse("192.168.1.50"), 200, "lan");

        Assert.Equal(300, netProc.CurrentSessionDownloadData);
        Assert.True(netProc.MyProcesses!.TryGetValue("lan", out var process));
        Assert.NotNull(process);
        Assert.Equal(300, process!.CurrentDataRecv);
    }

    [Theory]
    [InlineData("2001:db8::10")]   // the adapter's public address
    [InlineData("2001:db8::abcd")] // a temporary address of the same adapter
    [InlineData("fe80::1234")]     // its link-local address
    public void SendProcess_CountsTrafficFromEveryAddressOfTheAdapter(string localAddress)
    {
        using var networkType = new NetworkTypeScope(2);
        using var netProc = CreateNetworkProcessWithSeveralAddresses();

        netProc.TestInvokeSendProcess(IPAddress.Parse(localAddress), IPAddress.Parse("2001:db8:ffff::1"), 700, "browser");
        netProc.TestInvokeRecvProcess(IPAddress.Parse("2001:db8:ffff::1"), IPAddress.Parse(localAddress), 900, "browser");

        Assert.Equal(700, netProc.CurrentSessionUploadData);
        Assert.Equal(900, netProc.CurrentSessionDownloadData);
    }

    [Fact]
    public void SendProcess_SkipsTrafficBetweenTwoAddressesOfTheAdapter()
    {
        using var networkType = new NetworkTypeScope(2);
        using var netProc = CreateNetworkProcessWithSeveralAddresses();

        netProc.TestInvokeSendProcess(IPAddress.Parse("2001:db8::10"), IPAddress.Parse("2001:db8::abcd"), 700, "local");

        Assert.Equal(0, netProc.CurrentSessionUploadData);
        Assert.Empty(netProc.MyProcesses!);
    }

    [Fact]
    public void SendProcess_SkipsAnAddressTheAdapterDoesNotHave()
    {
        using var networkType = new NetworkTypeScope(2);
        using var netProc = CreateNetworkProcessWithSeveralAddresses();

        netProc.TestInvokeSendProcess(IPAddress.Parse("2001:db8::99"), IPAddress.Parse("2001:db8:ffff::1"), 700, "vpn");
        netProc.TestInvokeSendProcess(IPAddress.Parse("10.8.0.2"), IPAddress.Parse("93.184.216.34"), 700, "vpn");

        Assert.Equal(0, netProc.CurrentSessionUploadData);
        Assert.Empty(netProc.MyProcesses!);
    }

    [Theory]
    [InlineData("203.0.113.70", "239.255.255.250")] // SSDP
    [InlineData("203.0.113.70", "224.0.0.251")]     // mDNS
    [InlineData("203.0.113.70", "255.255.255.255")] // broadcast
    [InlineData("203.0.113.70", "203.0.113.127")]   // the subnet's broadcast address (not a private range)
    [InlineData("2001:db8::10", "ff02::fb")]        // mDNS over IPv6
    [InlineData("fe80::1234", "ff02::1:3")]         // LLMNR over IPv6
    public void SendProcess_MulticastAndBroadcastAreLocalNetworkTraffic(string localAddress, string destination)
    {
        using var netProc = CreateNetworkProcessWithSeveralAddresses();

        using (new NetworkTypeScope(1)) // Public only
            netProc.TestInvokeSendProcess(IPAddress.Parse(localAddress), IPAddress.Parse(destination), 300, "discovery");

        Assert.Equal(0, netProc.CurrentSessionUploadData);

        using (new NetworkTypeScope(0)) // Private only
            netProc.TestInvokeSendProcess(IPAddress.Parse(localAddress), IPAddress.Parse(destination), 300, "discovery");

        Assert.Equal(300, netProc.CurrentSessionUploadData);
    }

    [Fact]
    public void SendProcess_AnotherSubnetsBroadcastLookingAddressStaysPublic()
    {
        using var networkType = new NetworkTypeScope(1);
        using var netProc = CreateNetworkProcessWithSeveralAddresses();

        // Ends in .255 but is an ordinary host as far as this adapter (a /26) knows.
        netProc.TestInvokeSendProcess(IPAddress.Parse("203.0.113.70"), IPAddress.Parse("198.51.100.255"), 300, "app");

        Assert.Equal(300, netProc.CurrentSessionUploadData);
    }

    // An adapter on a public /26 with three IPv6 addresses, as Windows lists them.
    private static NetworkProcess CreateNetworkProcessWithSeveralAddresses()
    {
        var proc = new NetworkProcess();
        proc.TestSetLocalAddresses(LocalAddresses.From(new (IPAddress, IPAddress?)[]
        {
            (IPAddress.Parse("203.0.113.70"), IPAddress.Parse("255.255.255.192")),
            (IPAddress.Parse("2001:db8::10"), null),
            (IPAddress.Parse("2001:db8::abcd"), null),
            (IPAddress.Parse("fe80::1234%7"), null),
        }));
        return proc;
    }

    private static NetworkProcess CreateNetworkProcess()
    {
        var proc = new NetworkProcess();
        proc.TestSetLocalIPs(LocalIPv4, EmptyIPv6);
        return proc;
    }

    private sealed class NetworkTypeScope : IDisposable
    {
        private readonly int originalNetworkType;

        public NetworkTypeScope(int networkType)
        {
            originalNetworkType = SettingsManager.Current.NetworkType;
            SettingsManager.Current.NetworkType = networkType;
        }

        public void Dispose()
        {
            SettingsManager.Current.NetworkType = originalNetworkType;
        }
    }
}
