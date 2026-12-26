// PulseWin11 Zero-Dependency C# 5.0 Unit Test Armor
// Compiled with Windows built-in .NET Framework 4.8 csc.exe (/warnaserror+) via test.ps1.
// Runs 100% isolated in a disposable %TEMP% directory and disposable HKCU test key.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;
using PulseWin11;

namespace PulseWin11.Tests
{
    public static class TestRunner
    {
        private static int _passed = 0;
        private static int _failed = 0;
        private static string _tempBaseDir;

        [STAThread]
        public static int Main(string[] args)
        {
            _tempBaseDir = Path.Combine(Path.GetTempPath(), "pw11_ut_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempBaseDir);
            StorageManager.OverrideBaseDir = _tempBaseDir;

            try
            {
                RunSuite("TestTweakCatalogAndRedLines", TestTweakCatalogAndRedLines);
                RunSuite("TestMinOsBuildFiltering", TestMinOsBuildFiltering);
                RunSuite("TestRegistryApplyAndUndoSymmetry", TestRegistryApplyAndUndoSymmetry);
                RunSuite("TestAtomicJsonAndCorruptRecovery", TestAtomicJsonAndCorruptRecovery);
                RunSuite("TestHtmlReportXssEscaping", TestHtmlReportXssEscaping);
                RunSuite("TestLocalizationVersionAndJunction", TestLocalizationVersionAndJunction);
                RunSuite("TestOnboardingSimpleModeAndFeedback", TestOnboardingSimpleModeAndFeedback);
            }
            finally
            {
                StorageManager.Config = null;
                StorageManager.OverrideBaseDir = null;
                TryDeleteDirectory(_tempBaseDir);
            }

            Console.WriteLine(string.Format("SUMMARY: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void RunSuite(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("Assertion failed: " + message);
        }

        private static void AssertEqual(int expected, int actual, string message)
        {
            if (expected != actual)
                throw new Exception(string.Format("Assertion failed ({0}): expected {1}, got {2}", message, expected, actual));
        }

        private static void AssertEqual(string expected, string actual, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new Exception(string.Format("Assertion failed ({0}): expected '{1}', got '{2}'", message, expected, actual));
        }

        // 1. Catalog Integrity & Red-Line Security Guard
        private static void TestTweakCatalogAndRedLines()
        {
            List<SystemTweak> all = OptimizerEngine.GetAllTweaks();
            AssertEqual(40, all.Count, "GetAllTweaks count");

            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] forbidden = new string[]
            {
                "Windows Defender",
                "FirewallPolicy",
                "EnableLUA",
                "NoAutoUpdate"
            };

            for (int i = 0; i < all.Count; i++)
            {
                SystemTweak t = all[i];
                Assert(!string.IsNullOrWhiteSpace(t.Id), "Tweak Id empty at index " + i);
                Assert(ids.Add(t.Id), "Duplicate tweak Id: " + t.Id);
                Assert(!string.IsNullOrWhiteSpace(t.TitleTr), "TitleTr empty: " + t.Id);
                Assert(!string.IsNullOrWhiteSpace(t.TitleEn), "TitleEn empty: " + t.Id);
                Assert(!string.IsNullOrWhiteSpace(t.DescTr), "DescTr empty: " + t.Id);
                Assert(!string.IsNullOrWhiteSpace(t.DescEn), "DescEn empty: " + t.Id);
                Assert(!string.IsNullOrWhiteSpace(t.CategoryTr), "CategoryTr empty: " + t.Id);
                Assert(!string.IsNullOrWhiteSpace(t.CategoryEn), "CategoryEn empty: " + t.Id);
                Assert(t.Actions != null && t.Actions.Count >= 1, "No actions for tweak: " + t.Id);

                for (int j = 0; j < t.Actions.Count; j++)
                {
                    RegActionSpec a = t.Actions[j];
                    Assert(string.Equals(a.Hive, "HKCU", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(a.Hive, "HKLM", StringComparison.OrdinalIgnoreCase),
                           "Invalid Hive for " + t.Id);
                    Assert(!string.IsNullOrWhiteSpace(a.SubKey), "Empty SubKey for " + t.Id);
                    Assert(!string.IsNullOrWhiteSpace(a.ValueName), "Empty ValueName for " + t.Id);
                    Assert(a.TargetValue != null, "Null TargetValue for " + t.Id);

                    bool hasSafeUndo = a.DeleteOnUndoIfNoSnapshot ||
                                       a.SubKey.IndexOf(@"\Policies\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       a.DefaultUndoValue != null;
                    Assert(hasSafeUndo, "Missing safe undo semantics for " + t.Id);

                    string combined = a.SubKey + "\\" + a.ValueName;
                    for (int f = 0; f < forbidden.Length; f++)
                    {
                        Assert(combined.IndexOf(forbidden[f], StringComparison.OrdinalIgnoreCase) < 0,
                               "Red-line violation (" + forbidden[f] + ") in tweak: " + t.Id);
                    }
                }
            }
        }

        // 2. Windows 10/11 MinOsBuild Filtering
        private static void TestMinOsBuildFiltering()
        {
            List<SystemTweak> win11_24h2 = OptimizerEngine.GetApplicableTweaks(26100);
            AssertEqual(40, win11_24h2.Count, "Build 26100 tweak count");

            List<SystemTweak> win11_23h2 = OptimizerEngine.GetApplicableTweaks(22631);
            AssertEqual(37, win11_23h2.Count, "Build 22631 tweak count");
            Assert(!ContainsId(win11_23h2, "ai_recall_disable"), "22631 must exclude ai_recall_disable");
            Assert(!ContainsId(win11_23h2, "ai_clicktodo_user"), "22631 must exclude ai_clicktodo_user");
            Assert(!ContainsId(win11_23h2, "ai_recall_machine_policy"), "22631 must exclude ai_recall_machine_policy");

            List<SystemTweak> win10_22h2 = OptimizerEngine.GetApplicableTweaks(19045);
            AssertEqual(30, win10_22h2.Count, "Build 19045 tweak count");
            string[] win11OnlyIds = new string[]
            {
                "priv_start_recom",
                "priv_start_websites_policy",
                "ai_copilot_btn",
                "ai_copilot_nudges",
                "ai_widgets_taskbar",
                "ai_start_webview2_off",
                "perf_endtask_taskbar",
                "ai_recall_disable",
                "ai_clicktodo_user",
                "ai_recall_machine_policy"
            };
            for (int i = 0; i < win11OnlyIds.Length; i++)
            {
                Assert(!ContainsId(win10_22h2, win11OnlyIds[i]), "Win10 19045 must exclude " + win11OnlyIds[i]);
            }

            int recAll = CountRecommended(win11_24h2);
            int recWin10 = CountRecommended(win10_22h2);
            Assert(recWin10 < recAll, "Win10 recommended denominator must be strictly smaller than Win11 24H2");
            AssertEqual(28, recWin10, "Win10 recommended tweak count");
        }

        private static bool ContainsId(List<SystemTweak> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Id, id, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static int CountRecommended(List<SystemTweak> list)
        {
            int c = 0;
            for (int i = 0; i < list.Count; i++) if (list[i].Recommended) c++;
            return c;
        }

        // 3. Registry Apply & Undo Symmetry (Disposable HKCU Key)
        private static void TestRegistryApplyAndUndoSymmetry()
        {
            string testSubKey = @"Software\PulseWin11_UnitTest_" + Guid.NewGuid().ToString("N");
            try
            {
                // Case A: Value did not exist before -> Apply -> Undo deletes it
                SystemTweak tweakNew = new SystemTweak { Id = "ut_new", RequiresAdmin = false };
                tweakNew.Actions.Add(new RegActionSpec
                {
                    Hive = "HKCU",
                    SubKey = testSubKey,
                    ValueName = "NewDword",
                    Kind = RegistryValueKind.DWord,
                    TargetValue = 1,
                    DefaultUndoValue = 0
                });

                string err;
                Assert(OptimizerEngine.ApplyTweak(tweakNew, out err), "Case A ApplyTweak failed: " + err);
                Assert(OptimizerEngine.IsTweakApplied(tweakNew), "Case A IsTweakApplied must be true");
                Dictionary<string, RegistryBackupEntry> bkA = StorageManager.LoadRegistryBackups();
                string bkKeyA = "ut_new|HKCU|" + testSubKey + "|NewDword";
                Assert(bkA.ContainsKey(bkKeyA) && !bkA[bkKeyA].ExistedBefore, "Case A backup must record ExistedBefore=false");

                Assert(OptimizerEngine.UndoTweak(tweakNew, out err), "Case A UndoTweak failed: " + err);
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(testSubKey, false))
                {
                    Assert(k == null || k.GetValue("NewDword", null) == null, "Case A Undo must delete previously absent value");
                }
                Assert(!StorageManager.LoadRegistryBackups().ContainsKey(bkKeyA), "Case A backup entry must be removed after undo");

                // Case B: Values existed before (DWord=77, String="orig_val") -> Apply -> Undo restores exact values & kinds
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(testSubKey))
                {
                    k.SetValue("ExistingDword", 77, RegistryValueKind.DWord);
                    k.SetValue("ExistingStr", "orig_val", RegistryValueKind.String);
                }

                SystemTweak tweakExisting = new SystemTweak { Id = "ut_existing", RequiresAdmin = false };
                tweakExisting.Actions.Add(new RegActionSpec
                {
                    Hive = "HKCU",
                    SubKey = testSubKey,
                    ValueName = "ExistingDword",
                    Kind = RegistryValueKind.DWord,
                    TargetValue = 0,
                    DefaultUndoValue = 1
                });
                tweakExisting.Actions.Add(new RegActionSpec
                {
                    Hive = "HKCU",
                    SubKey = testSubKey,
                    ValueName = "ExistingStr",
                    Kind = RegistryValueKind.String,
                    TargetValue = "new_val",
                    DefaultUndoValue = "default_val"
                });

                Assert(OptimizerEngine.ApplyTweak(tweakExisting, out err), "Case B ApplyTweak failed: " + err);
                Assert(OptimizerEngine.IsTweakApplied(tweakExisting), "Case B IsTweakApplied must be true");

                Assert(OptimizerEngine.UndoTweak(tweakExisting, out err), "Case B UndoTweak failed: " + err);
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(testSubKey, false))
                {
                    Assert(k != null, "Case B subkey must exist");
                    AssertEqual(77, Convert.ToInt32(k.GetValue("ExistingDword")), "Case B ExistingDword restored");
                    Assert(k.GetValueKind("ExistingDword") == RegistryValueKind.DWord, "Case B DWord kind preserved");
                    AssertEqual("orig_val", Convert.ToString(k.GetValue("ExistingStr")), "Case B ExistingStr restored");
                    Assert(k.GetValueKind("ExistingStr") == RegistryValueKind.String, "Case B String kind preserved");
                }

                // Case C: No snapshot + DeleteOnUndoIfNoSnapshot = true -> Undo deletes value cleanly
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(testSubKey))
                {
                    k.SetValue("OverrideVal", 1, RegistryValueKind.DWord);
                }
                SystemTweak tweakNoSnap = new SystemTweak { Id = "ut_nosnap", RequiresAdmin = false };
                tweakNoSnap.Actions.Add(new RegActionSpec
                {
                    Hive = "HKCU",
                    SubKey = testSubKey,
                    ValueName = "OverrideVal",
                    Kind = RegistryValueKind.DWord,
                    TargetValue = 1,
                    DefaultUndoValue = 0,
                    DeleteOnUndoIfNoSnapshot = true
                });
                Assert(OptimizerEngine.UndoTweak(tweakNoSnap, out err), "Case C UndoTweak failed: " + err);
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(testSubKey, false))
                {
                    Assert(k == null || k.GetValue("OverrideVal", null) == null, "Case C must delete value when DeleteOnUndoIfNoSnapshot is true");
                }
            }
            finally
            {
                try { Registry.CurrentUser.DeleteSubKeyTree(testSubKey, false); } catch { }
            }
        }

