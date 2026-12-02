using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PulseWin11
{
    public class HardwareSnapshot
    {
        public string CpuName { get; set; }
        public double CpuPercent { get; set; }
        public int CpuMhz { get; set; }
        public long TotalRamBytes { get; set; }
        public long UsedRamBytes { get; set; }
        public long AvailRamBytes { get; set; }
        public long CachedRamBytes { get; set; }
        public int RamLoadPercent { get; set; }
        public double DownloadKbps { get; set; }
        public double UploadKbps { get; set; }
        public string GpuSummary { get; set; }
        public int GpuTempC { get; set; }
        public int GpuLoadPercent { get; set; }
        public string PowerPlanName { get; set; }
        public bool IsOnBattery { get; set; }
        public bool HasBattery { get; set; }
        public int BatteryPercent { get; set; }
        public bool MinCpuLockedAt100 { get; set; }
        public string OsSummary { get; set; }
    }

    public class HardwareMonitor
    {
        private ulong _prevIdle = 0;
        private ulong _prevKernel = 0;
        private ulong _prevUser = 0;

        private long _prevRxBytes = -1;
        private long _prevTxBytes = -1;
        private DateTime _prevNetTime = DateTime.UtcNow;

        private DateTime _lastGpuPoll = DateTime.MinValue;
        private DateTime _lastPowerPoll = DateTime.MinValue;

        private string _cachedCpuName = "CPU";
        private int _cachedBaseMhz = 0;
        private string _cachedOsSummary = "Windows 11";
        private string _cachedFallbackGpu = "GPU";
        private string _cachedGpuSummary = "-";
        private int _cachedGpuTemp = -1;
        private int _cachedGpuLoad = 0;
        private string _cachedPowerPlan = "Dengeli";
        private bool _cachedMinCpu100 = false;

        public readonly List<double> CpuHistory = new List<double>();
        public readonly List<double> RamHistory = new List<double>();
        public readonly List<double> NetHistory = new List<double>();

        public HardwareMonitor()
        {
            LoadStaticSystemInfo();
            for (int i = 0; i < 60; i++)
            {
                CpuHistory.Add(0);
                RamHistory.Add(0);
                NetHistory.Add(0);
            }
            // Prime CPU counters
            NativeMethods.FILETIME idle, kernel, user;
            if (NativeMethods.GetSystemTimes(out idle, out kernel, out user))
            {
                _prevIdle = idle.ToUInt64();
                _prevKernel = kernel.ToUInt64();
                _prevUser = user.ToUInt64();
            }
        }

        private void LoadStaticSystemInfo()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (k != null)
                    {
                        object name = k.GetValue("ProcessorNameString");
                        if (name != null) _cachedCpuName = name.ToString().Trim();
                        object mhz = k.GetValue("~MHz");
                        if (mhz != null) _cachedBaseMhz = Convert.ToInt32(mhz);
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string buildStr = Convert.ToString(k.GetValue("CurrentBuild", "22631"));
                        string dispVer = Convert.ToString(k.GetValue("DisplayVersion", ""));
                        string edition = Convert.ToString(k.GetValue("EditionID", ""));
                        int buildNum = 0;
                        int.TryParse(buildStr, out buildNum);
                        string winVer = buildNum >= 22000 ? "Windows 11" : "Windows 10";
                        _cachedOsSummary = string.Format("{0} {1} ({2}, Build {3})", winVer, dispVer, edition, buildStr);
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey baseKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (baseKey != null)
                    {
                        List<string> gpus = new List<string>();
                        foreach (string sub in baseKey.GetSubKeyNames())
                        {
                            if (!sub.StartsWith("0")) continue;
                            using (RegistryKey gk = baseKey.OpenSubKey(sub))
                            {
                                if (gk != null)
                                {
                                    object desc = gk.GetValue("DriverDesc");
                                    if (desc != null && !string.IsNullOrWhiteSpace(desc.ToString()))
                                    {
                                        gpus.Add(desc.ToString().Trim());
                                    }
                                }
                            }
                        }
                        if (gpus.Count > 0)
                        {
                            _cachedFallbackGpu = string.Join(" + ", gpus.ToArray());
                            _cachedGpuSummary = _cachedFallbackGpu;
                        }
                    }
                }
            }
            catch { }
        }

        public HardwareSnapshot Sample()
        {
            HardwareSnapshot snap = new HardwareSnapshot();
            snap.CpuName = _cachedCpuName;
            snap.CpuMhz = _cachedBaseMhz;
            snap.OsSummary = _cachedOsSummary;

            // 1. CPU % via GetSystemTimes
            NativeMethods.FILETIME idleFt, kernelFt, userFt;
            if (NativeMethods.GetSystemTimes(out idleFt, out kernelFt, out userFt))
            {
                ulong idle = idleFt.ToUInt64();
                ulong kernel = kernelFt.ToUInt64();
                ulong user = userFt.ToUInt64();

                ulong idleDiff = idle - _prevIdle;
                ulong totalDiff = (kernel - _prevKernel) + (user - _prevUser);
                _prevIdle = idle;
                _prevKernel = kernel;
                _prevUser = user;

                if (totalDiff > 0)
                {
                    double busy = 100.0 * (1.0 - ((double)idleDiff / (double)totalDiff));
                    if (busy < 0) busy = 0;
                    if (busy > 100) busy = 100;
                    snap.CpuPercent = busy;
                }
            }

            // 2. RAM + Standby Cache
            NativeMethods.MEMORYSTATUSEX mem = new NativeMethods.MEMORYSTATUSEX();
            if (NativeMethods.GlobalMemoryStatusEx(mem))
            {
                snap.TotalRamBytes = (long)mem.ullTotalPhys;
                snap.AvailRamBytes = (long)mem.ullAvailPhys;
                snap.UsedRamBytes = snap.TotalRamBytes - snap.AvailRamBytes;
                snap.RamLoadPercent = (int)mem.dwMemoryLoad;
            }

            NativeMethods.PERFORMANCE_INFORMATION perf;
            uint perfSize = (uint)Marshal.SizeOf(typeof(NativeMethods.PERFORMANCE_INFORMATION));
            if (NativeMethods.GetPerformanceInfo(out perf, perfSize))
            {
                long pageSize = (long)perf.PageSize.ToUInt64();
                snap.CachedRamBytes = (long)perf.SystemCache.ToUInt64() * pageSize;
            }

            // 3. Network Throughput
            try
            {
                long rx = 0;
                long tx = 0;
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus == OperationalStatus.Up &&
                        nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        nic.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    {
                        IPv4InterfaceStatistics stats = nic.GetIPv4Statistics();
                        rx += stats.BytesReceived;
                        tx += stats.BytesSent;
                    }
                }
                DateTime now = DateTime.UtcNow;
                double elapsedSec = (now - _prevNetTime).TotalSeconds;
                if (_prevRxBytes >= 0 && elapsedSec > 0.2)
                {
                    snap.DownloadKbps = Math.Max(0, (rx - _prevRxBytes) / 1024.0 / elapsedSec);
                    snap.UploadKbps = Math.Max(0, (tx - _prevTxBytes) / 1024.0 / elapsedSec);
                }
                _prevRxBytes = rx;
                _prevTxBytes = tx;
                _prevNetTime = now;
            }
            catch { }

            // 4. Battery & AC Power
            NativeMethods.SYSTEM_POWER_STATUS sps;
            if (NativeMethods.GetSystemPowerStatus(out sps))
            {
                snap.HasBattery = (sps.BatteryFlag != 128 && sps.BatteryLifePercent <= 100);
                snap.IsOnBattery = (sps.ACLineStatus == 0);
                snap.BatteryPercent = sps.BatteryLifePercent <= 100 ? (int)sps.BatteryLifePercent : 100;
            }

            // 5. GPU Telemetry (every 4 seconds via nvidia-smi if present)
            if ((DateTime.UtcNow - _lastGpuPoll).TotalSeconds >= 4.0)
            {
                _lastGpuPoll = DateTime.UtcNow;
                PollNvidiaGpu();
            }
            snap.GpuSummary = _cachedGpuSummary;
            snap.GpuTempC = _cachedGpuTemp;
            snap.GpuLoadPercent = _cachedGpuLoad;

            // 6. Active Power Plan & Min CPU 100% check (every 6 seconds)
            if ((DateTime.UtcNow - _lastPowerPoll).TotalSeconds >= 6.0)
            {
                _lastPowerPoll = DateTime.UtcNow;
                PollActivePowerPlan();
            }
            snap.PowerPlanName = _cachedPowerPlan;
            snap.MinCpuLockedAt100 = _cachedMinCpu100;

            // Update histories
            PushHistory(CpuHistory, snap.CpuPercent);
            PushHistory(RamHistory, snap.RamLoadPercent);
            PushHistory(NetHistory, snap.DownloadKbps + snap.UploadKbps);

            return snap;
        }

        private static void PushHistory(List<double> list, double val)
        {
            if (list.Count >= 60) list.RemoveAt(0);
            list.Add(val);
        }

        private void PollNvidiaGpu()
        {
            try
            {
                string smi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
                if (!File.Exists(smi))
                {
                    smi = @"C:\Program Files\NVIDIA Corporation\NVSMI\nvidia-smi.exe";
                }
                if (!File.Exists(smi)) return;

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = smi;
                psi.Arguments = "--query-gpu=name,temperature.gpu,utilization.gpu,power.draw,memory.used,memory.total --format=csv,noheader,nounits";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;

                using (Process p = Process.Start(psi))
                {
                    string line = p.StandardOutput.ReadLine();
                    p.WaitForExit(1500);
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        string[] parts = line.Split(',');
                        if (parts.Length >= 6)
                        {
                            string name = parts[0].Trim().Replace("NVIDIA GeForce ", "");
                            int temp = 0;
                            int.TryParse(parts[1].Trim(), out temp);
                            int util = 0;
                            int.TryParse(parts[2].Trim(), out util);
                            string pwrRaw = parts[3].Trim();
                            string memUsed = parts[4].Trim();
                            string memTotal = parts[5].Trim();

                            _cachedGpuTemp = temp;
                            _cachedGpuLoad = util;

                            double watts;
                            if (double.TryParse(pwrRaw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out watts))
                            {
                                _cachedGpuSummary = string.Format("{0} · {1} °C · %{2} · {3:0.0} W · {4}/{5} MB",
                                    name, temp, util, watts, memUsed, memTotal);
                            }
                            else
                            {
                                _cachedGpuSummary = string.Format("{0} · {1} °C · %{2} · VRAM {3}/{4} MB",
                                    name, temp, util, memUsed, memTotal);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void PollActivePowerPlan()
        {
            try
            {
                string output = CommandRunner.RunCapture("powercfg.exe", "/getactivescheme", 1500);
                if (!string.IsNullOrWhiteSpace(output))
                {
                    int openP = output.IndexOf('(');
                    int closeP = output.LastIndexOf(')');
                    if (openP >= 0 && closeP > openP)
                    {
                        _cachedPowerPlan = output.Substring(openP + 1, closeP - openP - 1).Trim();
                    }
                }

                string q = CommandRunner.RunCapture("powercfg.exe", "/query SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN", 1500);
                if (!string.IsNullOrWhiteSpace(q))
                {
                    // Extract hex values; the last two 0xXXXXXXXX entries are Current AC and Current DC indexes
                    List<string> hexVals = new List<string>();
                    string[] tokens = q.Split(new char[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < tokens.Length; i++)
                    {
                        if (tokens[i].StartsWith("0x", StringComparison.OrdinalIgnoreCase) && tokens[i].Length == 10)
                        {
                            hexVals.Add(tokens[i]);
                        }
                    }
                    if (hexVals.Count >= 2)
                    {
                        string acHex = hexVals[hexVals.Count - 2];
                        _cachedMinCpu100 = string.Equals(acHex, "0x00000064", StringComparison.OrdinalIgnoreCase);
                    }
                    else
                    {
                        _cachedMinCpu100 = false;
                    }
                }
            }
            catch { }
        }
    }

    public class BatteryWearReport
    {
        public bool HasBattery { get; set; }
        public long DesignCapacityMwh { get; set; }
        public long FullChargeCapacityMwh { get; set; }
        public int HealthPercent { get; set; }
        public int WearPercent { get; set; }
        public string Summary { get; set; }
    }

    public static class SystemExtraTools
    {
        public static BatteryWearReport AnalyzeBatteryHealth()
        {
            BatteryWearReport rep = new BatteryWearReport();
            try
            {
                string xmlPath = Path.Combine(Path.GetTempPath(), "pulsewin11_battery.xml");
                if (File.Exists(xmlPath)) File.Delete(xmlPath);
                CommandRunner.RunCapture("powercfg.exe", "/batteryreport /xml /output \"" + xmlPath + "\"", 5000);
                if (File.Exists(xmlPath))
                {
                    string xml = File.ReadAllText(xmlPath);
                    long design = ExtractXmlLong(xml, "<DesignCapacity>", "</DesignCapacity>");
                    long full = ExtractXmlLong(xml, "<FullChargeCapacity>", "</FullChargeCapacity>");
                    try { File.Delete(xmlPath); } catch { }
                    if (design > 0 && full > 0)
                    {
                        rep.HasBattery = true;
                        rep.DesignCapacityMwh = design;
                        rep.FullChargeCapacityMwh = full;
                        int health = (int)Math.Round((full * 100.0) / design);
                        if (health > 100) health = 100;
                        rep.HealthPercent = health;
                        rep.WearPercent = Math.Max(0, 100 - health);
                        rep.Summary = string.Format(
                            Loc.T("Fabrika Kapasitesi: {0:N0} mWh  ·  Mevcut Tam Dolum: {1:N0} mWh  ·  Pil Sağlığı: %{2} (Aşınma: %{3})",
                                  "Design Capacity: {0:N0} mWh  ·  Current Full Charge: {1:N0} mWh  ·  Battery Health: {2}% (Wear: {3}%)"),
                            design, full, rep.HealthPercent, rep.WearPercent);
                        return rep;
                    }
                }
            }
            catch { }
            rep.HasBattery = false;
            rep.Summary = Loc.T("Batarya raporu bulunamadı (Masaüstü cihaz veya batarya takılı değil).",
                                "No battery hardware detected (Desktop PC or battery not present).");
            return rep;
        }

        private static long ExtractXmlLong(string xml, string openTag, string closeTag)
        {
            int idx = xml.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return 0;
            idx += openTag.Length;
            int end = xml.IndexOf(closeTag, idx, StringComparison.OrdinalIgnoreCase);
            if (end <= idx) return 0;
            long val = 0;
            long.TryParse(xml.Substring(idx, end - idx).Trim(), out val);
            return val;
        }

        public static string CheckGitHubUpdate(string currentTag)
        {
            try
            {
                System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://api.github.com/repos/huseyinyalciinn/pulsewin11/releases/latest");
                req.UserAgent = "PulseWin11-UpdateChecker";
                req.Timeout = 4500;
                using (System.Net.WebResponse resp = req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                {
                    string json = sr.ReadToEnd();
                    int tIdx = json.IndexOf("\"tag_name\"", StringComparison.OrdinalIgnoreCase);
                    if (tIdx >= 0)
                    {
                        int q1 = json.IndexOf('"', tIdx + 10);
                        int q2 = json.IndexOf('"', q1 + 1);
                        if (q1 > 0 && q2 > q1)
                        {
                            string latest = json.Substring(q1 + 1, q2 - q1 - 1);
                            if (!string.Equals(latest.TrimStart('v'), currentTag.TrimStart('v'), StringComparison.OrdinalIgnoreCase))
                            {
                                return Loc.T("🎉 Yeni sürüm mevcut: " + latest + " — İndirme sayfası açılıyor...",
                                             "🎉 New version available: " + latest + " — Opening release page...");
                            }
                            return Loc.T("✓ En güncel sürümdesiniz (" + latest + ").", "✓ You are running the latest version (" + latest + ").");
                        }
                    }
                }
            }
            catch
            {
                return Loc.T("Güncelleme sunucusuna şu an ulaşılamadı.", "Could not reach GitHub update server.");
            }
            return Loc.T("✓ Güncel sürüm.", "✓ Up to date.");
        }

        public static string ExportTechnicianCustomerReport(string shopName, string customerName, SystemHealthReport rep, HardwareSnapshot snap)
        {
            string safeShop = string.IsNullOrWhiteSpace(shopName) ? "PulseWin11 Teknik Servis" : shopName.Trim();
            string safeCust = string.IsNullOrWhiteSpace(customerName) ? "Sayın Müşterimiz" : customerName.Trim();
            string outPath = Path.Combine(StorageManager.BaseDir, "Teknik_Servis_Bakim_Karnesi_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + safeShop + " — Cihaz Bakım Raporu</title>");
            sb.AppendLine("<style>body{background:#f8fafc;color:#0f172a;font-family:'Segoe UI',sans-serif;padding:36px;max-width:880px;margin:auto;}");
            sb.AppendLine(".hdr{background:#0f172a;color:#fff;padding:24px 28px;border-radius:12px;display:flex;justify-content:space-between;align-items:center;}");
            sb.AppendLine(".box{background:#fff;border:1px solid #cbd5e1;border-radius:12px;padding:22px;margin-top:18px;box-shadow:0 4px 12px rgba(0,0,0,0.04);}");
            sb.AppendLine(".badge{font-size:32px;font-weight:800;color:#0284c7;}</style></head><body>");
            sb.AppendFormat("<div class='hdr'><div><h1 style='margin:0;font-size:22px;'>⚡ {0}</h1><p style='margin:4px 0 0;opacity:0.8;'>Resmi Bilgisayar Performans, Termal & Güvenlik Bakım Karnesi</p></div><div style='text-align:right;'><strong>Tarih:</strong> {1:dd.MM.yyyy HH:mm}<br><strong>Müşteri:</strong> {2}</div></div>",
                safeShop, DateTime.Now, safeCust);
            sb.AppendFormat("<div class='box'><div class='badge'>Teslim Sağlık Skoru: {0} / 100 ({1})</div><p><strong>Donanım:</strong> {2} · {3} · {4}</p>",
                rep.OverallScore, rep.Grade, snap.OsSummary, snap.CpuName, snap.GpuSummary);
            sb.AppendFormat("<p>Bellek Sağlığı: <b>{0}/100</b> | Termal & Soğutma: <b>{1}/100</b> | Disk Sağlığı: <b>{2}/100</b> | Güvenlik: <b>{3}/100</b> | Hızlandırma: <b>{4}/100</b></p></div>",
                rep.MemoryScore, rep.ThermalPowerScore, rep.DiskScore, rep.SecurityScore, rep.StartupTweakScore);
            sb.AppendFormat("<div class='box'><h3>Uygulanan Bakım Özeti</h3><ul><li>Ön plan korumalı RAM & önbellek optimizasyonu tamamlandı (Toplam kazanılan: {0}).</li><li>Geçici sistem/tarayıcı önbellek temizliği yapıldı (Toplam temizlenen: {1}).</li><li>C-State işlemci termal soğutma ve dijital imza güvenlik denetimi doğrulandı.</li></ul><p style='color:#64748b;font-size:12px;margin-top:18px;'>Powered by PulseWin11 Technician Suite — github.com/huseyinyalciinn/pulsewin11</p></div></body></html>",
                Loc.FormatBytes(StorageManager.Config.TotalRamFreedBytes), Loc.FormatBytes(StorageManager.Config.TotalDiskFreedBytes));
            File.WriteAllText(outPath, sb.ToString(), System.Text.Encoding.UTF8);
            return outPath;
        }
    }

    public static class CommandRunner
    {
        public static string RunCapture(string fileName, string arguments, int timeoutMs)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = fileName;
                psi.Arguments = arguments;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process p = Process.Start(psi))
                {
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit(timeoutMs);
                    return string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;
                }
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }
    }
}
