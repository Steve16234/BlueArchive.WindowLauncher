using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

internal record Settings(string Folder = "", bool Minimized = false, int Width = 1280, int Height = 720)
{
    internal static readonly string FileName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BlueArchive.WindowLauncher", "settings.json");

    internal static Settings Load()
    {
        if (!File.Exists(FileName)) return new();
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FileName)) ?? new(); }
        catch (JsonException) { return new(); }
    }
}

internal static class Launcher
{
    internal const string Loader = "xldr_BlueArchiveOnline_JP_loader_x64.exe";
    internal const string Game = "BlueArchive.exe";

    internal static void WriteAtomic(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, content);
            File.Move(tmp, path, true);
        }
        finally { File.Delete(tmp); }
    }

    internal static void Configure(string path, Settings settings)
    {
        if (!File.Exists(path)) return;
        if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject options)
            throw new InvalidDataException("无法识别 DeviceOption，已保留原文件。");
        options["ScreenModeType"] = 1;
        options["ScreenRatioType"] = 1;
        if (!settings.Minimized && options["windowRect"] is JsonObject rect)
        {
            rect["m_Width"] = settings.Width;
            rect["m_Height"] = settings.Height;
        }
        if (!File.Exists(path + ".windowlauncher.bak"))
            File.Copy(path, path + ".windowlauncher.bak");
        WriteAtomic(path, options.ToJsonString());
    }

    internal static ProcessStartInfo Build(Settings settings)
    {
        if (!Path.IsPathFullyQualified(settings.Folder))
            throw new ArgumentException("请选择游戏安装目录。");
        var folder = Path.GetFullPath(settings.Folder);
        foreach (var name in new[] { Game, Loader })
            if (!File.Exists(Path.Combine(folder, name)))
                throw new FileNotFoundException($"游戏目录中缺少 {name}。请先使用官方启动器安装或更新游戏。");
        var start = new ProcessStartInfo(Path.Combine(folder, Loader))
        {
            WorkingDirectory = folder,
            UseShellExecute = true
        };
        start.ArgumentList.Add(Game);
        start.ArgumentList.Add("-screen-fullscreen");
        start.ArgumentList.Add("0");
        if (!settings.Minimized)
        {
            start.ArgumentList.Add("-screen-width");
            start.ArgumentList.Add(settings.Width.ToString());
            start.ArgumentList.Add("-screen-height");
            start.ArgumentList.Add(settings.Height.ToString());
        }
        return start;
    }

    internal static async Task StartAsync(Settings settings, CancellationToken token)
    {
        var start = Build(settings);
        foreach (var name in new[] { Game, Loader })
        {
            var running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(name));
            foreach (var process in running) process.Dispose();
            if (running.Length != 0) throw new InvalidOperationException("游戏或加载器已在运行，请先退出。");
        }

        WriteAtomic(Settings.FileName, JsonSerializer.Serialize(settings));
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "AppData", "LocalLow", "YostarJP", "BlueArchive", "DeviceOption");
        Configure(path, settings);
        using var loader = Process.Start(start) ?? throw new InvalidOperationException("无法启动官方加载器。");
        if (!settings.Minimized) return;

        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(30))
        {
            await Task.Delay(250, token);
            var window = FindGameWindow();
            if (window == 0) continue;
            await Task.Delay(1500, token);
            if (FindGameWindow() != window) continue;
            ShowWindowAsync(window, 7); // SW_SHOWMINNOACTIVE
            await Task.Delay(500, token);
            if (!IsIconic(window)) throw new InvalidOperationException("游戏已启动，但未能最小化。");
            return;
        }
        throw new TimeoutException("未在 30 秒内找到游戏窗口。请检查官方加载器和游戏版本。");
    }

    private static nint FindGameWindow()
    {
        nint found = 0;
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;
            var name = new StringBuilder(128);
            GetClassNameW(hwnd, name, name.Capacity);
            if (name.ToString() != "UnityWndClass") return true;
            GetWindowThreadProcessId(hwnd, out var id);
            try
            {
                using var process = Process.GetProcessById((int)id);
                if (!process.ProcessName.Equals("BlueArchive", StringComparison.OrdinalIgnoreCase)) return true;
                found = hwnd;
                return false;
            }
            catch (ArgumentException) { return true; }
            catch (InvalidOperationException) { return true; }
            catch (System.ComponentModel.Win32Exception) { return true; }
        }, 0);
        return found;
    }

    private delegate bool Visit(nint hwnd, nint data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Visit visit, nint data);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(nint hwnd, int command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassNameW(nint hwnd, StringBuilder name, int capacity);
}
