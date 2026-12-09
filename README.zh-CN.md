# Gemini 桌面悬浮球

**语言切换**：[English (README.md)](README.md) | **简体中文**

## 欢迎测评：免费层级额度实测

> 欢迎测评：本项目用 Google AI Studio 免费层级 API。划词翻译默认用 gemini-3.5-flash-lite，遇到限流、繁忙或失败时依次降级到 gemini-flash-lite-latest、gemini-3.5-flash；实时双语字幕用 models/gemini-4-live-translate。目前不清楚每天能翻译多少次。欢迎多用、多反馈：一天翻了多少次、什么时候提示超限、有没有触发降级、用的哪个模型。你的数据能帮大家摸清免费额度的实际上限。

> 反馈时请附上：1）一天大概翻译了多少次，2）超限提示原文，3）有没有降级、最后命中的模型。

面向 Windows 桌面的 **3D 霓虹水晶悬浮球、全系统静默划词助手与系统音频实时双语字幕** 工具。程序内置中英文双语界面与环境自适应能力，可联动本机官方 Gemini 桌面客户端，并以彩虹霓虹玻璃风格统一呈现所有弹出界面。

---

## 界面预览

| 右键快捷菜单 | 实时双语字幕与密钥设置 | 划词悬浮条与双色结果卡片 |
|---|---|---|
| ![右键快捷菜单](docs/screenshots/menu.png) | ![实时双语字幕与设置弹窗](docs/screenshots/captions.png) | ![划词工具条与翻译卡片](docs/screenshots/selection.png) |

---

## 核心特性

1. **中英文自适应与即时切换**
   - 启动时自动读取系统显示语言（简体中文 Windows 默认中文，非中文系统自动显示英文）；右键菜单新增 **「界面语言」** 入口，可在「跟随系统 / 简体中文 / English」之间一键切换，无需重启，并联动 AI 解释/总结输出语种与字幕默认目标语言。
   - 也可通过启动参数 `--lang=en` 或 `--lang=zh` 显式指定语言，按钮与弹窗宽度会根据语种自动调整。
2. **3D 水晶四芒星悬浮球与四层光环动效**
   - 透明背景无圆框底壳，静止待机零渲染占用；悬停放大至 105%、按下微缩、左键单击触发沿 `-24°` 倾斜轨道运行一圈的 360° 霓虹流光特效，并展开或收起官方 Gemini 客户端。
   - 打开右键菜单时外圈光环平滑下滑化为磁浮底座，关闭菜单后平滑回弹复位；支持按住拖动并记忆坐标。
3. **四套统一彩虹霓虹玻璃弹窗**
   - **右键菜单**：深蓝半透明玻璃底板配双层彩虹霓虹发光边框与全部线性矢量图标，支持点外部任意桌面/窗口、按住拖出菜单、按 `Esc` 键或再次点击悬浮球即时收起。
   - **划词悬浮条与结果卡片**：拖选或双击任意应用文字在选区旁弹出，支持 **翻译、解释、总结、润色** 与 **问 Gemini**，结果区采用电光蓝原文预览条 + 翠绿译文卡片双区呈现，支持一键复制与 `Esc` 收起。
   - **实时双语字幕与历史记录**：通过 Windows WASAPI 回环采集电脑当前播放声音，支持隐藏原文、小/中/大字号切换与展开完整字幕记录窗口。
   - **本地加密设置窗**：输入 Gemini API Key 后通过 Windows DPAPI 按当前用户加密保存于本机 `%LOCALAPPDATA%\GeminiFloatingBall\captions-key.dat`，可随时更换或清除。
4. **静默后台与跟随官方 Gemini 启停**
   - 悬浮球启动时自动拉起静默划词后台（无示例窗口、无多余托盘图标），退出悬浮球时所有相关子进程同步关闭；配合 `--follow-gemini` 可随官方客户端打开或彻底退出自动启停（关闭到系统托盘时仍保留悬浮球）。

---

## 功能通道与额度说明

