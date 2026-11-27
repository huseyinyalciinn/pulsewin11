using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace PulseWin11
{
    public class FreedAppRecord
    {
        public string ProcessName { get; set; }
        public long FreedBytes { get; set; }
    }

    public class MemoryCleanResult
    {
        public DateTime Timestamp { get; set; }
        public int BeforePercent { get; set; }
        public int AfterPercent { get; set; }
        public long BeforeAvailBytes { get; set; }
        public long AfterAvailBytes { get; set; }
        public long GainedBytes { get; set; }
        public int TrimmedProcessCount { get; set; }
        public bool StandbyPurged { get; set; }
        public List<FreedAppRecord> TopFreedApps { get; set; }

        public MemoryCleanResult()
        {
            TopFreedApps = new List<FreedAppRecord>();
        }
    }

    public static class MemoryCleanerEngine
    {
        private static readonly HashSet<string> _protectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Idle", "System", "Registry", "MemCompression", "smss", "csrss",
            "wininit", "services", "lsass", "dwm", "audiodg", "fontdrvhost",
            "MsMpEng", "NisSrv", "PulseWin11"
        };

        public static int GetForegroundPid()
        {
            try
            {
                IntPtr hwnd = NativeMethods.GetForegroundWindow();
                if (hwnd != IntPtr.Zero)
                {
                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                    return (int)pid;
                }
            }
            catch { }
            return -1;
        }

        public static MemoryCleanResult CleanMemory(bool protectForeground)
        {
            MemoryCleanResult res = new MemoryCleanResult();
            res.Timestamp = DateTime.Now;

            NativeMethods.MEMORYSTATUSEX beforeMem = new NativeMethods.MEMORYSTATUSEX();
            NativeMethods.GlobalMemoryStatusEx(beforeMem);
            res.BeforePercent = (int)beforeMem.dwMemoryLoad;
            res.BeforeAvailBytes = (long)beforeMem.ullAvailPhys;

            int fgPid = protectForeground ? GetForegroundPid() : -1;
            int selfPid = Process.GetCurrentProcess().Id;

            Dictionary<string, long> freedByApp = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            int trimmedCount = 0;

            Process[] procs = Process.GetProcesses();
            for (int i = 0; i < procs.Length; i++)
            {
                Process p = procs[i];
                try
                {
                    if (p.Id <= 4 || p.Id == selfPid || p.Id == fgPid) continue;
                    if (_protectedNames.Contains(p.ProcessName)) continue;

                    long wsBefore = p.WorkingSet64;
                    if (wsBefore < 20L * 1048576L) continue; // Skip tiny <20 MB processes to avoid thrashing

                    if (NativeMethods.EmptyWorkingSet(p.Handle))
                    {
                        trimmedCount++;
                        p.Refresh();
                        long wsAfter = p.WorkingSet64;
                        long delta = wsBefore - wsAfter;
                        if (delta > 0)
                        {
                            long cur;
                            freedByApp.TryGetValue(p.ProcessName, out cur);
                            freedByApp[p.ProcessName] = cur + delta;
                        }
                    }
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }

            // Purge Standby Memory List if running as Admin
            res.StandbyPurged = NativeMethods.PurgeStandbyMemory(false);
            res.TrimmedProcessCount = trimmedCount;

            System.Threading.Thread.Sleep(150);

            NativeMethods.MEMORYSTATUSEX afterMem = new NativeMethods.MEMORYSTATUSEX();
            NativeMethods.GlobalMemoryStatusEx(afterMem);
            res.AfterPercent = (int)afterMem.dwMemoryLoad;
            res.AfterAvailBytes = (long)afterMem.ullAvailPhys;
            res.GainedBytes = Math.Max(0, res.AfterAvailBytes - res.BeforeAvailBytes);

            StorageManager.Config.TotalRamFreedBytes += res.GainedBytes;
            StorageManager.SaveConfig();

            List<FreedAppRecord> sorted = new List<FreedAppRecord>();
            foreach (KeyValuePair<string, long> kv in freedByApp)
            {
                sorted.Add(new FreedAppRecord { ProcessName = kv.Key, FreedBytes = kv.Value });
            }
            sorted.Sort(delegate(FreedAppRecord a, FreedAppRecord b) { return b.FreedBytes.CompareTo(a.FreedBytes); });
            if (sorted.Count > 8) sorted.RemoveRange(8, sorted.Count - 8);
            res.TopFreedApps = sorted;

            return res;
        }

        public static long TrimSingleProcess(int pid)
        {
            try
            {
                using (Process p = Process.GetProcessById(pid))
                {
                    if (_protectedNames.Contains(p.ProcessName)) return 0;
                    long before = p.WorkingSet64;
                    if (NativeMethods.EmptyWorkingSet(p.Handle))
                    {
                        p.Refresh();
                        return Math.Max(0, before - p.WorkingSet64);
                    }
                }
            }
            catch { }
            return 0;
        }
    }

    public enum PowerProfilePreset
    {
        SilentEco,
        SmartBalanced,
        CoolPerformance,
        MaxGamingSafeIdle
    }

    public static class PowerPlanEngine
    {
        // Standard Windows Power Scheme GUIDs
        private const string GUID_POWER_SAVER = "a1841308-3541-4fab-bc81-f71556f20b4a";
        private const string GUID_BALANCED = "381b4222-f694-41f0-9685-ff5bb260df2e";
        private const string GUID_HIGH_PERF = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

        public static string ApplyPreset(PowerProfilePreset preset)
        {
            try
            {
                if (preset == PowerProfilePreset.SilentEco)
                {
                    // Activate Power Saver or Balanced with low max state & quiet fan
                    CommandRunner.RunCapture("powercfg.exe", "/setactive " + GUID_BALANCED, 2000);
                    // Min CPU = 5% AC/DC, Max CPU = 75% AC / 65% DC -> Silent fan, cool laptop
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 75", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 65", 1500);
                    // EPP = 80 (Power efficiency priority)
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFEPP 80", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFEPP 85", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setactive SCHEME_CURRENT", 1500);
                    return Loc.T(
                        "Sessiz & Serin mod uygulandı (Alt: %5, Üst: %75, EPP: 80 — sıfır fan sesi).",
                        "Silent & Cool profile applied (Min: 5%, Max: 75%, EPP: 80 — zero fan noise).");
                }
                else if (preset == PowerProfilePreset.SmartBalanced)
                {
                    CommandRunner.RunCapture("powercfg.exe", "/setactive " + GUID_BALANCED, 2000);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 100", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 90", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFEPP 35", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFEPP 60", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setactive SCHEME_CURRENT", 1500);
                    return Loc.T(
                        "Akıllı Denge uygulandı (Alt: %5 C-State uyku aktif, Üst: %100 Turbo, EPP: 35).",
                        "Smart Balance applied (Min: 5% C-State sleep active, Max: 100% Turbo, EPP: 35).");
                }
                else if (preset == PowerProfilePreset.CoolPerformance)
                {
                    CommandRunner.RunCapture("powercfg.exe", "/setactive " + GUID_BALANCED, 2000);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 100", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 95", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFEPP 15", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFEPP 45", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setactive SCHEME_CURRENT", 1500);
                    return Loc.T(
                        "Serin Performans uygulandı (Alt: %5, Üst: %100, EPP: 15 — laptop termal kısıtlama önlenir).",
                        "Cool Performance applied (Min: 5%, Max: 100%, EPP: 15 — prevents laptop thermal throttling).");
                }
                else
                {
                    // Try High Performance if exists, otherwise tune Balanced to full EPP=0 WITHOUT locking Min=100%!
                    string listOut = CommandRunner.RunCapture("powercfg.exe", "/list", 1500);
                    if (listOut != null && listOut.IndexOf(GUID_HIGH_PERF, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        CommandRunner.RunCapture("powercfg.exe", "/setactive " + GUID_HIGH_PERF, 1500);
                    }
                    else
                    {
                        CommandRunner.RunCapture("powercfg.exe", "/setactive " + GUID_BALANCED, 1500);
                    }
                    // CRITICAL IMPROVEMENT OVER HFIX: Keep Min = 5% on AC so idle cores cool down instead of spinning fans 24/7!
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 100", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFEPP 0", 1500);
                    CommandRunner.RunCapture("powercfg.exe", "/setactive SCHEME_CURRENT", 1500);
                    return Loc.T(
                        "Akıllı Tam Güç uygulandı (EPP: 0 Maksimum Boost, fakat boşta %5 C-State ile fan bağırması engellendi!).",
                        "Smart Full Power applied (EPP: 0 Max Boost, while keeping 5% idle C-State so fans stay quiet at idle!).");
                }
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        public static string FixMinCpu100Trap()
        {
            CommandRunner.RunCapture("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
            CommandRunner.RunCapture("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5", 1500);
            CommandRunner.RunCapture("powercfg.exe", "/setactive SCHEME_CURRENT", 1500);
            return Loc.T(
                "İşlemci alt sınırı %100 -> %5 olarak düzeltildi; boşta ısınma ve fan sesi giderildi.",
                "Minimum CPU state fixed from 100% -> 5%; idle heat and fan noise eliminated.");
        }
    }
}
