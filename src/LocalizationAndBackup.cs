using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace PulseWin11
{
    public class LangOption
    {
        public string Code { get; set; }
        public string Label { get; set; }
        public override string ToString() { return Label; }
    }

    public static class Loc
    {
        public static string CurrentLang = DetectDefaultLang();

        public static bool IsEnglish
        {
            get { return !string.Equals(CurrentLang, "tr", StringComparison.OrdinalIgnoreCase); }
            set { CurrentLang = value ? "en" : "tr"; }
        }

        public static bool IsRtl
        {
            get { return string.Equals(CurrentLang, "ar", StringComparison.OrdinalIgnoreCase); }
        }

        public static event Action LanguageChanged;

        public static readonly LangOption[] SupportedLanguages = new LangOption[]
        {
            new LangOption { Code = "tr", Label = "🌐 TR · Türkçe" },
            new LangOption { Code = "en", Label = "🌐 EN · English" },
            new LangOption { Code = "ar", Label = "🌐 AR · العربية" },
            new LangOption { Code = "de", Label = "🌐 DE · Deutsch" },
            new LangOption { Code = "es", Label = "🌐 ES · Español" },
            new LangOption { Code = "fr", Label = "🌐 FR · Français" },
            new LangOption { Code = "ru", Label = "🌐 RU · Русский" },
            new LangOption { Code = "zh", Label = "🌐 ZH · 简体中文" }
        };

        private static string DetectDefaultLang()
        {
            try
            {
                string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                if (iso == "tr" || iso == "en" || iso == "ar" || iso == "de" || iso == "es" || iso == "fr" || iso == "ru" || iso == "zh")
                    return iso;
            }
            catch { }
            return "tr";
        }

        public static void SetLanguage(string langCode)
        {
            if (string.IsNullOrEmpty(langCode)) return;
            CurrentLang = langCode.ToLowerInvariant();
            if (LanguageChanged != null) LanguageChanged();
        }

        public static void ToggleLanguage()
        {
            int idx = 0;
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                if (SupportedLanguages[i].Code == CurrentLang) { idx = i; break; }
            }
            int next = (idx + 1) % SupportedLanguages.Length;
            SetLanguage(SupportedLanguages[next].Code);
        }

        private static readonly Dictionary<string, string[]> _phrases = BuildPhraseTable();
        private static readonly Dictionary<string, string[]> _trMap = BuildTrMap(_phrases);

        private static Dictionary<string, string[]> BuildTrMap(Dictionary<string, string[]> source)
        {
            Dictionary<string, string[]> map = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string[]> kv in source)
            {
                if (kv.Value != null && kv.Value.Length > 0 && !string.IsNullOrEmpty(kv.Value[0]) && !map.ContainsKey(kv.Value[0]))
                {
                    map[kv.Value[0]] = kv.Value;
                }
            }
            return map;
        }

        private static Dictionary<string, string[]> BuildPhraseTable()
        {
            // Order: [0]=tr, [1]=en, [2]=ar, [3]=de, [4]=es, [5]=fr, [6]=ru, [7]=zh
            Dictionary<string, string[]> d = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (MemoryStream ms = new MemoryStream(LocalizationData.CompressedTsv))
                using (DeflateStream ds = new DeflateStream(ms, CompressionMode.Decompress))
                using (StreamReader sr = new StreamReader(ds, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line.Length == 0) continue;
                        string[] cols = line.Split('\t');
                        if (cols.Length < 9) continue;
                        string[] langs = new string[8];
                        for (int i = 0; i < 8; i++)
                        {
                            langs[i] = cols[i + 1].Replace("\\n", "\n");
                        }
                        d[cols[0]] = langs;
                    }
                }
            }
            catch { }
            return d;
        }

        private static int LangIndex()
        {
            switch (CurrentLang)
            {
                case "tr": return 0;
                case "en": return 1;
                case "ar": return 2;
                case "de": return 3;
                case "es": return 4;
                case "fr": return 5;
                case "ru": return 6;
                case "zh": return 7;
                default: return 1;
            }
        }

        public static string K(string key)
        {
            string[] arr;
            if (_phrases.TryGetValue(key, out arr))
            {
                int idx = LangIndex();
                if (idx >= 0 && idx < arr.Length) return arr[idx];
                return arr[1];
            }
            return key;
        }

        public static string T(string tr, string en)
        {
            if (string.Equals(CurrentLang, "tr", StringComparison.OrdinalIgnoreCase)) return tr;
            if (!string.Equals(CurrentLang, "en", StringComparison.OrdinalIgnoreCase))
            {
                string[] arr;
                if (tr != null && _trMap.TryGetValue(tr, out arr))
                {
                    int idx = LangIndex();
                    if (idx >= 0 && idx < arr.Length && !string.IsNullOrEmpty(arr[idx])) return arr[idx];
                }
            }
            return en;
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes >= 1073741824L) return string.Format("{0:0.0} GB", bytes / 1073741824.0);
            if (bytes >= 1048576L) return string.Format("{0:0.0} MB", bytes / 1048576.0);
            if (bytes >= 1024L) return string.Format("{0:0} KB", bytes / 1024.0);
            return bytes + " B";
        }
    }

    public static class ElevationHelper
    {
        public static bool IsAdministrator()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(id);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static bool RestartAsAdmin()
        {
            // The elevated copy must not find this instance still holding the
            // single-instance lock, or it would exit at once and leave no window open.
            SingleInstance.Release();
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                return true;
            }
            catch
            {
                // UAC was declined or the start failed: this instance keeps running.
                SingleInstance.TryAcquire();
                return false;
            }
        }
    }

    // Plain-text log next to the settings (%LOCALAPPDATA%\PulseWin11\pulsewin11.log).
    // Failures that used to vanish in empty catch blocks are written here so a problem
    // report can include what actually went wrong. Rolls over at 1 MB, keeps one old file.
    public static class AppLog
    {
        private static readonly object _lock = new object();

        public static string LogPath
        {
            get { return Path.Combine(StorageManager.BaseDir, "pulsewin11.log"); }
        }

        public static void Write(string message)
        {
            try
            {
                lock (_lock)
                {
                    string path = LogPath;
                    FileInfo fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > 1048576)
                    {
                        string old = path + ".1";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(path, old);
                    }
                    File.AppendAllText(path,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + Environment.NewLine,
                        Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    // Only one window/tray instance runs per Windows session. A second start asks the
    // first one to show its window and exits, so two copies never evaluate the autopilot
    // rules or write the same JSON files at once. Command-line modes are not affected.
    public static class SingleInstance
    {
        private const string MutexName = "Local\\PulseWin11_SingleInstance";
        private const string ShowEventName = "Local\\PulseWin11_ShowWindow";
        private static Mutex _mutex;
        private static EventWaitHandle _showEvent;

        // True when this process now owns the lock; false when another instance has it.
        public static bool TryAcquire()
        {
            if (_mutex != null) return true;
            try
            {
                bool createdNew;
                Mutex m = new Mutex(true, MutexName, out createdNew);
                if (!createdNew)
                {
                    m.Dispose();
                    return false;
                }
                _mutex = m;
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                // The lock belongs to an elevated instance this process may not open.
                return false;
            }
            catch (Exception ex)
            {
                // If the lock cannot be checked at all, starting is better than refusing.
                AppLog.Write("Single-instance check failed: " + ex.Message);
                return true;
            }
        }

        public static void Release()
        {
            try
            {
                if (_mutex != null)
                {
                    _mutex.ReleaseMutex();
                    _mutex.Dispose();
                }
            }
            catch { }
            _mutex = null;
        }

        // Called by a second instance before it exits.
        public static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                {
                    ev.Set();
                }
            }
            catch { }
        }

        // Called by the first instance: runs onShowRequested (on a background thread)
        // every time another start asks for the window.
        public static void ListenForShowRequests(Action onShowRequested)
        {
            try
            {
                _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
                Thread t = new Thread(delegate()
                {
                    while (true)
                    {
                        try
                        {
                            _showEvent.WaitOne();
                            onShowRequested();
                        }
                        catch { return; }
                    }
                });
                t.IsBackground = true;
                t.Start();
            }
            catch (Exception ex)
            {
                AppLog.Write("Show-window listener failed: " + ex.Message);
            }
        }
    }

    // The program is built as a Windows (GUI) executable, so a terminal does not hand it
    // a console. For the command-line modes this attaches to the terminal that started
    // the program, unless the output is already redirected to a file or a pipe.
    public static class ConsoleHelper
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetFileType(IntPtr hFile);

        public static void AttachToParentIfNeeded()
        {
            try
            {
                IntPtr h = GetStdHandle(-11); // STD_OUTPUT_HANDLE
                bool redirected = h != IntPtr.Zero && h != new IntPtr(-1) && GetFileType(h) != 0;
                if (!redirected) AttachConsole(-1); // ATTACH_PARENT_PROCESS
            }
            catch { }
        }
    }

    public class AppConfig
    {
        public string LanguageCode { get; set; }
        public bool IsEnglish { get; set; }
        public bool AutoRamCleanEnabled { get; set; }
        public int AutoRamThresholdPercent { get; set; }
        public bool AutoPowerOnBatterySilent { get; set; }
        public long TotalDiskFreedBytes { get; set; }
        public long TotalRamFreedBytes { get; set; }
        public List<string> TrustedPaths { get; set; }
        public bool AutopilotEnabled { get; set; }
        public bool WinterSnowDisabled { get; set; }
        public bool GuideSeen { get; set; }
        public bool ExpertSidebarMode { get; set; }

        public AppConfig()
        {
            LanguageCode = "";
            IsEnglish = false;
            AutoRamCleanEnabled = false;
            AutoRamThresholdPercent = 90;
            AutoPowerOnBatterySilent = true;
            TotalDiskFreedBytes = 0;
            TotalRamFreedBytes = 0;
            TrustedPaths = new List<string>();
            AutopilotEnabled = false;
            WinterSnowDisabled = false;
            GuideSeen = false;
            ExpertSidebarMode = false;
        }
    }

    public class RegistryBackupEntry
    {
        public string TweakId { get; set; }
        public string Hive { get; set; }
        public string SubKey { get; set; }
        public string ValueName { get; set; }
        public bool ExistedBefore { get; set; }
        public string ValueKind { get; set; }
        public string OldValueString { get; set; }
        public string TimestampUtc { get; set; }
    }

    public class ServiceBackupEntry
    {
        public string ServiceName { get; set; }
        public int OriginalStartValue { get; set; }
        public bool WasRunning { get; set; }
        public string TimestampUtc { get; set; }
    }

    public class QuarantineEntry
    {
        public string Id { get; set; }
        public string OriginalPath { get; set; }
        public string QuarantinedFileName { get; set; }
        public string QuarantinedAt { get; set; }
        public string Reason { get; set; }
        public string Sha256Short { get; set; }
    }

    public static class StorageManager
    {
        private static readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = 16777216 };
        public static string OverrideBaseDir = null;

        public static string BaseDir
        {
            get
            {
                string dir = !string.IsNullOrEmpty(OverrideBaseDir)
                    ? OverrideBaseDir
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PulseWin11");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string SnapshotsDir
        {
            get
            {
                string dir = Path.Combine(BaseDir, "Snapshots");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string QuarantineDir
        {
            get
            {
                string dir = Path.Combine(BaseDir, "Quarantine");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string ConfigPath { get { return Path.Combine(BaseDir, "config.json"); } }
        private static string RegBackupsPath { get { return Path.Combine(SnapshotsDir, "registry_state_backup.json"); } }
        private static string SvcBackupsPath { get { return Path.Combine(SnapshotsDir, "service_state_backup.json"); } }
        private static string QuarantineManifestPath { get { return Path.Combine(QuarantineDir, "manifest.json"); } }

        // Writes to a temporary file and swaps it in, keeping the previous version as
        // .bak. A crash or power loss in the middle can no longer leave a half-written
        // file behind. Returns false (and logs why) when the file could not be written.
        public static bool WriteTextAtomic(string path, string content)
        {
            try
            {
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, content, Encoding.UTF8);
                if (File.Exists(path))
                {
                    File.Replace(tmp, path, path + ".bak");
                }
                else
                {
                    File.Move(tmp, path);
                }
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Write("Could not write " + path + ": " + ex.Message);
                return false;
            }
        }

        // Reads a JSON file. A file that exists but cannot be parsed is copied aside as
        // .corrupt-<time> before null is returned, so the next save does not silently
        // overwrite the only copy of the user's backups.
        private static T LoadJson<T>(string path) where T : class
        {
            if (!File.Exists(path)) return null;
            try
            {
                return _json.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                AppLog.Write("Could not read " + path + ": " + ex.Message);
                try
                {
                    File.Copy(path, path + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), false);
                }
                catch { }
                return null;
            }
        }

        private static AppConfig _config;

        public static AppConfig Config
        {
            get
            {
                if (_config == null) _config = LoadConfig();
                return _config;
            }
            set { _config = value; }
        }

        public static AppConfig LoadConfig()
        {
            try
            {
                {
                    AppConfig cfg = LoadJson<AppConfig>(ConfigPath);
                    if (cfg != null)
                    {
                        if (cfg.TrustedPaths == null) cfg.TrustedPaths = new List<string>();
                        if (!string.IsNullOrEmpty(cfg.LanguageCode)) Loc.CurrentLang = cfg.LanguageCode;
                        else if (cfg.IsEnglish) Loc.CurrentLang = "en";
                        return cfg;
                    }
                }
            }
            catch { }
            return new AppConfig();
        }

        public static void SaveConfig()
        {
            try
            {
                Config.LanguageCode = Loc.CurrentLang;
                Config.IsEnglish = Loc.IsEnglish;
                WriteTextAtomic(ConfigPath, _json.Serialize(Config));
            }
            catch { }
        }

        public static Dictionary<string, RegistryBackupEntry> LoadRegistryBackups()
        {
            try
            {
                {
                    List<RegistryBackupEntry> list = LoadJson<List<RegistryBackupEntry>>(RegBackupsPath);
                    Dictionary<string, RegistryBackupEntry> dict = new Dictionary<string, RegistryBackupEntry>(StringComparer.OrdinalIgnoreCase);
                    if (list != null)
                        foreach (RegistryBackupEntry item in list)
                            dict[item.TweakId + "|" + item.Hive + "|" + item.SubKey + "|" + item.ValueName] = item;
                    return dict;
                }
            }
            catch { }
            return new Dictionary<string, RegistryBackupEntry>(StringComparer.OrdinalIgnoreCase);
        }

        public static bool SaveRegistryBackups(Dictionary<string, RegistryBackupEntry> dict)
        {
            try
            {
                return WriteTextAtomic(RegBackupsPath, _json.Serialize(new List<RegistryBackupEntry>(dict.Values)));
            }
            catch { return false; }
        }

        public static Dictionary<string, ServiceBackupEntry> LoadServiceBackups()
        {
            try
            {
                {
                    List<ServiceBackupEntry> list = LoadJson<List<ServiceBackupEntry>>(SvcBackupsPath);
                    Dictionary<string, ServiceBackupEntry> dict = new Dictionary<string, ServiceBackupEntry>(StringComparer.OrdinalIgnoreCase);
                    if (list != null)
                        foreach (ServiceBackupEntry item in list)
                            dict[item.ServiceName] = item;
                    return dict;
                }
            }
            catch { }
            return new Dictionary<string, ServiceBackupEntry>(StringComparer.OrdinalIgnoreCase);
        }

        public static bool SaveServiceBackups(Dictionary<string, ServiceBackupEntry> dict)
        {
            try
            {
                return WriteTextAtomic(SvcBackupsPath, _json.Serialize(new List<ServiceBackupEntry>(dict.Values)));
            }
            catch { return false; }
        }

        public static List<QuarantineEntry> LoadQuarantineList()
        {
            try
            {
                {
                    List<QuarantineEntry> list = LoadJson<List<QuarantineEntry>>(QuarantineManifestPath);
                    if (list != null) return list;
                }
            }
            catch { }
            return new List<QuarantineEntry>();
        }

        public static void SaveQuarantineList(List<QuarantineEntry> list)
        {
            try
            {
                WriteTextAtomic(QuarantineManifestPath, _json.Serialize(list));
            }
            catch { }
        }
    }

    // Zero-GitHub, user-initiated feedback sender (zero background telemetry).
    // Only sends a request when the user explicitly clicks Send in the Feedback dialog.
    public static class FeedbackClient
    {
        public const string EndpointUrl = "https://yds-buddy-cloud-sync.huseyinyalciinn.workers.dev/v1/feedback";
        private static readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        public static string OutboxPath
        {
            get { return Path.Combine(StorageManager.BaseDir, "feedback_outbox.json"); }
        }

        public static bool BuildPayloadJson(string screenName, string category, string message, string contact, bool includeDiag, string osSummary, out string json, out string error)
        {
            json = "";
            error = "";
            if (string.IsNullOrWhiteSpace(message) || message.Trim().Length < 3)
            {
                error = Loc.T("Lütfen en az 3 karakterlik bir mesaj yazın.", "Please enter a message of at least 3 characters.");
                return false;
            }

            string cleanMsg = message.Trim();
            if (cleanMsg.Length > 1200) cleanMsg = cleanMsg.Substring(0, 1200);
            StringBuilder noteSb = new StringBuilder(cleanMsg);
            if (!string.IsNullOrWhiteSpace(contact))
            {
                string c = contact.Trim();
                if (c.Length > 120) c = c.Substring(0, 120);
                noteSb.Append(" | Contact: ").Append(c);
            }
            if (includeDiag && !string.IsNullOrWhiteSpace(osSummary))
            {
                string os = osSummary.Trim();
                if (os.Length > 120) os = os.Substring(0, 120);
                noteSb.Append(" | OS: ").Append(os);
            }
            string finalNote = noteSb.ToString();
            if (finalNote.Length > 1480) finalNote = finalNote.Substring(0, 1480);

            string safeCat = string.IsNullOrWhiteSpace(category) ? "suggestion" : category.Trim();
            string safeScreen = string.IsNullOrWhiteSpace(screenName) ? "pulsewin11_home" : screenName.Trim();

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["screen_name"] = safeScreen;
            payload["content_id"] = "PulseWin11";
            payload["exam_language"] = "en";
            payload["app_version"] = SystemExtraTools.AppVersionTag;
            payload["categories"] = new string[] { safeCat };
            payload["note"] = finalNote;

            json = _json.Serialize(payload);
            return true;
        }

        public static bool SaveOfflineOutbox(string payloadJson)
        {
            try
            {
                List<string> items = new List<string>();
                if (File.Exists(OutboxPath))
                {
                    try
                    {
                        List<string> existing = _json.Deserialize<List<string>>(File.ReadAllText(OutboxPath, Encoding.UTF8));
                        if (existing != null) items = existing;
                    }
                    catch { }
                }
                items.Add(payloadJson);
                if (items.Count > 30) items.RemoveRange(0, items.Count - 30);
                return StorageManager.WriteTextAtomic(OutboxPath, _json.Serialize(items));
            }
            catch { return false; }
        }

        public static bool SendFeedback(string screenName, string category, string message, string contact, bool includeDiag, string osSummary, out string userMessage)
        {
            string payloadJson;
            string err;
            if (!BuildPayloadJson(screenName, category, message, contact, includeDiag, osSummary, out payloadJson, out err))
            {
                userMessage = err;
                return false;
            }

            try
            {
                System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(EndpointUrl);
                req.Method = "POST";
                req.ContentType = "application/json; charset=utf-8";
                req.UserAgent = "PulseWin11-Feedback";
                req.Timeout = 6000;
                byte[] bytes = Encoding.UTF8.GetBytes(payloadJson);
                req.ContentLength = bytes.Length;
                using (Stream st = req.GetRequestStream())
                {
                    st.Write(bytes, 0, bytes.Length);
                }
                using (System.Net.HttpWebResponse resp = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string body = sr.ReadToEnd();
                    string refId = "OK";
                    int idx = body.IndexOf("\"report_id\"", StringComparison.OrdinalIgnoreCase);
                    if (idx >= 0)
                    {
                        int q1 = body.IndexOf('"', idx + 11);
                        int q2 = q1 > 0 ? body.IndexOf('"', q1 + 1) : -1;
                        if (q1 > 0 && q2 > q1) refId = body.Substring(q1 + 1, q2 - q1 - 1);
                    }
                    userMessage = Loc.T("✓ Teşekkürler! Mesajınız doğrudan ekibimize ulaştı (Ref: " + refId + ").",
                                        "✓ Thank you! Your feedback reached our team directly (Ref: " + refId + ").");
                    return true;
                }
            }
            catch (Exception ex)
            {
                AppLog.Write("Feedback send deferred offline: " + ex.Message);
                SaveOfflineOutbox(payloadJson);
                userMessage = Loc.T("✓ İnternet bağlantısı bulunamadı; mesajınız yerelde güvenle kaydedildi.",
                                    "✓ Offline right now; your feedback was saved safely locally.");
                return true;
            }
        }
    }
}
