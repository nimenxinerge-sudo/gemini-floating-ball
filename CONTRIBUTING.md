# 贡献指南

欢迎提交问题反馈（Issue）或功能改进（Pull Request）。

## 本地编译验证

修改 `src\` 下的任意源码后，请先在 Windows PowerShell 中执行以下编译与自检命令，确保零编译错误与零界面回归：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
Start-Process -FilePath .\dist\GeminiFloatingBall.exe -ArgumentList '--selftest', '--theme=rainbow' -Wait
Start-Process -FilePath .\dist\GeminiFloatingBall.exe -ArgumentList '--selftest', '--theme=light', '--size=large', '--opacity=80' -Wait
```

## 提交规范

- 保持项目对系统内置 .NET Framework 4.x `csc.exe` 的零第三方包依赖特性。
- 严禁提交 `dist\` 编译输出目录、`*.exe`、`*.dat`、`*.ini`、`*.cfg`、`usage-stats.json`、`selection-history.json`、`custom-prompts.json` 或任何 API Key。
- 涉及 UI 调整时，请同步检查高分屏（DPI）下的文本清晰度、按钮宽度边距与四套主题的可读性。
