<div align="center" dir="rtl">

🌐 **اللغة / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**اجعل ويندوز 10 و11 أسرع وأهدأ وأنقى بنقرة واحدة — ملف `.exe` واحد مفتوح المصدر بحجم ~305 كيلوبايت، بدون تثبيت، بدون تتبّع، ومع نسخ احتياطية كاملة للتراجع.**

[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**⬇️ تحميل PulseWin11.exe**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🌐 الموقع الرسمي**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 جميع الإصدارات**](https://github.com/huseyinyalciinn/pulsewin11/releases)

</div>

<div dir="rtl">

![الواجهة الرئيسية لـ PulseWin11](../screenshots/01_self_audit_dashboard.png)

## أبرز المزايا

- **تقرير صحة النظام:** يفحص الذاكرة والطاقة والقرص والأمان والإعدادات (درجة من 0 إلى 100 مع تصدير HTML).
- **أوضاع الطاقة والتبريد:** أربعة أوضاع جاهزة لضبط حدود المعالج وتقليل صوت المروحة عبر خطة طاقة ويندوز.
- **تحرير الذاكرة دون تقطيع:** يفرّغ ذاكرة التطبيقات الخلفية دون المساس بالنافذة النشطة أو عمليات النظام.
- **الخصوصية وتعديلات الواجهة:** يقلّل التتبّع والإعلانات وCopilot مع نسخ القيم الأصلية احتياطياً قبل أي تعديل.
- **تنظيف القرص:** يزيل الملفات المؤقتة ومخلفات التحديثات وذاكرة التخزين المؤقت دون لمس ملفات تعريف الارتباط أو كلمات المرور.
- **بدء التشغيل والخدمات والعمليات والشبكة:** يعرض العناصر مع توقيعاتها الرقمية.
- **فحص المخاطر وقياس DNS:** يتحقق من العمليات غير الموقعة وملف `hosts` ويقيس زمن استجابة خوادم DNS.
- **الطيار الآلي:** قواعد أتمتة اختيارية («إذا ← إذن») — **مُعطّل افتراضياً**.

## نموذج الأمان

- **بدون أي تتبّع (Telemetry):** لا يجمع أي بيانات؛ الطلب الشبكي الوحيد هو فحص التحديثات اليدوي من GitHub.
- **لا يمس أمان ويندوز:** لا يعدّل Defender أو الجدار الناري أو UAC أو Windows Update.
- **يسأل ويحفظ نسخة احتياطية أولاً:** كل تغيير يتطلب تأكيداً ويحفظ القيم الأصلية في `%LOCALAPPDATA%\PulseWin11\Snapshots`.
- **بدون مكتبات خارجية:** يُبنى مباشرة باستخدام مُصرّف C# المدمج في ويندوز (`.\build.ps1`).

</div>

```powershell
# التحقق من بصمة SHA-256 مقارنة بملف SHA256SUMS.txt
Get-FileHash .\PulseWin11.exe -Algorithm SHA256
```

<div dir="rtl">

التفاصيل: [SECURITY.md](../SECURITY.md) · [CONTRIBUTING.md](../CONTRIBUTING.md)

---

👨‍💻 **طُوّر بواسطة حسين يالتشين (Hüseyin Yalçın)** · الرخصة: [MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)

</div>
