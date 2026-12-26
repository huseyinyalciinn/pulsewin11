using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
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

            // Top Header Telemetry Titles
            d["hdr_cpu"] = new string[] { "İŞLEMCİ / CPU", "PROCESSOR / CPU", "المعالج / CPU", "PROZESSOR / CPU", "PROCESADOR / CPU", "PROCESSEUR / CPU", "ПРОЦЕССОР / CPU", "处理器 / CPU" };
            d["hdr_ram"] = new string[] { "BELLEK / RAM", "MEMORY / RAM", "الذاكرة / RAM", "ARBEITSSPEICHER", "MEMORIA / RAM", "MÉMOIRE / RAM", "ПАМЯТЬ / ОЗУ", "内存 / RAM" };
            d["hdr_net"] = new string[] { "AĞ / İNTERNET", "NETWORK", "الشبكة", "NETZWERK", "RED / INTERNET", "RÉSEAU", "СЕТЬ", "网络流量" };
            d["hdr_gpu"] = new string[] { "EKRAN KARTI / GPU", "GRAPHICS / GPU", "كرت الشاشة / GPU", "GRAFIKKARTE / GPU", "GRÁFICOS / GPU", "CARTE GRAPHIQUE", "ВИДЕОКАРТА / GPU", "显卡 / GPU" };
            d["hdr_pwr"] = new string[] { "GÜÇ & SICAKLIK", "POWER & THERMAL", "الطاقة والحرارة", "ENERGIE & THERMIK", "ENERGÍA Y TEMP.", "ÉNERGIE & THERMIQUE", "ПИТАНИЕ И ТЕМП.", "电源与散热" };

            d["lbl_free"] = new string[] { "Boş: ", "Free: ", "متاح: ", "Frei: ", "Libre: ", "Libre : ", "Свободно: ", "可用: " };
            d["lbl_cached"] = new string[] { "Önbellek: ", "Cached: ", "مؤقت: ", "Cache: ", "Caché: ", "Cache : ", "Кэш: ", "缓存: " };
            d["lbl_thermal_ok"] = new string[] { "Sıcaklık İdeal", "Thermal Normal", "الحرارة طبيعية", "Temperatur OK", "Temp. Normal", "Température OK", "Температура в норме", "温度正常" };
            d["lbl_cstate_ok"] = new string[] { "✓ Boşta soğutma aktif", "✓ Idle cooling active", "✓ التبريد الخامل نشط", "✓ Leerlauf-Kühlung aktiv", "✓ Enfriamiento activo", "✓ Refroidissement actif", "✓ Охлаждение активно", "✓ 待机降温已激活" };
            d["lbl_grade"] = new string[] { "Derece: ", "Grade: ", "الدرجة: ", "Note: ", "Nivel: ", "Note : ", "Оценка: ", "评级: " };

            // 5 Health Pillar Titles
            d["pil_mem"] = new string[] { "BELLEK SAĞLIĞI", "MEMORY HEALTH", "صحة الذاكرة", "RAM-ZUSTAND", "SALUD DE RAM", "SANTÉ RAM", "ПАМЯТЬ", "内存健康" };
            d["pil_thm"] = new string[] { "FAN & SOĞUTMA", "COOLING & POWER", "التبريد والطاقة", "KÜHLUNG & ENERGIE", "FRÍO Y ENERGÍA", "REFROIDISSEMENT", "ОХЛАЖДЕНИЕ", "散热与电源" };
            d["pil_dsk"] = new string[] { "DİSK ALANI", "DISK HEADROOM", "مساحة القرص", "SPEICHERPLATZ", "ESPACIO EN DISCO", "ESPACE DISQUE", "ДИСК", "磁盘空间" };
            d["pil_sec"] = new string[] { "GÜVENLİK & İMZA", "SECURITY & TRUST", "الأمان والتوقيع", "SICHERHEIT", "SEGURIDAD", "SÉCURITÉ", "БЕЗОПАСНОСТЬ", "安全与签名" };
            d["pil_opt"] = new string[] { "HIZLANDIRMA", "SPEED TUNING", "التسريع", "OPTIMIERUNG", "OPTIMIZACIÓN", "OPTIMISATION", "УСКОРЕНИЕ", "系统提速" };

            // 13 Sidebar Navigation Tabs
            d["nav_0"] = new string[] { "★  Tek Tık Hızlandır & Sağlık", "★  1-Click Boost & Health", "★  تسريع بنقرة وصحة النظام", "★  1-Klick-Boost & Zustand", "★  Turbo en 1 Clic y Salud", "★  Boost 1-Clic & Santé", "★  Ускорение в 1 клик", "★  一键加速与系统体检" };
            d["nav_1"] = new string[] { "⚙  7/24 Otopilot & Kurallar", "⚙  24/7 Autopilot & Rules", "⚙  الطيار الآلي والقواعد 24/7", "⚙  24/7 Autopilot & Regeln", "⚙  Piloto Automático 24/7", "⚙  Pilote Auto 24/7 & Règles", "⚙  Автопилот 24/7 и правила", "⚙  全天候自动驾驶与规则" };
            d["nav_2"] = new string[] { "⚡  Anında RAM Rahatlat", "⚡  Instant RAM Relief", "⚡  تحرير الذاكرة فوراً", "⚡  RAM sofort freigeben", "⚡  Liberar RAM al Instante", "⚡  Libérer la RAM", "⚡  Очистка памяти (ОЗУ)", "⚡  无感释放内存" };
            d["nav_3"] = new string[] { "❄  Fan Sustur & Pil Sağlığı", "❄  Silence Fan & Battery", "❄  تهدئة المروحة وصحة البطارية", "❄  Lüfter leise & Akku-Check", "❄  Silenciar Fan y Batería", "❄  Silence & Santé Batterie", "❄  Тихий кулер и батарея", "❄  静音降温与电池健康" };
            d["nav_4"] = new string[] { "🚀  Windows'u Hafiflet", "🚀  Speed Up Windows", "🚀  تخفيف وتسريع ويندوز", "🚀  Windows beschleunigen", "🚀  Acelerar Windows", "🚀  Accélérer Windows", "🚀  Ускорение Windows", "🚀  系统精简与提速" };
            d["nav_5"] = new string[] { "🧹  Gereksizleri Kaldır", "🧹  Remove Bloatware", "🧹  إزالة البرامج الزائدة", "🧹  Bloatware entfernen", "🧹  Quitar Apps Basura", "🧹  Supprimer Bloatwares", "🧹  Удаление мусорных ПО", "🧹  卸载预装冗余应用" };
            d["nav_6"] = new string[] { "🌐  İnterneti Kim Yiyor?", "🌐  Who Uses My Internet?", "🌐  من يستهلك الإنترنت؟", "🌐  Wer nutzt mein Internet?", "🌐  ¿Quién Usa Mi Internet?", "🌐  Qui utilise mon Internet ?", "🌐  Кто тратит интернет?", "🌐  网络占用监控" };
            d["nav_7"] = new string[] { "📊  Çalışan Programlar", "📊  Running Programs", "📊  البرامج قيد التشغيل", "📊  Laufende Programme", "📊  Programas Activos", "📊  Programmes actifs", "📊  Запущенные процессы", "📊  运行进程监控" };
            d["nav_8"] = new string[] { "🚦  Açılışı Hızlandır", "🚦  Fast Boot & Startup", "🚦  تسريع إقلاع النظام", "🚦  Schnellstart & Autostart", "🚦  Arranque Rápido", "🚦  Démarrage rapide", "🚦  Быстрый запуск ПК", "🚦  开机启动项加速" };
            d["nav_9"] = new string[] { "🔧  Arka Plan Servisleri", "🔧  Background Services", "🔧  خدمات الخلفية", "🔧  Hintergrunddienste", "🔧  Servicios de Fondo", "🔧  Services d'arrière-plan", "🔧  Фоновые службы", "🔧  后台服务优化" };
            d["nav_10"] = new string[] { "💾  Diskte Yer Aç", "💾  Free Up Disk Space", "💾  توفير مساحة القرص", "💾  Speicherplatz freigeben", "💾  Liberar Espacio en Disco", "💾  Libérer de l'espace disque", "💾  Очистка диска и папок", "💾  磁盘清理与大文件夹" };
            d["nav_11"] = new string[] { "🛡  Risk Tarama & Hızlı DNS", "🛡  Threat Scan & Fast DNS", "🛡  فحص المخاطر وأسرع DNS", "🛡  Risikoscan & Schnelles DNS", "🛡  Escaneo de Riesgos y DNS", "🛡  Scan Sécurité & DNS Rapide", "🛡  Проверка угроз и DNS", "🛡  风险查杀与极速 DNS" };
            d["nav_12"] = new string[] { "💎  Destek & Teknik Servis", "💎  Support & IT Report", "💎  الدعم وتقرير الصيانة", "💎  Support & IT-Bericht", "💎  Soporte e Informe IT", "💎  Soutien & Rapport IT", "💎  Поддержка и отчёт IT", "💎  开源支持与技术报告" };

            // 3-Second Instant Hook Headlines & Buttons
            d["hero_hook_title"] = new string[] {
                "Kasan, ısınan ve şişen bilgisayarınızı tek tıkla rahatlatın ⚡",
                "Stop the lag, silence the fan & free your RAM in one click ⚡",
                "تخلّص من البطء وصوت المروحة وحرّر الذاكرة بنقرة واحدة ⚡",
                "Schluss mit Rucklern, lauten Lüftern & vollem RAM mit einem Klick ⚡",
                "Elimina la lentitud, silencia el ventilador y libera RAM en un clic ⚡",
                "Fini les lenteurs, le ventilateur bruyant et la RAM saturée en un clic ⚡",
                "Уберите тормоза, шум кулера и нехватку ОЗУ в один клик ⚡",
                "一键告别卡顿、风扇狂转与内存爆满，让电脑瞬间轻快如新 ⚡"
            };
            d["hero_hook_sub"] = new string[] {
                "Siz işinize veya oyununuza bakın; Otopilot arka planda bilgisayarınızı yormadan kendi kendine denetlesin, soğutsun ve korusun. Bozma riski yok: her işlem tek tıkla geri alınabilir.",
                "Focus on your work or game while Autopilot quietly checks, cools, and speeds up your PC 24/7. Zero risk: every change is 100% reversible in one click.",
                "ركّز على عملك أو ألعابك بينما يقوم الطيار الآلي بفحص جهازك وتبريده وتسريعه تلقائياً على مدار الساعة. أمان تام وإمكانية التراجع بنقرة واحدة.",
                "Konzentriere dich auf Arbeit oder Spiel – der Autopilot prüft, kühlt und beschleunigt deinen PC rund um die Uhr. Null Risiko: alles ist mit einem Klick umkehrbar.",
                "Concéntrate en tu trabajo o juego mientras el Piloto Automático revisa, enfría y acelera tu PC 24/7. Cero riesgo: todo es 100% reversible en un clic.",
                "Concentrez-vous sur vos tâches pendant que le Pilote Automatique vérifie, refroidit et accélère votre PC 24h/24. Zéro risque : tout est réversible en un clic.",
                "Занимайтесь делами или играйте, пока Автопилот 24/7 проверяет, охлаждает и ускоряет ПК. Без риска: любое изменение обратимо в один клик.",
                "专注您的工作或游戏，自动驾驶在后台全天候自动巡检、降温与提速。零风险设计：所有优化均可一键还原。"
            };
            d["btn_autoheal"] = new string[] {
                "✨ Bilgisayarımı Şimdi Rahatlat (Tek Tık)", "✨ Boost & Fix My PC Now (1-Click)", "✨ سرّع وأصلح جهازي الآن",
                "✨ PC jetzt optimieren (1-Klick)", "✨ Acelerar y Reparar Mi PC Ahora", "✨ Optimiser mon PC maintenant",
                "✨ Ускорить мой ПК (в 1 клик)", "✨ 立即一键全面提速"
            };
            d["btn_reaudit"] = new string[] { "🔄 Tekrar Kontrol Et", "🔄 Check Again", "🔄 إعادة الفحص", "🔄 Erneut prüfen", "🔄 Revisar de Nuevo", "🔄 Vérifier à nouveau", "🔄 Проверить снова", "🔄 重新体检" };
            d["btn_html"] = new string[] { "📄 Rapor Al", "📄 Full Report", "📄 تقرير كامل", "📄 Bericht", "📄 Informe HTML", "📄 Rapport HTML", "📄 HTML-отчёт", "📄 导出报告" };
            d["btn_share"] = new string[] { "📸 Skor Kartı Paylaş", "📸 Share Score Card", "📸 مشاركة بطاقة الأداء", "📸 Score-Karte teilen", "📸 Compartir Tarjeta", "📸 Partager le score", "📸 Поделиться карточкой", "📸 生成分享卡片" };
            d["btn_tray"] = new string[] { "↘ Arka Plana Al (7/24 Korusun)", "↘ Hide to Tray (Guard 24/7)", "↘ تصغير للخلفية (حماية 24/7)", "↘ In den Hintergrund (24/7 Schutz)", "↘ Minimizar (Proteger 24/7)", "↘ Réduire (Protection 24/7)", "↘ В трей (Защита 24/7)", "↘ 最小化到托盘（全天候守护）" };
            d["btn_update"] = new string[] { "🔄 Güncelleme", "🔄 Update", "🔄 تحديث", "🔄 Update", "🔄 Actualizar", "🔄 Mise à jour", "🔄 Обновить", "🔄 检查更新" };
            d["btn_guide"] = new string[] { "❓ Rehber", "❓ Guide", "❓ دليل", "❓ Anleitung", "❓ Guía", "❓ Guide", "❓ Гид", "❓ 指南" };
            d["btn_feedback"] = new string[] { "💬 Geri Bildirim", "💬 Feedback", "💬 ملاحظات", "💬 Feedback", "💬 Comentarios", "💬 Avis", "💬 Отзыв", "💬 反馈" };
            d["mode_simple"] = new string[] { "✨ Sade Mod (6) · Tümünü Gör ▾", "✨ Simple Mode (6) · Show All ▾", "✨ الوضع البسيط (6) · عرض الكل ▾", "✨ Einfach (6) · Alle zeigen ▾", "✨ Modo Simple (6) · Ver Todo ▾", "✨ Mode Simple (6) · Tout voir ▾", "✨ Простой (6) · Показать все ▾", "✨ 简洁模式 (6) · 显示全部 ▾" };
            d["mode_expert"] = new string[] { "🛠 Tüm Araçlar (13) · Sadeleştir ▴", "🛠 All Tools (13) · Simplify ▴", "🛠 كل الأدوات (13) · تبسيط ▴", "🛠 Alle Tools (13) · Vereinfachen ▴", "🛠 Todas (13) · Simplificar ▴", "🛠 Tous les outils (13) · Simplifier ▴", "🛠 Все (13) · Упростить ▴", "🛠 全部工具 (13) · 精简 ▴" };
            d["snow_tip_on"] = new string[] { "Kış kar efektini kapat", "Disable winter snowfall effect", "إيقاف تأثير تساقط الثلج", "Schneefall-Effekt deaktivieren", "Desactivar efecto de nieve", "Désactiver l'effet neige", "Отключить эффект снега", "关闭冬季飘雪效果" };
            d["snow_tip_off"] = new string[] { "Kış kar efektini aç", "Enable winter snowfall effect", "تشغيل تأثير تساقط الثلج", "Schneefall-Effekt aktivieren", "Activar efecto de nieve", "Activer l'effet neige", "Включить эффект снега", "开启冬季飘雪效果" };
            d["autopilot_on"] = new string[] { "● Otopilot: AÇIK", "● Autopilot: ON", "● الطيار الآلي: مفعل", "● Autopilot: AN", "● Piloto Auto: ON", "● Pilote Auto : ACTIF", "● Автопилот: ВКЛ", "● 自动驾驶：开启" };
            d["autopilot_off"] = new string[] { "○ Otopilot: KAPALI", "○ Autopilot: OFF", "○ الطيار الآلي: متوقف", "○ Autopilot: AUS", "○ Piloto Auto: OFF", "○ Pilote Auto : ARRÊT", "○ Автопилот: ВЫКЛ", "○ 自动驾驶：关闭" };
            d["admin_yes"] = new string[] { "✓ Yönetici", "✓ Admin", "✓ مسؤول", "✓ Admin", "✓ Admin", "✓ Admin", "✓ Админ", "✓ 管理员" };
            d["admin_no"] = new string[] { "▲ Yönetici Başlat", "▲ Run Admin", "▲ تشغيل كمسؤول", "▲ Als Admin", "▲ Modo Admin", "▲ Mode Admin", "▲ От админа", "▲ 管理员运行" };

            // System Tray Menu, Tooltip & Balloons (8 Languages)
            d["tray_open"] = new string[] { "PulseWin11 Panelini Aç", "Open PulseWin11 Panel", "فتح لوحة PulseWin11", "PulseWin11-Panel öffnen", "Abrir panel de PulseWin11", "Ouvrir le panneau PulseWin11", "Открыть панель PulseWin11", "打开 PulseWin11 面板" };
            d["tray_ram"] = new string[] { "⚡ Akıllı RAM Temizle", "⚡ Smart RAM Clean", "⚡ تنظيف الذاكرة الذكي", "⚡ Intelligente RAM-Bereinigung", "⚡ Limpieza inteligente de RAM", "⚡ Nettoyage intelligent de la RAM", "⚡ Умная очистка ОЗУ", "⚡ 智能内存清理" };
            d["tray_autoheal"] = new string[] { "✨ Tek Tık Otonom İyileştir (Auto-Heal)", "✨ 1-Click Autonomous Self-Heal", "✨ إصلاح تلقائي بنقرة واحدة", "✨ 1-Klick-Selbstheilung (Auto-Heal)", "✨ Auto-reparación en 1 clic", "✨ Auto-réparation en 1 clic", "✨ Авто-лечение в 1 клик", "✨ 一键自动修复 (Auto-Heal)" };
            d["tray_silent"] = new string[] { "🤫 Sessiz & Serin Güç Modu", "🤫 Silent & Cool Power Mode", "🤫 وضع الطاقة الهادئ والبارد", "🤫 Leiser & kühler Energiemodus", "🤫 Modo Silencioso y Frío", "🤫 Mode Silencieux & Froid", "🤫 Тихий и прохладный режим", "🤫 静音降温电源模式" };
            d["tray_gaming"] = new string[] { "🔥 Akıllı Tam Güç (Oyun Modu)", "🔥 Smart Full Power (Gaming Mode)", "🔥 طاقة كاملة ذكية (وضع الألعاب)", "🔥 Volle Leistung (Spielemodus)", "🔥 Máxima potencia inteligente (Juegos)", "🔥 Pleine puissance (Mode Jeu)", "🔥 Полная мощность (Игровой режим)", "🔥 智能全速模式（游戏）" };
            d["tray_exit"] = new string[] { "Çıkış (Tamamen Kapat)", "Exit (Quit Completely)", "خروج (إغلاق كامل)", "Beenden (Vollständig schließen)", "Salir (Cerrar por completo)", "Quitter (Fermer complètement)", "Выход (Закрыть полностью)", "退出（完全关闭）" };
            d["tray_tip_fmt"] = new string[] { "PulseWin11 | CPU %{0:0} | RAM %{1} | Otopilot: {2}", "PulseWin11 | CPU {0:0}% | RAM {1}% | Autopilot: {2}", "PulseWin11 | المعالج {0:0}% | الذاكرة {1}% | آلي: {2}", "PulseWin11 | CPU {0:0}% | RAM {1}% | Autopilot: {2}", "PulseWin11 | CPU {0:0}% | RAM {1}% | Piloto: {2}", "PulseWin11 | CPU {0:0}% | RAM {1}% | Pilote: {2}", "PulseWin11 | ЦП {0:0}% | ОЗУ {1}% | Автопилот: {2}", "PulseWin11 | CPU {0:0}% | 内存 {1}% | 自动: {2}" };
            d["state_on"] = new string[] { "AÇIK", "ON", "مفعل", "AN", "ON", "ACTIF", "ВКЛ", "开启" };
            d["state_off"] = new string[] { "KAPALI", "OFF", "متوقف", "AUS", "OFF", "ARRÊT", "ВЫКЛ", "关闭" };
            d["tray_title"] = new string[] { "PulseWin11 Otopilot", "PulseWin11 Autopilot", "الطيار الآلي PulseWin11", "PulseWin11 Autopilot", "Piloto Automático PulseWin11", "Pilote Automatique PulseWin11", "Автопилот PulseWin11", "PulseWin11 自动驾驶" };
            d["tray_boot"] = new string[] { "Arka planda otonom koruma ve öz-denetim aktif.", "Autonomous protection & self-audit active in tray.", "الحماية التلقائية والتدقيق الذاتي نشطان في الخلفية.", "Autonomer Schutz & Selbstprüfung im Infobereich aktiv.", "Protección autónoma y autoauditoría activas en segundo plano.", "Protection autonome et auto-audit actifs en arrière-plan.", "Автономная защита и самопроверка активны в трее.", "后台自动守护与自检已激活。" };
            d["tray_min"] = new string[] { "Uygulama sistem tepsisinde otonom denetime devam ediyor. Çift tıklayarak açabilirsiniz.", "PulseWin11 continues autonomous guarding in the system tray.", "يواصل التطبيق الحماية التلقائية في علبة النظام. انقر مرتين للفتح.", "PulseWin11 läuft im Infobereich weiter. Doppelklick zum Öffnen.", "PulseWin11 sigue protegiendo el equipo en la bandeja del sistema.", "PulseWin11 poursuit la surveillance autonome dans la zone de notification.", "PulseWin11 продолжает автономную защиту в системном трее.", "PulseWin11 正在系统托盘中继续自动守护。双击图标即可打开。" };

            // Shareable PNG Health Score Card (8 Languages)
            d["card_title"] = new string[] { "⚡ PulseWin11 {0} · KIZILELMA — Sistem Sağlık Karnesi", "⚡ PulseWin11 {0} · KIZILELMA — System Health Card", "⚡ PulseWin11 {0} · KIZILELMA — بطاقة صحة النظام", "⚡ PulseWin11 {0} · KIZILELMA — System-Gesundheitskarte", "⚡ PulseWin11 {0} · KIZILELMA — Tarjeta de Salud", "⚡ PulseWin11 {0} · KIZILELMA — Bilan de Santé PC", "⚡ PulseWin11 {0} · KIZILELMA — Карта здоровья ПК", "⚡ PulseWin11 {0} · KIZILELMA — 系统健康评分卡" };
            d["card_score"] = new string[] { "Sistem Sağlık Skoru:  {0} / 100   (Derece: {1})", "System Health Score:  {0} / 100   (Grade: {1})", "نقاط صحة النظام:  {0} / 100   (التقييم: {1})", "System-Gesundheitsscore:  {0} / 100   (Note: {1})", "Puntuación de Salud:  {0} / 100   (Nivel: {1})", "Score de Santé Système :  {0} / 100   (Note : {1})", "Индекс здоровья ПК:  {0} / 100   (Оценка: {1})", "系统健康总评分： {0} / 100   （评级：{1}）" };
            d["card_pillars"] = new string[] { "Bellek: {0}/100  ·  Termal & C-State: {1}/100  ·  Disk: {2}/100  ·  Güvenlik: {3}/100  ·  Hızlandırma: {4}/100", "Memory: {0}/100  ·  Thermal & C-State: {1}/100  ·  Disk: {2}/100  ·  Security: {3}/100  ·  Tuning: {4}/100", "الذاكرة: {0}/100  ·  الحرارة: {1}/100  ·  القرص: {2}/100  ·  الأمان: {3}/100  ·  التحسين: {4}/100", "RAM: {0}/100  ·  Thermik & C-State: {1}/100  ·  Disk: {2}/100  ·  Sicherheit: {3}/100  ·  Tuning: {4}/100", "RAM: {0}/100  ·  Térmica & C-State: {1}/100  ·  Disco: {2}/100  ·  Seguridad: {3}/100  ·  Ajustes: {4}/100", "RAM : {0}/100  ·  Thermique : {1}/100  ·  Disque : {2}/100  ·  Sécurité : {3}/100  ·  Optim. : {4}/100", "ОЗУ: {0}/100  ·  Охлаждение: {1}/100  ·  Диск: {2}/100  ·  Защита: {3}/100  ·  Твики: {4}/100", "内存: {0}/100  ·  散热温控: {1}/100  ·  磁盘: {2}/100  ·  安全: {3}/100  ·  提速: {4}/100" };
            d["card_totals"] = new string[] { "Toplam Kazanılan RAM: {0}   ·   Temizlenen Disk Çöpü: {1}   ·   {2}", "Total RAM Reclaimed: {0}   ·   Disk Junk Cleaned: {1}   ·   {2}", "إجمالي الذاكرة المحررة: {0}   ·   القرص المنظف: {1}   ·   {2}", "Freigegebener RAM: {0}   ·   Bereinigter Speicher: {1}   ·   {2}", "RAM liberada: {0}   ·   Espacio limpiado: {1}   ·   {2}", "RAM libérée : {0}   ·   Disque nettoyé : {1}   ·   {2}", "Освобождено ОЗУ: {0}   ·   Очищено на диске: {1}   ·   {2}", "累计释放内存: {0}   ·   累计清理垃圾: {1}   ·   {2}" };
            d["card_footer"] = new string[] { "Ücretsiz & MIT Açık Kaynak ({0} Tek Exe):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin", "Free & MIT Open Source ({0} Single Exe):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin", "مجاني ومفتوح المصدر MIT ({0}):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin", "Kostenlos & MIT Open Source ({0} Exe):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin", "Gratis y Open Source MIT ({0} Exe único):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin", "Gratuit & Open Source MIT ({0} Exe) :  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin", "Бесплатно и Open Source MIT ({0} .exe):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin", "免费 MIT 开源（{0} 单文件）： github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin" };

            // Tab 1 Headless CLI Reference Block (8 Languages)
            d["cli_ref_block"] = new string[] {
                "PulseWin11.exe --tray               # Sistem tepsisinde sessiz 7/24 otonom koruma\n" +
                "PulseWin11.exe --auto-heal          # Tek komutla RAM + Termal + Önbellek + Önerilen ayarları onar\n" +
                "PulseWin11.exe --clean-ram          # Ön plan korumalı akıllı RAM boşaltma\n" +
                "PulseWin11.exe --clean-disk         # Güvenli geçici önbellek temizliği\n" +
                "PulseWin11.exe --self-audit         # Konsola 0-100 Sistem Sağlık Skoru ve bulgu raporu basar",

                "PulseWin11.exe --tray               # Silent 24/7 autonomous guard in system tray\n" +
                "PulseWin11.exe --auto-heal          # One-command RAM + Thermal + Cache + Recommended tweaks\n" +
                "PulseWin11.exe --clean-ram          # Foreground-safe smart RAM trim\n" +
                "PulseWin11.exe --clean-disk         # Safe temporary cache cleanup\n" +
                "PulseWin11.exe --self-audit         # Prints 0-100 System Health Score & findings to console",

                "PulseWin11.exe --tray               # حماية تلقائية صامتة 24/7 في علبة النظام\n" +
                "PulseWin11.exe --auto-heal          # إصلاح الذاكرة والحرارة والملفات المؤقتة بأمر واحد\n" +
                "PulseWin11.exe --clean-ram          # تحرير ذكي للذاكرة مع حماية التطبيق النشط\n" +
                "PulseWin11.exe --clean-disk         # تنظيف آمن للملفات المؤقتة\n" +
                "PulseWin11.exe --self-audit         # طباعة نقاط صحة النظام 0-100 والتقرير في وحدة التحكم",

                "PulseWin11.exe --tray               # Stiller 24/7-Autopilot-Schutz im Infobereich\n" +
                "PulseWin11.exe --auto-heal          # RAM + Thermik + Cache + empfohlene Tweaks per Befehl\n" +
                "PulseWin11.exe --clean-ram          # Vordergrund-sichere RAM-Freigabe\n" +
                "PulseWin11.exe --clean-disk         # Sichere Bereinigung temporärer Caches\n" +
                "PulseWin11.exe --self-audit         # Gibt 0-100 System-Gesundheitsscore in der Konsole aus",

                "PulseWin11.exe --tray               # Protección autónoma silenciosa 24/7 en la bandeja\n" +
                "PulseWin11.exe --auto-heal          # RAM + Térmica + Caché + ajustes recomendados en un comando\n" +
                "PulseWin11.exe --clean-ram          # Limpieza inteligente de RAM protegiendo la app activa\n" +
                "PulseWin11.exe --clean-disk         # Limpieza segura de cachés temporales\n" +
                "PulseWin11.exe --self-audit         # Imprime la puntuación de salud 0-100 en la consola",

                "PulseWin11.exe --tray               # Protection autonome silencieuse 24h/24 dans la barre\n" +
                "PulseWin11.exe --auto-heal          # RAM + Thermique + Cache + réglages recommandés en 1 commande\n" +
                "PulseWin11.exe --clean-ram          # Libération RAM intelligente sans toucher l'app active\n" +
                "PulseWin11.exe --clean-disk         # Nettoyage sûr des caches temporaires\n" +
                "PulseWin11.exe --self-audit         # Affiche le score de santé 0-100 dans la console",

                "PulseWin11.exe --tray               # Тихая автономная защита 24/7 в системном трее\n" +
                "PulseWin11.exe --auto-heal          # ОЗУ + Охлаждение + Кэш + рекомендуемые твики одной командой\n" +
                "PulseWin11.exe --clean-ram          # Умная очистка ОЗУ с защитой активного окна\n" +
                "PulseWin11.exe --clean-disk         # Безопасная очистка временного кэша\n" +
                "PulseWin11.exe --self-audit         # Выводит индекс здоровья ПК 0-100 и отчёт в консоль",

                "PulseWin11.exe --tray               # 系统托盘静默全天候自动守护\n" +
                "PulseWin11.exe --auto-heal          # 一条命令完成内存 + 散热 + 缓存 + 推荐优化\n" +
                "PulseWin11.exe --clean-ram          # 保护前台应用的智能内存释放\n" +
                "PulseWin11.exe --clean-disk         # 安全清理临时缓存文件\n" +
                "PulseWin11.exe --self-audit         # 在控制台输出 0-100 系统健康评分与检测报告"
            };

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