        // 4. Atomic JSON & .corrupt Recovery
        private static void TestAtomicJsonAndCorruptRecovery()
        {
            string probePath = Path.Combine(StorageManager.BaseDir, "atomic_probe.json");
            string utf8Sample = "{\"msg\":\"ğüşıöçĞÜŞİÖÇ العربية 中文\"}";
            Assert(StorageManager.WriteTextAtomic(probePath, "{\"v\":1}"), "Initial WriteTextAtomic failed");
            Assert(File.Exists(probePath), "Initial file missing");
            Assert(StorageManager.WriteTextAtomic(probePath, utf8Sample), "Overwrite WriteTextAtomic failed");
            Assert(File.Exists(probePath + ".bak"), "Backup .bak file must exist on overwrite");
            AssertEqual(utf8Sample, File.ReadAllText(probePath, Encoding.UTF8), "UTF-8 round-trip mismatch");

            string cfgPath = Path.Combine(StorageManager.BaseDir, "config.json");
            File.WriteAllText(cfgPath, "{ broken json", Encoding.UTF8);
            AppConfig cfg = StorageManager.LoadConfig();
            Assert(cfg != null, "LoadConfig must return safe default on corrupt JSON");
            string[] cfgCorrupts = Directory.GetFiles(StorageManager.BaseDir, "config.json.corrupt-*");
            Assert(cfgCorrupts.Length >= 1, "config.json.corrupt-* backup must be created");

            string regBkPath = Path.Combine(StorageManager.SnapshotsDir, "registry_state_backup.json");
            File.WriteAllText(regBkPath, "[not valid json", Encoding.UTF8);
            Dictionary<string, RegistryBackupEntry> bk = StorageManager.LoadRegistryBackups();
            Assert(bk != null && bk.Count == 0, "LoadRegistryBackups must return empty dict on corrupt JSON");
            string[] bkCorrupts = Directory.GetFiles(StorageManager.SnapshotsDir, "registry_state_backup.json.corrupt-*");
            Assert(bkCorrupts.Length >= 1, "registry_state_backup.json.corrupt-* backup must be created");
        }

