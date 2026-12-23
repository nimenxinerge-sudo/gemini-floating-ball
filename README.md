# Gemini 桌面悬浮球 v3.0 雏形（Duplex 1 实时语音与看屏版）

一款基于 Windows 原生 `.NET Framework 4.x`（WPF + WinForms）与 Node.js 的轻量级桌面悬浮助手。本仓库为现役运行版的脱敏整理快照（`v3.0-preview.1`），在官方微 3D 悬浮球、全域划词翻译和 WASAPI 实时双语字幕的基础上，完整集成了 **Gemini Live Duplex 1** 全双工实时语音通话与屏幕/窗口共享，并已打通 **Antigravity（反重力）** 派活。

核心分工先说清：**Duplex 1 只负责“看和说”**——看你的屏幕/窗口、语音讲流程，它不能操控电脑、不能改东西；**真正动手干活的是反重力**。语音里说一句“让反重力去改/去查/去写”，悬浮球就通过本地桥接在反重力桌面端新建一个可见任务并开始执行，还能语音查询任务进度。简单说：Duplex 1 是眼睛和嘴，反重力是手，悬浮球把它们接在了一起。

## 界面预览

| 右键菜单与 3D 微立体悬浮球 | Duplex 1 极简高透明语音条 | WASAPI 实时双语字幕 |
| --- | --- | --- |
| ![右键菜单](docs/screenshots/menu.png) | ![极简语音条](docs/screenshots/voice.png) | ![实时字幕](docs/screenshots/captions.png) |

## 核心功能

- **Duplex 1 全双工实时语音与看屏**：直连 `gemini-live-duplex-1`（`v1beta` Live Interactions WebSocket），支持 16kHz 录入、24kHz 播放、随时插话打断、长连接自动续连，以及主屏幕或任意应用窗口每秒 1 帧（长边不超过 1024px）的实时画面共享。
- **极简高透明语音条与全文记录窗**：通话中仅占用底部 `560 × 98` 高透明浮条，提供静音、共享切换、展开完整记录与停止 4 枚矢量按钮；悬浮球白环同步上移呼吸提示通话状态。
- **官方微 3D 四芒星与果冻物理动效**：采用圆润微 3D 高光四芒星主体与分层朦胧白光环，拖动时触发二阶弹簧挤压拉伸与景深视差，静止时自动停帧实现低占用。
- **官方快捷对话窗口（`Alt+G`）联动**：支持右键直开和“左键优先打开快捷对话窗”，官方客户端未启动时自动拉起后呼出；支持 `--follow-gemini` 随官方客户端同启同退。
- **全域划词翻译与实时双语字幕**：后台静默划词工具支持翻译、解释、总结与润色（默认调用 `gemini-3.5-flash-lite`）；系统音频实时字幕走 `models/gemini-4-live-translate`。
- **本地 DPAPI 加密隔离**：划词/字幕密钥（`captions-key.dat`）与实时语音密钥（`voice-key.dat`）均由 Windows DPAPI 加密独立存放在 `%LOCALAPPDATA%\GeminiFloatingBall\`，绝不写入仓库或日志。
- **打通 Antigravity（反重力）派活**：`voice-worker.mjs` 内置三个桥接工具——`dispatch_to_antigravity`（在反重力桌面端新建可见任务并立即执行）、`list_antigravity_tasks`（查最近任务与状态）、`get_antigravity_task_status`（查指定任务状态与摘要），经本地桥接 `127.0.0.1:3847` 调用（可通过 `ANTIGRAVITY_BRIDGE_PORT` 修改端口）。派活需要本地桥接服务正在运行；未启动桥接时，普通 Duplex 1 语音与看屏对话不受影响，只是派不了活。

## 环境要求

- Windows 10 / 11（64 位）
- 系统内置 `.NET Framework 4.x`（无需额外安装 Visual Studio）
- **Node.js 22+**（含 `npm`，用于运行实时语音引擎、实时字幕与可选本地脚本）
- 有效的 Gemini API Key（建议为实时语音单独配置）

## 快速开始

1. 在仓库根目录执行编译脚本：

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   ```

   如需仅先验证 C# 编译、稍后再安装 Node 依赖，可追加 `-SkipNpmInstall`，之后手动进入 `dist\实时语音引擎` 运行 `npm install --omit=dev`。

2. 启动程序：

   ```powershell
   .\dist\Gemini悬浮球.exe
   ```

   或运行 `.\dist\启动Gemini悬浮球.vbs` 静默启动；如需随官方 Gemini 客户端同步启停，可运行：

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\InstallStartupSync.ps1
   ```

   卸载自启快捷方式时添加 `-Uninstall` 参数即可。

3. 配置密钥并开启实时语音：
   - 右键悬浮球 -> **语音密钥与设置**，输入 API Key（或点“导入字幕密钥副本”复用本地字幕密钥）。
   - 右键悬浮球 -> **开启实时语音 (Duplex 1)**，选择“仅实时语音”、“共享整个主屏幕”或指定应用窗口即可开始通话。

4. **配合 OBS 虚拟摄像头使用说明**：
   - 如电脑无物理摄像头、想把手机镜头画面喂给实时对话，可在手机浏览器打开 `VDO.Ninja` 推流至 OBS，并在 OBS 中启动“虚拟摄像机”。
   - 当前 v3.0 雏形原生支持“共享整个主屏幕”或“共享 OBS 预览窗口”来实现手机画面接入；后续可按需扩展直接枚举 DirectShow 摄像头设备。

## 注意事项

- **费用提醒**：Gemini Live Duplex 1 付费层按通话时长与视频开启状态持续计费，单次测试建议控制在几分钟内；程序内置 30 分钟单次安全保护上限。
- **看屏实测与用法**：屏幕识别挺好用，做电脑操作时让它看着屏幕讲流程能跟上；但 Duplex 1 有点话痨、有时不太听指挥，让它安静、别看屏幕时偶尔仍会自己读屏幕内容。建议需要时共享单个窗口、用完关掉，不要全程独占整个屏幕；多桌面、多屏一起开更容易乱。
- **可选本地 CLI 兜底路径**：划词本地兜底脚本 `src/划词翻译体验版/翻译服务.cjs` 默认调用 `agy`，可通过环境变量 `ANTIGRAVITY_AGY_PATH` 指定可执行文件路径。
- **请勿提交密钥与运行数据**：`.gitignore` 已排除 `dist/`、`node_modules/`、`*.exe`、`*.dat`、`*.cfg`、`*.ini`、`*.log` 与用量统计文件。

## 目录结构

```text
.
├── .github/ISSUE_TEMPLATE/
│   ├── bug_report.md
│   └── feature_request.md
├── assets/
│   └── gemini_star_body.png
├── docs/screenshots/
│   ├── captions.png
│   ├── menu.png
│   └── voice.png
├── scripts/
│   ├── InstallStartupSync.ps1
│   └── LaunchSilent.vbs
├── src/
│   ├── Gemini悬浮球.cs
│   ├── 实时语音.cs
│   ├── 划词翻译体验版/
│   │   ├── Gemini划词翻译.cs
│   │   ├── 实时字幕.cs
│   │   ├── 实时字幕.cjs
│   │   └── 翻译服务.cjs
│   └── 实时语音引擎/
│       ├── package.json
│       └── voice-worker.mjs
├── .gitignore
├── build.ps1
├── CHANGELOG.md
├── CONTRIBUTING.md
├── LICENSE
└── README.md
```

## 开源协议

基于 [MIT License](LICENSE) 开源。
