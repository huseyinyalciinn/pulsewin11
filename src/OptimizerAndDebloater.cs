using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace PulseWin11
{
    public class RegActionSpec
    {
        public string Hive { get; set; } // "HKCU" or "HKLM"
        public string SubKey { get; set; }
        public string ValueName { get; set; }
        public RegistryValueKind Kind { get; set; }
        public object TargetValue { get; set; }
        public object DefaultUndoValue { get; set; } // Used only if no prior snapshot exists
        public bool DeleteOnUndoIfNoSnapshot { get; set; }
    }

    public class SystemTweak
    {
        public string Id { get; set; }
        public string CategoryTr { get; set; }
        public string CategoryEn { get; set; }
        public string TitleTr { get; set; }
        public string TitleEn { get; set; }
        public string DescTr { get; set; }
        public string DescEn { get; set; }
        public bool Recommended { get; set; }
        public bool RequiresAdmin { get; set; }
        public int MinOsBuild { get; set; }
        public List<RegActionSpec> Actions { get; set; }

        public SystemTweak()
        {
            Actions = new List<RegActionSpec>();
            Recommended = true;
            RequiresAdmin = false;
            MinOsBuild = 0;
        }

        public bool IsApplicableToBuild(int osBuild)
        {
            return MinOsBuild <= 0 || osBuild <= 0 || osBuild >= MinOsBuild;
        }
    }

    public class InstalledBloatApp
    {
        public string FriendlyName { get; set; }
        public string PackagePattern { get; set; }
        public string FullPackageName { get; set; }
        public string DescTr { get; set; }
        public string DescEn { get; set; }
        public bool IsSelected { get; set; }
    }

    public static class OptimizerEngine
    {
        private static List<SystemTweak> _tweaks;
        private static int _cachedOsBuild = -1;

        public static int GetCurrentOsBuild()
        {
            if (_cachedOsBuild > 0) return _cachedOsBuild;
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false))
                {
                    if (k != null)
                    {
                        string buildStr = Convert.ToString(k.GetValue("CurrentBuild", null));
                        if (string.IsNullOrEmpty(buildStr))
                            buildStr = Convert.ToString(k.GetValue("CurrentBuildNumber", null));
                        int parsed = 0;
                        if (!string.IsNullOrEmpty(buildStr) && int.TryParse(buildStr.Trim(), out parsed) && parsed > 0)
                        {
                            _cachedOsBuild = parsed;
                            return _cachedOsBuild;
                        }
                    }
                }
            }
            catch { }

            try
            {
                int envBuild = Environment.OSVersion.Version.Build;
                if (envBuild > 0)
                {
                    _cachedOsBuild = envBuild;
                    return _cachedOsBuild;
                }
            }
            catch { }

            _cachedOsBuild = 22631;
            return _cachedOsBuild;
        }

        public static List<SystemTweak> GetApplicableTweaks()
        {
            return GetApplicableTweaks(GetCurrentOsBuild());
        }

        public static List<SystemTweak> GetApplicableTweaks(int osBuild)
        {
            List<SystemTweak> all = GetAllTweaks();
            List<SystemTweak> filtered = new List<SystemTweak>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsApplicableToBuild(osBuild))
                {
                    filtered.Add(all[i]);
                }
            }
            return filtered;
        }

        public static List<SystemTweak> GetAllTweaks()
        {
            if (_tweaks != null) return _tweaks;
            _tweaks = new List<SystemTweak>();

            // === CATEGORY 1: PRIVACY & TELEMETRY (Win11 Home + Pro Compatible) ===
            AddDwordTweak("priv_ad_id",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Reklam Kimliğini (Advertising ID) Kapat", "Disable Windows Advertising ID",
                "Uygulamaların reklam profili çıkarmak için benzersiz kimliğinizi izlemesini kapatır.",
                "Prevents apps from tracking your Advertising ID for targeted ads.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, 1);

            AddDwordTweak("priv_start_track",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Uygulama Başlatma İzlemesini Kapat", "Disable App Launch Tracking",
                "Başlat menüsünün hangi programları kaç kez açtığınızı kaydetmesini durdurur.",
                "Stops Windows from tracking app launches to personalize Start Menu.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 0, 1);

            AddDwordTweak("priv_tailored_exp",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Tanılama Verileriyle Özel İpuçlarını Kapat", "Disable Tailored Experiences",
                "Microsoft'un tanılama verilerinizi kullanarak reklam ve ipucu göstermesini engeller.",
                "Prevents Microsoft from using diagnostic data for personalized tips and ads.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, 1);

            AddDwordTweak("priv_feedback_freq",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Geri Bildirim İsteklerini (Feedback) Kapat", "Disable Feedback Prompts",
                "Windows'un arka planda geri bildirim anketleri çıkarmasını engeller.",
                "Stops Windows from periodically asking for feedback.",
                true, false, "HKCU", @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0, 1);

            AddDwordTweak("priv_typing_ink",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Klavye ve Mürekkep Verisi Toplamayı Kapat", "Disable Typing & Inking Data Collection",
                "Yazım ve konuşma alışkanlıklarınızın bulut sözlüğü için toplanmasını durdurur.",
                "Disables local/cloud harvesting of typing and handwriting patterns.",
                true, false, "HKCU", @"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1, 0);

            AddDwordTweak("priv_speech_online",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Çevrimiçi Ses Tanıma Telemetrisini Kapat", "Disable Online Speech Telemetry",
                "Ses verilerinin bulut tabanlı analiz için gönderilmesini kapatır.",
                "Turns off online speech recognition telemetry.",
                true, false, "HKCU", @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0, 1);

            AddDwordTweak("priv_lockscreen_ads",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Kilit Ekranı Reklam ve İpuçlarını Kapat", "Disable Lock Screen Tips & Facts",
                "Kilit ekranındaki 'Eğlenceli bilgiler ve ipuçları' reklam katmanını kapatır.",
                "Removes 'Fun facts, tips, and tricks' ads from the Lock Screen.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338387Enabled", 0, 1);

            AddDwordTweak("priv_silent_apps",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Sessizce Kurulan Sponsorlu Uygulamaları Engelle", "Block Silent Sponsored App Installs",
                "Windows'un arka planda izinsiz tanıtım oyun/uygulaması indirmesini engeller.",
                "Blocks ContentDeliveryManager from silently installing promoted apps.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0, 1);

            AddDwordTweak("priv_settings_ads",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Ayarlar Uygulaması Öneri Kartlarını Kapat", "Disable Suggestions in Settings App",
                "Ayarlar menüsü içindeki Microsoft abonelik ve öneri banner'larını kapatır.",
                "Hides promotional banners and suggestions inside Settings.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", 0, 1);

            AddDwordTweak("priv_welcome_exp",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Güncelleme Sonrası Tam Ekran Tanıtımları Kapat", "Disable Post-Update Nag Screens",
                "Windows güncellemelerinden sonra çıkan 'Kurulumu tamamlayın / OneDrive' tam ekranlarını kapatır.",
                "Skips the full-screen Microsoft upsell prompts after Windows Updates.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-310093Enabled", 0, 1);

            AddDwordTweak("priv_explorer_sync_ads",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Dosya Gezgini Bulut/Reklam Bildirimlerini Kapat", "Disable File Explorer Sync Provider Ads",
                "Dosya Gezgini üst çubuğunda çıkan OneDrive/Office reklam bildirimlerini gizler.",
                "Disables promotional sync provider notifications inside File Explorer.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", 0, 1);

            AddDwordTweak("priv_start_recom",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Başlat Menüsü İpuçları ve Reklam Önerilerini Kapat", "Disable Start Menu Recommendations & Ads",
                "Başlat menüsünde mağaza uygulaması reklamlarının önerilmesini kapatır.",
                "Hides app promotions and tips in the Windows 11 Start Menu.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 0, 1, 22000);

            AddDwordTweak("priv_getstarted_policy",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Windows 'Başlarken' (Get Started) Tanıtımını Kapat (HKLM)", "Disable Windows 'Get Started' Onboarding Policy (HKLM)",
                "Makine politikasıyla Windows Başlarken ipuçları ve kurulum tanıtım ekranlarını kapatır.",
                "Disables Windows Get Started onboarding tips and welcome screens via HKLM policy.",
                true, true, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableGetStarted", 1, 0);

            AddDwordTweak("priv_start_websites_policy",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Başlat Menüsü Önerilen Web Sitelerini Gizle (HKLM)", "Hide Recommended Websites in Start Menu (HKLM)",
                "Başlat menüsünün Önerilenler bölümünde kişiselleştirilmiş web sitesi bağlantılarını makine politikasıyla gizler.",
                "Hides personalized recommended website links in the Start Menu Recommended section via HKLM policy.",
                true, true, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecommendedPersonalizedSites", 1, 0, 22000);

            AddDwordTweak("priv_telemetry_min",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Sistem Telemetri Düzeyini En Aza İndir", "Minimize OS Telemetry Level",
                "Tanılama veri gönderimini izin verilen en düşük seviyeye çeker.",
                "Reduces OS diagnostic data collection to minimum.",
                true, true, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, 1);

            AddDwordTweak("priv_activity_hist",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Etkinlik Geçmişi (Activity History) Kaydını Kapat", "Disable Activity History Publishing",
                "Kullanıcı etkinlik geçmişinin Microsoft bulutuna eşitlenmesini durdurur.",
                "Disables publishing and syncing user activities to Microsoft.",
                true, true, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0, 1);

            AddDwordTweak("priv_wer",
                "Gizlilik ve Telemetri", "Privacy & Telemetry",
                "Windows Hata Raporlama Gönderimini Kısıtla", "Disable Windows Error Reporting Uploads",
                "Çökme dökümlerinin arka planda interneti kullanarak yüklenmesini kapatır.",
                "Prevents background network uploads of crash reports.",
                true, false, "HKCU", @"Software\Microsoft\Windows\Windows Error Reporting", "Disabled", 1, 0);

            // === CATEGORY 2: COPILOT, RECALL, BING & AI BACKGROUND LOAD ===
            AddDwordTweak("ai_copilot_user",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Windows Copilot Entegrasyonunu Kapat", "Disable Windows Copilot Integration",
                "Görev çubuğu ve arka plandaki yerleşik Copilot bileşenini devre dışı bırakır.",
                "Disables built-in Windows Copilot sidebar and background hooks.",
                true, false, "HKCU", @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1, 0);

            AddDwordTweak("ai_copilot_btn",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Görev Çubuğu Copilot Düğmesini Gizle", "Hide Taskbar Copilot Button",
                "Görev çubuğundaki Copilot kısayolunu kapatır.",
                "Hides the Copilot icon from the Windows 11 taskbar.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0, 1, 22000);

            AddDwordTweak("ai_recall_disable",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Windows Recall (Ekran Görüntüsü Kaydı) Özelliğini Kapat", "Disable Windows AI Recall Snapshots",
                "Windows AI veri analizinin ekran görüntülerini sürekli kaydetmesini engeller.",
                "Prevents Windows AI Recall from capturing periodic screen snapshots.",
                true, false, "HKCU", @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1, 0, 26100);

            AddDwordTweak("ai_bing_start",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Başlat Menüsünde Bing Web Aramasını Kapat (Hızlı Arama!)", "Disable Bing Web Search in Start Menu",
                "Başlat'ta dosya ararken her harfte Bing'e bağlanmayı keser; yerel arama anında hızlanır!",
                "Stops Start Menu searches from querying Bing on every keystroke; makes local search instant!",
                true, false, "HKCU", @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, 0);

            AddDwordTweak("ai_search_highlights",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Arama Kutusu Görsel Gündem/Öne Çıkanları Kapat", "Disable Search Box Highlights",
                "Arama çubuğundaki günlük web görsellerini ve arka plan web içeriklerini kapatır.",
                "Turns off dynamic web images and news highlights inside Windows Search.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", 0, 1);

            AddDwordTweak("ai_widgets_taskbar",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Görev Çubuğu Widget'lar (WebView2 RAM Yükü) Kapat", "Disable Taskbar Widgets (Saves ~250 MB RAM)",
                "Arka planda sürekli çalışan MSN Haberler/Widgets WebView2 sürecini kapatarak ciddi RAM kazandırır.",
                "Disables taskbar Widgets board and stops background WebView2 news processes.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 0, 1, 22000);

            AddDwordTweak("ai_edge_startup_boost",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Edge Arka Plan 'Başlangıç Hızlandırma' Süreçlerini Kapat", "Disable Edge Background Startup Boost",
                "Edge kapalıyken bile bellekte 5-8 adet msedge.exe tutulmasını engeller (~300-600 MB RAM kazancı).",
                "Stops Microsoft Edge from keeping multiple msedge.exe processes resident in RAM when closed.",
                true, false, "HKCU", @"Software\Policies\Microsoft\Edge", "StartupBoostEnabled", 0, 1);

            AddDwordTweak("ai_edge_bg_mode",
                "Copilot, Recall ve Yapay Zeka", "Copilot, Recall & AI Load",
                "Edge Kapandığında Arka Plan Uzantılarını Durdur", "Stop Edge Background Apps When Closed",
                "Tarayıcıyı kapattığınızda Edge'in arka planda çalışmaya devam etmesini önler.",
                "Prevents Edge extensions/services from running after closing Edge.",
                true, false, "HKCU", @"Software\Policies\Microsoft\Edge", "BackgroundModeEnabled", 0, 1);

            // === WIN11DEBLOAT 2026.12.09 ADDITIONS (Click to Do, M365 Copilot Setup, Start WebView2) ===
            SystemTweak clickToDoUser = new SystemTweak
            {
                Id = "ai_clicktodo_user",
                CategoryTr = "Copilot, Recall ve Yapay Zeka",
                CategoryEn = "Copilot, Recall & AI Load",
                TitleTr = "Click to Do AI Analizini ve Recall Sabitlemesini Kapat",
                TitleEn = "Disable Click to Do AI & Unpin Recall",
                DescTr = "Windows 11 25H2/26H2 'Click to Do' ekran metin/gorsel analizini ve görev çubuğu Recall sabitlemesini kapatır.",
                DescEn = "Disables Windows 11 Click to Do AI screen analysis and unpins Recall from the taskbar.",
                Recommended = true,
                RequiresAdmin = false,
                MinOsBuild = 26100
            };
            clickToDoUser.Actions.Add(new RegActionSpec { Hive = "HKCU", SubKey = @"Software\Policies\Microsoft\Windows\WindowsAI", ValueName = "DisableClickToDo", Kind = RegistryValueKind.DWord, TargetValue = 1, DefaultUndoValue = 0 });
            clickToDoUser.Actions.Add(new RegActionSpec { Hive = "HKCU", SubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", ValueName = "RecallPin", Kind = RegistryValueKind.DWord, TargetValue = 0, DefaultUndoValue = 1 });
            _tweaks.Add(clickToDoUser);

            SystemTweak copilotNudges = new SystemTweak
            {
                Id = "ai_copilot_nudges",
                CategoryTr = "Copilot, Recall ve Yapay Zeka",
                CategoryEn = "Copilot, Recall & AI Load",
                TitleTr = "Copilot Sabitleme, Taskbar Companion ve Önerileri Gizle",
                TitleEn = "Disable Copilot PWA Pin, Companion & Nudges",
                DescTr = "Copilot PWA görev çubuğu sabitlemesini, yan yardımcı (Companion) çağrısını ve sistem içi Copilot dürtmelerini kapatır.",
                DescEn = "Turns off Copilot PWA pin, Taskbar Companion, and promotional Copilot nudges.",
                Recommended = true,
                RequiresAdmin = false,
                MinOsBuild = 22000
            };
            copilotNudges.Actions.Add(new RegActionSpec { Hive = "HKCU", SubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", ValueName = "CopilotPWAPin", Kind = RegistryValueKind.DWord, TargetValue = 0, DefaultUndoValue = 1 });
            copilotNudges.Actions.Add(new RegActionSpec { Hive = "HKCU", SubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", ValueName = "TaskbarCompanion", Kind = RegistryValueKind.DWord, TargetValue = 0, DefaultUndoValue = 1 });
            copilotNudges.Actions.Add(new RegActionSpec { Hive = "HKCU", SubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", ValueName = "ShowCopilotNudges", Kind = RegistryValueKind.DWord, TargetValue = 0, DefaultUndoValue = 1 });
            _tweaks.Add(copilotNudges);

            SystemTweak recallMachinePolicy = new SystemTweak
            {
                Id = "ai_recall_machine_policy",
                CategoryTr = "Copilot, Recall ve Yapay Zeka",
                CategoryEn = "Copilot, Recall & AI Load",
                TitleTr = "Recall, Click to Do ve M365 Copilot Kurulum Ekranını Makine Düzeyinde Engelle",
                TitleEn = "Enforce Recall, Click to Do & M365 Copilot Policies (HKLM)",
                DescTr = "Makine politikası olarak Recall anlık ekran görüntüsü kaydını, Click to Do ekran analizini ve M365 Copilot sabitleme ekranını engeller.",
                DescEn = "Applies HKLM policies to block Recall snapshots, Click to Do screen analysis, and the M365 Copilot setup pin screen.",
                Recommended = true,
                RequiresAdmin = true,
                MinOsBuild = 26100
            };
            recallMachinePolicy.Actions.Add(new RegActionSpec { Hive = "HKLM", SubKey = @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", ValueName = "DisableAIDataAnalysis", Kind = RegistryValueKind.DWord, TargetValue = 1, DefaultUndoValue = 0 });
            recallMachinePolicy.Actions.Add(new RegActionSpec { Hive = "HKLM", SubKey = @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", ValueName = "AllowRecallEnablement", Kind = RegistryValueKind.DWord, TargetValue = 0, DefaultUndoValue = 1 });
            recallMachinePolicy.Actions.Add(new RegActionSpec { Hive = "HKLM", SubKey = @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", ValueName = "TurnOffSavingSnapshots", Kind = RegistryValueKind.DWord, TargetValue = 1, DefaultUndoValue = 0 });
            recallMachinePolicy.Actions.Add(new RegActionSpec { Hive = "HKLM", SubKey = @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", ValueName = "DisableClickToDo", Kind = RegistryValueKind.DWord, TargetValue = 1, DefaultUndoValue = 0 });
            recallMachinePolicy.Actions.Add(new RegActionSpec { Hive = "HKLM", SubKey = @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", ValueName = "DisableCopilotPinScreen", Kind = RegistryValueKind.DWord, TargetValue = 1, DefaultUndoValue = 0 });
            _tweaks.Add(recallMachinePolicy);

            SystemTweak startWebView2Off = new SystemTweak
            {
                Id = "ai_start_webview2_off",
                CategoryTr = "Copilot, Recall ve Yapay Zeka",
                CategoryEn = "Copilot, Recall & AI Load",
                TitleTr = "Başlat Aramasında WebView2 Bellek Yükünü Kapat (Yeniden Başlatma Gerekir)",
                TitleEn = "Disable WebView2 Rendering in Windows Search (Reboot Required)",
                DescTr = "Windows Başlat aramasının WebView2 tabanlı web katmanını devre dışı bırakarak arka plan RAM kullanımını azaltır.",
                DescEn = "Disables WebView2-based rendering in Windows Search to reduce background RAM overhead (requires reboot).",
                Recommended = false,
                RequiresAdmin = true,
                MinOsBuild = 22000
            };
            startWebView2Off.Actions.Add(new RegActionSpec
            {
                Hive = "HKLM",
                SubKey = @"SYSTEM\CurrentControlSet\Control\FeatureManagement\Overrides\8\1694661260",
                ValueName = "EnabledState",
                Kind = RegistryValueKind.DWord,
                TargetValue = 1,
                DefaultUndoValue = 0,
                DeleteOnUndoIfNoSnapshot = true
            });
            _tweaks.Add(startWebView2Off);

            // === CATEGORY 3: PERFORMANCE, GAMING & RESPONSIVENESS ===
            AddDwordTweak("perf_gamedvr",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "Arka Plan Oyun Kaydını (GameDVR) Kapat", "Disable Background GameDVR Recording",
                "Oyunlarda FPS düşüşüne yol açan sürekli arka plan video tamponunu kapatır (Oyun Modu açık kalır).",
                "Stops constant background video capture buffer while keeping Game Mode active.",
                true, false, "HKCU", @"System\GameConfigStore", "GameDVR_Enabled", 0, 1);

            AddDwordTweak("perf_gamemode_on",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "Windows Oyun Modunu (Game Mode) Etkinleştir", "Ensure Windows Game Mode is Enabled",
                "Oyun ve tam ekran uygulamalarda arka plan Windows görevlerinin işlemci çalmasını önler.",
                "Prioritizes foreground games and suppresses background update threads.",
                true, false, "HKCU", @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, 1);

            AddStringTweak("perf_menu_delay",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "Menü Açılış Gecikmesini Hızlandır (400ms -> 20ms)", "Speed Up Context & Menu Delay (400ms -> 20ms)",
                "Sağ tık ve alt menülerin bekleme süresini 400 ms'den 20 ms'ye indirerek tepkiselliği artırır.",
                "Reduces menu hover/popup delay from 400ms to 20ms for snappier UI feel.",
                true, false, "HKCU", @"Control Panel\Desktop", "MenuShowDelay", "20", "400");

            AddDwordTweak("perf_transparency",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "Akrilik / Saydamlık Efektlerini Kapat (DWM GPU Tasarrufu)", "Disable Transparency Effects (Saves iGPU/MX250 Load)",
                "Özellikle Intel UHD + MX250 gibi hibrit laptoplarda pencere sürükleme takılmalarını ve DWM yükünü azaltır.",
                "Reduces Desktop Window Manager GPU composition overhead on hybrid laptops.",
                false, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0, 1);

            AddDwordTweak("perf_startup_delay",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "Windows Açılış Uygulama Gecikmesini Kaldır", "Remove Windows Startup App Artificial Delay",
                "Masaüstü açıldıktan sonra başlangıç programlarına uygulanan 10 saniyelik yapay beklemeyi kaldırır.",
                "Removes the artificial 10-second throttling delay during desktop logon.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0, 1);

            AddDwordTweak("perf_endtask_taskbar",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "Görev Çubuğu Sağ Tık 'Görevi Sonlandır' Özelliğini Aç", "Enable 'End Task' on Taskbar Right-Click",
                "Windows 11'in gizli geliştirici özelliği: Görev Yöneticisi açmadan görev çubuğundan donan programı kapatır!",
                "Enables Windows 11 native 'End Task' option directly when right-clicking taskbar icons!",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", "TaskbarEndTask", 1, 0, 22000);

            AddDwordTweak("perf_net_throttling",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "Multimedya Ağ Kısıtlamasını (Network Throttling) Kaldır", "Disable Multimedia Network Throttling",
                "Ses/video oynarken Windows'un ağ paketlerini saniyede 10 paketle sınırlamasını kaldırır.",
                "Lifts Windows' default 10-packets/ms multimedia network throttling index.",
                true, true, "HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", -1, 10);

            AddDwordTweak("perf_ntfs_lastaccess",
                "Performans ve Oyun Akıcılığı", "Performance & Gaming",
                "SSD İçin NTFS 'Son Erişim Zamanı' Yazımını Kapat", "Disable NTFS Last Access Timestamp Writes",
                "Her dosya okumada SSD'ye gereksiz zaman damgası yazılmasını önleyerek disk G/Ç yükünü azaltır.",
                "Reduces unnecessary SSD metadata writes on every file read.",
                true, true, "HKLM", @"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", 1, 0);

            // === CATEGORY 4: UI & EXPLORER QUALITY OF LIFE ===
            AddDwordTweak("ui_file_ext",
                "Arayüz ve Güvenli Gezgin", "UI & Safe Explorer",
                "Dosya Uzantılarını Her Zaman Göster (.exe/.pdf Güvenliği!)", "Show File Extensions (.exe/.pdf Spoof Protection)",
                "Zararlı yazılımların kendisini 'fatura.pdf.exe' olarak gizlemesini engellemek için uzantıları görünür yapar.",
                "Shows real file extensions in Explorer to prevent '.pdf.exe' malware spoofing.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0, 1);

            AddDwordTweak("ui_taskview_hide",
                "Arayüz ve Güvenli Gezgin", "UI & Safe Explorer",
                "Görev Görünümü (Task View) Düğmesini Sadeleştir", "Hide Task View Button on Taskbar",
                "Kullanmıyorsanız görev çubuğundaki Görev Görünümü düğmesini gizler (Win+Tab çalışmaya devam eder).",
                "Cleans up taskbar by hiding Task View icon (Win+Tab shortcut still works).",
                false, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowTaskViewButton", 0, 1);

            AddDwordTweak("ui_explorer_thispc",
                "Arayüz ve Güvenli Gezgin", "UI & Safe Explorer",
                "Dosya Gezgini'ni 'Giriş' Yerine Doğrudan 'Bu Bilgisayar'da Aç", "Open File Explorer Directly to 'This PC'",
                "Dosya Gezgini açılırken bulut son kullanılanları taramak yerine anında disklerinizi gösterir.",
                "Opens File Explorer straight to 'This PC' drives without cloud recent-files lag.",
                true, false, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LaunchTo", 1, 2);

            return _tweaks;
        }

        private static void AddDwordTweak(string id, string catTr, string catEn, string titleTr, string titleEn,
            string descTr, string descEn, bool rec, bool admin, string hive, string subKey, string valName, int target, int defUndo)
        {
            AddDwordTweak(id, catTr, catEn, titleTr, titleEn, descTr, descEn, rec, admin, hive, subKey, valName, target, defUndo, 0);
        }

        private static void AddDwordTweak(string id, string catTr, string catEn, string titleTr, string titleEn,
            string descTr, string descEn, bool rec, bool admin, string hive, string subKey, string valName, int target, int defUndo, int minOsBuild)
        {
            SystemTweak t = new SystemTweak
            {
                Id = id,
                CategoryTr = catTr,
                CategoryEn = catEn,
                TitleTr = titleTr,
                TitleEn = titleEn,
                DescTr = descTr,
                DescEn = descEn,
                Recommended = rec,
                RequiresAdmin = admin,
                MinOsBuild = minOsBuild
            };
            t.Actions.Add(new RegActionSpec
            {
                Hive = hive,
                SubKey = subKey,
                ValueName = valName,
                Kind = RegistryValueKind.DWord,
                TargetValue = target,
                DefaultUndoValue = defUndo,
                DeleteOnUndoIfNoSnapshot = false
            });
            _tweaks.Add(t);
        }

        private static void AddStringTweak(string id, string catTr, string catEn, string titleTr, string titleEn,
            string descTr, string descEn, bool rec, bool admin, string hive, string subKey, string valName, string target, string defUndo)
        {
            SystemTweak t = new SystemTweak
            {
                Id = id,
                CategoryTr = catTr,
                CategoryEn = catEn,
                TitleTr = titleTr,
                TitleEn = titleEn,
                DescTr = descTr,
                DescEn = descEn,
                Recommended = rec,
                RequiresAdmin = admin
            };
            t.Actions.Add(new RegActionSpec
            {
                Hive = hive,
                SubKey = subKey,
                ValueName = valName,
                Kind = RegistryValueKind.String,
                TargetValue = target,
                DefaultUndoValue = defUndo,
                DeleteOnUndoIfNoSnapshot = false
            });
            _tweaks.Add(t);
        }

        private static RegistryKey GetRoot(string hive)
        {
            return string.Equals(hive, "HKLM", StringComparison.OrdinalIgnoreCase)
                ? Registry.LocalMachine
                : Registry.CurrentUser;
        }

        public static bool IsTweakApplied(SystemTweak tweak)
        {
            try
            {
                foreach (RegActionSpec a in tweak.Actions)
                {
                    using (RegistryKey k = GetRoot(a.Hive).OpenSubKey(a.SubKey, false))
                    {
                        if (k == null) return false;
                        object val = k.GetValue(a.ValueName, null);
                        if (val == null) return false;
                        if (a.Kind == RegistryValueKind.DWord)
                        {
                            if (Convert.ToInt32(val) != Convert.ToInt32(a.TargetValue)) return false;
                        }
                        else
                        {
                            if (!string.Equals(Convert.ToString(val), Convert.ToString(a.TargetValue), StringComparison.OrdinalIgnoreCase))
                                return false;
                        }
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool ApplyTweak(SystemTweak tweak, out string error)
        {
            error = "";
            if (tweak.RequiresAdmin && !ElevationHelper.IsAdministrator())
            {
                error = Loc.T("Bu ayar (HKLM) için Yönetici yetkisi gerekir.", "Administrator privileges required for this HKLM setting.");
                return false;
            }

            try
            {
                // The original values are written to the backup file before anything is
                // changed. If the backup cannot be saved, the tweak is not applied, so a
                // change can never exist without a way back.
                Dictionary<string, RegistryBackupEntry> backups = StorageManager.LoadRegistryBackups();
                bool backupsChanged = false;
                foreach (RegActionSpec a in tweak.Actions)
                {
                    string bKey = tweak.Id + "|" + a.Hive + "|" + a.SubKey + "|" + a.ValueName;
                    if (!backups.ContainsKey(bKey))
                    {
                        RegistryBackupEntry entry = new RegistryBackupEntry
                        {
                            TweakId = tweak.Id,
                            Hive = a.Hive,
                            SubKey = a.SubKey,
                            ValueName = a.ValueName,
                            TimestampUtc = DateTime.UtcNow.ToString("o")
                        };
                        using (RegistryKey existing = GetRoot(a.Hive).OpenSubKey(a.SubKey, false))
                        {
                            if (existing != null && existing.GetValue(a.ValueName, null) != null)
                            {
                                entry.ExistedBefore = true;
                                entry.ValueKind = existing.GetValueKind(a.ValueName).ToString();
                                entry.OldValueString = Convert.ToString(existing.GetValue(a.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames));
                            }
                            else
                            {
                                entry.ExistedBefore = false;
                            }
                        }
                        backups[bKey] = entry;
                        backupsChanged = true;
                    }
                }
                if (backupsChanged && !StorageManager.SaveRegistryBackups(backups))
                {
                    error = Loc.T("Yedek dosyası yazılamadığı için ayar uygulanmadı.", "The tweak was not applied because its backup could not be saved.");
                    return false;
                }

                foreach (RegActionSpec a in tweak.Actions)
                {
                    using (RegistryKey writable = GetRoot(a.Hive).CreateSubKey(a.SubKey))
                    {
                        if (writable == null)
                        {
                            error = Loc.T("Kayıt defteri anahtarı yazılamadı.", "Failed to open writable registry key.");
                            return false;
                        }
                        writable.SetValue(a.ValueName, a.TargetValue, a.Kind);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool UndoTweak(SystemTweak tweak, out string error)
        {
            error = "";
            if (tweak.RequiresAdmin && !ElevationHelper.IsAdministrator())
            {
                error = Loc.T("Geri almak için Yönetici yetkisi gerekir.", "Administrator privileges required to revert.");
                return false;
            }

            try
            {
                Dictionary<string, RegistryBackupEntry> backups = StorageManager.LoadRegistryBackups();
                foreach (RegActionSpec a in tweak.Actions)
                {
                    string bKey = tweak.Id + "|" + a.Hive + "|" + a.SubKey + "|" + a.ValueName;
                    RegistryBackupEntry snap;
                    using (RegistryKey writable = GetRoot(a.Hive).CreateSubKey(a.SubKey))
                    {
                        if (writable == null) continue;
                        if (backups.TryGetValue(bKey, out snap))
                        {
                            if (!snap.ExistedBefore)
                            {
                                writable.DeleteValue(a.ValueName, false);
                            }
                            else
                            {
                                // Put the value back with the type it had, not the type
                                // of the tweak that replaced it.
                                RegistryValueKind kind = a.Kind;
                                if (!string.IsNullOrEmpty(snap.ValueKind))
                                {
                                    try { kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), snap.ValueKind); }
                                    catch { kind = a.Kind; }
                                }
                                if (kind == RegistryValueKind.DWord)
                                    writable.SetValue(a.ValueName, Convert.ToInt32(snap.OldValueString), RegistryValueKind.DWord);
                                else if (kind == RegistryValueKind.QWord)
                                    writable.SetValue(a.ValueName, Convert.ToInt64(snap.OldValueString), RegistryValueKind.QWord);
                                else if (kind == RegistryValueKind.ExpandString)
                                    writable.SetValue(a.ValueName, snap.OldValueString, RegistryValueKind.ExpandString);
                                else
                                    writable.SetValue(a.ValueName, snap.OldValueString, RegistryValueKind.String);
                            }
                            backups.Remove(bKey);
                        }
                        else if (a.DeleteOnUndoIfNoSnapshot || a.SubKey.IndexOf(@"\Policies\", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            // No snapshot for a policy or override value: removing it returns
                            // Windows to "not configured". Writing a default would leave a key behind.
                            writable.DeleteValue(a.ValueName, false);
                        }
                        else
                        {
                            writable.SetValue(a.ValueName, a.DefaultUndoValue, a.Kind);
                        }
                    }
                }
                StorageManager.SaveRegistryBackups(backups);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static List<InstalledBloatApp> ScanInstalledBloatware()
        {
            List<InstalledBloatApp> candidates = new List<InstalledBloatApp>
            {
                new InstalledBloatApp { FriendlyName = "Clipchamp Video Editor", PackagePattern = "Clipchamp.Clipchamp", DescTr = "Ön yüklü bulut video düzenleyici", DescEn = "Preinstalled cloud video editor" },
                new InstalledBloatApp { FriendlyName = "Microsoft Haberler (Bing News)", PackagePattern = "Microsoft.BingNews", DescTr = "Arka plan haber akışı ve bildirimler", DescEn = "Background news feed app" },
                new InstalledBloatApp { FriendlyName = "Hava Durumu (Bing Weather)", PackagePattern = "Microsoft.BingWeather", DescTr = "MSN Hava durumu uygulaması", DescEn = "MSN Weather app" },
                new InstalledBloatApp { FriendlyName = "Solitaire & Casual Games", PackagePattern = "Microsoft.MicrosoftSolitaireCollection", DescTr = "Reklamlı kart oyunları paketi", DescEn = "Ad-supported card games" },
                new InstalledBloatApp { FriendlyName = "İpuçları (Microsoft Tips)", PackagePattern = "Microsoft.Getstarted", DescTr = "Windows tanıtım ve ipucu uygulaması", DescEn = "Windows tips & upsell app" },
                new InstalledBloatApp { FriendlyName = "Yardım Al (Get Help)", PackagePattern = "Microsoft.GetHelp", DescTr = "Destek sohbet botu", DescEn = "Support bot app" },
                new InstalledBloatApp { FriendlyName = "Kişiler (Microsoft People)", PackagePattern = "Microsoft.People", DescTr = "Eski kişi eşitleme bileşeni", DescEn = "Legacy contacts bar integration" },
                new InstalledBloatApp { FriendlyName = "Power Automate Desktop", PackagePattern = "Microsoft.PowerAutomateDesktop", DescTr = "Kurumsal akış otomasyon aracı", DescEn = "Enterprise flow automation tool" },
                new InstalledBloatApp { FriendlyName = "Microsoft 365 (Office Hub)", PackagePattern = "Microsoft.MicrosoftOfficeHub", DescTr = "Office abonelik tanıtım uygulaması", DescEn = "Microsoft 365 promotional hub" },
                new InstalledBloatApp { FriendlyName = "Geri Bildirim Merkezi (Feedback Hub)", PackagePattern = "Microsoft.WindowsFeedbackHub", DescTr = "Microsoft telemetri/anket uygulaması", DescEn = "Feedback and survey client" },
                new InstalledBloatApp { FriendlyName = "Haritalar (Windows Maps)", PackagePattern = "Microsoft.WindowsMaps", DescTr = "Arka plan harita güncelleme servisi", DescEn = "Windows Maps app" },
                new InstalledBloatApp { FriendlyName = "Microsoft Copilot (Uygulama)", PackagePattern = "Microsoft.Copilot", DescTr = "Mağaza tabanlı Copilot uygulaması", DescEn = "Store Copilot wrapper app" }
            };

            List<InstalledBloatApp> found = new List<InstalledBloatApp>();
            try
            {
                string psOut = CommandRunner.RunCapture("powershell.exe",
                    "-NoProfile -Command \"Get-AppxPackage | Select-Object -ExpandProperty Name\"", 60000);
                if (!string.IsNullOrWhiteSpace(psOut))
                {
                    string[] lines = psOut.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    HashSet<string> installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        installed.Add(lines[i].Trim());
                    }

                    foreach (InstalledBloatApp c in candidates)
                    {
                        if (installed.Contains(c.PackagePattern))
                        {
                            c.FullPackageName = c.PackagePattern;
                            // Nothing is pre-selected: the user picks what to remove.
                            c.IsSelected = false;
                            found.Add(c);
                        }
                    }
                }
            }
            catch { }
            return found;
        }

        // Removes the app for the current user and reports whether it is really gone.
        // The package name ends up inside a PowerShell command line, so only the plain
        // characters that real package names use are accepted.
        public static bool RemoveBloatApp(string packageName)
        {
            if (string.IsNullOrEmpty(packageName)) return false;
            for (int i = 0; i < packageName.Length; i++)
            {
                char c = packageName[i];
                if (!(char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_')) return false;
            }

            string output;
            int exitCode = CommandRunner.Run("powershell.exe",
                string.Format("-NoProfile -Command \"Get-AppxPackage -Name '{0}' | Remove-AppxPackage -ErrorAction SilentlyContinue; if (Get-AppxPackage -Name '{0}') {{ exit 1 }} else {{ exit 0 }}\"", packageName),
                120000, out output);
            return exitCode == 0;
        }
    }
}
