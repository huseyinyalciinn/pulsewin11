using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace PulseWin11
{
    public static class Loc
    {
        public static bool IsEnglish = false;

        public static event Action LanguageChanged;

        public static string T(string tr, string en)
        {
            return IsEnglish ? en : tr;
        }

        public static void ToggleLanguage()
        {
            IsEnglish = !IsEnglish;
            if (LanguageChanged != null)
            {
                LanguageChanged();
            }
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes >= 1073741824L)
                return string.Format("{0:0.0} GB", bytes / 1073741824.0);
            if (bytes >= 1048576L)
                return string.Format("{0:0.0} MB", bytes / 1048576.0);
            if (bytes >= 1024L)
                return string.Format("{0:0} KB", bytes / 1024.0);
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
            catch
            {
                return false;
            }
        }

        public static bool RestartAsAdmin()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public class AppConfig
    {
        public bool IsEnglish { get; set; }
        public bool AutoRamCleanEnabled { get; set; }
        public int AutoRamThresholdPercent { get; set; }
        public bool AutoPowerOnBatterySilent { get; set; }
        public long TotalDiskFreedBytes { get; set; }
        public long TotalRamFreedBytes { get; set; }
        public List<string> TrustedPaths { get; set; }

        public AppConfig()
        {
            IsEnglish = false;
            AutoRamCleanEnabled = false;
            AutoRamThresholdPercent = 90;
            AutoPowerOnBatterySilent = true;
            TotalDiskFreedBytes = 0;
            TotalRamFreedBytes = 0;
            TrustedPaths = new List<string>();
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

        public static string BaseDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PulseWin11");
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

        private static string ConfigPath
        {
            get { return Path.Combine(BaseDir, "config.json"); }
        }

        private static string RegBackupsPath
        {
            get { return Path.Combine(SnapshotsDir, "registry_state_backup.json"); }
        }

        private static string SvcBackupsPath
        {
            get { return Path.Combine(SnapshotsDir, "service_state_backup.json"); }
        }

        private static string QuarantineManifestPath
        {
            get { return Path.Combine(QuarantineDir, "manifest.json"); }
        }

        public static AppConfig Config = LoadConfig();

        public static AppConfig LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string raw = File.ReadAllText(ConfigPath, Encoding.UTF8);
                    AppConfig cfg = _json.Deserialize<AppConfig>(raw);
                    if (cfg != null)
                    {
                        if (cfg.TrustedPaths == null) cfg.TrustedPaths = new List<string>();
                        Loc.IsEnglish = cfg.IsEnglish;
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
                Config.IsEnglish = Loc.IsEnglish;
                File.WriteAllText(ConfigPath, _json.Serialize(Config), Encoding.UTF8);
            }
            catch { }
        }

        public static Dictionary<string, RegistryBackupEntry> LoadRegistryBackups()
        {
            try
            {
                if (File.Exists(RegBackupsPath))
                {
                    string raw = File.ReadAllText(RegBackupsPath, Encoding.UTF8);
                    List<RegistryBackupEntry> list = _json.Deserialize<List<RegistryBackupEntry>>(raw);
                    Dictionary<string, RegistryBackupEntry> dict = new Dictionary<string, RegistryBackupEntry>(StringComparer.OrdinalIgnoreCase);
                    if (list != null)
                    {
                        foreach (RegistryBackupEntry item in list)
                        {
                            dict[item.TweakId + "|" + item.Hive + "|" + item.SubKey + "|" + item.ValueName] = item;
                        }
                    }
                    return dict;
                }
            }
            catch { }
            return new Dictionary<string, RegistryBackupEntry>(StringComparer.OrdinalIgnoreCase);
        }

        public static void SaveRegistryBackups(Dictionary<string, RegistryBackupEntry> dict)
        {
            try
            {
                List<RegistryBackupEntry> list = new List<RegistryBackupEntry>(dict.Values);
                File.WriteAllText(RegBackupsPath, _json.Serialize(list), Encoding.UTF8);
            }
            catch { }
        }

        public static Dictionary<string, ServiceBackupEntry> LoadServiceBackups()
        {
            try
            {
                if (File.Exists(SvcBackupsPath))
                {
                    string raw = File.ReadAllText(SvcBackupsPath, Encoding.UTF8);
                    List<ServiceBackupEntry> list = _json.Deserialize<List<ServiceBackupEntry>>(raw);
                    Dictionary<string, ServiceBackupEntry> dict = new Dictionary<string, ServiceBackupEntry>(StringComparer.OrdinalIgnoreCase);
                    if (list != null)
                    {
                        foreach (ServiceBackupEntry item in list)
                        {
                            dict[item.ServiceName] = item;
                        }
                    }
                    return dict;
                }
            }
            catch { }
            return new Dictionary<string, ServiceBackupEntry>(StringComparer.OrdinalIgnoreCase);
        }

        public static void SaveServiceBackups(Dictionary<string, ServiceBackupEntry> dict)
        {
            try
            {
                List<ServiceBackupEntry> list = new List<ServiceBackupEntry>(dict.Values);
                File.WriteAllText(SvcBackupsPath, _json.Serialize(list), Encoding.UTF8);
            }
            catch { }
        }

        public static List<QuarantineEntry> LoadQuarantineList()
        {
            try
            {
                if (File.Exists(QuarantineManifestPath))
                {
                    string raw = File.ReadAllText(QuarantineManifestPath, Encoding.UTF8);
                    List<QuarantineEntry> list = _json.Deserialize<List<QuarantineEntry>>(raw);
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
                File.WriteAllText(QuarantineManifestPath, _json.Serialize(list), Encoding.UTF8);
            }
            catch { }
        }
    }
}
