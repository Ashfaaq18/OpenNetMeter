using System;
using System.Collections.Generic;
using System.Net;
using System.Runtime.Versioning;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Models
{
    /// <summary>Receives one captured packet: the addresses, its size and the name of the process it belongs to.</summary>
    internal delegate void PacketHandler(IPAddress src, IPAddress dest, int size, string processName, bool isRecv);

    /// <summary>
    /// A running packet capture. An interface so tests can count starts and stops without a real ETW session,
    /// which needs administrator rights and is machine-wide.
    /// </summary>
    internal interface IKernelCaptureSession : IDisposable
    {
        /// <summary>Delivers packets to the handler and blocks until the session is disposed or fails.</summary>
        void Process();
    }

    /// <summary>
    /// The names of processes that ended a moment ago, by process id. The trace forgets a process's name when the
    /// process ends, but the last packets it sent are often reported just after that (a program that closes its
    /// connection and exits at once), and they would be counted under "System". Used on the capture thread only.
    /// </summary>
    internal sealed class EndedProcessNames
    {
        private readonly int capacity;
        private readonly Dictionary<int, (string Name, long Entry)> names = new();
        private readonly Queue<(int ProcessId, long Entry)> order = new();
        private long entries;

        /// <param name="capacity">How many ended processes are remembered; the oldest make room for new ones.</param>
        public EndedProcessNames(int capacity = 1024)
        {
            this.capacity = Math.Max(1, capacity);
        }

        public void Ended(int processId, string? name)
        {
            if (string.IsNullOrEmpty(name))
                return;

            long entry = ++entries;
            names[processId] = (name, entry);
            order.Enqueue((processId, entry));

            while (order.Count > capacity)
            {
                // Only if the id wasn't reused meanwhile: then the entry is a newer one and stays.
                var (oldId, oldEntry) = order.Dequeue();
                if (names.TryGetValue(oldId, out var old) && old.Entry == oldEntry)
                    names.Remove(oldId);
            }
        }

        /// <summary>The id belongs to a new process now; from here the trace knows its name.</summary>
        public void Started(int processId) => names.Remove(processId);

        /// <summary>The name of the process that last ended with this id, or "" if none is remembered.</summary>
        public string NameOf(int processId) => names.TryGetValue(processId, out var entry) ? entry.Name : "";

        /// <summary>
        /// The process name as the trace reports it for a running process: the image's file name without its
        /// folder and extension.
        /// </summary>
        public static string NameFromImage(string? image)
        {
            if (string.IsNullOrEmpty(image))
                return "";

            int start = image.LastIndexOf('\\') + 1;
            int end = image.LastIndexOf('.');
            if (end <= start)
                end = image.Length;

            return image.Substring(start, end - start);
        }
    }

    /// <summary>
    /// ETW kernel session that traces every TCP/UDP send and receive on the machine. Creating it starts the
    /// session, so a failure (no administrator rights, no free session) surfaces from the constructor on the
    /// calling thread instead of inside the capture task.
    /// </summary>
    [SupportedOSPlatform("windows")]
    internal sealed class EtwKernelCaptureSession : IKernelCaptureSession
    {
        private readonly TraceEventSession session;
        private readonly EndedProcessNames endedProcesses = new();

        public EtwKernelCaptureSession(string sessionName, PacketHandler onPacket)
        {
            // The default (Create) options stop and recreate a session of the same name that is already running,
            // so an orphan left by a crash is cleaned up here; no separate GetActiveSession(...).Stop() is needed.
            session = new TraceEventSession(sessionName);
            try
            {
                session.EnableKernelProvider(KernelTraceEventParser.Keywords.NetworkTCPIP);
                StartupTiming.LogEtwEnabled();

                // Subscribe to all TCP/UDP send/receive events
                // All events funnel through the handler (NetworkProcess.ProcessPacket) for unified handling
                var kernel = session.Source.Kernel;

                // The session also carries process start and stop events (the trace takes its process names from
                // them). Keep the name of a process that stops, for the packets reported after it.
                kernel.ProcessStop += data => endedProcesses.Ended(data.ProcessID, EndedProcessNames.NameFromImage(data.KernelImageFileName));
                kernel.ProcessStart += data => endedProcesses.Started(data.ProcessID);

                // Receive events (download)
                kernel.TcpIpRecv += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: true);
                kernel.TcpIpRecvIPV6 += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: true);
                kernel.UdpIpRecv += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: true);
                kernel.UdpIpRecvIPV6 += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: true);

                // Send events (upload)
                kernel.TcpIpSend += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: false);
                kernel.TcpIpSendIPV6 += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: false);
                kernel.UdpIpSend += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: false);
                kernel.UdpIpSendIPV6 += data => onPacket(data.saddr, data.daddr, data.size, NameOf(data), isRecv: false);
            }
            catch
            {
                session.Dispose();
                throw;
            }
        }

        // The trace's name for the process, or, once the process has ended, the name it had.
        private string NameOf(TraceEvent data)
        {
            string name = data.ProcessName;
            return string.IsNullOrEmpty(name) ? endedProcesses.NameOf(data.ProcessID) : name;
        }

        /// <summary>Blocks until the session is disposed.</summary>
        public void Process() => session.Source.Process();

        public void Dispose() => session.Dispose();
    }
}
