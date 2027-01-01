# BlueArchive.WindowLauncher

蔚蓝档案日服 PC 版的独立窗口启动工具。适用于 Windows x64，自带 .NET 运行时。

**窗口启动功能由 [Steve16234](https://github.com/Steve16234) 编写并实测。**

## 下载与使用

1. 先用官方启动器安装、更新并运行一次游戏，然后退出游戏。
2. 从 [Releases](https://github.com/Steve16234/BlueArchive.WindowLauncher/releases) 下载 Windows x64 压缩包，解压并运行 `BlueArchive.WindowLauncher.exe`。
3. 点击「浏览」，选择官方游戏安装目录中的 `BlueArchive.exe`。
4. 选择「窗口化」并填写宽高，或选择「最小化」，然后点击「启动游戏」。

默认尺寸为 1280 × 720，指游戏画面所在的客户区，不含标题栏和边框。建议使用 16:9，游戏可能会自行调整其他比例的尺寸。

## 工作原理

### 为什么只改 DeviceOption 仍会出现全屏大小的窗口？

Unity 会先创建游戏窗口，游戏稍后才读取自己的窗口配置。两者之间的时间差会影响启动结果。

Steve16234 在 2560 × 1440 的屏幕上做过一次对照测试。启动前已将 `DeviceOption` 中的 `ScreenModeType` 设为 `1`，并把 `windowRect` 的尺寸写为 1280 × 720。启动后，窗口外框仍占满屏幕，游戏还把 2542 × 1393 的客户区尺寸写回了 `windowRect`。

根据测试中观察到的注册表和文件变化，原因是 Unity 沿用了上次保存在 `HKCU\Software\YostarJP\BlueArchive` 的全屏设置。首个窗口产生的尺寸变化事件提前覆盖了 `windowRect`。等游戏的 `CoInitializeWindowMode` 读取配置时，原先写入的 1280 × 720 已经丢失。

### 窗口化如何解决这个问题？

工具按顺序完成两步，让游戏配置与 Unity 创建的首个窗口使用相同的显示模式。

1. **启动前写入游戏配置。** 将已有 `DeviceOption` 中的 `ScreenModeType` 设为 `1`（窗口化），`ScreenRatioType` 设为 `1`（16:9）。如果已有 `windowRect`，只更新 `m_Width` 和 `m_Height`，保留窗口位置和其他设置。
2. **通过官方加载器传入 Unity 参数。** `-screen-fullscreen 0` 让 Unity 从第一个窗口开始就使用窗口模式，`-screen-width` 和 `-screen-height` 指定初始客户区尺寸。

以 1280 × 720 为例，工具在游戏目录中执行的等效命令为

```bat
xldr_BlueArchiveOnline_JP_loader_x64.exe BlueArchive.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720
```

在同一轮对照测试中，组合方案得到的客户区为 1280 × 720，含标题栏和边框的外框为 1298 × 767。外框大小会随 Windows 缩放和窗口样式变化。工具不直接修改 Unity 注册表，也不会在启动后持续纠正窗口尺寸。

### 最小化如何工作？

最小化模式同样写入窗口化和 16:9 设置，但保留原来的窗口尺寸，只向 Unity 传入 `-screen-fullscreen 0`。工具在 30 秒的等待期内查找 `BlueArchive` 进程的可见 `UnityWndClass` 窗口。找到后等待 1.5 秒，确认仍是同一窗口，再调用一次 `ShowWindowAsync(SW_SHOWMINNOACTIVE)`。检查最小化结果后结束，不常驻。

## 本地文件与恢复

- 工具设置保存在 `%LOCALAPPDATA%\BlueArchive.WindowLauncher\settings.json`。
- 游戏配置位于 `%USERPROFILE%\AppData\LocalLow\YostarJP\BlueArchive\DeviceOption`。文件不存在时，工具跳过写入，仅传启动参数。已有文件无法解析时，工具保留原文件并提示错误。
- 首次修改前，工具在同目录保留 `DeviceOption.windowlauncher.bak`。如需还原，请先关闭游戏，备份当前文件，再用该副本替换 `DeviceOption`。
- 工具不修改 `game-launcher-config.json`，不包含游戏文件。请仅选择可信的官方游戏安装目录。

## 构建与自测

在 Windows 上使用 .NET 10 SDK 执行 `dotnet publish -c Release -o dist`。运行生成的程序并传入 `--self-test` 参数，退出码为 0 表示通过。自测使用临时目录，不启动游戏。

## 许可

本工具为非官方项目，遵循 [MIT License](LICENSE)。游戏名称及商标归各自权利人所有。