        // 5. HTML XSS Escaping (SecurityElement.Escape)
        private static void TestHtmlReportXssEscaping()
        {
            string payload = "<script>alert('xss')</script>&\"'";
            HardwareSnapshot snap = new HardwareSnapshot
            {
                OsSummary = "Win " + payload,
                CpuName = "CPU " + payload,
                GpuSummary = "GPU " + payload
            };
            SystemHealthReport rep = new SystemHealthReport
            {
                OverallScore = 88,
                Grade = "A" + payload,
                MemoryScore = 90,
                ThermalPowerScore = 90,
                DiskScore = 85,
                SecurityScore = 95,
                StartupTweakScore = 80
            };
            rep.Issues.Add(new AuditIssueItem
            {
                Pillar = "Pillar " + payload,
                Severity = "Sev " + payload,
                Title = "Title " + payload,
                Recommendation = "Rec " + payload
            });

            string healthHtmlPath = AutopilotAndAuditEngine.ExportHtmlHealthReport(rep, snap);
            Assert(File.Exists(healthHtmlPath), "ExportHtmlHealthReport file missing");
            string healthHtml = File.ReadAllText(healthHtmlPath, Encoding.UTF8);
            Assert(healthHtml.IndexOf("<script>", StringComparison.OrdinalIgnoreCase) < 0, "Raw <script> leaked in Health HTML");
            Assert(healthHtml.IndexOf("&lt;script&gt;", StringComparison.Ordinal) >= 0, "Escaped &lt;script&gt; missing in Health HTML");

            string techHtmlPath = SystemExtraTools.ExportTechnicianCustomerReport("Shop " + payload, "Client " + payload, rep, snap);
            Assert(File.Exists(techHtmlPath), "ExportTechnicianCustomerReport file missing");
            string techHtml = File.ReadAllText(techHtmlPath, Encoding.UTF8);
            Assert(techHtml.IndexOf("<script>", StringComparison.OrdinalIgnoreCase) < 0, "Raw <script> leaked in Technician HTML");
            Assert(techHtml.IndexOf("&lt;script&gt;", StringComparison.Ordinal) >= 0, "Escaped &lt;script&gt; missing in Technician HTML");
        }

