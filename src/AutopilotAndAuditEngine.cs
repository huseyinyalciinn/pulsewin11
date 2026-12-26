using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace PulseWin11
{
    public class AuditIssueItem
    {
        public string Pillar { get; set; }
        public string Severity { get; set; } // "Kritik", "Uyarı", "İyi"
        public string Title { get; set; }
        public string Recommendation { get; set; }
        public string AutoFixCode { get; set; } // "clean_ram", "fix_cpu100", "clean_temp", "apply_hkcu_tweaks", ""
    }

    public class SystemHealthReport
    {
        public DateTime GeneratedAt { get; set; }
        public int OverallScore { get; set; }
        public string Grade { get; set; }
        public int MemoryScore { get; set; }
        public int ThermalPowerScore { get; set; }
        public int DiskScore { get; set; }
        public int SecurityScore { get; set; }
        public int StartupTweakScore { get; set; }
        public List<AuditIssueItem> Issues { get; set; }

        public SystemHealthReport()
        {
            Issues = new List<AuditIssueItem>();
        }
    }

    public class AuditLogEntry
    {
        public string Timestamp { get; set; }
        public string Source { get; set; } // "Otopilot", "Öz-Denetim", "Manuel", "CLI"
        public string ActionTitle { get; set; }
        public string ResultSummary { get; set; }
    }

    public class AutomationRule
    {
        public string Id { get; set; }
        public bool Enabled { get; set; }
        public string NameTr { get; set; }
        public string NameEn { get; set; }
        public string TriggerType { get; set; }
        // TriggerTypes: "RamAbove", "OnBattery", "OnAcPlugged", "ProcessRunning", "MinCpu100Trap", "PeriodicMinutes", "DiskFreeBelowGb"
        public int Threshold { get; set; }
        public string ProcessWatchList { get; set; }
        public string ActionType { get; set; }
        // ActionTypes: "SmartRamClean", "PowerSilent", "PowerBalanced", "PowerCoolPerf", "PowerMaxGaming", "FixCpu100", "CleanTempJunk", "RunSelfAudit"
        public int CooldownSeconds { get; set; }
        public string LastTriggered { get; set; }
        public int TriggerCount { get; set; }

        public string DisplayName
        {
            get { return Loc.IsEnglish ? NameEn : NameTr; }
        }
    }

    public class ExportedProfileBundle
    {
        public string ProfileName { get; set; }
        public string ExportedAt { get; set; }
        public bool AutopilotMasterEnabled { get; set; }
        public List<AutomationRule> Rules { get; set; }
        public List<string> AppliedTweakIds { get; set; }
    }

    public static class AutopilotAndAuditEngine
    {
        private static readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = 16777216 };
        private static readonly Dictionary<string, DateTime> _lastFiredUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private static bool? _lastBatteryState = null;
        private static bool _wasGameRunning = false;

        // Autopilot is off until the user switches it on, and the choice is remembered in
        // config.json. It used to start enabled on every launch with all preset rules active.
        public static bool AutopilotMasterEnabled
        {
            get { return StorageManager.Config.AutopilotEnabled; }
            set
            {
                StorageManager.Config.AutopilotEnabled = value;
                StorageManager.SaveConfig();
            }
        }

        private static string RulesPath
        {
            get { return Path.Combine(StorageManager.BaseDir, "automation_rules.json"); }
        }

        private static string AuditLogPath
        {
            get { return Path.Combine(StorageManager.BaseDir, "audit_log.json"); }
        }

        public static List<AutomationRule> LoadOrCreateDefaultRules()
        {
            return LoadOrCreateDefaultRules(true);
        }

        public static List<AutomationRule> LoadOrCreateDefaultRules(bool saveIfMissing)
        {
            try
            {
                if (File.Exists(RulesPath))
                {
                    string raw = File.ReadAllText(RulesPath, Encoding.UTF8);
                    List<AutomationRule> loaded = _json.Deserialize<List<AutomationRule>>(raw);
                    if (loaded != null && loaded.Count > 0) return loaded;
                }
            }
            catch { }

            List<AutomationRule> defaults = BuildPresetRules("autonomous_shield");
            if (saveIfMissing) SaveRules(defaults);
            return defaults;
        }

        public static void SaveRules(List<AutomationRule> rules)
        {
            try
            {
                StorageManager.WriteTextAtomic(RulesPath, _json.Serialize(rules));
            }
            catch { }
        }

        public static List<AuditLogEntry> LoadAuditLog()
        {
            try
            {
                if (File.Exists(AuditLogPath))
                {
                    string raw = File.ReadAllText(AuditLogPath, Encoding.UTF8);
                    List<AuditLogEntry> list = _json.Deserialize<List<AuditLogEntry>>(raw);
                    if (list != null) return list;
                }
            }
            catch { }
            return new List<AuditLogEntry>();
        }

        public static void AppendAuditLog(string source, string title, string summary)
        {
            try
            {
                List<AuditLogEntry> list = LoadAuditLog();
                list.Insert(0, new AuditLogEntry
                {
                    Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Source = source,
                    ActionTitle = title,
                    ResultSummary = summary
                });
                if (list.Count > 150) list.RemoveRange(150, list.Count - 150);
                StorageManager.WriteTextAtomic(AuditLogPath, _json.Serialize(list));
            }
            catch { }
        }

        public static List<AutomationRule> BuildPresetRules(string profileKey)
        {
            List<AutomationRule> r = new List<AutomationRule>();

            r.Add(new AutomationRule
            {
                Id = "rule_ram_guard",
                Enabled = true,
                NameTr = "Eğer RAM > %86 ise -> Ön Plan Korumalı Akıllı RAM Temizle",
                NameEn = "If RAM > 86% -> Run Foreground-Safe Smart RAM Clean",
                TriggerType = "RamAbove",
                Threshold = profileKey == "gaming" ? 82 : 86,
                ProcessWatchList = "",
                ActionType = "SmartRamClean",
                CooldownSeconds = 120,
                LastTriggered = "-",
                TriggerCount = 0
            });

            r.Add(new AutomationRule
            {
                Id = "rule_cpu100_selfheal",
                Enabled = true,
                NameTr = "Eğer İşlemci Alt Sınırı %100 Fan Tuzağı Algılanırsa -> Otomatik %5 C-State Onar",
                NameEn = "If 100% Min-CPU Fan Trap Detected -> Auto-Heal to 5% C-State",
                TriggerType = "MinCpu100Trap",
                Threshold = 100,
                ProcessWatchList = "",
                ActionType = "FixCpu100",
                CooldownSeconds = 60,
                LastTriggered = "-",
                TriggerCount = 0
            });

            r.Add(new AutomationRule
            {
                Id = "rule_battery_silent",
                Enabled = (profileKey != "gaming"),
                NameTr = "Eğer Laptop Pilde Çalışmaya Geçerse -> Sessiz & Serin Güç Moduna Geç",
                NameEn = "When Laptop Switches to Battery -> Activate Silent & Cool Profile",
                TriggerType = "OnBattery",
                Threshold = 0,
                ProcessWatchList = "",
                ActionType = "PowerSilent",
                CooldownSeconds = 30,
                LastTriggered = "-",
                TriggerCount = 0
            });

            r.Add(new AutomationRule
            {
                Id = "rule_ac_balanced",
                Enabled = true,
                NameTr = "Eğer Laptop Fişe (AC) Takılırsa -> Akıllı Laptop Dengesi Moduna Geç",
                NameEn = "When Laptop Plugged into AC -> Activate Smart Balance Profile",
                TriggerType = "OnAcPlugged",
                Threshold = 0,
                ProcessWatchList = "",
                ActionType = profileKey == "developer" ? "PowerCoolPerf" : "PowerBalanced",
                CooldownSeconds = 30,
                LastTriggered = "-",
                TriggerCount = 0
            });

            r.Add(new AutomationRule
            {
                Id = "rule_game_boost",
                Enabled = true,
                NameTr = "Eğer Oyun / Ağır Uygulama Açılırsa -> Akıllı Tam Güç + Arka Plan RAM Boşalt",
                NameEn = "When Game / Heavy App Launches -> Smart Full Power + Trim Background RAM",
                TriggerType = "ProcessRunning",
                Threshold = 1,
                ProcessWatchList = "cs2,valorant,gta5,eldenring,cyberpunk2077,fortnite,blender,premiere,afterfx,resolve",
                ActionType = "PowerMaxGaming",
                CooldownSeconds = 180,
                LastTriggered = "-",
                TriggerCount = 0
            });

            r.Add(new AutomationRule
            {
                Id = "rule_periodic_audit",
                Enabled = true,
                NameTr = "Her 30 Dakikada -> Kendi Kendine Güvenlik, Termal ve Sağlık Denetimi Yap",
                NameEn = "Every 30 Minutes -> Run Autonomous Security, Thermal & Health Self-Audit",
                TriggerType = "PeriodicMinutes",
                Threshold = 30,
                ProcessWatchList = "",
                ActionType = "RunSelfAudit",
                CooldownSeconds = 1800,
                LastTriggered = "-",
                TriggerCount = 0
            });

            r.Add(new AutomationRule
            {
                Id = "rule_disk_low_clean",
                Enabled = true,
                NameTr = "Eğer C: Diski Boş Alan < 25 GB Düşerse -> Geçici Önbellekleri Otomatik Temizle",
                NameEn = "If C: Free Space < 25 GB -> Auto-Clean Safe Temp Caches",
                TriggerType = "DiskFreeBelowGb",
                Threshold = 25,
                ProcessWatchList = "",
                ActionType = "CleanTempJunk",
                CooldownSeconds = 3600,
                LastTriggered = "-",
                TriggerCount = 0
            });

            return r;
        }

        // === AUTONOMOUS TICK EVALUATOR ===
        public static List<string> EvaluateRulesTick(HardwareSnapshot snap, List<AutomationRule> rules)
        {
            List<string> triggeredEvents = new List<string>();
            if (!AutopilotMasterEnabled || rules == null) return triggeredEvents;

            DateTime now = DateTime.UtcNow;

            bool batteryTransitionToDc = false;
            bool batteryTransitionToAc = false;
            if (snap.HasBattery)
            {
                if (_lastBatteryState.HasValue && _lastBatteryState.Value != snap.IsOnBattery)
                {
                    batteryTransitionToDc = snap.IsOnBattery;
                    batteryTransitionToAc = !snap.IsOnBattery;
                }
                _lastBatteryState = snap.IsOnBattery;
            }

            for (int i = 0; i < rules.Count; i++)
            {
                AutomationRule rule = rules[i];
                if (!rule.Enabled) continue;

                DateTime lastFire;
                if (_lastFiredUtc.TryGetValue(rule.Id, out lastFire))
                {
                    if ((now - lastFire).TotalSeconds < Math.Max(15, rule.CooldownSeconds))
                        continue;
                }

                bool fire = false;
                if (rule.TriggerType == "RamAbove" && snap.RamLoadPercent >= rule.Threshold)
                {
                    fire = true;
                }
                else if (rule.TriggerType == "MinCpu100Trap" && snap.MinCpuLockedAt100)
                {
                    fire = true;
                }
                else if (rule.TriggerType == "OnBattery" && batteryTransitionToDc)
                {
                    fire = true;
                }
                else if (rule.TriggerType == "OnAcPlugged" && batteryTransitionToAc)
                {
                    fire = true;
                }
                else if (rule.TriggerType == "ProcessRunning" && !string.IsNullOrWhiteSpace(rule.ProcessWatchList))
                {
                    bool anyMatch = CheckAnyWatchedProcessRunning(rule.ProcessWatchList);
                    if (anyMatch && !_wasGameRunning)
                    {
                        _wasGameRunning = true;
                        fire = true;
                    }
                    else if (!anyMatch)
                    {
                        _wasGameRunning = false;
                    }
                }
                else if (rule.TriggerType == "PeriodicMinutes")
                {
                    if (!_lastFiredUtc.ContainsKey(rule.Id))
                    {
                        _lastFiredUtc[rule.Id] = now; // Arm timer from startup
                    }
                    else if ((now - _lastFiredUtc[rule.Id]).TotalMinutes >= Math.Max(1, rule.Threshold))
                    {
                        fire = true;
                    }
                }
                else if (rule.TriggerType == "DiskFreeBelowGb")
                {
                    double cFreeGb = GetSystemDriveFreeGb();
                    if (cFreeGb > 0 && cFreeGb < rule.Threshold)
                    {
                        fire = true;
                    }
                }

                if (fire)
                {
                    _lastFiredUtc[rule.Id] = now;
                    string outcome = ExecuteRuleAction(rule.ActionType);
                    rule.LastTriggered = DateTime.Now.ToString("HH:mm:ss");
                    rule.TriggerCount++;
                    AppendAuditLog("Otopilot", rule.DisplayName, outcome);
                    triggeredEvents.Add(rule.DisplayName + " -> " + outcome);
                }
            }

            if (triggeredEvents.Count > 0)
            {
                SaveRules(rules);
            }
            return triggeredEvents;
        }

        private static bool CheckAnyWatchedProcessRunning(string csvNames)
        {
            try
            {
                string[] parts = csvNames.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    string clean = parts[i].Trim();
                    if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        clean = clean.Substring(0, clean.Length - 4);
                    Process[] found = Process.GetProcessesByName(clean);
                    bool running = found != null && found.Length > 0;
                    if (found != null)
                    {
                        for (int j = 0; j < found.Length; j++) { try { found[j].Dispose(); } catch { } }
                    }
                    if (running) return true;
                }
            }
            catch { }
            return false;
        }

        private static double GetSystemDriveFreeGb()
        {
            try
            {
                string sysRoot = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.System));
                DriveInfo di = new DriveInfo(sysRoot);
                if (di.IsReady) return di.AvailableFreeSpace / 1073741824.0;
            }
            catch { }
            return 999;
        }

        public static string ExecuteRuleAction(string actionType)
        {
            if (actionType == "SmartRamClean")
            {
                MemoryCleanResult res = MemoryCleanerEngine.CleanMemory(true);
                return string.Format(Loc.T("RAM %{0} -> %{1} (+{2} kazanıldı)", "RAM {0}% -> {1}% (+{2} freed)"),
                    res.BeforePercent, res.AfterPercent, Loc.FormatBytes(res.GainedBytes));
            }
            if (actionType == "FixCpu100")
            {
                return PowerPlanEngine.FixMinCpu100Trap();
            }
            if (actionType == "PowerSilent")
            {
                return PowerPlanEngine.ApplyPreset(PowerProfilePreset.SilentEco);
            }
            if (actionType == "PowerBalanced")
            {
                return PowerPlanEngine.ApplyPreset(PowerProfilePreset.SmartBalanced);
            }
            if (actionType == "PowerCoolPerf")
            {
                return PowerPlanEngine.ApplyPreset(PowerProfilePreset.CoolPerformance);
            }
            if (actionType == "PowerMaxGaming")
            {
                MemoryCleanerEngine.CleanMemory(true);
                return PowerPlanEngine.ApplyPreset(PowerProfilePreset.MaxGamingSafeIdle);
            }
            if (actionType == "CleanTempJunk")
            {
                List<DiskCategoryItem> cats = DiskCleanupEngine.BuildCategories();
                int del;
                long freed = DiskCleanupEngine.CleanSelected(cats, out del);
                return string.Format(Loc.T("{0} çöp temizlendi ({1} dosya)", "Freed {0} junk ({1} files)"), Loc.FormatBytes(freed), del);
            }
            if (actionType == "RunSelfAudit")
            {
                HardwareMonitor hm = new HardwareMonitor();
                hm.RefreshSlowTelemetrySync();
                SystemHealthReport rep = RunComprehensiveSelfAudit(hm.Sample());
                return string.Format(Loc.T("Sağlık Skoru: {0}/100 ({1}) — {2} bulgu", "Health Score: {0}/100 ({1}) — {2} issues"),
                    rep.OverallScore, rep.Grade, rep.Issues.Count);
            }
            return "OK";
        }

        // === SELF-AUDIT & 0-100 HEALTH SCORE ENGINE ===
        public static SystemHealthReport RunComprehensiveSelfAudit(HardwareSnapshot snap)
        {
            SystemHealthReport r = new SystemHealthReport();
            r.GeneratedAt = DateTime.Now;

            // 1. Memory Pillar (0-100)
            if (snap.RamLoadPercent >= 90)
            {
                r.MemoryScore = 45;
                r.Issues.Add(new AuditIssueItem
                {
                    Pillar = Loc.T("Bellek", "Memory"),
                    Severity = Loc.T("Kritik", "Critical"),
                    Title = string.Format(Loc.T("RAM kullanımı çok yüksek (%{0})", "RAM usage critically high ({0}%)"), snap.RamLoadPercent),
                    Recommendation = Loc.T("Ön plan korumalı Akıllı RAM Temizliği çalıştırın ve Otopilot RAM korumasını açık tutun.",
                                           "Run Foreground-Safe Smart RAM Clean and keep Autopilot RAM Guard enabled."),
                    AutoFixCode = "clean_ram"
                });
            }
            else if (snap.RamLoadPercent >= 78)
            {
                r.MemoryScore = 74;
                r.Issues.Add(new AuditIssueItem
                {
                    Pillar = Loc.T("Bellek", "Memory"),
                    Severity = Loc.T("Uyarı", "Warning"),
                    Title = string.Format(Loc.T("Bellek doluluk oranı yüksek (%{0}, Önbellek: {1})", "Elevated RAM load ({0}%, Standby: {1})"),
                        snap.RamLoadPercent, Loc.FormatBytes(snap.CachedRamBytes)),
                    Recommendation = Loc.T("Arka plan bellek önbelleği rahatlatılabilir.", "Idle background working sets can be trimmed safely."),
                    AutoFixCode = "clean_ram"
                });
            }
            else
            {
                r.MemoryScore = 96;
            }

            // 2. Thermal & Power Pillar (0-100)
            r.ThermalPowerScore = 95;
            if (snap.MinCpuLockedAt100)
            {
                r.ThermalPowerScore -= 35;
                r.Issues.Add(new AuditIssueItem
                {
                    Pillar = Loc.T("Termal & Güç", "Thermal & Power"),
                    Severity = Loc.T("Kritik", "Critical"),
                    Title = Loc.T("İşlemci alt sınırı %100'de kilitli (Fan ve ısınma tuzağı!)", "Minimum CPU state locked at 100% (Idle heat & fan noise!)"),
                    Recommendation = Loc.T("Boşta C-State uyku modunu açmak için alt sınırı %5'e çekin.", "Restore minimum CPU state to 5% to re-enable C-states."),
                    AutoFixCode = "fix_cpu100"
                });
            }
            if (snap.GpuTempC >= 82)
            {
                r.ThermalPowerScore -= 25;
                r.Issues.Add(new AuditIssueItem
                {
                    Pillar = Loc.T("Termal & Güç", "Thermal & Power"),
                    Severity = Loc.T("Uyarı", "Warning"),
                    Title = string.Format(Loc.T("GPU sıcaklığı yüksek ({0} °C)", "High GPU temperature ({0} °C)"), snap.GpuTempC),
                    Recommendation = Loc.T("Serin Performans güç profiline geçin.", "Switch to Cool Performance power profile."),
                    AutoFixCode = ""
                });
            }

            // 3. Disk & Junk Pillar (0-100)
            r.DiskScore = 95;
            List<DriveSummaryInfo> drives = DiskCleanupEngine.GetDrives();
            for (int i = 0; i < drives.Count; i++)
            {
                if (drives[i].UsedPercent >= 90)
                {
                    r.DiskScore = 50;
                    r.Issues.Add(new AuditIssueItem
                    {
                        Pillar = "Disk (" + drives[i].Name + ")",
                        Severity = Loc.T("Kritik", "Critical"),
                        Title = string.Format(Loc.T("{0} diski %{1} dolu ({2} boş kaldı)", "Drive {0} is {1}% full ({2} free)"),
                            drives[i].Name, drives[i].UsedPercent, Loc.FormatBytes(drives[i].FreeBytes)),
                        Recommendation = Loc.T("Geçici önbellekleri temizleyin ve Büyük Klasör Analizi sekmesini inceleyin.",
                                               "Clean temp caches and inspect Largest Folders analyzer."),
                        AutoFixCode = "clean_temp"
                    });
                }
                else if (drives[i].UsedPercent >= 82)
                {
                    r.DiskScore = Math.Min(r.DiskScore, 76);
                    r.Issues.Add(new AuditIssueItem
                    {
                        Pillar = "Disk (" + drives[i].Name + ")",
                        Severity = Loc.T("Uyarı", "Warning"),
                        Title = string.Format(Loc.T("{0} diski %{1} dolu ({2} boş)", "Drive {0} is {1}% full ({2} free)"),
                            drives[i].Name, drives[i].UsedPercent, Loc.FormatBytes(drives[i].FreeBytes)),
                        Recommendation = Loc.T("Önbellek ve gölgelendirici artıklarını temizleyerek SSD nefes payını koruyun.",
                                               "Clean temporary & shader caches to maintain SSD TRIM headroom."),
                        AutoFixCode = "clean_temp"
                    });
                }
            }

            List<DiskCategoryItem> junkCats = DiskCleanupEngine.BuildCategories();
            DiskCleanupEngine.ScanCategories(junkCats);
            long totalJunk = 0;
            for (int i = 0; i < junkCats.Count; i++) totalJunk += junkCats[i].ScannedBytes;
            if (totalJunk >= 500L * 1048576L)
            {
                r.DiskScore = Math.Max(45, r.DiskScore - 12);
                r.Issues.Add(new AuditIssueItem
                {
                    Pillar = Loc.T("Disk Çöpleri", "Temp Junk"),
                    Severity = Loc.T("Uyarı", "Warning"),
                    Title = string.Format(Loc.T("{0} temizlenebilir geçici önbellek birikmiş", "{0} of reclaimable cache junk detected"), Loc.FormatBytes(totalJunk)),
                    Recommendation = Loc.T("Tek tıkla güvenli önbellek temizliği yapılabilir.", "Safe cache cleanup can reclaim this space immediately."),
                    AutoFixCode = "clean_temp"
                });
            }

            // 4. Security Pillar (0-100)
            r.SecurityScore = 96;
            List<RiskFindingItem> risks = SecurityAndRepairEngine.RunSystemRiskScan();
            int highRisks = 0;
            for (int i = 0; i < risks.Count; i++)
            {
                if (risks[i].Severity == "Yüksek" || risks[i].Severity == "High") highRisks++;
            }
            if (highRisks > 0)
            {
                r.SecurityScore = Math.Max(45, 92 - (highRisks * 18));
                r.Issues.Add(new AuditIssueItem
                {
                    Pillar = Loc.T("Güvenlik", "Security"),
                    Severity = Loc.T("Kritik", "Critical"),
                    Title = string.Format(Loc.T("{0} adet yüksek öncelikli güvenlik/imza bulgusu var", "{0} high-priority security/signature findings"), highRisks),
                    Recommendation = Loc.T("Risk Analizi sekmesinden SHA-256 ve Defender doğrulaması yapın.", "Inspect SHA-256 & Defender scan in Security tab."),
                    AutoFixCode = ""
                });
            }
            else if (risks.Count > 1)
            {
                r.SecurityScore = 85;
            }

            // 5. Windows Optimization & Startup Pillar (0-100)
            List<SystemTweak> tweaks = OptimizerEngine.GetApplicableTweaks();
            int recTotal = 0;
            int recApplied = 0;
            for (int i = 0; i < tweaks.Count; i++)
            {
                if (tweaks[i].Recommended)
                {
                    recTotal++;
                    if (OptimizerEngine.IsTweakApplied(tweaks[i])) recApplied++;
                }
            }
            r.StartupTweakScore = recTotal > 0 ? (int)(60 + (40.0 * recApplied / recTotal)) : 90;
            if (recApplied < recTotal / 2)
            {
                r.Issues.Add(new AuditIssueItem
                {
                    Pillar = Loc.T("Hızlandırma & Telemetri", "Optimization & Telemetry"),
                    Severity = Loc.T("Uyarı", "Warning"),
                    Title = string.Format(Loc.T("Önerilen hızlandırma/gizlilik ayarlarının {0}/{1} tanesi henüz uygulanmamış",
                                                "Only {0}/{1} recommended privacy & speed tweaks are applied"), recApplied, recTotal),
                    Recommendation = Loc.T("Tek tıkla JSON yedekli önerilen ayarları uygulayarak telemetri ve arka plan yükünü kapatın.",
                                           "Apply JSON-backed recommended tweaks in 1 click to cut background load."),
                    AutoFixCode = "apply_hkcu_tweaks"
                });
            }

            r.OverallScore = (int)Math.Round(
                (r.MemoryScore * 0.25) +
                (r.ThermalPowerScore * 0.20) +
                (r.DiskScore * 0.20) +
                (r.SecurityScore * 0.20) +
                (r.StartupTweakScore * 0.15));

            if (r.OverallScore >= 90) r.Grade = "A+";
            else if (r.OverallScore >= 80) r.Grade = "A";
            else if (r.OverallScore >= 70) r.Grade = "B";
            else if (r.OverallScore >= 58) r.Grade = "C";
            else r.Grade = "D";

            return r;
        }

        // === ONE-CLICK AUTONOMOUS SELF-HEAL ===
        public static string RunOneClickAutoHeal()
        {
            List<string> actions = new List<string>();

            // 1. Fix CPU 100% trap if present
            PowerPlanEngine.FixMinCpu100Trap();
            actions.Add(Loc.T("C-State termal koruma doğrulandı", "C-State thermal protection verified"));

            // 2. Foreground-safe Smart RAM Clean
            MemoryCleanResult memRes = MemoryCleanerEngine.CleanMemory(true);
            actions.Add(string.Format(Loc.T("+{0} RAM kazanıldı", "+{0} RAM reclaimed"), Loc.FormatBytes(memRes.GainedBytes)));

            // 3. Safe Temp & Cache Cleanup
            List<DiskCategoryItem> cats = DiskCleanupEngine.BuildCategories();
            int delFiles;
            long diskFreed = DiskCleanupEngine.CleanSelected(cats, out delFiles);
            actions.Add(string.Format(Loc.T("{0} geçici çöp silindi", "{0} junk cleaned"), Loc.FormatBytes(diskFreed)));

            // 4. Apply Recommended Tweaks (HKCU + HKLM if Admin)
            List<SystemTweak> tweaks = OptimizerEngine.GetApplicableTweaks();
            int appliedNow = 0;
            for (int i = 0; i < tweaks.Count; i++)
            {
                if (tweaks[i].Recommended && !OptimizerEngine.IsTweakApplied(tweaks[i]))
                {
                    string err;
                    if (OptimizerEngine.ApplyTweak(tweaks[i], out err)) appliedNow++;
                }
            }
            if (appliedNow > 0)
            {
                actions.Add(string.Format(Loc.T("{0} hızlandırma ayarı uygulandı", "{0} speed/privacy tweaks applied"), appliedNow));
            }

            string summary = string.Join(" · ", actions.ToArray());
            AppendAuditLog("Öz-Onarım", Loc.T("Tek Tık Otonom İyileştirme", "1-Click Autonomous Self-Heal"), summary);
            return summary;
        }

        // === PROFILE EXPORT / IMPORT & HTML REPORT ===
        public static void ExportProfileToFile(string filePath, string profileName, List<AutomationRule> rules)
        {
            List<string> appliedIds = new List<string>();
            List<SystemTweak> tweaks = OptimizerEngine.GetAllTweaks();
            for (int i = 0; i < tweaks.Count; i++)
            {
                if (OptimizerEngine.IsTweakApplied(tweaks[i])) appliedIds.Add(tweaks[i].Id);
            }

            ExportedProfileBundle bundle = new ExportedProfileBundle
            {
                ProfileName = profileName,
                ExportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                AutopilotMasterEnabled = AutopilotMasterEnabled,
                Rules = rules,
                AppliedTweakIds = appliedIds
            };
            File.WriteAllText(filePath, _json.Serialize(bundle), Encoding.UTF8);
        }

        public static ExportedProfileBundle ImportProfileFromFile(string filePath)
        {
            string raw = File.ReadAllText(filePath, Encoding.UTF8);
            ExportedProfileBundle bundle = _json.Deserialize<ExportedProfileBundle>(raw);
            if (bundle != null)
            {
                AutopilotMasterEnabled = bundle.AutopilotMasterEnabled;
                if (bundle.Rules != null && bundle.Rules.Count > 0)
                {
                    SaveRules(bundle.Rules);
                }
                if (bundle.AppliedTweakIds != null)
                {
                    HashSet<string> targetIds = new HashSet<string>(bundle.AppliedTweakIds, StringComparer.OrdinalIgnoreCase);
                    List<SystemTweak> tweaks = OptimizerEngine.GetApplicableTweaks();
                    for (int i = 0; i < tweaks.Count; i++)
                    {
                        if (targetIds.Contains(tweaks[i].Id))
                        {
                            string err;
                            OptimizerEngine.ApplyTweak(tweaks[i], out err);
                        }
                    }
                }
            }
            return bundle;
        }

        private static string HtmlEsc(string value)
        {
            return SecurityElement.Escape(value ?? "");
        }

        public static string ExportHtmlHealthReport(SystemHealthReport rep, HardwareSnapshot snap)
        {
            string outPath = Path.Combine(StorageManager.BaseDir, "PulseWin11_Health_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'><title>PulseWin11 Sistem Denetim Raporu</title>");
            sb.AppendLine("<style>body{background:#0b0f19;color:#f1f5f9;font-family:'Segoe UI',sans-serif;padding:32px;max-width:960px;margin:auto;}");
            sb.AppendLine(".card{background:#141d32;border:1px solid #243252;border-radius:12px;padding:20px;margin-bottom:16px;}");
            sb.AppendLine(".score{font-size:44px;font-weight:800;color:#38bdf8;} table{width:100%;border-collapse:collapse;} th,td{padding:10px;border-bottom:1px solid #243252;text-align:left;}</style></head><body>");
            sb.AppendLine("<h1>⚡ PulseWin11 — Otonom Sistem & Güvenlik Denetim Raporu</h1>");
            sb.AppendFormat("<div class='card'><div class='score'>Sağlık Skoru: {0} / 100 ({1})</div><p>{2} · {3} · GPU: {4}</p>",
                rep.OverallScore,
                HtmlEsc(rep.Grade),
                HtmlEsc(snap != null ? snap.OsSummary : ""),
                HtmlEsc(snap != null ? snap.CpuName : ""),
                HtmlEsc(snap != null ? snap.GpuSummary : ""));
            sb.AppendFormat("<p>Bellek: {0}/100 · Termal/Güç: {1}/100 · Disk: {2}/100 · Güvenlik: {3}/100 · Hızlandırma: {4}/100</p></div>",
                rep.MemoryScore, rep.ThermalPowerScore, rep.DiskScore, rep.SecurityScore, rep.StartupTweakScore);
            sb.AppendLine("<div class='card'><h2>Tespit Edilen Bulgular & Öneriler</h2><table><tr><th>Alan</th><th>Önem</th><th>Bulgu</th><th>Öneri</th></tr>");
            for (int i = 0; i < rep.Issues.Count; i++)
            {
                AuditIssueItem it = rep.Issues[i];
                sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td></tr>",
                    HtmlEsc(it.Pillar), HtmlEsc(it.Severity), HtmlEsc(it.Title), HtmlEsc(it.Recommendation));
            }
            sb.AppendLine("</table></div></body></html>");
            File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
            return outPath;
        }

        // === WINDOWS AUTOSTART (TRAY GUARD) REGISTRATION ===
        private const string AUTOSTART_VAL_NAME = "PulseWin11_Autopilot";

        public static bool IsAutostartEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    return k != null && k.GetValue(AUTOSTART_VAL_NAME) != null;
                }
            }
            catch { return false; }
        }

        public static void SetAutostart(bool enable)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (k == null) return;
                    if (enable)
                    {
                        string exe = Process.GetCurrentProcess().MainModule.FileName;
                        k.SetValue(AUTOSTART_VAL_NAME, "\"" + exe + "\" --tray", RegistryValueKind.String);
                    }
                    else
                    {
                        k.DeleteValue(AUTOSTART_VAL_NAME, false);
                    }
                }
            }
            catch { }
        }
    }
}
