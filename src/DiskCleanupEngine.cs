using System;
using System.Collections.Generic;
using System.IO;

namespace PulseWin11
{
    public class DiskCategoryItem
    {
        public string Id { get; set; }
        public string TitleTr { get; set; }
        public string TitleEn { get; set; }
        public string DescTr { get; set; }
        public string DescEn { get; set; }
        public List<string> TargetFolders { get; set; }
        public string FilePattern { get; set; }
        public bool IsRecycleBin { get; set; }
        public bool IsSelected { get; set; }
        public long ScannedBytes { get; set; }
        public int ScannedFileCount { get; set; }

        public DiskCategoryItem()
        {
            TargetFolders = new List<string>();
            FilePattern = "*";
            IsSelected = true;
        }
    }

    public class LargeFolderItem
    {
        public string FolderName { get; set; }
        public string FullPath { get; set; }
        public long SizeBytes { get; set; }
    }

    public class DriveSummaryInfo
    {
        public string Name { get; set; }
        public string Label { get; set; }
        public long TotalBytes { get; set; }
        public long FreeBytes { get; set; }
        public int UsedPercent { get; set; }
    }

    public static class DiskCleanupEngine
    {
        public static List<DriveSummaryInfo> GetDrives()
        {
            List<DriveSummaryInfo> list = new List<DriveSummaryInfo>();
            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                for (int i = 0; i < drives.Length; i++)
                {
                    DriveInfo d = drives[i];
                    if (d.IsReady && d.DriveType == DriveType.Fixed)
                    {
                        long used = d.TotalSize - d.AvailableFreeSpace;
                        int pct = d.TotalSize > 0 ? (int)((used * 100L) / d.TotalSize) : 0;
                        list.Add(new DriveSummaryInfo
                        {
                            Name = d.Name,
                            Label = string.IsNullOrWhiteSpace(d.VolumeLabel) ? Loc.T("Yerel Disk", "Local Disk") : d.VolumeLabel,
                            TotalBytes = d.TotalSize,
                            FreeBytes = d.AvailableFreeSpace,
                            UsedPercent = pct
                        });
                    }
                }
            }
            catch { }
            return list;
        }

        public static List<DiskCategoryItem> BuildCategories()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string progData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

            List<DiskCategoryItem> cats = new List<DiskCategoryItem>();

            DiskCategoryItem userTemp = new DiskCategoryItem
            {
                Id = "user_temp",
                TitleTr = "Kullanıcı Geçici Dosyaları (%TEMP%)",
                TitleEn = "User Temporary Files (%TEMP%)",
                DescTr = "Uygulama kurulum ve çalışma sırasında kalan geçici önbellek dosyaları",
                DescEn = "Leftover temporary installer and app runtime files",
                IsSelected = true
            };
            userTemp.TargetFolders.Add(Path.GetTempPath());
            cats.Add(userTemp);

            DiskCategoryItem winTemp = new DiskCategoryItem
            {
                Id = "win_temp",
                TitleTr = "Windows Sistem Temp Klasörü",
                TitleEn = "Windows System Temp Folder",
                DescTr = "C:\\Windows\\Temp altındaki sistem geçici dosyaları",
                DescEn = "System-wide temporary files under C:\\Windows\\Temp",
                IsSelected = true
            };
            winTemp.TargetFolders.Add(Path.Combine(winDir, "Temp"));
            cats.Add(winTemp);

            DiskCategoryItem wuCache = new DiskCategoryItem
            {
                Id = "wu_cache",
                TitleTr = "Windows Update İndirme Artıkları",
                TitleEn = "Windows Update Download Cache",
                DescTr = "Kurulmuş güncellemelerden geriye kalan SoftwareDistribution paketleri",
                DescEn = "Downloaded update packages under SoftwareDistribution\\Download",
                IsSelected = false
            };
            wuCache.TargetFolders.Add(Path.Combine(winDir, @"SoftwareDistribution\Download"));
            cats.Add(wuCache);