        // 6. 8-Language Localization, Version Parser & NTFS Junction Guard
        private static void TestLocalizationVersionAndJunction()
        {
            string origLang = Loc.CurrentLang;
            try
            {
                AssertEqual(8, Loc.SupportedLanguages.Length, "SupportedLanguages count");
                string[] keysToCheck = new string[]
                {
                    "hdr_cpu", "nav_0", "nav_1", "nav_4", "nav_12",
                    "autopilot_on", "autopilot_off", "cli_ref_block"
                };

                for (int i = 0; i < Loc.SupportedLanguages.Length; i++)
                {
                    string code = Loc.SupportedLanguages[i].Code;
                    Loc.SetLanguage(code);
                    Assert(Loc.IsRtl == string.Equals(code, "ar", StringComparison.OrdinalIgnoreCase), "IsRtl mismatch for " + code);

                    for (int k = 0; k < keysToCheck.Length; k++)
                    {
                        string val = Loc.K(keysToCheck[k]);
                        Assert(!string.IsNullOrWhiteSpace(val) && !string.Equals(val, keysToCheck[k], StringComparison.Ordinal),
                               "Missing localized key " + keysToCheck[k] + " for " + code);
                    }

                    string offLabel = Loc.K("autopilot_off");
                    Assert(offLabel.StartsWith("○", StringComparison.Ordinal), "autopilot_off must start with ○ for " + code);
                }
            }
            finally
            {
                Loc.SetLanguage(origLang);
            }

            Assert(SystemExtraTools.IsNewerVersion("v2.4.4", "v2.4.3"), "v2.4.4 must be newer than v2.4.3");
            Assert(!SystemExtraTools.IsNewerVersion("v2.4.3", "v2.4.3"), "v2.4.3 must not be newer than v2.4.3");
            Assert(!SystemExtraTools.IsNewerVersion("v2.4.2", "v2.4.3"), "v2.4.2 must not be newer than v2.4.3");
            Assert(SystemExtraTools.IsNewerVersion("v2.5.0-rc.1", "v2.4.3"), "v2.5.0-rc.1 must be newer than v2.4.3");

            // Isolated NTFS Junction Guard Test
            string victimDir = Path.Combine(_tempBaseDir, "junc_victim");
            string cacheDir = Path.Combine(_tempBaseDir, "junc_cache");
            string juncLink = Path.Combine(cacheDir, "link_to_victim");
            Directory.CreateDirectory(victimDir);
            Directory.CreateDirectory(cacheDir);
            string victimFile = Path.Combine(victimDir, "keep.txt");
            string junkFile = Path.Combine(cacheDir, "junk.tmp");
            File.WriteAllText(victimFile, "important", Encoding.UTF8);
            File.WriteAllText(junkFile, "disposable", Encoding.UTF8);

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c mklink /J \"" + juncLink + "\" \"" + victimDir + "\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                Assert(p.WaitForExit(10000), "mklink /J timed out");
                AssertEqual(0, p.ExitCode, "mklink /J setup exit code");
            }
            Assert(File.Exists(Path.Combine(juncLink, "keep.txt")), "Junction setup verification");

