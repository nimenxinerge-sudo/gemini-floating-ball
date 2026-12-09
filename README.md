# Gemini Floating Ball

**Language**: **English** | [简体中文 (README.zh-CN.md)](README.zh-CN.md)

## Help Us Test the Free-Tier Limits

> Help us test the free-tier limits: This project uses the Google AI Studio free tier. Selection translation defaults to gemini-3.5-flash-lite, falling back to gemini-flash-lite-latest, then gemini-3.5-flash on rate limits or failures; live captions use models/gemini-4-live-translate. We don't yet know the real daily limit. Please share: how many translations per day, when you hit the limit, whether fallback triggered, and which model was used.

> Please include in your report: 1) approximate translations per day, 2) the exact limit message, 3) whether fallback triggered and which model was finally used.

A lightweight Windows desktop companion featuring a **3D neon-crystal floating orb**, **system-wide silent text selection translator**, and **real-time system audio bilingual captions** — styled in unified dark midnight-blue glass with rainbow neon borders and automatic English / Simplified Chinese localization.

---

## Screenshots

| Context Menu | Live Captions & API Key Settings | Selection Toolbar & Result Card |
|---|---|---|
| ![Context Menu](docs/screenshots/en_menu.png) | ![Live Captions & Settings](docs/screenshots/en_captions.png) | ![Selection Toolbar & Result](docs/screenshots/en_selection.png) |

---

## Highlights

1. **Automatic & Live Bilingual UI (EN / ZH-CN)**
   - Automatically detects Windows display language on launch (`CultureInfo.CurrentUICulture`: Simplified Chinese on `zh-*` systems, English on all other systems).
   - Cycle **Auto (System) / Simplified Chinese / English** directly from the floating ball context menu without restarting, or launch with `--lang=en` / `--lang=zh`.
   - Prompt instructions for Explain/Summarize and default caption target language adapt dynamically to the active UI language, with responsive button/panel sizing so English text never clips.
2. **4-Layer 3D Crystal Star & Orbit Animations**
   - Frameless transparent overlay with zero idle render loop overhead. Hover scales to 105%, press dips to 95%, and left-click triggers a 360-degree rainbow light trail along a `-24°` tilted orbit while toggling the official Gemini desktop app.
   - Opening the context menu smoothly drops the ring into a glowing levitation dock beneath the star, and recovers cleanly when dismissed.
3. **Unified Rainbow Neon-Glass Popups**
   - **Context Menu**: Dark translucent glass panel with dual-layer rainbow border glow, linear vector icons, and smart auto-dismiss (click outside anywhere on desktop/other apps, drag out, press `Esc`, or click the orb again).
   - **Selection Helper**: Silently monitors text selection across browsers, editors, and PDFs (no demo window or stray tray icon), offering **Translate**, **Explain**, **Summarize**, **Polish**, and **Ask Gemini** via direct HTTPS API calls.
   - **Live Bilingual Captions**: Captures system loopback audio via Windows WASAPI, displays real-time source and translated lines in color-accented glass cards, and provides an expandable transcript history window.
4. **Synchronized Lifecycle & Official App Watcher**
   - Automatically starts and stops the background selection helper via shared memory and a Win32 Job Object (`JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE`), preventing orphaned processes even on crash.
   - Optional `--follow-gemini` mode watches both `GeminiAppLauncher` and `Gemini`: stays active while Gemini is minimized to the system tray and exits cleanly together only when Gemini fully closes.

---

## Routing & Quota Architecture

| Entry Point | Transport / Target | Quota Used |
|---|---|---|
| Selection Popup (**Translate / Explain / Summarize / Polish**) | Direct Google Gemini REST API (`gemini-3.5-flash-lite` with fallback) | Local saved Gemini API Key |
| Context Menu (**Live Bilingual Captions**) | Direct Google Live Translate WebSocket (`models/gemini-4-live-translate`) | Same local Gemini API Key |
| **Ask Gemini** & Menu (**Screenshot / Translate / Summarize to Gemini**) | Official local Gemini Windows desktop app | Desktop Gemini account |

---

## Requirements

- **OS**: Windows 10 or Windows 11 (uses built-in `.NET Framework 4.x`; no Visual Studio required).
- **Gemini API Key**: Required for selection AI actions and live captions (obtainable from Google AI Studio).
- **Node.js 22+** *(optional)*: Only needed if you use **Live Bilingual Captions** (built-in native `WebSocket` support). Selection actions use native HTTPS directly with zero Node.js dependency.
- **Official Gemini Desktop App** *(optional)*: Needed for window toggle, Ask Gemini paste-in, and `--follow-gemini` sync.

---

## Quick Start

### 1. Build with Zero External Dependencies

Run the included PowerShell build script from the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Compiled binaries (`dist\Gemini悬浮球.exe`, `dist\划词翻译体验版\Gemini划词翻译体验版.exe`) and runtime scripts will be generated under `dist\`.

### 2. Configure API Key & Run

1. Launch `dist\Gemini悬浮球.exe` (or `dist\启动Gemini悬浮球.vbs`).
2. Right-click the floating orb, open **API Key & Caption Language**, enter your Gemini API Key, keep **Remember key** checked, and save.
3. Highlight text in any application to use Translate, Explain, Summarize, Polish, or Ask Gemini.
4. Switch UI language anytime from the **Language** item in the right-click menu, or pass `--lang=en` / `--lang=zh`.

### 3. Follow Official Gemini Startup (Optional)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\安装开机跟随自启.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\安装开机跟随自启.ps1 -Uninstall
```

---

## Repository Layout

```text
├── src/
│   ├── Core/
│   │   └── Localization.cs             # Shared EN/ZH-CN adapter (system locale + position.cfg)
│   ├── Gemini悬浮球.cs                 # 3D floating orb, animations, rainbow menu & watcher
│   └── 划词翻译体验版/
│       ├── Gemini划词翻译.cs           # Selection monitor, floating bar, direct API & usage log
│       ├── 实时字幕.cs                 # Shared neon-glass GDI+ renderer, captions & DPAPI settings
│       └── 实时字幕.cjs                # Node.js WebSocket client for real-time audio translation
├── assets/
│   └── gemini_star_body.png            # 3D crystal star image embedded into main executable
├── docs/screenshots/                   # Rendered English & Chinese UI previews
├── scripts/
│   ├── 启动Gemini悬浮球.vbs            # Silent windowless launcher
│   └── 安装开机跟随自启.ps1            # Windows Startup shortcut installer / uninstaller
├── build.ps1                           # Zero-dependency .NET 4.x build script
├── config.example.json                 # Reference configuration & model schema (no real keys)
├── .gitignore                          # Excludes binaries, encrypted keys, configs & logs
├── LICENSE                             # MIT License
├── README.md                           # English documentation (default GitHub landing page)
└── README.zh-CN.md                     # Simplified Chinese documentation
```

---

## Privacy & Security

- This repository contains **zero** API keys, credentials, personal paths, or usage history.
- Saved API keys are encrypted locally per Windows user via DPAPI (`%LOCALAPPDATA%\GeminiFloatingBall\captions-key.dat`), and `.gitignore` excludes all `.dat`, `.cfg`, `.log`, `.exe`, and local usage files by default.

---

## License

Released under the [MIT License](LICENSE).
