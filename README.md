# Gemini 桌面悬浮球（中文升级版）

> English version: [gemini-floating-ball-en](https://github.com/nimenxinerge-sudo/gemini-floating-ball-en)

一款基于 Windows 原生编译环境构建的轻量级 3D 立体桌面悬浮助手，集成了四套视觉主题、靠边自动半隐藏、全域划词翻译（支持自定义快捷指令与近百条历史回溯）、多平台大模型接口兼容、每日 Token 用量统计，以及系统音频实时双语字幕。

## 实机界面预览

| 右键彩虹玻璃菜单 | 四套主题风格对比 |
| :---: | :---: |
| ![右键菜单](docs/screenshots/menu.png) | ![主题对比](docs/screenshots/themes.png) |

| 划词胶囊工具条与结果卡片 | 实时双语字幕与多模型设置 |
| :---: | :---: |
| ![划词翻译](docs/screenshots/selection.png) | ![字幕与设置](docs/screenshots/captions.png) |

| 工作台：每日用量、历史与外观控制 |
| :---: |
| ![工作台](docs/screenshots/dashboard.png) |

## 核心特性

- **四层遮挡 3D 动效悬浮球**：内置倾斜立体光环与左键 360° 流光动效、右键光环下沉底座展开菜单，无后台持续空转占用。
- **外观风格与交互自定义**：
  - 四套主题：`彩虹霓虹`、`冰川蓝`、`曜石极简`、`浅色磨砂`
  - 三档尺寸与透明度：`小号 (56px)` / `中号 (68px)` / `大号 (82px)`，`60%` / `80%` / `100%` 空闲透明度
  - 靠边自动半隐藏：拖动到屏幕左右边缘自动贴靠吸附，离开后半隐藏，鼠标移入即平滑滑出
- **全域划词翻译与自定义快捷指令**：
  - 在浏览器、PDF、编辑器或任意支持选中文字的应用中划词后自动弹出胶囊条（`翻译`、`解释`、`总结`、`润色` 及自定义指令如 `纠错`、`白话`，支持一键 `问 Gemini`）。
  - 所有交互逻辑自动联动，退出悬浮球时自动通过作业对象与事件通知同步关闭划词后台，不残留孤立进程。
- **八大目标语种全局切换**：支持 `中文`、`英语`、`日语`、`韩语`、`西语`、`法语`、`德语`、`葡语`，划词提示词与实时双语字幕目标语言同步生效。
- **多大模型接口兼容**：
  - 原生 **Google Gemini** 接口（含 `gemini-3.5-flash-lite` 自动回退）
  - 标准 OpenAI 兼容 `/chat/completions` 接口预设：**OpenAI**、**OpenRouter**、**DeepSeek**、**Ollama（本地免密）** 以及自定义 `Base URL` 与 `Model`
  - 本地加密存储：API Key 使用 Windows DPAPI（`DataProtectionScope.CurrentUser`）加密保存于 `%LOCALAPPDATA%\GeminiFloatingBallZh\captions-key.dat`，不上传、不明文落盘。
- **综合工作台面板**：
  - `Token 用量`：统计今日调用次数、输入/输出 Token 及近 7 日柱状趋势图与功能/模型分布
  - `划词历史`：保留最近 100 条划词源文本与处理结果，支持检索与一键复制
  - `自定义指令`：可视化开关与编辑 2 个自定义划词槽位提示词
  - `外观风格`：实时切换主题、尺寸、透明度与靠边半隐藏并热更新悬浮球
- **实时双语字幕**：通过 WASAPI 回环采集系统播放音频并接入 Gemini Live 实时语音转译，支持隐藏原文、三档字号与完整字幕历史记录（需本机安装 Node.js 22+）。

## 环境要求与一键编译

- 系统：Windows 10 / 11（内置 .NET Framework 4.x `csc.exe`，无需额外安装 Visual Studio）
- 实时双语字幕可选项：Node.js 22+
- 客户端联动可选项：Google Gemini 官方 Windows 客户端

在仓库根目录执行 PowerShell 构建脚本即可完成编译：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

编译产物位于 `dist\` 目录：
- 启动主程序：`dist\GeminiFloatingBall.exe`
- 随官方 Gemini 桌面客户端自动启停：`dist\GeminiFloatingBall.exe --follow-gemini`
- 安装开机自动跟随：`powershell -ExecutionPolicy Bypass -File .\scripts\InstallStartupSync.ps1`

## 目录结构

```text
.
├── assets/                     # 悬浮球 3D 星体透明素材
├── docs/screenshots/           # 实机界面预览图
├── scripts/                    # 静默启动与开机跟随自启脚本
├── src/
│   ├── Core/AppConfig.cs       # 配置读写、历史记录、用量与自定义指令存储
│   ├── GeminiFloatingBall.cs   # 3D 悬浮球主界面、右键菜单与生命周期管控
│   └── SelectionHelper/
│       ├── SelectionHelper.cs  # 全局划词监听、多模型请求与结果卡片
│       ├── LiveCaptions.cs     # 实时双语字幕与 API/模型/语种设置窗
│       ├── LiveCaptionsWorker.cjs # Gemini Live WebSocket 音频字幕桥接脚本
│       └── InsightsDashboard.cs   # 工作台 4 标签页（用量/历史/指令/外观）
├── build.ps1                   # Windows 单命令编译脚本
└── config.example.json         # 配置字段说明参考
```

## 安全与隐私声明

- 源代码与默认配置文件不包含任何 API Key、用户路径或个人隐私数据。
- 所有本地密钥、使用记录（`usage-stats.json`）、划词历史（`selection-history.json`）与个人配置文件（`config.ini`）均只保存在你的本地设备。