            DiskCategoryItem cat = new DiskCategoryItem
            {
                Id = "ut_cache",
                IsSelected = true
            };
            cat.TargetFolders.Add(cacheDir);
            List<DiskCategoryItem> cats = new List<DiskCategoryItem> { cat };

            DiskCleanupEngine.ScanCategories(cats);
            AssertEqual(1, cat.ScannedFileCount, "ScanCategories must not count files across junction");

            int deletedFiles;
            DiskCleanupEngine.CleanSelected(cats, out deletedFiles);
            Assert(!File.Exists(junkFile), "Ordinary junk.tmp must be deleted");
            Assert(File.Exists(victimFile), "REGRESSION: CleanSelected followed NTFS junction and deleted victim file");
        }

        // 7. Onboarding Guide, Simple Sidebar Defaults & Zero-GitHub Feedback Client
        private static void TestOnboardingSimpleModeAndFeedback()
        {
            AppConfig fresh = new AppConfig();
            Assert(!fresh.GuideSeen, "Default GuideSeen must be false for first-launch guide");
            Assert(!fresh.ExpertSidebarMode, "Default ExpertSidebarMode must be false for Simple Mode");

            string json;
            string err;
            Assert(!FeedbackClient.BuildPayloadJson("pulsewin11_tab_0", "suggestion", "  ", "", false, "Win11", out json, out err),
                   "Blank feedback message must be rejected");

            Assert(FeedbackClient.BuildPayloadJson("pulsewin11_tab_0", "suggestion", "Çok sade ve güzel olmuş!", "test@example.com", false, "Windows 11 SecretBuild", out json, out err),
                   "Valid feedback without diag must succeed: " + err);
            Assert(json.IndexOf("SecretBuild", StringComparison.Ordinal) < 0, "OS summary must NOT be included when includeDiag is false");
            Assert(json.IndexOf("PulseWin11", StringComparison.Ordinal) >= 0, "content_id PulseWin11 missing");

            Assert(FeedbackClient.BuildPayloadJson("pulsewin11_tab_0", "bug", "Fan düğmesi harika", "", true, "Windows 11 26H2", out json, out err),
                   "Valid feedback with diag must succeed: " + err);
            Assert(json.IndexOf("Windows 11 26H2", StringComparison.Ordinal) >= 0, "OS summary must be included when includeDiag is true");

            Assert(FeedbackClient.SaveOfflineOutbox(json), "SaveOfflineOutbox must succeed in isolated temp dir");
            Assert(File.Exists(FeedbackClient.OutboxPath), "feedback_outbox.json must exist in isolated OverrideBaseDir");

            // Verify DeflateStream 8-language dictionary & _trMap auto-translation
            string prevLang = Loc.CurrentLang;
            try
            {
                string[] langs = new string[] { "tr", "en", "ar", "de", "es", "fr", "ru", "zh" };
                for (int i = 0; i < langs.Length; i++)
                {
                    Loc.CurrentLang = langs[i];
                    Assert(!string.IsNullOrEmpty(Loc.K("hdr_cpu")), "Deflate key hdr_cpu empty for " + langs[i]);
                    Assert(!string.IsNullOrEmpty(Loc.K("cli_ref_block")), "Deflate key cli_ref_block empty for " + langs[i]);
                    Assert(!string.IsNullOrEmpty(Loc.K("ux_g1_t")), "Deflate key ux_g1_t empty for " + langs[i]);
                    Assert(!string.IsNullOrEmpty(Loc.K("ux_fb_t")), "Deflate key ux_fb_t empty for " + langs[i]);
                    Assert(Loc.K("cli_ref_block").IndexOf('\n') > 0, "Escaped newline not restored in cli_ref_block for " + langs[i]);
                }
                Loc.CurrentLang = "de";
                string deTitle = Loc.T("👋 Hoş Geldiniz! Tek Bakışta Bilgisayarınızın Sağlığı", "👋 Welcome! Your PC Health at a Glance");
                Assert(deTitle.IndexOf("Willkommen", StringComparison.OrdinalIgnoreCase) >= 0, "_trMap must resolve German guide title, got: " + deTitle);
                Loc.CurrentLang = "zh";
                string zhFb = Loc.T("💬 Bize Yazın — Üyelik veya GitHub Gerekmez", "💬 Send Feedback — No Login or GitHub Needed");
                Assert(zhFb.IndexOf("反馈", StringComparison.Ordinal) >= 0, "_trMap must resolve Chinese feedback title, got: " + zhFb);
                Loc.CurrentLang = "fr";
                string frSend = Loc.T("📨 Gönder", "📨 Send Feedback");
                Assert(frSend.IndexOf("Envoyer", StringComparison.Ordinal) >= 0, "_trMap must resolve French send button, got: " + frSend);
            }
            finally
            {
                Loc.CurrentLang = prevLang;
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
            try
            {
                // Remove any junctions first so Directory.Delete never follows them
                string[] dirs = Directory.GetDirectories(path, "*", SearchOption.AllDirectories);
                for (int i = dirs.Length - 1; i >= 0; i--)
                {
                    try
                    {
                        if ((File.GetAttributes(dirs[i]) & FileAttributes.ReparsePoint) != 0)
                        {
                            Directory.Delete(dirs[i], false);
                        }
                    }
                    catch { }
                }
                Directory.Delete(path, true);
            }
            catch { }
        }
    }
}
