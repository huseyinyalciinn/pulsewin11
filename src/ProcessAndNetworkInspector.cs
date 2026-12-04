using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace PulseWin11
{
    public class ProcessRowItem
    {
        public int Pid { get; set; }
        public string Name { get; set; }
        public int InstanceCount { get; set; }
        public string ExePath { get; set; }
        public string SignatureText { get; set; }
        public TrustStatus Trust { get; set; }
        public bool IsSuspicious { get; set; }
        public double CpuPercent { get; set; }
        public long RamBytes { get; set; }
        public string RamFormatted { get; set; }
        public double IoKbps { get; set; }
        public string IoFormatted { get; set; }
        public int TotalConnections { get; set; }
        public int EstablishedConnections { get; set; }
        public string EndpointsSummary { get; set; }
    }

    public class ProcessInspectorEngine
    {
        private class ProcPrevState
        {
            public TimeSpan CpuTime;
            public ulong IoBytes;
            public DateTime SampleTimeUtc;
        }

        private readonly Dictionary<int, ProcPrevState> _prev = new Dictionary<int, ProcPrevState>();
        private readonly Dictionary<int, string> _pidPathCache = new Dictionary<int, string>();

        public List<ProcessRowItem> SampleProcesses(bool mergeSameName, bool onlyUnsignedOrSuspicious, bool onlyWithNetwork, string searchFilter)
        {
            Dictionary<int, ProcessNetSummary> netMap = NativeMethods.GetProcessNetworkMap();
            Process[] procs = Process.GetProcesses();
            DateTime now = DateTime.UtcNow;
            int cpuCores = Math.Max(1, Environment.ProcessorCount);

            List<ProcessRowItem> rawRows = new List<ProcessRowItem>();
            HashSet<int> alivePids = new HashSet<int>();

            for (int i = 0; i < procs.Length; i++)
            {
                Process p = procs[i];
                try
                {
                    int pid = p.Id;
                    if (pid == 0) continue;
                    alivePids.Add(pid);

                    string name = p.ProcessName;
                    long ram = 0;
                    try { ram = p.WorkingSet64; } catch { }

                    double cpuPct = 0;
                    double ioKbps = 0;

                    try
                    {
                        TimeSpan curCpu = p.TotalProcessorTime;
                        ulong curIo = 0;
                        NativeMethods.IO_COUNTERS io;
                        if (NativeMethods.GetProcessIoCounters(p.Handle, out io))
                        {
                            curIo = io.ReadTransferCount + io.WriteTransferCount;
                        }

                        ProcPrevState old;
                        if (_prev.TryGetValue(pid, out old))
                        {
                            double sec = (now - old.SampleTimeUtc).TotalSeconds;
                            if (sec > 0.2)
                            {
                                double cpuMs = (curCpu - old.CpuTime).TotalMilliseconds;
                                cpuPct = (cpuMs / (sec * 1000.0 * cpuCores)) * 100.0;
                                if (cpuPct < 0) cpuPct = 0;
                                if (cpuPct > 100) cpuPct = 100;

                                if (curIo >= old.IoBytes)
                                {
                                    ioKbps = ((double)(curIo - old.IoBytes) / 1024.0) / sec;
                                }
                            }
                        }

                        _prev[pid] = new ProcPrevState
                        {
                            CpuTime = curCpu,
                            IoBytes = curIo,
                            SampleTimeUtc = now
                        };
                    }
                    catch { }

                    string exePath;
                    if (!_pidPathCache.TryGetValue(pid, out exePath))
                    {
                        exePath = "";
                        if (pid > 4)
                        {
                            try { exePath = p.MainModule.FileName; } catch { exePath = ""; }
                        }
                        _pidPathCache[pid] = exePath;
                    }

                    SignatureInfo sig;
                    if (pid <= 4 || string.Equals(name, "Registry", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "MemCompression", StringComparison.OrdinalIgnoreCase))
                    {
                        sig = new SignatureInfo
                        {
                            Status = TrustStatus.SystemProtected,
                            Publisher = "Windows Kernel",
                            StatusBadgeTr = "Sistem Çekirdeği",
                            StatusBadgeEn = "Windows Kernel"
                        };
                    }
                    else if (string.IsNullOrEmpty(exePath))
                    {
                        sig = new SignatureInfo
                        {
                            Status = TrustStatus.SystemProtected,
                            Publisher = "Korumalı Sistem Süreci",
                            StatusBadgeTr = "Korumalı Süreç",
                            StatusBadgeEn = "Protected Process"
                        };
                    }
                    else
                    {
                        sig = SignatureVerifier.VerifyFile(exePath);
                    }

                    ProcessNetSummary net;
                    int totalConn = 0;
                    int estConn = 0;
                    string epText = "-";
                    if (netMap.TryGetValue(pid, out net))
                    {
                        totalConn = net.TotalConnections;
                        estConn = net.EstablishedCount;
                        if (net.SampleEndpoints.Count > 0)
                        {
                            epText = string.Join(", ", net.SampleEndpoints.ToArray());
                        }
                    }

                    bool isUnsignedOrSusp = (sig.Status == TrustStatus.Unsigned || sig.Status == TrustStatus.SignedUntrusted || sig.IsSuspiciousLocation);

                    rawRows.Add(new ProcessRowItem
                    {
                        Pid = pid,
                        Name = name,
                        InstanceCount = 1,
                        ExePath = exePath,
                        SignatureText = Loc.IsEnglish ? sig.StatusBadgeEn : sig.StatusBadgeTr,
                        Trust = sig.Status,
                        IsSuspicious = isUnsignedOrSusp,
                        CpuPercent = cpuPct,
                        RamBytes = ram,
                        IoKbps = ioKbps,
                        TotalConnections = totalConn,
                        EstablishedConnections = estConn,
                        EndpointsSummary = epText
                    });
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }

            // Cleanup dead PIDs from cache periodically
            if (_prev.Count > 600)
            {
                List<int> dead = new List<int>();
                foreach (int k in _prev.Keys)
                {
                    if (!alivePids.Contains(k)) dead.Add(k);
                }
                for (int i = 0; i < dead.Count; i++)
                {
                    _prev.Remove(dead[i]);
                    _pidPathCache.Remove(dead[i]);
                }
            }

            List<ProcessRowItem> finalRows;
            if (mergeSameName)
            {
                Dictionary<string, ProcessRowItem> merged = new Dictionary<string, ProcessRowItem>(StringComparer.OrdinalIgnoreCase);
                foreach (ProcessRowItem r in rawRows)
                {
                    ProcessRowItem m;
                    if (!merged.TryGetValue(r.Name, out m))
                    {
                        merged[r.Name] = r;
                    }
                    else
                    {
                        m.InstanceCount += 1;
                        m.CpuPercent += r.CpuPercent;
                        m.RamBytes += r.RamBytes;
                        m.IoKbps += r.IoKbps;
                        m.TotalConnections += r.TotalConnections;
                        m.EstablishedConnections += r.EstablishedConnections;
                        if (r.IsSuspicious) m.IsSuspicious = true;
                        if (m.EndpointsSummary == "-" && r.EndpointsSummary != "-") m.EndpointsSummary = r.EndpointsSummary;
                    }
                }
                finalRows = new List<ProcessRowItem>(merged.Values);
            }
            else
            {
                finalRows = rawRows;
            }

            List<ProcessRowItem> filtered = new List<ProcessRowItem>();
            string q = string.IsNullOrWhiteSpace(searchFilter) ? "" : searchFilter.Trim().ToLowerInvariant();
            foreach (ProcessRowItem item in finalRows)
            {
                if (onlyUnsignedOrSuspicious && !item.IsSuspicious) continue;
                if (onlyWithNetwork && item.TotalConnections == 0) continue;
                if (q.Length > 0)
                {
                    bool match = item.Name.ToLowerInvariant().Contains(q) ||
                                 (item.SignatureText != null && item.SignatureText.ToLowerInvariant().Contains(q)) ||
                                 (item.EndpointsSummary != null && item.EndpointsSummary.ToLowerInvariant().Contains(q));
                    if (!match) continue;
                }

                item.RamFormatted = Loc.FormatBytes(item.RamBytes);
                item.IoFormatted = item.IoKbps >= 1024.0
                    ? string.Format("{0:0.1} MB/s", item.IoKbps / 1024.0)
                    : string.Format("{0:0} KB/s", item.IoKbps);
                filtered.Add(item);
            }

            if (onlyWithNetwork)
            {
                filtered.Sort(delegate(ProcessRowItem a, ProcessRowItem b)
                {
                    int c = b.TotalConnections.CompareTo(a.TotalConnections);
                    return c != 0 ? c : b.RamBytes.CompareTo(a.RamBytes);
                });
            }
            else
            {
                filtered.Sort(delegate(ProcessRowItem a, ProcessRowItem b)
                {
                    return b.RamBytes.CompareTo(a.RamBytes);
                });
            }

            return filtered;
        }

        public static void OpenFileLocation(string path)
        {
            try
            {
                string clean = SignatureVerifier.ExtractExecutablePath(path);
                if (!string.IsNullOrEmpty(clean) && File.Exists(clean))
                {
                    Process.Start(CommandRunner.ResolveToolPath("explorer.exe"), "/select,\"" + clean + "\"");
                }
            }
            catch { }
        }
    }
}
