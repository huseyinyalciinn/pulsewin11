using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace PulseWin11
{
    public enum TrustStatus
    {
        SignedTrusted,
        SignedUntrusted,
        Unsigned,
        SystemProtected,
        Missing
    }

    public class SignatureInfo
    {
        public TrustStatus Status { get; set; }
        public string Publisher { get; set; }
        public string StatusBadgeTr { get; set; }
        public string StatusBadgeEn { get; set; }
        public bool IsSuspiciousLocation { get; set; }

        public SignatureInfo()
        {
            Status = TrustStatus.Unsigned;
            Publisher = "";
            StatusBadgeTr = "İmzasız";
            StatusBadgeEn = "Unsigned";
            IsSuspiciousLocation = false;
        }
    }

    public static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                this.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PERFORMANCE_INFORMATION
        {
            public uint cb;
            public UIntPtr CommitTotal;
            public UIntPtr CommitLimit;
            public UIntPtr CommitPeak;
            public UIntPtr PhysicalTotal;
            public UIntPtr PhysicalAvailable;
            public UIntPtr SystemCache;
            public UIntPtr KernelTotal;
            public UIntPtr KernelPaged;
            public UIntPtr KernelNonpaged;
            public UIntPtr PageSize;
            public uint HandleCount;
            public uint ProcessCount;
            public uint ThreadCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;

            public ulong ToUInt64()
            {
                return ((ulong)dwHighDateTime << 32) | dwLowDateTime;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetPerformanceInfo(out PERFORMANCE_INFORMATION pPerformanceInformation, uint cb);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps);

        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetProcessIoCounters(IntPtr hProcess, out IO_COUNTERS lpIoCounters);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("ntdll.dll")]
        public static extern int RtlAdjustPrivilege(int Privilege, bool bEnablePrivilege, bool IsThreadPrivilege, out bool PreviousValue);

        [DllImport("ntdll.dll")]
        public static extern int NtSetSystemInformation(int InfoClass, ref int Info, int Length);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern uint SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        // Windows Security Center (wscapi.dll) — read-only antivirus health detection
        public const uint WSC_SECURITY_PROVIDER_ANTIVIRUS = 0x4;
        public const int WSC_SECURITY_PROVIDER_HEALTH_GOOD = 0;
        public const int WSC_SECURITY_PROVIDER_HEALTH_NOTMONITORED = 1;
        public const int WSC_SECURITY_PROVIDER_HEALTH_POOR = 2;
        public const int WSC_SECURITY_PROVIDER_HEALTH_SNOOZE = 3;

        [DllImport("wscapi.dll")]
        private static extern int WscGetSecurityProviderHealth(uint Providers, out int pHealth);

        public static bool TryGetAntivirusHealth(out int health)
        {
            health = WSC_SECURITY_PROVIDER_HEALTH_NOTMONITORED;
            try
            {
                return WscGetSecurityProviderHealth(WSC_SECURITY_PROVIDER_ANTIVIRUS, out health) == 0;
            }
            catch
            {
                return false;
            }
        }

        // WinVerifyTrust for Authenticode verification
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WINTRUST_FILE_INFO
        {
            public uint cbStruct;
            public IntPtr pcwszFilePath;
            public IntPtr hFile;
            public IntPtr pgKnownSubject;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WINTRUST_DATA
        {
            public uint cbStruct;
            public IntPtr pPolicyCallbackData;
            public IntPtr pSIPClientData;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public IntPtr pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
            public IntPtr pSignatureSettings;
        }

        [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = false, CharSet = CharSet.Unicode)]
        public static extern uint WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID, ref WINTRUST_DATA pWVTData);

        // IP Helper API for per-process TCP/UDP connections
        [StructLayout(LayoutKind.Sequential)]
        public struct MIB_TCPROW_OWNER_PID
        {
            public uint state;
            public uint localAddr;
            public byte localPort1;
            public byte localPort2;
            public byte localPort3;
            public byte localPort4;
            public uint remoteAddr;
            public byte remotePort1;
            public byte remotePort2;
            public byte remotePort3;
            public byte remotePort4;
            public int owningPid;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MIB_UDPROW_OWNER_PID
        {
            public uint localAddr;
            public byte localPort1;
            public byte localPort2;
            public byte localPort3;
            public byte localPort4;
            public int owningPid;
        }

        [DllImport("iphlpapi.dll", SetLastError = true)]
        public static extern uint GetExtendedTcpTable(IntPtr pTcpTable, ref int dwOutBufLen, bool sort, int ipVersion, int tblClass, uint reserved);

        [DllImport("iphlpapi.dll", SetLastError = true)]
        public static extern uint GetExtendedUdpTable(IntPtr pUdpTable, ref int dwOutBufLen, bool sort, int ipVersion, int tblClass, uint reserved);

        public static void ApplyDarkTitleBar(IntPtr hwnd)
        {
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
                int round = 2; // DWMWCP_ROUND on Win11
                DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
            }
            catch { }
        }

        public static bool PurgeStandbyMemory(bool includeModifiedFlush)
        {
            try
            {
                bool prev;
                // SeProfileSingleProcessPrivilege = 13, SeIncreaseQuotaPrivilege = 5
                RtlAdjustPrivilege(13, true, false, out prev);
                RtlAdjustPrivilege(5, true, false, out prev);

                if (includeModifiedFlush)
                {
                    int flushMod = 3; // MemoryFlushModifiedList
                    NtSetSystemInformation(80, ref flushMod, sizeof(int));
                }

                int purgeStandby = 4; // MemoryPurgeStandbyList
                int status = NtSetSystemInformation(80, ref purgeStandby, sizeof(int));
                return status == 0;
            }
            catch
            {
                return false;
            }
        }

        public static Dictionary<int, ProcessNetSummary> GetProcessNetworkMap()
        {
            Dictionary<int, ProcessNetSummary> map = new Dictionary<int, ProcessNetSummary>();
            try
            {
                int afInet = 2; // IPv4
                int tcpClass = 5; // TCP_TABLE_OWNER_PID_ALL
                int bufLen = 0;
                GetExtendedTcpTable(IntPtr.Zero, ref bufLen, false, afInet, tcpClass, 0);
                if (bufLen > 0)
                {
                    IntPtr ptr = Marshal.AllocHGlobal(bufLen);
                    try
                    {
                        if (GetExtendedTcpTable(ptr, ref bufLen, false, afInet, tcpClass, 0) == 0)
                        {
                            int count = Marshal.ReadInt32(ptr);
                            IntPtr rowPtr = (IntPtr)((long)ptr + 4);
                            int rowSize = Marshal.SizeOf(typeof(MIB_TCPROW_OWNER_PID));
                            for (int i = 0; i < count; i++)
                            {
                                MIB_TCPROW_OWNER_PID row = (MIB_TCPROW_OWNER_PID)Marshal.PtrToStructure(rowPtr, typeof(MIB_TCPROW_OWNER_PID));
                                ProcessNetSummary s;
                                if (!map.TryGetValue(row.owningPid, out s))
                                {
                                    s = new ProcessNetSummary();
                                    map[row.owningPid] = s;
                                }
                                s.TcpCount++;
                                if (row.state == 5) s.EstablishedCount++; // MIB_TCP_STATE_ESTAB
                                if (row.remoteAddr != 0 && row.remoteAddr != 0x0100007F && s.SampleEndpoints.Count < 3)
                                {
                                    string ip = new IPAddress(row.remoteAddr).ToString();
                                    int rPort = (row.remotePort1 << 8) + row.remotePort2;
                                    string ep = ip + ":" + rPort;
                                    if (!s.SampleEndpoints.Contains(ep))
                                    {
                                        s.SampleEndpoints.Add(ep);
                                    }
                                }
                                rowPtr = (IntPtr)((long)rowPtr + rowSize);
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(ptr);
                    }
                }

                int udpClass = 1; // UDP_TABLE_OWNER_PID
                int udpLen = 0;
                GetExtendedUdpTable(IntPtr.Zero, ref udpLen, false, afInet, udpClass, 0);
                if (udpLen > 0)
                {
                    IntPtr uPtr = Marshal.AllocHGlobal(udpLen);
                    try
                    {
                        if (GetExtendedUdpTable(uPtr, ref udpLen, false, afInet, udpClass, 0) == 0)
                        {
                            int count = Marshal.ReadInt32(uPtr);
                            IntPtr rowPtr = (IntPtr)((long)uPtr + 4);
                            int rowSize = Marshal.SizeOf(typeof(MIB_UDPROW_OWNER_PID));
                            for (int i = 0; i < count; i++)
                            {
                                MIB_UDPROW_OWNER_PID row = (MIB_UDPROW_OWNER_PID)Marshal.PtrToStructure(rowPtr, typeof(MIB_UDPROW_OWNER_PID));
                                ProcessNetSummary s;
                                if (!map.TryGetValue(row.owningPid, out s))
                                {
                                    s = new ProcessNetSummary();
                                    map[row.owningPid] = s;
                                }
                                s.UdpCount++;
                                rowPtr = (IntPtr)((long)rowPtr + rowSize);
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(uPtr);
                    }
                }
            }
            catch { }
            return map;
        }
    }

    public class ProcessNetSummary
    {
        public int TcpCount { get; set; }
        public int EstablishedCount { get; set; }
        public int UdpCount { get; set; }
        public List<string> SampleEndpoints { get; set; }

        public ProcessNetSummary()
        {
            SampleEndpoints = new List<string>();
        }

        public int TotalConnections
        {
            get { return TcpCount + UdpCount; }
        }
    }

    public static class SignatureVerifier
    {
        private static readonly ConcurrentDictionary<string, SignatureInfo> _cache =
            new ConcurrentDictionary<string, SignatureInfo>(StringComparer.OrdinalIgnoreCase);

        private static readonly Guid WINTRUST_ACTION_GENERIC_VERIFY_V2 =
            new Guid("{00AAC56B-CD44-11d0-8CC2-00C04FC295EE}");

        public static bool IsSuspiciousPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string p = path.ToLowerInvariant();
            if (p.Contains("\\appdata\\local\\temp\\") ||
                p.Contains("\\windows\\temp\\") ||
                p.Contains("\\downloads\\") ||
                p.Contains("\\users\\public\\") ||
                p.Contains("\\programdata\\") && !p.Contains("\\microsoft\\") && !p.Contains("\\nvidia") && !p.Contains("\\package cache"))
            {
                return true;
            }
            return false;
        }

        public static string ExtractExecutablePath(string rawCommand)
        {
            if (string.IsNullOrWhiteSpace(rawCommand)) return "";
            string cmd = Environment.ExpandEnvironmentVariables(rawCommand.Trim());
            if (cmd.StartsWith("\""))
            {
                int endQuote = cmd.IndexOf('"', 1);
                if (endQuote > 1)
                {
                    return cmd.Substring(1, endQuote - 1);
                }
            }
            int exeIdx = cmd.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIdx > 0)
            {
                return cmd.Substring(0, exeIdx + 4).Trim();
            }
            int spaceIdx = cmd.IndexOf(' ');
            if (spaceIdx > 0)
            {
                string first = cmd.Substring(0, spaceIdx);
                if (File.Exists(first)) return first;
            }
            return cmd;
        }

        public static SignatureInfo VerifyFile(string rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return new SignatureInfo
                {
                    Status = TrustStatus.Missing,
                    Publisher = "-",
                    StatusBadgeTr = "Bilinmiyor",
                    StatusBadgeEn = "Unknown"
                };
            }

            string cleanPath = ExtractExecutablePath(rawPath);
            SignatureInfo cached;
            if (_cache.TryGetValue(cleanPath, out cached))
            {
                return cached;
            }

            SignatureInfo info = new SignatureInfo();
            info.IsSuspiciousLocation = IsSuspiciousPath(cleanPath);

            if (!File.Exists(cleanPath))
            {
                // System32 fallback check
                string sys32 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), cleanPath);
                if (File.Exists(sys32))
                {
                    cleanPath = sys32;
                }
                else
                {
                    info.Status = TrustStatus.Missing;
                    info.Publisher = "-";
                    info.StatusBadgeTr = "Dosya yok / Sistem";
                    info.StatusBadgeEn = "Not found / System";
                    _cache[cleanPath] = info;
                    return info;
                }
            }

            IntPtr filePathPtr = Marshal.StringToCoTaskMemUni(cleanPath);
            IntPtr fileInfoPtr = IntPtr.Zero;
            try
            {
                NativeMethods.WINTRUST_FILE_INFO fileInfo = new NativeMethods.WINTRUST_FILE_INFO();
                fileInfo.cbStruct = (uint)Marshal.SizeOf(typeof(NativeMethods.WINTRUST_FILE_INFO));
                fileInfo.pcwszFilePath = filePathPtr;
                fileInfo.hFile = IntPtr.Zero;
                fileInfo.pgKnownSubject = IntPtr.Zero;

                fileInfoPtr = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(NativeMethods.WINTRUST_FILE_INFO)));
                Marshal.StructureToPtr(fileInfo, fileInfoPtr, false);

                NativeMethods.WINTRUST_DATA data = new NativeMethods.WINTRUST_DATA();
                data.cbStruct = (uint)Marshal.SizeOf(typeof(NativeMethods.WINTRUST_DATA));
                data.dwUIChoice = 2; // WTD_UI_NONE
                data.fdwRevocationChecks = 0; // WTD_REVOKE_NONE for fast offline/local check
                data.dwUnionChoice = 1; // WTD_CHOICE_FILE
                data.pFile = fileInfoPtr;
                data.dwStateAction = 0; // WTD_STATEACTION_IGNORE
                data.dwProvFlags = 0x00000010; // WTD_CACHE_ONLY_URL_RETRIEVAL

                Guid action = WINTRUST_ACTION_GENERIC_VERIFY_V2;
                uint result = NativeMethods.WinVerifyTrust(IntPtr.Zero, action, ref data);

                string publisher = ExtractPublisherName(cleanPath);
                if (result == 0)
                {
                    info.Status = TrustStatus.SignedTrusted;
                    info.Publisher = string.IsNullOrEmpty(publisher) ? "Doğrulanmış Yayıncı" : publisher;
                    info.StatusBadgeTr = "İmzalı (" + info.Publisher + ")";
                    info.StatusBadgeEn = "Signed (" + info.Publisher + ")";
                }
                else if (!string.IsNullOrEmpty(publisher))
                {
                    info.Status = TrustStatus.SignedUntrusted;
                    info.Publisher = publisher;
                    info.StatusBadgeTr = "Geçersiz İmza (" + publisher + ")";
                    info.StatusBadgeEn = "Untrusted Sig (" + publisher + ")";
                }
                else
                {
                    // Check if core Windows binary signed via catalog (Win32 catalog-signed OS files)
                    string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                    if (cleanPath.StartsWith(winDir, StringComparison.OrdinalIgnoreCase))
                    {
                        System.Diagnostics.FileVersionInfo fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(cleanPath);
                        if (fvi != null && !string.IsNullOrEmpty(fvi.CompanyName) &&
                            fvi.CompanyName.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            info.Status = TrustStatus.SignedTrusted;
                            info.Publisher = "Microsoft Windows (OS)";
                            info.StatusBadgeTr = "İmzalı (Microsoft OS)";
                            info.StatusBadgeEn = "Signed (Microsoft OS)";
                        }
                        else
                        {
                            info.Status = TrustStatus.Unsigned;
                            info.Publisher = "İmzasız";
                            info.StatusBadgeTr = "İmzasız";
                            info.StatusBadgeEn = "Unsigned";
                        }
                    }
                    else
                    {
                        info.Status = TrustStatus.Unsigned;
                        info.Publisher = "İmzasız";
                        info.StatusBadgeTr = info.IsSuspiciousLocation ? "Şüpheli & İmzasız" : "İmzasız";
                        info.StatusBadgeEn = info.IsSuspiciousLocation ? "Suspicious & Unsigned" : "Unsigned";
                    }
                }
            }
            catch
            {
                info.Status = TrustStatus.Unsigned;
                info.Publisher = "İmzasız";
                info.StatusBadgeTr = "İmzasız";
                info.StatusBadgeEn = "Unsigned";
            }
            finally
            {
                if (fileInfoPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(fileInfoPtr);
                if (filePathPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(filePathPtr);
            }

            _cache[cleanPath] = info;
            return info;
        }

        private static string ExtractPublisherName(string filePath)
        {
            try
            {
                X509Certificate cert = X509Certificate.CreateFromSignedFile(filePath);
                if (cert != null)
                {
                    string subj = cert.Subject;
                    int cnIdx = subj.IndexOf("CN=", StringComparison.OrdinalIgnoreCase);
                    if (cnIdx >= 0)
                    {
                        string sub = subj.Substring(cnIdx + 3).Trim();
                        if (sub.StartsWith("\""))
                        {
                            int endQ = sub.IndexOf('"', 1);
                            if (endQ > 1) return sub.Substring(1, endQ - 1);
                        }
                        int comma = sub.IndexOf(',');
                        return comma > 0 ? sub.Substring(0, comma).Trim() : sub;
                    }
                    return subj;
                }
            }
            catch { }
            return "";
        }

        public static string ComputeSha256Short(string filePath)
        {
            try
            {
                string clean = ExtractExecutablePath(filePath);
                if (!File.Exists(clean)) return "-";
                using (FileStream fs = new FileStream(clean, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < hash.Length; i++)
                    {
                        sb.Append(hash[i].ToString("x2"));
                    }
                    string full = sb.ToString();
                    return full.Substring(0, 12) + "..." + full.Substring(full.Length - 6);
                }
            }
            catch
            {
                return "-";
            }
        }
    }
}
