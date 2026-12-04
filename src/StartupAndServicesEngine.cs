using System;
using System.Collections.Generic;
using System.IO;
using System.ServiceProcess;
using Microsoft.Win32;

namespace PulseWin11
{
    public class StartupEntryItem
    {
        public string Name { get; set; }
        public string SourceType { get; set; } // HKCU Run, HKLM Run, Startup Folder, Scheduled Task
        public string RawCommand { get; set; }
        public string ExePath { get; set; }
        public string SignatureBadge { get; set; }
        public bool IsUnsignedOrSuspicious { get; set; }
        public bool IsEnabled { get; set; }
        public string StatusText { get; set; }
        public string RegistryHive { get; set; }
        public string RegistrySubKey { get; set; }
    }

    public class ServiceRowItem
    {
        public string ServiceName { get; set; }
        public string DisplayName { get; set; }
        public string Category { get; set; }
        public string StatusText { get; set; }
        public bool IsRunning { get; set; }
        public int StartModeValue { get; set; } // 2=Auto, 3=Manual, 4=Disabled
        public string StartModeText { get; set; }
        public string ExePath { get; set; }
        public string SignatureBadge { get; set; }
        public bool IsUnsignedOrSuspicious { get; set; }
        public bool IsSafeToStop { get; set; }
        public bool IsSelected { get; set; }
    }

