using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using Microsoft.Win32;

namespace PulseWin11
{
    public class RiskFindingItem
    {
        public string Severity { get; set; } // "Yüksek" / "İncele" / "Bilgi"
        public string Category { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public string FilePath { get; set; }
        public string Sha256Short { get; set; }
        public bool CanQuarantine { get; set; }
    }

    public class DnsPresetItem
    {
        public string Name { get; set; }
        public string PrimaryIp { get; set; }
        public string SecondaryIp { get; set; }
        public string DescTr { get; set; }
        public string DescEn { get; set; }
        public long AvgPingMs { get; set; }
        public string PingBadge { get; set; }
    }

    public class InstalledProgramItem
    {
        public string Name { get; set; }
        public string Publisher { get; set; }
        public string Version { get; set; }
        public string SizeText { get; set; }
        public long SizeKb { get; set; }
        public string InstallDate { get; set; }
        public string UninstallString { get; set; }
    }

    public static class SecurityAndRepairEngine
    {
        public static List<RiskFindingItem> RunSystemRiskScan()
        {
            List<RiskFindingItem> findings = new List<RiskFindingItem>();
            HashSet<string> trusted = new HashSet<string>(StorageManager.Config.TrustedPaths, StringComparer.OrdinalIgnoreCase);

            // 1. Read-only Antivirus health check via Windows Security Center (supports 3rd-party AVs)
            try
            {
                int wscHealth;
                if (NativeMethods.TryGetAntivirusHealth(out wscHealth))
                {
                    if (wscHealth == NativeMethods.WSC_SECURITY_PROVIDER_HEALTH_GOOD)
                    {
                        // Defender or a 3rd-party AV (Kaspersky, ESET, Bitdefender, etc.) is active and healthy.
                    }
                    else if (wscHealth == NativeMethods.WSC_SECURITY_PROVIDER_HEALTH_POOR ||
                             wscHealth == NativeMethods.WSC_SECURITY_PROVIDER_HEALTH_SNOOZE)
                    {
                        findings.Add(new RiskFindingItem
                        {
                            Severity = Loc.T("Yüksek", "High"),
                            Category = Loc.T("Antivirüs (WSC)", "Antivirus (WSC)"),
                            Title = wscHealth == NativeMethods.WSC_SECURITY_PROVIDER_HEALTH_SNOOZE
                                ? Loc.T("Gerçek Zamanlı Antivirüs Koruması Ertelenmiş (Snoozed)!", "Real-Time Antivirus Protection Snoozed!")
                                : Loc.T("Aktif Antivirüs Koruması Kapalı veya Riskli!", "Active Antivirus Protection Disabled or At Risk!"),
                            Detail = Loc.T("Windows Güvenlik Merkezi (WSC) sağlıklı bir gerçek zamanlı antivirüs koruması bildirmiyor.",
                                           "Windows Security Center (WSC) reports no healthy real-time antivirus protection."),
                            FilePath = "",
                            Sha256Short = "-",
                            CanQuarantine = false
                        });
                    }
                    else
                    {
                        CheckDefenderRealtimeFallback(findings);
                    }
                }
                else
                {
                    CheckDefenderRealtimeFallback(findings);
                }
            }
            catch { }

            // 2. Running Unsigned / Suspicious Path Processes
            Dictionary<int, ProcessNetSummary> netMap = NativeMethods.GetProcessNetworkMap();
            Process[] procs = Process.GetProcesses();
            HashSet<string> seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < procs.Length; i++)
            {
                Process p = procs[i];
                try
                {
                    if (p.Id <= 4) continue;
                    string path = "";
                    try { path = p.MainModule.FileName; } catch { continue; }
                    if (string.IsNullOrEmpty(path) || seenPaths.Contains(path) || trusted.Contains(path)) continue;
                    seenPaths.Add(path);

                    SignatureInfo sig = SignatureVerifier.VerifyFile(path);
                    bool hasNet = netMap.ContainsKey(p.Id);

                    if (sig.Status == TrustStatus.Unsigned || sig.Status == TrustStatus.SignedUntrusted || sig.IsSuspiciousLocation)
                    {
                        bool highRisk = (sig.IsSuspiciousLocation && sig.Status == TrustStatus.Unsigned) || (hasNet && sig.Status == TrustStatus.Unsigned);
                        findings.Add(new RiskFindingItem
                        {
                            Severity = highRisk ? Loc.T("Yüksek", "High") : Loc.T("İncele", "Review"),
                            Category = Loc.T("Çalışan Süreç", "Running Process"),
                            Title = p.ProcessName + (hasNet ? Loc.T(" (İnternete Bağlı & İmzasız)", " (Network Active & Unsigned)") : Loc.T(" (İmzasız Süreç)", " (Unsigned Process)")),
                            Detail = path,
                            FilePath = path,
                            Sha256Short = SignatureVerifier.ComputeSha256Short(path),
                            CanQuarantine = true
                        });
                    }
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }

            // 3. Image File Execution Options (IFEO) Debugger Hijacks
            try
            {
                using (RegistryKey ifeo = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options", false))
                {
                    if (ifeo != null)
                    {
                        string[] subs = ifeo.GetSubKeyNames();
                        for (int i = 0; i < subs.Length; i++)
                        {
                            using (RegistryKey sk = ifeo.OpenSubKey(subs[i], false))
                            {
                                if (sk == null) continue;
                                string dbg = Convert.ToString(sk.GetValue("Debugger", ""));
                                if (!string.IsNullOrWhiteSpace(dbg))
                                {
                                    findings.Add(new RiskFindingItem
                                    {
                                        Severity = Loc.T("İncele", "Review"),
                                        Category = "IFEO Debugger",
                                        Title = subs[i] + " -> " + dbg,
                                        Detail = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\" + subs[i],
                                        FilePath = SignatureVerifier.ExtractExecutablePath(dbg),
                                        Sha256Short = "-",
                                        CanQuarantine = false
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            // 4. Hosts File Inspection
            try
            {
                string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (File.Exists(hostsPath))
                {
                    string[] lines = File.ReadAllLines(hostsPath);
                    int customBlocks = 0;
                    int customRedirects = 0;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string ln = lines[i].Trim();
                        if (ln.Length == 0 || ln.StartsWith("#")) continue;
                        if (ln.StartsWith("127.0.0.1") || ln.StartsWith("0.0.0.0") || ln.StartsWith("::1"))
                        {
                            if (ln.IndexOf("localhost", StringComparison.OrdinalIgnoreCase) < 0)
                                customBlocks++;
                        }
                        else
                        {
                            customRedirects++;
                        }
                    }

                    if (customRedirects > 0)
                    {
                        findings.Add(new RiskFindingItem
                        {
                            Severity = Loc.T("Yüksek", "High"),
                            Category = "Hosts Dosyası",
                            Title = string.Format(Loc.T("Hosts dosyasında {0} adet özel IP yönlendirmesi bulundu!", "{0} custom IP redirects found in hosts file!"), customRedirects),
                            Detail = hostsPath,
                            FilePath = hostsPath,
                            Sha256Short = "-",
                            CanQuarantine = false
                        });
                    }
                    else if (customBlocks > 0)
                    {
                        findings.Add(new RiskFindingItem
                        {
                            Severity = Loc.T("Bilgi", "Info"),
                            Category = "Hosts Dosyası",
                            Title = string.Format(Loc.T("Hosts dosyasında {0} adet alan adı engellemesi (0.0.0.0) mevcut", "{0} domain block entries (0.0.0.0) in hosts file"), customBlocks),
                            Detail = hostsPath,
                            FilePath = hostsPath,
                            Sha256Short = "-",
                            CanQuarantine = false
                        });
                    }
                }
            }
            catch { }

            return findings;
        }

        private static void CheckDefenderRealtimeFallback(List<RiskFindingItem> findings)
        {
            try
            {
                using (RegistryKey defKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Defender\Real-Time Protection", false))
                {
                    if (defKey != null)
                    {
                        object dis = defKey.GetValue("DisableRealtimeMonitoring", 0);
                        if (Convert.ToInt32(dis) == 1)
                        {
                            findings.Add(new RiskFindingItem
                            {
                                Severity = Loc.T("Yüksek", "High"),
                                Category = "Microsoft Defender",
                                Title = Loc.T("Gerçek Zamanlı Antivirüs Koruması Kapalı!", "Real-Time Antivirus Protection Disabled!"),
                                Detail = Loc.T("Başka bir güvenlik yazılımı kullanmıyorsanız Windows Güvenliği'nden hemen etkinleştirin.",
                                               "Enable Real-Time Protection in Windows Security unless using another AV."),
                                FilePath = "",
                                Sha256Short = "-",
                                CanQuarantine = false
                            });
                        }
                    }
                }
            }
            catch { }
        }

        public static bool QuarantineFile(RiskFindingItem item, out string msg)
        {
            msg = "";
            if (string.IsNullOrEmpty(item.FilePath) || !File.Exists(item.FilePath))
            {
                msg = Loc.T("Karantinaya alınacak dosya bulunamadı.", "Target file does not exist.");
                return false;
            }

            try
            {
                // Terminate only the processes that run from this exact file. Matching on the
                // name alone would also kill unrelated programs that share the file name.
                string fullTarget = Path.GetFullPath(item.FilePath);
                Process[] procs = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(fullTarget));
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        string procPath = null;
                        try { procPath = procs[i].MainModule.FileName; } catch { }
                        if (procPath != null && string.Equals(Path.GetFullPath(procPath), fullTarget, StringComparison.OrdinalIgnoreCase))
                        {
                            procs[i].Kill();
                            procs[i].WaitForExit(3000);
                        }
                    }
                    catch { }
                    finally { try { procs[i].Dispose(); } catch { } }
                }

                string qId = Guid.NewGuid().ToString("N").Substring(0, 10);
                string qFile = qId + "_" + Path.GetFileName(item.FilePath) + ".quarantine";
                string dst = Path.Combine(StorageManager.QuarantineDir, qFile);

                File.Move(item.FilePath, dst);

                List<QuarantineEntry> list = StorageManager.LoadQuarantineList();
                list.Add(new QuarantineEntry
                {
                    Id = qId,
                    OriginalPath = item.FilePath,
                    QuarantinedFileName = qFile,
                    QuarantinedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Reason = item.Title,
                    Sha256Short = item.Sha256Short
                });
                StorageManager.SaveQuarantineList(list);
                msg = Loc.T("Dosya güvenle karantinaya taşındı (istediğiniz zaman geri yükleyebilirsiniz).",
                            "File safely moved to quarantine (restorable anytime).");
                return true;
            }
            catch (Exception ex)
            {
                msg = ex.Message;
                return false;
            }
        }

        // The newest quarantine entry, or null when the quarantine is empty. The UI shows
        // its OriginalPath to the user before anything is moved back.
        public static QuarantineEntry PeekLastQuarantined()
        {
            List<QuarantineEntry> list = StorageManager.LoadQuarantineList();
            return list.Count == 0 ? null : list[list.Count - 1];
        }

        public static bool RestoreLastQuarantined(out string msg)
        {
            List<QuarantineEntry> list = StorageManager.LoadQuarantineList();
            if (list.Count == 0)
            {
                msg = Loc.T("Karantinada dosya bulunmuyor.", "Quarantine is empty.");
                return false;
            }

            QuarantineEntry last = list[list.Count - 1];
            try
            {
                // The manifest lives in a folder any process of this user can write to, so
                // its fields are checked before a file is moved with this program's rights.
                string qName = last.QuarantinedFileName;
                string original = last.OriginalPath;
                bool nameOk = !string.IsNullOrEmpty(qName)
                    && string.Equals(qName, Path.GetFileName(qName), StringComparison.Ordinal)
                    && qName.EndsWith(".quarantine", StringComparison.OrdinalIgnoreCase);
                bool pathOk = !string.IsNullOrEmpty(original) && Path.IsPathRooted(original);
                if (nameOk && pathOk)
                {
                    original = Path.GetFullPath(original);
                    string expected = last.Id + "_" + Path.GetFileName(original) + ".quarantine";
                    nameOk = string.Equals(expected, qName, StringComparison.OrdinalIgnoreCase);
                }
                if (!nameOk || !pathOk)
                {
                    msg = Loc.T("Karantina kaydı geçersiz; dosya geri yüklenmedi.", "Quarantine record is invalid; nothing was restored.");
                    return false;
                }

                string src = Path.Combine(StorageManager.QuarantineDir, qName);
                if (!File.Exists(src))
                {
                    list.RemoveAt(list.Count - 1);
                    StorageManager.SaveQuarantineList(list);
                    msg = Loc.T("Karantinadaki dosya bulunamadı; kayıt listeden çıkarıldı: ", "Quarantined file is missing; its record was removed: ") + original;
                    return false;
                }
                if (File.Exists(original) || Directory.Exists(original))
                {
                    msg = Loc.T("Hedefte aynı adda bir dosya var; üzerine yazılmadı: ", "A file with that name already exists; it was not overwritten: ") + original;
                    return false;
                }

                string dir = Path.GetDirectoryName(original);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.Move(src, original);

                list.RemoveAt(list.Count - 1);
                StorageManager.SaveQuarantineList(list);
                msg = Loc.T("Geri yüklendi: ", "Restored: ") + original;
                return true;
            }
            catch (Exception ex)
            {
                msg = ex.Message;
                return false;
            }
        }

        public static string ScanWithDefender(string targetFilePath)
        {
            string mpCmd = @"C:\Program Files\Windows Defender\MpCmdRun.exe";
            if (!File.Exists(mpCmd))
            {
                return Loc.T("Windows Defender komut aracı (MpCmdRun.exe) bulunamadı.", "Windows Defender CLI (MpCmdRun.exe) not found.");
            }
            string args = string.IsNullOrEmpty(targetFilePath)
                ? "-Scan -ScanType 1"
                : "-Scan -ScanType 3 -File \"" + targetFilePath + "\"";
            return CommandRunner.RunCapture(mpCmd, args, 1800000);
        }

        // === LIVE DNS BENCHMARK & SWITCHER ===
        public static List<DnsPresetItem> GetDnsPresets()
        {
            return new List<DnsPresetItem>
            {
                new DnsPresetItem { Name = "Otomatik (ISS / DHCP)", PrimaryIp = "", SecondaryIp = "", DescTr = "Modem / İnternet sağlayıcı varsayılan DNS ayarı", DescEn = "Router / ISP default automatic DNS", AvgPingMs = 9999, PingBadge = "-" },
                new DnsPresetItem { Name = "Cloudflare (1.1.1.1)", PrimaryIp = "1.1.1.1", SecondaryIp = "1.0.0.1", DescTr = "Çok düşük gecikme ve gizlilik odaklı hızlı DNS", DescEn = "Ultra-fast privacy-first DNS", AvgPingMs = 9999, PingBadge = "-" },
                new DnsPresetItem { Name = "Cloudflare Zararlı Engelleme (1.1.1.2)", PrimaryIp = "1.1.1.2", SecondaryIp = "1.0.0.2", DescTr = "Oltalama ve zararlı yazılım sitelerini DNS katmanında engeller", DescEn = "Blocks malware & phishing domains automatically", AvgPingMs = 9999, PingBadge = "-" },
                new DnsPresetItem { Name = "Google Public DNS (8.8.8.8)", PrimaryIp = "8.8.8.8", SecondaryIp = "8.8.4.4", DescTr = "Yüksek kararlılık ve küresel önbellek", DescEn = "High reliability global resolver", AvgPingMs = 9999, PingBadge = "-" },
                new DnsPresetItem { Name = "Quad9 Güvenlik (9.9.9.9)", PrimaryIp = "9.9.9.9", SecondaryIp = "149.112.112.112", DescTr = "İsviçre merkezli tehdit istihbaratlı güvenli DNS", DescEn = "Swiss threat-blocking security DNS", AvgPingMs = 9999, PingBadge = "-" },
                new DnsPresetItem { Name = "AdGuard DNS (Reklam Engelleme)", PrimaryIp = "94.140.14.14", SecondaryIp = "94.140.15.15", DescTr = "Reklam, izleyici ve telemetri alan adlarını engeller", DescEn = "Blocks ads, trackers, and telemetry domains", AvgPingMs = 9999, PingBadge = "-" },
                new DnsPresetItem { Name = "OpenDNS (Cisco)", PrimaryIp = "208.67.222.222", SecondaryIp = "208.67.220.220", DescTr = "Klasik kurumsal DNS çözümü", DescEn = "Classic enterprise DNS", AvgPingMs = 9999, PingBadge = "-" }
            };
        }

        public static void BenchmarkDnsPresets(List<DnsPresetItem> presets)
        {
            long bestMs = long.MaxValue;
            DnsPresetItem bestItem = null;

            foreach (DnsPresetItem item in presets)
            {
                if (string.IsNullOrEmpty(item.PrimaryIp))
                {
                    item.PingBadge = Loc.T("Varsayılan", "Default");
                    continue;
                }

                long sum = 0;
                int ok = 0;
                try
                {
                    using (Ping ping = new Ping())
                    {
                        for (int t = 0; t < 2; t++)
                        {
                            PingReply r = ping.Send(item.PrimaryIp, 900);
                            if (r != null && r.Status == IPStatus.Success)
                            {
                                sum += Math.Max(1, r.RoundtripTime);
                                ok++;
                            }
                        }
                    }
                }
                catch { }

                if (ok > 0)
                {
                    item.AvgPingMs = sum / ok;
                    item.PingBadge = item.AvgPingMs + " ms";
                    if (item.AvgPingMs < bestMs)
                    {
                        bestMs = item.AvgPingMs;
                        bestItem = item;
                    }
                }
                else
                {
                    item.AvgPingMs = 9999;
                    item.PingBadge = Loc.T("Yanıt yok", "Timeout");
                }
            }

            if (bestItem != null)
            {
                bestItem.PingBadge = bestItem.AvgPingMs + " ms ★ " + Loc.T("EN HIZLI", "FASTEST");
            }
        }

        public static bool ApplyDnsToActiveAdapters(DnsPresetItem preset, out string msg)
        {
            if (!ElevationHelper.IsAdministrator())
            {
                msg = Loc.T("DNS değiştirmek için Yönetici yetkisi gerekir.", "Administrator privileges required to set DNS.");
                return false;
            }

            int updated = 0;
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
                        nic.NetworkInterfaceType != NetworkInterfaceType.Ethernet) continue;

                    string name = nic.Name;
                    if (string.IsNullOrEmpty(preset.PrimaryIp))
                    {
                        CommandRunner.RunCapture("netsh.exe", "interface ip set dns name=\"" + name + "\" source=dhcp", 3000);
                    }
                    else
                    {
                        CommandRunner.RunCapture("netsh.exe", "interface ip set dns name=\"" + name + "\" static " + preset.PrimaryIp, 3000);
                        if (!string.IsNullOrEmpty(preset.SecondaryIp))
                        {
                            CommandRunner.RunCapture("netsh.exe", "interface ip add dns name=\"" + name + "\" " + preset.SecondaryIp + " index=2", 3000);
                        }
                    }
                    updated++;
                }
                CommandRunner.RunCapture("ipconfig.exe", "/flushdns", 2000);
                msg = string.Format(Loc.T("{0} aktif ağ bağdaştırıcısına '{1}' uygulandı ve DNS önbelleği temizlendi.",
                                          "Applied '{1}' to {0} active network adapter(s) and flushed DNS cache."), updated, preset.Name);
                return updated > 0;
            }
            catch (Exception ex)
            {
                msg = ex.Message;
                return false;
            }
        }

        // === INSTALLED PROGRAMS READER ===
        public static List<InstalledProgramItem> GetInstalledPrograms(string search)
        {
            Dictionary<string, InstalledProgramItem> map = new Dictionary<string, InstalledProgramItem>(StringComparer.OrdinalIgnoreCase);
            ReadUninstallKey(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", map);
            ReadUninstallKey(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", map);
            ReadUninstallKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall", map);

            List<InstalledProgramItem> list = new List<InstalledProgramItem>();
            string q = string.IsNullOrWhiteSpace(search) ? "" : search.Trim().ToLowerInvariant();
            foreach (InstalledProgramItem item in map.Values)
            {
                if (q.Length > 0)
                {
                    bool m = item.Name.ToLowerInvariant().Contains(q) ||
                             (item.Publisher != null && item.Publisher.ToLowerInvariant().Contains(q));
                    if (!m) continue;
                }
                list.Add(item);
            }

            list.Sort(delegate(InstalledProgramItem a, InstalledProgramItem b)
            {
                int sz = b.SizeKb.CompareTo(a.SizeKb);
                return sz != 0 ? sz : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        private static void ReadUninstallKey(RegistryKey root, string path, Dictionary<string, InstalledProgramItem> map)
        {
            try
            {
                using (RegistryKey rk = root.OpenSubKey(path, false))
                {
                    if (rk == null) return;
                    string[] subs = rk.GetSubKeyNames();
                    for (int i = 0; i < subs.Length; i++)
                    {
                        using (RegistryKey sk = rk.OpenSubKey(subs[i], false))
                        {
                            if (sk == null) continue;
                            string dispName = Convert.ToString(sk.GetValue("DisplayName", "")).Trim();
                            if (string.IsNullOrEmpty(dispName)) continue;
                            int sysComp = Convert.ToInt32(sk.GetValue("SystemComponent", 0));
                            if (sysComp == 1) continue;

                            if (map.ContainsKey(dispName)) continue;
                            long sizeKb = 0;
                            object estSize = sk.GetValue("EstimatedSize");
                            if (estSize != null) long.TryParse(estSize.ToString(), out sizeKb);

                            map[dispName] = new InstalledProgramItem
                            {
                                Name = dispName,
                                Publisher = Convert.ToString(sk.GetValue("Publisher", "-")),
                                Version = Convert.ToString(sk.GetValue("DisplayVersion", "-")),
                                SizeKb = sizeKb,
                                SizeText = sizeKb > 0 ? Loc.FormatBytes(sizeKb * 1024L) : "-",
                                InstallDate = Convert.ToString(sk.GetValue("InstallDate", "-")),
                                UninstallString = Convert.ToString(sk.GetValue("UninstallString", ""))
                            };
                        }
                    }
                }
            }
            catch { }
        }
    }
}
