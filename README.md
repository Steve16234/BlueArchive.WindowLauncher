# BlueArchive.WindowLauncher

蔚蓝档案日服 PC 版的独立窗口启动工具。适用于 Windows x64，自带 .NET 运行时。

## 下载与使用

1. 在 [Releases](https://github.com/Steve16234/BlueArchive.WindowLauncher/releases) 下载 Windows x64 压缩包，解压后运行 BlueArchive.WindowLauncher.exe。
2. 点击「浏览」，选择已安装的日服游戏主程序 BlueArchive.exe。
3. 选择「窗口化」并填写宽高，或选择「最小化」，然后点击「启动游戏」。

窗口化默认 1280 × 720。建议使用 16:9，实际尺寸可能被游戏调整。最小化会等待游戏窗口出现，执行一次最小化后退出，不常驻。工具通过同目录的官方 xldr_BlueArchiveOnline_JP_loader_x64.exe 启动游戏。请先用官方启动器完成安装、更新和首次运行。

## 本地文件

- 工具设置保存在 %LOCALAPPDATA%\BlueArchive.WindowLauncher\settings.json。
- 启动前更新 %USERPROFILE%\AppData\LocalLow\YostarJP\BlueArchive\DeviceOption 中的 ScreenModeType 和 ScreenRatioType。窗口化时同步已有 windowRect 的宽高，保留位置。文件不存在时仅传 Unity 参数。
- 首次修改前在同目录保留 DeviceOption.windowlauncher.bak。如需还原，请先关闭游戏，备份当前文件，再用该副本替换 DeviceOption。
- 不修改 game-launcher-config.json，不包含游戏文件。请仅选择可信的官方游戏安装目录。

## 构建与自测

在 Windows 上使用 .NET 10 SDK 执行 dotnet publish -c Release -o dist。运行生成的程序并传入 --self-test 参数，退出码为 0 表示通过。自测使用临时目录，不启动游戏。

## 许可

本工具为非官方项目，窗口启动逻辑源于 [Cafe Launcher](https://github.com/Steve16234/Cafe.Launcher.Avalonia)，遵循 [MIT License](LICENSE)。游戏名称及商标归各自权利人所有。