    public static class StartupAndServicesEngine
    {
        public static List<StartupEntryItem> ScanStartupItems(bool includeScheduledTasks)
        {
            List<StartupEntryItem> list = new List<StartupEntryItem>();

            // 1. Registry Run & Run_PulseDisabled keys
            ScanRunKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Run", true, list);
            ScanRunKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Run_PulseDisabled", false, list);
            ScanRunKey("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true, list);
            ScanRunKey("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run_PulseDisabled", false, list);
            ScanRunKey("HKLM", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", true, list);

            // 2. Startup Folders
            ScanStartupFolder(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Startup (User)", list);
            ScanStartupFolder(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Startup (Common)", list);

            // 3. Non-Microsoft Scheduled Tasks via fast Registry TaskCache
            if (includeScheduledTasks)
            {
                ScanScheduledTasksFromRegistry(list);
            }

            list.Sort(delegate(StartupEntryItem a, StartupEntryItem b)
            {
                int susp = b.IsUnsignedOrSuspicious.CompareTo(a.IsUnsignedOrSuspicious);
                if (susp != 0) return susp;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            return list;
        }

        private static void ScanRunKey(string hive, string subKey, bool enabled, List<StartupEntryItem> list)
        {
            try
            {
                RegistryKey root = hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
                using (RegistryKey k = root.OpenSubKey(subKey, false))
                {
                    if (k == null) return;
                    string[] names = k.GetValueNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        string valName = names[i];
                        if (string.IsNullOrEmpty(valName)) continue;
                        string cmd = Convert.ToString(k.GetValue(valName, ""));
                        string exe = SignatureVerifier.ExtractExecutablePath(cmd);
                        SignatureInfo sig = SignatureVerifier.VerifyFile(exe);
                        bool susp = (sig.Status == TrustStatus.Unsigned || sig.Status == TrustStatus.SignedUntrusted || sig.IsSuspiciousLocation);

                        list.Add(new StartupEntryItem
                        {
                            Name = valName,
                            SourceType = hive + " Run",
                            RawCommand = cmd,
                            ExePath = exe,
                            SignatureBadge = Loc.IsEnglish ? sig.StatusBadgeEn : sig.StatusBadgeTr,
                            IsUnsignedOrSuspicious = susp,
                            IsEnabled = enabled,
                            StatusText = enabled ? Loc.T("Etkin", "Enabled") : Loc.T("Devre Dışı", "Disabled"),
                            RegistryHive = hive,
                            RegistrySubKey = subKey
                        });
                    }
                }
            }
            catch { }
        }

        private static void ScanStartupFolder(string folderPath, string label, List<StartupEntryItem> list)
        {
            try
            {
                if (!Directory.Exists(folderPath)) return;
                string[] files = Directory.GetFiles(folderPath);
                for (int i = 0; i < files.Length; i++)
                {
                    string f = files[i];
                    string fn = Path.GetFileName(f);
                    if (string.Equals(fn, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    SignatureInfo sig = SignatureVerifier.VerifyFile(f);
                    bool susp = fn.EndsWith(".vbs", StringComparison.OrdinalIgnoreCase) ||
                                fn.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) ||
                                fn.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) ||
                                sig.Status == TrustStatus.Unsigned;

                    list.Add(new StartupEntryItem
                    {
                        Name = Path.GetFileNameWithoutExtension(f),
                        SourceType = label,
                        RawCommand = f,
                        ExePath = f,
                        SignatureBadge = fn.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
                            ? Loc.T("Kısayol (.lnk)", "Shortcut (.lnk)")
                            : (Loc.IsEnglish ? sig.StatusBadgeEn : sig.StatusBadgeTr),
                        IsUnsignedOrSuspicious = susp,
                        IsEnabled = true,
                        StatusText = Loc.T("Etkin", "Enabled")
                    });
                }
            }
            catch { }
        }

        private static void ScanScheduledTasksFromRegistry(List<StartupEntryItem> list)
        {
            try
            {
                using (RegistryKey tasksRoot = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\TaskCache\Tasks", false))
                {
                    if (tasksRoot == null) return;
                    string[] guids = tasksRoot.GetSubKeyNames();
                    for (int i = 0; i < guids.Length; i++)
                    {
                        using (RegistryKey tk = tasksRoot.OpenSubKey(guids[i], false))
                        {
                            if (tk == null) continue;
                            string uri = Convert.ToString(tk.GetValue("URI", ""));
                            if (string.IsNullOrEmpty(uri)) continue;
                            if (uri.StartsWith(@"\Microsoft\Windows\", StringComparison.OrdinalIgnoreCase)) continue;

                            string author = Convert.ToString(tk.GetValue("Author", ""));
                            string taskName = uri.TrimStart('\\');
                            list.Add(new StartupEntryItem
                            {
                                Name = taskName,
                                SourceType = Loc.T("Zamanlanmış Görev", "Scheduled Task"),
                                RawCommand = uri,
                                ExePath = "",
                                SignatureBadge = string.IsNullOrEmpty(author) ? Loc.T("Üçüncü Taraf Görev", "3rd-Party Task") : author,
                                IsUnsignedOrSuspicious = string.IsNullOrEmpty(author),
                                IsEnabled = true,
                                StatusText = Loc.T("Kayıtlı", "Registered")
                            });
                        }
                    }
                }
            }
            catch { }
        }

        public static bool ToggleRegistryStartupItem(StartupEntryItem item, out string message)
        {
            message = "";
            if (string.IsNullOrEmpty(item.RegistryHive))
            {
                message = Loc.T("Yalnızca Kayıt Defteri başlangıç öğeleri buradan değiştirilebilir.", "Only Registry Run items can be toggled directly.");
                return false;
            }
            if (item.RegistryHive == "HKLM" && !ElevationHelper.IsAdministrator())
            {
                message = Loc.T("HKLM başlangıç öğesini değiştirmek için Yönetici yetkisi gerekir.", "Administrator privileges required for HKLM startup items.");
                return false;
            }

            try
            {
                RegistryKey root = item.RegistryHive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
                string activeKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
                string disabledKey = @"Software\Microsoft\Windows\CurrentVersion\Run_PulseDisabled";

                string srcPath = item.IsEnabled ? item.RegistrySubKey : disabledKey;
                string dstPath = item.IsEnabled ? disabledKey : activeKey;

                using (RegistryKey src = root.OpenSubKey(srcPath, true))
                using (RegistryKey dst = root.CreateSubKey(dstPath))
                {
                    if (src == null || dst == null)
                    {
                        message = Loc.T("Anahtar açılamadı.", "Could not open registry key.");
                        return false;
                    }
                    object val = src.GetValue(item.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (val != null)
                    {
                        // Keep the value's own type; REG_EXPAND_SZ entries stop working
                        // if they come back as plain strings.
                        dst.SetValue(item.Name, val, src.GetValueKind(item.Name));
                        src.DeleteValue(item.Name, false);
                    }
                }
                message = Loc.T("Başlangıç durumu güncellendi.", "Startup item state updated.");
                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        // === SERVICES AUDITOR & MANAGER ===
        private static readonly HashSet<string> _bloatTelemetryServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DiagTrack", "dmwappushservice", "MapsBroker", "lfsvc", "RetailDemo", "wisvc", "WerSvc", "PcaSvc", "SysMain"
        };

        private static readonly HashSet<string> _remoteServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TermService", "SessionEnv", "UmRdpService", "RemoteRegistry", "RemoteAccess",
            "AnyDesk", "TeamViewer", "RustDesk", "sshd", "uvnc_service", "tvnserver"
        };

        private static readonly HashSet<string> _printerServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Spooler", "Fax", "StiSvc", "PrintNotify"
        };

        private static readonly HashSet<string> _vmServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VMAuthdService", "VMnetDHCP", "VMUSBArbService", "VMware NAT Service", "vmms", "com.docker.service", "wslservice"
        };

        public static List<ServiceRowItem> ScanServices(bool onlySafeOrRunning, string searchFilter)
        {
            List<ServiceRowItem> rows = new List<ServiceRowItem>();
            string q = string.IsNullOrWhiteSpace(searchFilter) ? "" : searchFilter.Trim().ToLowerInvariant();

            try
            {
                ServiceController[] services = ServiceController.GetServices();
                for (int i = 0; i < services.Length; i++)
                {
                    ServiceController sc = services[i];
                    try
                    {
                        string sName = sc.ServiceName;
                        string dName = sc.DisplayName;
                        bool running = (sc.Status == ServiceControllerStatus.Running);

                        int startVal = 3;
                        string imgPath = "";
                        using (RegistryKey sk = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + sName, false))
                        {
                            if (sk != null)
                            {
                                startVal = Convert.ToInt32(sk.GetValue("Start", 3));
                                imgPath = Convert.ToString(sk.GetValue("ImagePath", ""));
                            }
                        }

                        string cleanExe = SignatureVerifier.ExtractExecutablePath(imgPath);
                        bool isSvchostOrWin = cleanExe.IndexOf(@"\Windows\", StringComparison.OrdinalIgnoreCase) >= 0;

                        SignatureInfo sig;
                        if (isSvchostOrWin)
                        {
                            sig = new SignatureInfo
                            {
                                Status = TrustStatus.SignedTrusted,
                                StatusBadgeTr = "Microsoft Windows",
                                StatusBadgeEn = "Microsoft Windows"
                            };
                        }
                        else
                        {
                            sig = SignatureVerifier.VerifyFile(cleanExe);
                        }

                        string cat;
                        bool safeToStop = false;
                        if (_bloatTelemetryServices.Contains(sName))
                        {
                            cat = Loc.T("Gereksiz / Telemetri", "Bloat / Telemetry");
                            safeToStop = true;
                        }
                        else if (_remoteServices.Contains(sName))
                        {
                            cat = Loc.T("Uzaktan Erişim", "Remote Access");
                            safeToStop = true;
                        }
                        else if (_printerServices.Contains(sName))
                        {
                            cat = Loc.T("Yazıcı / Tarayıcı", "Print / Fax / Scan");
                            safeToStop = true;
                        }
                        else if (_vmServices.Contains(sName))
                        {
                            cat = Loc.T("Sanal Makine (Korunuyor)", "Virtual Machine (Protected)");
                            safeToStop = false;
                        }
                        else if (!isSvchostOrWin)
                        {
                            cat = Loc.T("Üçüncü Taraf Servis", "3rd-Party Service");
                            // Third-party services are never suggested for stopping. Matching on the
                            // word "update" used to flag browser and driver updaters, and turning
                            // those off silently stops security updates.
                            safeToStop = false;
                        }
                        else
                        {
                            cat = Loc.T("Windows Sistem", "Windows Core");
                            safeToStop = false;
                        }

                        bool susp = (!isSvchostOrWin && (sig.Status == TrustStatus.Unsigned || sig.IsSuspiciousLocation));

                        if (onlySafeOrRunning && !safeToStop && !susp) continue;

                        if (q.Length > 0)
                        {
                            bool match = sName.ToLowerInvariant().Contains(q) ||
                                         (dName != null && dName.ToLowerInvariant().Contains(q)) ||
                                         cat.ToLowerInvariant().Contains(q);
                            if (!match) continue;
                        }

                        string startText = startVal == 2 ? Loc.T("Otomatik", "Automatic")
                            : (startVal == 3 ? Loc.T("Elle", "Manual")
                            : (startVal == 4 ? Loc.T("Devre Dışı", "Disabled") : startVal.ToString()));

                        rows.Add(new ServiceRowItem
                        {
                            ServiceName = sName,
                            DisplayName = dName,
                            Category = cat,
                            IsRunning = running,
                            StatusText = running ? Loc.T("Çalışıyor", "Running") : Loc.T("Durduruldu", "Stopped"),
                            StartModeValue = startVal,
                            StartModeText = startText,
                            ExePath = cleanExe,
                            SignatureBadge = Loc.IsEnglish ? sig.StatusBadgeEn : sig.StatusBadgeTr,
                            IsUnsignedOrSuspicious = susp,
                            IsSafeToStop = safeToStop,
                            // Nothing is pre-selected: the user picks what to stop.
                            IsSelected = false
                        });
                    }
                    catch { }
                    finally
                    {
                        try { sc.Dispose(); } catch { }
                    }
                }
            }
            catch { }

            rows.Sort(delegate(ServiceRowItem a, ServiceRowItem b)
            {
                int s1 = b.IsUnsignedOrSuspicious.CompareTo(a.IsUnsignedOrSuspicious);
                if (s1 != 0) return s1;
                int s2 = b.IsSafeToStop.CompareTo(a.IsSafeToStop);
                if (s2 != 0) return s2;
                return b.IsRunning.CompareTo(a.IsRunning);
            });

            return rows;
        }

        // Returns the installed service's own name for the given name, or null when no
        // such service exists. Names are only ever passed to sc.exe after this check, so a
        // value read from the JSON backup file cannot smuggle extra sc.exe parameters in.
        private static string ResolveInstalledServiceName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            string found = null;
            try
            {
                ServiceController[] all = ServiceController.GetServices();
                for (int i = 0; i < all.Length; i++)
                {
                    try
                    {
                        if (found == null && string.Equals(all[i].ServiceName, name, StringComparison.OrdinalIgnoreCase))
                        {
                            found = all[i].ServiceName;
                        }
                    }
                    catch { }
                    finally
                    {
                        try { all[i].Dispose(); } catch { }
                    }
                }
            }
            catch
            {
                return null;
            }
            if (found != null && found.IndexOf('"') >= 0) return null;
            return found;
        }

        private static int ReadServiceStartValue(string serviceName)
        {
            try
            {
                using (RegistryKey sk = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName, false))
                {
                    if (sk != null) return Convert.ToInt32(sk.GetValue("Start", -1));
                }
            }
            catch { }
            return -1;
        }

        private static bool WaitForServiceStatus(string serviceName, ServiceControllerStatus wanted, int timeoutMs)
        {
            try
            {
                using (ServiceController sc = new ServiceController(serviceName))
                {
                    sc.Refresh();
                    if (sc.Status == wanted) return true;
                    sc.WaitForStatus(wanted, TimeSpan.FromMilliseconds(timeoutMs));
                    sc.Refresh();
                    return sc.Status == wanted;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool StopAndDisableService(ServiceRowItem item, bool alsoDisable, out string error)
        {
            error = "";
            if (!ElevationHelper.IsAdministrator())
            {
                error = Loc.T("Servisleri durdurmak veya değiştirmek için Yönetici yetkisi gerekir.", "Administrator privileges required to modify services.");
                return false;
            }

            try
            {
                string svcName = ResolveInstalledServiceName(item.ServiceName);
                if (svcName == null)
                {
                    error = Loc.T("Servis bulunamadı: ", "Service not found: ") + item.ServiceName;
                    return false;
                }

                Dictionary<string, ServiceBackupEntry> backups = StorageManager.LoadServiceBackups();
                if (!backups.ContainsKey(svcName))
                {
                    backups[svcName] = new ServiceBackupEntry
                    {
                        ServiceName = svcName,
                        OriginalStartValue = item.StartModeValue,
                        WasRunning = item.IsRunning,
                        TimestampUtc = DateTime.UtcNow.ToString("o")
                    };
                    if (!StorageManager.SaveServiceBackups(backups))
                    {
                        error = Loc.T("Yedek dosyası yazılamadığı için servis değiştirilmedi: ", "The service was not changed because its backup could not be saved: ") + svcName;
                        return false;
                    }
                }

                if (alsoDisable)
                {
                    CommandRunner.RunCapture("sc.exe", "config \"" + svcName + "\" start= disabled", 3000);
                    if (ReadServiceStartValue(svcName) != 4)
                    {
                        error = Loc.T("Servis devre dışı bırakılamadı: ", "Service could not be disabled: ") + svcName;
                        return false;
                    }
                }

                CommandRunner.RunCapture("sc.exe", "stop \"" + svcName + "\"", 4000);
                if (!WaitForServiceStatus(svcName, ServiceControllerStatus.Stopped, 5000))
                {
                    error = alsoDisable
                        ? Loc.T("Servis devre dışı bırakıldı ama durdurulamadı; yeniden başlatmadan sonra çalışmayacak: ",
                                "Service was disabled but could not be stopped; it will not run after a restart: ") + svcName
                        : Loc.T("Servis durdurulamadı: ", "Service could not be stopped: ") + svcName;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // Restores the start mode of every service recorded in the backup file and returns
        // how many were actually restored. Entries that could not be restored stay in the
        // file so the user can try again; entries for services that are no longer installed
        // (or whose name is not a real service name) are dropped.
        public static int UndoAllServiceChanges()
        {
            if (!ElevationHelper.IsAdministrator()) return 0;
            Dictionary<string, ServiceBackupEntry> backups = StorageManager.LoadServiceBackups();
            List<string> done = new List<string>();
            int count = 0;
            foreach (KeyValuePair<string, ServiceBackupEntry> kv in backups)
            {
                ServiceBackupEntry b = kv.Value;
                string svcName = ResolveInstalledServiceName(b.ServiceName);
                if (svcName == null)
                {
                    done.Add(kv.Key);
                    continue;
                }

                // Only the three start modes this tool can have replaced are written back.
                string mode;
                if (b.OriginalStartValue == 2) mode = "auto";
                else if (b.OriginalStartValue == 3) mode = "demand";
                else if (b.OriginalStartValue == 4) mode = "disabled";
                else
                {
                    done.Add(kv.Key);
                    continue;
                }

                CommandRunner.RunCapture("sc.exe", "config \"" + svcName + "\" start= " + mode, 3000);
                if (ReadServiceStartValue(svcName) != b.OriginalStartValue) continue;

                if (b.WasRunning && b.OriginalStartValue != 4)
                {
                    CommandRunner.RunCapture("sc.exe", "start \"" + svcName + "\"", 4000);
                }
                done.Add(kv.Key);
                count++;
            }
            for (int i = 0; i < done.Count; i++) backups.Remove(done[i]);
            StorageManager.SaveServiceBackups(backups);
            return count;
        }
    }
}
