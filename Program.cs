using System.Text.Json.Nodes;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--self-test"]) return SelfTest();
        ApplicationConfiguration.Initialize();
        using var mutex = new Mutex(true, "Local\\BlueArchive.WindowLauncher", out var first);
        if (!first) return 0;
        try { Application.Run(new MainForm(Settings.Load())); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "启动失败"); return 1; }
        return 0;
    }

    private static int SelfTest()
    {
        var dir = Directory.CreateTempSubdirectory("BA test ");
        try
        {
            var settings = new Settings(dir.FullName);
            var file = Path.Combine(dir.FullName, "DeviceOption");
            Launcher.Configure(file, settings);
            if (File.Exists(file)) return 1;
            foreach (var exe in new[] { Launcher.Game, Launcher.Loader })
                File.WriteAllText(Path.Combine(dir.FullName, exe), "");
            const string json = """{"ScreenModeType":0,"windowRect":{"m_XMin":11},"sound":true}""";
            File.WriteAllText(file, json);
            Launcher.Configure(file, settings);
            var data = JsonNode.Parse(File.ReadAllText(file))!;
            if (File.ReadAllText(file + ".windowlauncher.bak") != json ||
                data["ScreenModeType"]!.GetValue<int>() != 1 || data["ScreenRatioType"]!.GetValue<int>() != 1 ||
                !data["sound"]!.GetValue<bool>() || data["windowRect"]!["m_XMin"]!.GetValue<int>() != 11 ||
                data["windowRect"]!["m_Width"]!.GetValue<int>() != 1280 ||
                data["windowRect"]!["m_Height"]!.GetValue<int>() != 720) return 2;
            if (!Launcher.Build(settings).ArgumentList.SequenceEqual(
                new[] { "BlueArchive.exe", "-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720" })) return 3;
            var mini = settings with { Minimized = true, Width = 1600 };
            Launcher.Configure(file, mini);
            if (Launcher.Build(mini).ArgumentList.Count != 3 ||
                JsonNode.Parse(File.ReadAllText(file))!["windowRect"]!["m_Width"]!.GetValue<int>() != 1280) return 4;
            File.WriteAllText(file, "{bad");
            try { Launcher.Configure(file, settings); return 5; }
            catch (System.Text.Json.JsonException) { return File.ReadAllText(file) == "{bad" ? 0 : 6; }
        }
        finally { dir.Delete(true); }
    }
}

internal sealed class MainForm : Form
{
    private readonly CancellationTokenSource closing = new();

    internal MainForm(Settings saved)
    {
        Text = "Blue Archive  ·  Window Launcher";
        Font = new Font("Microsoft YaHei UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(520, 343);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        ForeColor = Color.FromArgb(24, 48, 75);

        T Add<T>(T item, int x, int y, int w, int h) where T : Control
        {
            item.SetBounds(x, y, w, h);
            Controls.Add(item);
            return item;
        }
        void LabelAt(string text, int x, int y, int width) =>
            Add(new Label { Text = text, TextAlign = ContentAlignment.MiddleLeft }, x, y, width, 25);

        Add(new Label { Text = "蔚蓝档案  /  日服", Font = new Font(Font.FontFamily, 16, FontStyle.Bold) },
            24, 19, 350, 38);
        LabelAt("游戏安装目录", 26, 69, 200);
        var folder = Add(new TextBox { Text = saved.Folder, PlaceholderText = "选择 BlueArchive.exe 所在文件夹" }, 28, 99, 377, 30);
        if (folder.Text.Length == 0 && File.Exists(Path.Combine(AppContext.BaseDirectory, Launcher.Game)))
            folder.Text = AppContext.BaseDirectory;
        var browse = Add(new Button { Text = "浏览…" }, 414, 96, 78, 32);
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Blue Archive|BlueArchive.exe", Title = "选择游戏主程序" };
            if (dialog.ShowDialog(this) == DialogResult.OK) folder.Text = Path.GetDirectoryName(dialog.FileName);
        };
        LabelAt("启动模式", 26, 148, 140);
        var mode = Add(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 28, 179, 161, 30);
        mode.Items.AddRange(["窗口化", "最小化"]);
        LabelAt("宽度（像素）", 214, 148, 125);
        LabelAt("高度（像素）", 368, 148, 125);
        var width = Add(new NumericUpDown { Minimum = 640, Maximum = 7680, Value = Math.Clamp(saved.Width, 640, 7680) }, 216, 179, 121, 30);
        LabelAt("×", 346, 179, 20);
        var height = Add(new NumericUpDown { Minimum = 360, Maximum = 4320, Value = Math.Clamp(saved.Height, 360, 4320) }, 370, 179, 122, 30);
        mode.SelectedIndexChanged += (_, _) => width.Enabled = height.Enabled = mode.SelectedIndex == 0;
        mode.SelectedIndex = saved.Minimized ? 1 : 0;
        LabelAt("建议使用 16:9 分辨率。游戏可能会自动调整窗口尺寸。", 26, 219, 470);
        var launch = Add(new Button { Text = "启动游戏", FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 105, 185), ForeColor = Color.White }, 28, 271, 464, 44);
        launch.FlatAppearance.BorderSize = 0;
        AcceptButton = launch;
        FormClosed += (_, _) => closing.Cancel();
        launch.Click += async (_, _) =>
        {
            Enabled = false;
            launch.Text = "正在启动…";
            try
            {
                await Launcher.StartAsync(new Settings(folder.Text.Trim(), mode.SelectedIndex == 1,
                    (int)width.Value, (int)height.Value), closing.Token);
                Close();
            }
            catch (OperationCanceledException) when (closing.IsCancellationRequested) { }
            catch (Exception ex)
            {
                Enabled = true;
                launch.Text = "启动游戏";
                MessageBox.Show(this, ex.Message, "启动提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
    }
}
