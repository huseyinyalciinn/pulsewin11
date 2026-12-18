using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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

        private readonly object _telemetryLock = new object();
        private DateTime _lastGpuPoll = DateTime.MinValue;
        private DateTime _lastPowerPoll = DateTime.MinValue;
        private int _gpuPollInFlight = 0;
        private int _powerPollInFlight = 0;

        private string _cachedCpuName = "CPU";
        private int _cachedBaseMhz = 0;
        private string _cachedOsSummary = "Windows 11";
        private string _cachedFallbackGpu = "GPU";
        private bool _hasNvidiaGpu = false;
        private string _nvidiaSmiPath = "";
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
                            for (int gi = 0; gi < gpus.Count; gi++)
                            {
                                if (gpus[gi].IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    _hasNvidiaGpu = true;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            if (_hasNvidiaGpu)
            {
                try
                {
                    string smi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
                    if (!File.Exists(smi))
                    {
                        smi = @"C:\Program Files\NVIDIA Corporation\NVSMI\nvidia-smi.exe";
                    }
                    if (File.Exists(smi)) _nvidiaSmiPath = smi;
                }
                catch { }
            }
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

            // 5 & 6. Read cached GPU & Active Power Plan without blocking UI thread
            lock (_telemetryLock)
            {
                snap.GpuSummary = _cachedGpuSummary;
                snap.GpuTempC = _cachedGpuTemp;
                snap.GpuLoadPercent = _cachedGpuLoad;
                snap.PowerPlanName = _cachedPowerPlan;
                snap.MinCpuLockedAt100 = _cachedMinCpu100;
            }

            // Update histories
            PushHistory(CpuHistory, snap.CpuPercent);
            PushHistory(RamHistory, snap.RamLoadPercent);
            PushHistory(NetHistory, snap.DownloadKbps + snap.UploadKbps);

            return snap;
        }

        public void ApplyCachedSlowTelemetry(HardwareSnapshot snap)
        {
            if (snap == null) return;
            lock (_telemetryLock)
            {
                snap.GpuSummary = _cachedGpuSummary;
                snap.GpuTempC = _cachedGpuTemp;
                snap.GpuLoadPercent = _cachedGpuLoad;
                snap.PowerPlanName = _cachedPowerPlan;
                snap.MinCpuLockedAt100 = _cachedMinCpu100;
            }
        }

        // Used by CLI --self-audit or background callers that want initial GPU/power telemetry immediately.
        public void RefreshSlowTelemetrySync()
        {
            if (_hasNvidiaGpu && !string.IsNullOrEmpty(_nvidiaSmiPath))
            {
                _lastGpuPoll = DateTime.UtcNow;
                PollNvidiaGpu();
            }
            _lastPowerPoll = DateTime.UtcNow;
            PollActivePowerPlan();
        }

        // Runs nvidia-smi and powercfg on background Tasks and notifies caller when updated.
        public void TriggerBackgroundPollIfDue(Action onTelemetryUpdated)
        {
            DateTime now = DateTime.UtcNow;

            if (_hasNvidiaGpu && !string.IsNullOrEmpty(_nvidiaSmiPath) && (now - _lastGpuPoll).TotalSeconds >= 4.0)
            {
                if (Interlocked.CompareExchange(ref _gpuPollInFlight, 1, 0) == 0)
                {
                    _lastGpuPoll = now;
                    Task.Run(delegate
                    {
                        try
                        {
                            PollNvidiaGpu();
                            if (onTelemetryUpdated != null) onTelemetryUpdated();
                        }
                        finally
                        {
                            Interlocked.Exchange(ref _gpuPollInFlight, 0);
                        }
                    });
                }
            }

            if ((now - _lastPowerPoll).TotalSeconds >= 6.0)
            {
                if (Interlocked.CompareExchange(ref _powerPollInFlight, 1, 0) == 0)
                {
                    _lastPowerPoll = now;
                    Task.Run(delegate
                    {
                        try
                        {
                            PollActivePowerPlan();
                            if (onTelemetryUpdated != null) onTelemetryUpdated();
                        }
                        finally
                        {
                            Interlocked.Exchange(ref _powerPollInFlight, 0);
                        }
                    });
                }
            }
        }

        private static void PushHistory(List<double> list, double val)
        {
            if (list.Count >= 60) list.RemoveAt(0);
            list.Add(val);
        }

        private static string RunProcessWithTimeout(string exePath, string arguments, int timeoutMs)
        {
            try
            {
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return "";
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.Arguments = arguments;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                StringBuilder stdout = new StringBuilder();
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) { lock (stdout) { stdout.AppendLine(e.Data); } }
                    };
                    p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return "";
                    }
                    p.WaitForExit();
                    lock (stdout) { return stdout.ToString(); }
                }
            }
            catch
            {
                return "";
            }
        }

        private void PollNvidiaGpu()
        {
            try
            {
                if (!_hasNvidiaGpu || string.IsNullOrEmpty(_nvidiaSmiPath) || !File.Exists(_nvidiaSmiPath)) return;

                string output = RunProcessWithTimeout(
                    _nvidiaSmiPath,
                    "--query-gpu=name,temperature.gpu,utilization.gpu,power.draw,memory.used,memory.total --format=csv,noheader,nounits",
                    2500);
                if (string.IsNullOrWhiteSpace(output)) return;

                string line = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];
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

                        double watts;
                        string summary;
                        if (double.TryParse(pwrRaw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out watts))
                        {
                            summary = string.Format("{0} · {1} °C · %{2} · {3:0.0} W · {4}/{5} MB",
                                name, temp, util, watts, memUsed, memTotal);
                        }
                        else
                        {
                            summary = string.Format("{0} · {1} °C · %{2} · VRAM {3}/{4} MB",
                                name, temp, util, memUsed, memTotal);
                        }

                        lock (_telemetryLock)
                        {
                            _cachedGpuTemp = temp;
                            _cachedGpuLoad = util;
                            _cachedGpuSummary = summary;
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
                string powercfg = CommandRunner.ResolveToolPath("powercfg.exe");
                string output = RunProcessWithTimeout(powercfg, "/getactivescheme", 2500);
                string newPlan = null;
                if (!string.IsNullOrWhiteSpace(output))
                {
                    int openP = output.IndexOf('(');
                    int closeP = output.LastIndexOf(')');
                    if (openP >= 0 && closeP > openP)
                    {
                        newPlan = output.Substring(openP + 1, closeP - openP - 1).Trim();
                    }
                }

                string q = RunProcessWithTimeout(powercfg, "/query SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN", 2500);
                bool? newMin100 = null;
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
                        newMin100 = string.Equals(acHex, "0x00000064", StringComparison.OrdinalIgnoreCase);
                    }
                    else
                    {
                        newMin100 = false;
                    }
                }

                lock (_telemetryLock)
                {
                    if (!string.IsNullOrEmpty(newPlan)) _cachedPowerPlan = newPlan;
                    if (newMin100.HasValue) _cachedMinCpu100 = newMin100.Value;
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

        // The version comes from AssemblyInfo.cs and nowhere else, so the window title,
        // the update check and the self-test can no longer drift apart.
        public static string AppVersionTag
        {
            get
            {
                Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                return "v" + v.Major + "." + v.Minor + "." + v.Build;
            }
        }

        public static string AppVersionShort
        {
            get
            {
                Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                return "v" + v.Major + "." + v.Minor;
            }
        }

        // Asks Windows for a restore point and reports what actually happened. Windows
        // skips the request without an error when a point was created in the last 24 hours,
        // and refuses it when System Protection is switched off, so success is judged by
        // whether a new restore point shows up afterwards.
        public static bool CreateRestorePoint(out string message)
        {
            string output;
            int exitCode = CommandRunner.Run("powershell.exe",
                "-NoProfile -Command \"$b = (Get-ComputerRestorePoint -ErrorAction SilentlyContinue | Select-Object -Last 1).SequenceNumber; " +
                "Checkpoint-Computer -Description 'PulseWin11_Backup' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop -WarningAction SilentlyContinue -WarningVariable w; " +
                "$a = (Get-ComputerRestorePoint -ErrorAction SilentlyContinue | Select-Object -Last 1).SequenceNumber; " +
                "if ($a -and ($a -ne $b)) { exit 0 } elseif ($w) { exit 3 } else { exit 2 }\"",
                180000, out output);

            if (exitCode == 0)
            {
                message = Loc.T("✓ Sistem geri yükleme noktası oluşturuldu.", "✓ System Restore Point created.");
                return true;
            }
            if (exitCode == 3)
            {
                message = Loc.T("Windows yeni nokta oluşturmadı: son 24 saat içinde zaten bir geri yükleme noktası var.",
                                "Windows did not create a new point: a restore point already exists from the last 24 hours.");
                return false;
            }
            message = Loc.T("Geri yükleme noktası oluşturulamadı. Sistem Koruması kapalı olabilir (Denetim Masası > Sistem > Sistem Koruması).",
                            "Restore point could not be created. System Protection may be turned off (Control Panel > System > System Protection).");
            return false;
        }

        // True only when `latest` is a higher version than `current`. Tags look like
        // "v2.4.0" or "v2.4.0-rc.1"; a suffix after '-' is ignored. The old check
        // treated any difference as "new version", including an older latest release.
        public static bool IsNewerVersion(string latest, string current)
        {
            Version l;
            Version c;
            if (!TryParseTag(latest, out l) || !TryParseTag(current, out c)) return false;
            return l > c;
        }

        private static bool TryParseTag(string tag, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(tag)) return false;
            string t = tag.Trim().TrimStart('v', 'V');
            int dash = t.IndexOf('-');
            if (dash >= 0) t = t.Substring(0, dash);
            return Version.TryParse(t, out version);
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
                            if (IsNewerVersion(latest, currentTag))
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
            string rawShop = string.IsNullOrWhiteSpace(shopName) ? "PulseWin11 Teknik Servis" : shopName.Trim();
            string rawCust = string.IsNullOrWhiteSpace(customerName) ? "Sayın Müşterimiz" : customerName.Trim();
            string safeShop = SecurityElement.Escape(rawShop);
            string safeCust = SecurityElement.Escape(rawCust);
            string safeGrade = SecurityElement.Escape(rep != null && rep.Grade != null ? rep.Grade : "");
            string safeOs = SecurityElement.Escape(snap != null && snap.OsSummary != null ? snap.OsSummary : "");
            string safeCpu = SecurityElement.Escape(snap != null && snap.CpuName != null ? snap.CpuName : "");
            string safeGpu = SecurityElement.Escape(snap != null && snap.GpuSummary != null ? snap.GpuSummary : "");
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
                rep.OverallScore, safeGrade, safeOs, safeCpu, safeGpu);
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
        // A tool that has not finished after this long is treated as hung and terminated,
        // whatever shorter value the caller asked for. The old implementation never
        // enforced its timeouts, so callers' values were tuned for a check that did not exist.
        private const int MinTimeoutMs = 10000;

        // Turns a bare tool name ("sc.exe") into its full path under the Windows system
        // folders. Starting a tool by name alone lets Windows pick up a same-named file
        // from this program's own folder or the current directory first, which matters
        // because the portable exe usually runs from Downloads, often elevated.
        // Anything that already carries a path or a scheme is returned unchanged.
        public static string ResolveToolPath(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return fileName;
            if (fileName.IndexOf('\\') >= 0 || fileName.IndexOf('/') >= 0 || fileName.IndexOf(':') >= 0) return fileName;

            string sys = Environment.SystemDirectory;
            if (string.Equals(fileName, "powershell.exe", StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(sys, @"WindowsPowerShell\v1.0\powershell.exe");
            }

            string inSystem = Path.Combine(sys, fileName);
            if (File.Exists(inSystem)) return inSystem;

            string inWindows = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), fileName);
            if (File.Exists(inWindows)) return inWindows;

            return inSystem;
        }

        // Runs a tool hidden and returns its exit code, or -1 when it could not be started
        // or had to be terminated after the timeout. `output` receives stdout, or stderr
        // when stdout is empty; on failure it carries the reason.
        public static int Run(string fileName, string arguments, int timeoutMs, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = ResolveToolPath(fileName);
                psi.Arguments = arguments;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                // Both streams are read as they arrive. Reading one to the end before the
                // other can deadlock once the unread pipe's buffer fills up.
                StringBuilder stdout = new StringBuilder();
                StringBuilder stderr = new StringBuilder();

                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) { lock (stdout) { stdout.AppendLine(e.Data); } }
                    };
                    p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) { lock (stderr) { stderr.AppendLine(e.Data); } }
                    };

                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();

                    if (!p.WaitForExit(Math.Max(timeoutMs, MinTimeoutMs)))
                    {
                        try { p.Kill(); } catch { }
                        output = Loc.T("Komut zaman aşımına uğradı: ", "Command timed out: ") + Path.GetFileName(psi.FileName);
                        AppLog.Write("Timed out and terminated: " + psi.FileName + " " + arguments);
                        return -1;
                    }
                    p.WaitForExit(); // lets the asynchronous readers drain

                    string so;
                    string se;
                    lock (stdout) { so = stdout.ToString(); }
                    lock (stderr) { se = stderr.ToString(); }
                    output = string.IsNullOrWhiteSpace(so) ? se : so;
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                AppLog.Write("Could not run " + fileName + ": " + ex.Message);
                return -1;
            }
        }

        public static string RunCapture(string fileName, string arguments, int timeoutMs)
        {
            string output;
            Run(fileName, arguments, timeoutMs, out output);
            return output;
        }
    }
}