            DiskCategoryItem crashDumps = new DiskCategoryItem
            {
                Id = "wer_dumps",
                TitleTr = "Hata Raporları ve Çökme Dökümleri (WER / CrashDumps)",
                TitleEn = "Error Reports & Crash Dumps (WER / Minidumps)",
                DescTr = "Eski uygulama çökme dökümleri (.dmp) ve Windows Hata Raporlama arşivleri",
                DescEn = "Old crash dump files and Windows Error Reporting queues",
                IsSelected = true
            };
            crashDumps.TargetFolders.Add(Path.Combine(localApp, "CrashDumps"));
            crashDumps.TargetFolders.Add(Path.Combine(localApp, @"Microsoft\Windows\WER"));
            crashDumps.TargetFolders.Add(Path.Combine(progData, @"Microsoft\Windows\WER"));
            crashDumps.TargetFolders.Add(Path.Combine(winDir, "Minidump"));
            cats.Add(crashDumps);

            DiskCategoryItem gpuShaders = new DiskCategoryItem
            {
                Id = "gpu_shaders",
                TitleTr = "Ekran Kartı (DirectX / NVIDIA / Intel) Shader Önbelleği",
                TitleEn = "GPU Shader Caches (DirectX / NVIDIA / Intel)",
                DescTr = "Eski oyun ve grafik gölgelendirici önbellekleri (temizlenince oyunlar ilk açılışta yeniden derler)",
                DescEn = "Compiled shader caches (games rebuild shaders on next launch if cleared)",
                IsSelected = false
            };
            gpuShaders.TargetFolders.Add(Path.Combine(localApp, "D3DSCache"));
            gpuShaders.TargetFolders.Add(Path.Combine(localApp, @"NVIDIA\DXCache"));
            gpuShaders.TargetFolders.Add(Path.Combine(localApp, @"NVIDIA\GLCache"));
            cats.Add(gpuShaders);

            DiskCategoryItem thumbCache = new DiskCategoryItem
            {
                Id = "thumb_cache",
                TitleTr = "Küçük Resim (Thumbnail) Önbelleği",
                TitleEn = "Explorer Thumbnail Cache",
                DescTr = "Dosya Gezgini thumbcache_*.db dosyaları (kilitli olmayanlar güvenle temizlenir)",
                DescEn = "Explorer thumbnail cache databases",
                FilePattern = "thumbcache_*.db",
                IsSelected = false
            };
            thumbCache.TargetFolders.Add(Path.Combine(localApp, @"Microsoft\Windows\Explorer"));
            cats.Add(thumbCache);

            DiskCategoryItem browserCache = new DiskCategoryItem
            {
                Id = "browser_cache",
                TitleTr = "Tarayıcı Önbellekleri (Chrome / Edge / Brave — Şifre ve Çerezlere Dokunmaz!)",
                TitleEn = "Browser Media/Code Caches (Chrome / Edge / Brave — Keeps Logins & Cookies!)",
                DescTr = "Yalnızca Cache ve Code Cache klasörlerini temizler; oturumlarınız, şifreleriniz ve geçmişiniz korunur.",
                DescEn = "Cleans ONLY Cache & Code Cache; never touches cookies, saved passwords, or history.",
                IsSelected = true
            };
            browserCache.TargetFolders.Add(Path.Combine(localApp, @"Google\Chrome\User Data\Default\Cache"));
            browserCache.TargetFolders.Add(Path.Combine(localApp, @"Google\Chrome\User Data\Default\Code Cache"));
            browserCache.TargetFolders.Add(Path.Combine(localApp, @"Microsoft\Edge\User Data\Default\Cache"));
            browserCache.TargetFolders.Add(Path.Combine(localApp, @"Microsoft\Edge\User Data\Default\Code Cache"));
            browserCache.TargetFolders.Add(Path.Combine(localApp, @"BraveSoftware\Brave-Browser\User Data\Default\Cache"));
            cats.Add(browserCache);