| 功能入口 | 实际通道 | 使用的额度 / 权限 |
|---|---|---|
| 划词弹窗「翻译 / 解释 / 总结 / 润色」 | Google 官方 REST API（`gemini-3.5-flash-lite` 等） | 本地保存的 Gemini API Key 额度 |
| 右键菜单「实时双语字幕」 | Google 官方 WebSocket（`models/gemini-4-live-translate`） | 同一份本地 Gemini API Key 额度 |
| 划词与卡片上的「问 Gemini」 | 本机官方 Gemini 客户端 | 个人桌面端 Gemini 账号额度 |
| 左键显示/隐藏、右键截图及贴入翻译/总结 | 本机官方 Gemini 客户端 | 个人桌面端 Gemini 账号额度 |

---

## 环境要求

- **操作系统**：Windows 10 / Windows 11（系统自带 `.NET Framework 4.x` 即可直接编译运行，无需安装 Visual Studio）。
- **官方 Gemini 客户端**（可选，用于桌面贴入与跟随启停联动）。
- **Node.js 22+**：仅「实时双语字幕」需要内置原生 `WebSocket` 的 Node.js 运行环境（划词翻译直接走原生 HTTPS，无需 Node.js）。
- **Gemini API Key**：用于划词直连与实时双语字幕，可在 Google AI Studio 申请并随时替换。

---

## 快速开始

### 1. 一键编译

在 PowerShell 中进入仓库根目录并运行内置构建脚本：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会自动编译并生成 `dist\Gemini悬浮球.exe`、`dist\划词翻译体验版\Gemini划词翻译体验版.exe` 及配套脚本。

### 2. 配置 API Key 并启动

1. 双击 `dist\Gemini悬浮球.exe`（或 `dist\启动Gemini悬浮球.vbs`）启动悬浮球。
2. 右键点击悬浮球，选择 **「字幕密钥与语言」**，填入你的 Gemini API Key，勾选 **「记住密钥（仅当前 Windows 用户）」** 并保存。
3. 如需强制英文界面，可在右键菜单切换语言，或运行 `.\dist\Gemini悬浮球.exe --lang=en`。

### 3. 安装 / 卸载开机跟随自启

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\安装开机跟随自启.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\安装开机跟随自启.ps1 -Uninstall
```

---

## 目录结构

```text
├── src/
│   ├── Core/
│   │   └── Localization.cs             # 共享中英双语适配器（跟随系统 + 配置持久化）
│   ├── Gemini悬浮球.cs                 # 桌面 3D 悬浮球、动效光环、彩虹菜单与跟随守护
│   └── 划词翻译体验版/
│       ├── Gemini划词翻译.cs           # 静默选区捕获、胶囊工具条、直连 API 与统计
│       ├── 实时字幕.cs                 # 彩虹玻璃绘图核心、字幕浮窗与 DPAPI 密钥弹窗
│       └── 实时字幕.cjs                # Node.js 实时音频流翻译 WebSocket 客户端
├── assets/
│   └── gemini_star_body.png            # 嵌入主程序的 3D 四芒星主体素材
├── docs/screenshots/                   # 中英双语实机界面截图
├── scripts/
│   ├── 启动Gemini悬浮球.vbs            # 无黑框静默启动脚本
│   └── 安装开机跟随自启.ps1            # 开机自启快捷方式安装与卸载脚本
├── build.ps1                           # 零依赖 .NET 4.x 一键编译脚本
├── config.example.json                 # 配置说明与模型结构示例（不含真实密钥）
├── .gitignore                          # 屏蔽编译产物、加密密钥与本地日志
├── LICENSE                             # MIT 开源协议
├── README.md                           # 英文项目主页
└── README.zh-CN.md                     # 简体中文说明主页
```

---

## 隐私与安全声明

- 本开源仓库**不包含**任何 API Key、用户身份凭证、会话记录或本机私人路径。
- 运行时保存的密钥仅通过 Windows DPAPI 与当前 Windows 登录用户绑定加密存储在 `%LOCALAPPDATA%\GeminiFloatingBall\captions-key.dat`，`.gitignore` 已默认屏蔽所有 `.dat`、`.cfg`、`.log`、`.exe` 与用量统计文件。

---

## 开源协议

基于 [MIT License](LICENSE) 开源。
