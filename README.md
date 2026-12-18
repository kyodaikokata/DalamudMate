# DalamudMate · 卫月助手

适用于 FFXIV 卫月插件的独立 Windows 诊断工具。默认识别 `%APPDATA%\XIVLauncherCN`。可切换中英文，或通过「选择目录」指定其他卫月数据目录。可以查看插件、切换默认配置中的启用状态、对比崩溃前后的版本，并展开错误堆栈。共享依赖可能关联多个插件，诊断结果仅供排查。

从 [Releases](https://github.com/kyodaikokata/DalamudMate/releases/latest) 下载 `DalamudMate-release.zip`，解压到可写目录，双击 `DalamudMate.exe`。需要 Windows x64 和 .NET 10 桌面运行时。退出游戏后再修改，重启游戏生效。程序会在配置文件旁备份原文件。按 F5 刷新，双击有报错的插件查看详情。

## English

DalamudMate is a standalone Windows diagnostic tool for Dalamud plugins. It detects `%APPDATA%\XIVLauncherCN` by default. Use Folder for custom data paths. The UI supports Chinese and English. Inspect plugins, toggle them in the default profile, compare crash-time and installed versions, and explore stack traces. Shared libraries may implicate multiple plugins.

Download `DalamudMate-release.zip` from [Releases](https://github.com/kyodaikokata/DalamudMate/releases/latest), extract it to a writable folder, and run `DalamudMate.exe`. Requires Windows x64 and the .NET 10 Desktop Runtime. Close the game before changing settings. Changes take effect on the next launch. The original configuration is backed up alongside the file. Press F5 to refresh or double-click a flagged plugin for details.

## 构建 / Build

.NET 10 SDK

```powershell
dotnet publish src/DalamudMate.csproj -c Release -o dist
```



