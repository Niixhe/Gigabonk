using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GigaBonk;

internal sealed class Setup : Form
{
    static readonly Color Ink = Color.FromArgb(25, 21, 32);
    static readonly Color Surface = Color.FromArgb(49, 43, 61);
    static readonly Color Sun = Color.FromArgb(255, 214, 42);
    static readonly Color Paper = Color.FromArgb(255, 249, 226);
    static readonly Color Hint = Color.FromArgb(196, 186, 207);
    readonly SetupFonts fonts;
    readonly TextBox path;
    readonly Label state, detail;
    readonly Button install, remove, browse, launch;
    bool working;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using var fonts = new SetupFonts();
        using var window = new Setup(args.Length == 1 ? args[0] : Steam.Locate(), fonts);
        Application.Run(window);
    }

    Setup(string game, SetupFonts fonts)
    {
        this.fonts = fonts;
        Text = "GigaBonk Setup";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        BackColor = Ink;
        ForeColor = Paper;
        AutoScaleDimensions = new SizeF(96,96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(622, 442);
        Font = new Font("Segoe UI", 10);
        Add(new Panel { BackColor = Sun }, 0, 0, 622, 5);
        Caption("GigaBonk", 30, 20, 374, 61, fonts.Title, Sun);
        Caption("SETUP   /   v" + Release.Version, 432, 40, 156, 26, fonts.Heading, Hint)
            .TextAlign = ContentAlignment.MiddleRight;
        Caption("MEGABONK FOLDER", 34, 100, 420, 24, fonts.Heading, Hint);
        path = Add(new TextBox { BackColor = Surface, ForeColor = Paper, BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 12) }, 34, 131, 438, 36);
        browse = ActionButton("Browse...", 484, 128, 104, 35, false);
        browse.Click += (_,_) => ChooseFolder();
        state = Caption("", 34, 180, 554, 36, fonts.Status, Paper);
        detail = Add(new Label { ForeColor = Hint, UseMnemonic = false }, 34, 220, 554, 86);
        install = ActionButton("Install GigaBonk", 34, 318, 350, 52, true);
        remove = ActionButton("Uninstall...", 396, 318, 192, 52, false);
        launch = ActionButton("Launch MegaBonk", 34, 382, 350, 38, false);
        var credit = Add(new LinkLabel { Text = "Alagard by Hewett Tsoi", LinkColor = Hint,
            ActiveLinkColor = Sun, TextAlign = ContentAlignment.MiddleRight }, 396, 382, 192, 38);
        credit.LinkClicked += (_,_) =>
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Alagard.txt");
            using var reader = new StreamReader(stream);
            MessageBox.Show(this, reader.ReadToEnd(), "Font credits", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        launch.Click += (_,_) => Guard(() =>
        {
            var g = new Game(path.Text);
            var process = new ProcessStartInfo(g.At("Megabonk.exe")) { WorkingDirectory = g.Root, UseShellExecute = false };
            process.EnvironmentVariables["WINEDLLOVERRIDES"] = "winhttp=n,b";
            Process.Start(process);
        });
        install.Click += async (_,_) => await Install();
        remove.Click += (_,_) => Guard(Uninstall);
        path.TextChanged += (_,_) => Review();
        path.Text = game;
        Review();
        FormClosing += (_,e) => e.Cancel = working;
    }

    T Add<T>(T value, int x, int y, int w, int h) where T : Control
    {
        value.SetBounds(x, y, w, h);
        Controls.Add(value);
        return value;
    }

    Label Caption(string value, int x, int y, int w, int h, Font font, Color color) =>
        Add(new Label { Text = value, ForeColor = color, UseMnemonic = false,
            Font = font, UseCompatibleTextRendering = fonts.UseGdiPlus, TextAlign = ContentAlignment.MiddleLeft }, x, y, w, h);

    Button ActionButton(string text, int x, int y, int w, int h, bool primary)
    {
        var button = Add(new Button { Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = primary ? Sun : Surface, ForeColor = primary ? Ink : Paper,
            Font = fonts.Button, UseCompatibleTextRendering = fonts.UseGdiPlus }, x, y, w, h);
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    void ChooseFolder()
    {
        using var picker = new FolderBrowserDialog { Description = "Select the folder containing Megabonk.exe",
            ShowNewFolderButton = false, SelectedPath = path.Text };
        if (picker.ShowDialog(this) == DialogResult.OK) path.Text = picker.SelectedPath;
    }

    void Review()
    {
        launch.Visible = remove.Enabled = install.Enabled = false;
        install.Text = "Install GigaBonk";
        try
        {
            var game = new Game(path.Text);
            remove.Enabled = game.Installed || game.HasLoader;
            game.CheckInstall();
            install.Enabled = true;
            if (game.Installed) install.Text = "Repair GigaBonk";
            launch.Visible = game.Installed && game.HasLoader;
            state.Text = launch.Visible ? "GigaBonk detected" : "MegaBonk found";
            detail.Text = game.NeedsPack ? "Setup will download BepInEx " + Release.Pack + " for Windows x64 and install GigaBonk. The first launch can take a few minutes."
                : "Setup will reuse your existing BepInEx IL2CPP installation. Other plugins and settings stay in place.";
        }
        catch (Exception ex) { state.Text = "Check the game folder"; detail.Text = ex.Message; }
    }

    void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    async Task Install()
    {
        working = true;
        install.Enabled = remove.Enabled = browse.Enabled = path.Enabled = launch.Enabled = false;
        try
        {
            var game = new Game(path.Text);
            game.CheckInstall();
            using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("GigaBonk.dll");
            using var bytes = new MemoryStream();
            resource.CopyTo(bytes);
            byte[] pack = null;
            if (game.NeedsPack)
            {
                state.Text = "Downloading BepInEx...";
                pack = await Loader.Download();
            }
            state.Text = "Installing and verifying files...";
            await Task.Run(() => game.Install(bytes.ToArray(), pack));
            Review();
            state.Text = "GigaBonk installed";
            detail.Text = "First launch may take a few minutes. Look for the yellow GigaBonk in the main menu. Press F3 for settings.";
        }
        catch (Exception ex)
        {
            Review();
            MessageBox.Show(this, ex.GetBaseException().Message, "Setup could not finish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { working = false; browse.Enabled = path.Enabled = launch.Enabled = true; }
    }

    void Uninstall()
    {
        var game = new Game(path.Text);
        using var dialog = new Form { Text = "Uninstall GigaBonk", Icon = this.Icon, ClientSize = new Size(548, 420),
            BackColor = Ink, ForeColor = Paper, Font = Font, StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false, FormBorderStyle = FormBorderStyle.FixedDialog };
        var detach = new RadioButton { Text = "Detach GigaBonk only", Checked = true, Enabled = game.Installed, Bounds = new Rectangle(20,15,500,32) };
        var keep = new CheckBox { Text = "Keep GigaBonk preferences", Checked = true, Bounds = new Rectangle(42,50,465,32) };
        var full = new RadioButton { Text = "Remove BepInEx and ALL its mods and settings", Enabled = game.HasLoader, Bounds = new Rectangle(20,86,510,32) };
        var preview = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
            Bounds = new Rectangle(20,128,508,215), BackColor = Surface, ForeColor = Paper };
        var ok = new Button { Text = "Continue", DialogResult = DialogResult.OK, BackColor = Sun, ForeColor = Ink,
            Font = fonts.Button, UseCompatibleTextRendering = fonts.UseGdiPlus, Bounds = new Rectangle(348,358,180,42) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, BackColor = Surface,
            Font = fonts.Button, UseCompatibleTextRendering = fonts.UseGdiPlus, Bounds = new Rectangle(20,358,116,42) };
        dialog.Controls.AddRange(new Control[] { detach, keep, full, preview, ok, cancel });
        dialog.CancelButton = cancel;
        string[] plugins = game.Plugins();
        void Preview()
        {
            keep.Enabled = !full.Checked;
            ok.Enabled = full.Checked || game.Installed;
            try
            {
                var paths = game.Removal(full.Checked, keep.Checked);
                preview.Text = "Move to a dated backup in the game folder\r\n\r\n" + string.Join("\r\n", paths)
                    + (full.Checked ? "\r\n\r\nPlugin and patcher DLLs\r\n" + string.Join("\r\n", plugins)
                                    : "\r\n\r\nBepInEx and your other mods will stay active.");
            }
            catch (Exception ex) { preview.Text = ex.Message; ok.Enabled = false; }
        }
        full.CheckedChanged += (_,_) => Preview();
        keep.CheckedChanged += (_,_) => Preview();
        Preview();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (full.Checked && MessageBox.Show(this, "Move the entire BepInEx and dotnet folders, all installed BepInEx mods and loader files to backup?",
            "Confirm full removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        string backup = game.Remove(full.Checked, keep.Checked, plugins);
        Review();
        MessageBox.Show(this, "Backup saved to\r\n" + backup, "Removal complete");
    }
}