            return cats;
        }

        public static void ScanCategories(List<DiskCategoryItem> categories)
        {
            foreach (DiskCategoryItem cat in categories)
            {
                long bytes = 0;
                int count = 0;
                foreach (string folder in cat.TargetFolders)
                {
                    if (Directory.Exists(folder))
                    {
                        AccumulateFolder(folder, cat.FilePattern, ref bytes, ref count, 0);
                    }
                }
                cat.ScannedBytes = bytes;
                cat.ScannedFileCount = count;
            }
        }

        // A junction or symbolic link inside a temp folder can point anywhere on disk.
        // C:\Windows\Temp is writable by standard users, so following such a link while
        // running elevated would let any local process redirect the cleanup to files it
        // could not delete itself. Reparse points are therefore never entered.
        // If the attributes cannot be read, the path is treated as unsafe and skipped.
        private static bool IsReparsePoint(string path)
        {
            try
            {
                return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
            }
            catch
            {
                return true;
            }
        }

        private static void AccumulateFolder(string path, string pattern, ref long bytes, ref int count, int depth)
        {
            if (depth > 8) return;
            if (IsReparsePoint(path)) return;
            try
            {
                string[] files = Directory.GetFiles(path, string.IsNullOrEmpty(pattern) ? "*" : pattern);
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(files[i]);
                        bytes += fi.Length;
                        count++;
                    }
                    catch { }
                }

                if (string.IsNullOrEmpty(pattern) || pattern == "*")
                {
                    string[] dirs = Directory.GetDirectories(path);
                    for (int i = 0; i < dirs.Length; i++)
                    {
                        AccumulateFolder(dirs[i], pattern, ref bytes, ref count, depth + 1);
                    }
                }
            }
            catch { }
        }

        public static long CleanSelected(List<DiskCategoryItem> categories, out int deletedFiles)
        {
            long freed = 0;
            deletedFiles = 0;

            foreach (DiskCategoryItem cat in categories)
            {
                if (!cat.IsSelected) continue;
                foreach (string folder in cat.TargetFolders)
                {
                    if (Directory.Exists(folder))
                    {
                        DeleteInFolder(folder, cat.FilePattern, ref freed, ref deletedFiles, 0, false);
                    }
                }
            }

            StorageManager.Config.TotalDiskFreedBytes += freed;
            StorageManager.SaveConfig();
            return freed;
        }

        private static void DeleteInFolder(string path, string pattern, ref long freed, ref int deletedFiles, int depth, bool removeSelfDir)
        {
            if (depth > 8) return;
            if (IsReparsePoint(path)) return;
            try
            {
                string[] files = Directory.GetFiles(path, string.IsNullOrEmpty(pattern) ? "*" : pattern);
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(files[i]);
                        long len = fi.Length;
                        File.Delete(files[i]);
                        freed += len;
                        deletedFiles++;
                    }
                    catch { } // Locked/in-use files are safely skipped
                }

                if (string.IsNullOrEmpty(pattern) || pattern == "*")
                {
                    string[] dirs = Directory.GetDirectories(path);
                    for (int i = 0; i < dirs.Length; i++)
                    {
                        DeleteInFolder(dirs[i], pattern, ref freed, ref deletedFiles, depth + 1, true);
                    }
                }

                if (removeSelfDir)
                {
                    try
                    {
                        if (Directory.GetFiles(path).Length == 0 && Directory.GetDirectories(path).Length == 0)
                        {
                            Directory.Delete(path, false);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        // BONUS UPGRADE OVER HFIX: Fast Large Folder Analyzer for C:\ User & AppData Hogs
        public static List<LargeFolderItem> ScanTopUserSpaceHogs()
        {
            List<LargeFolderItem> results = new List<LargeFolderItem>();
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roamingApp = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            List<string> probeRoots = new List<string>();
            probeRoots.Add(Path.Combine(userProfile, "Downloads"));
            probeRoots.Add(Path.Combine(userProfile, "Desktop"));
            probeRoots.Add(Path.Combine(userProfile, "Videos"));

            try
            {
                if (Directory.Exists(localApp))
                {
                    string[] sub = Directory.GetDirectories(localApp);
                    for (int i = 0; i < sub.Length; i++) probeRoots.Add(sub[i]);
                }
                if (Directory.Exists(roamingApp))
                {
                    string[] sub = Directory.GetDirectories(roamingApp);
                    for (int i = 0; i < sub.Length; i++) probeRoots.Add(sub[i]);
                }
            }
            catch { }

            foreach (string dir in probeRoots)
            {
                if (!Directory.Exists(dir)) continue;
                long bytes = 0;
                int cnt = 0;
                AccumulateFolder(dir, "*", ref bytes, ref cnt, 0);
                if (bytes >= 100L * 1048576L) // >= 100 MB
                {
                    results.Add(new LargeFolderItem
                    {
                        FolderName = Path.GetFileName(dir),
                        FullPath = dir,
                        SizeBytes = bytes
                    });
                }
            }

            results.Sort(delegate(LargeFolderItem a, LargeFolderItem b) { return b.SizeBytes.CompareTo(a.SizeBytes); });
            if (results.Count > 12) results.RemoveRange(12, results.Count - 12);
            return results;
        }
    }
}
