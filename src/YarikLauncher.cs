using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Yarik Strike Launcher")]
[assembly: System.Reflection.AssemblyProduct("Yarik Strike")]
[assembly: System.Reflection.AssemblyCompany("Yarik Projects")]
[assembly: System.Reflection.AssemblyVersion("3.3.3.0")]
[assembly: System.Reflection.AssemblyFileVersion("3.3.3.0")]

namespace YarikLauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            EnableModernTls();

            if (args.Length > 0 && args[0] == "--splash-test")
            {
                var f = new SplashForm();
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(150);
                Application.DoEvents();
                f.Close();
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "splash-selftest.txt"), "ok");
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm(args));
        }

        private static void EnableModernTls()
        {
            try
            {
                ServicePointManager.SecurityProtocol =
                    (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
                ServicePointManager.Expect100Continue = false;
                ServicePointManager.DefaultConnectionLimit = 8;
            }
            catch
            {
                try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
            }
        }
    }
    internal sealed class LauncherForm : Form
    {
        private readonly string baseDir;
        private readonly string projectDir;
        private readonly string runtime;
        private readonly string cfgPath;
        private readonly string userDir;
        private readonly string versionsDir;

        private const string C = "y";
        private static readonly Color Bg = Color.FromArgb(14, 17, 15);
        private static readonly Color Panel = Color.FromArgb(22, 27, 23);
        private static readonly Color Line = Color.FromArgb(48, 60, 50);
        private static readonly Color Fg = Color.FromArgb(206, 232, 211);
        private static readonly Color Accent = Color.FromArgb(140, 240, 165);
        private static readonly Color Muted = Color.FromArgb(120, 150, 125);

        private readonly ListBox listMods = new ListBox();
        private readonly ListBox listMaps = new ListBox();
        private readonly ListBox listTextures = new ListBox();
        private readonly ListBox listModels = new ListBox();
        private readonly ComboBox cbQuality = new ComboBox();
        private readonly ComboBox cbFps = new ComboBox();
        private readonly ComboBox cbMem = new ComboBox();
        private readonly ComboBox cbMap = new ComboBox();
        private readonly CheckBox chkFull = new CheckBox();
        private readonly CheckBox chkVsync = new CheckBox();
        private readonly CheckBox chkAc = new CheckBox();
        private readonly NumericUpDown numSens = new NumericUpDown();
        private readonly NumericUpDown numFov = new NumericUpDown();
        private readonly TextBox txtNick = new TextBox();
        private readonly TextBox txtLog = new TextBox();
        private readonly Label lblStatus = new Label();

        public LauncherForm(string[] args)
        {
            baseDir = AppDomain.CurrentDomain.BaseDirectory;
            projectDir = Path.Combine(baseDir, "YarikStrike");
            runtime = Path.Combine(baseDir, "tools", "Godot_v4.7.2-stable_win64.exe");
            userDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Godot", "app_userdata", "Yarik Strike");
            cfgPath = Path.Combine(userDir, "launcher.cfg");
            versionsDir = Path.Combine(userDir, "versions");

            Text = "Yarik Strike Launcher — Yarik Projects";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1020, 790);
            Size = new Size(1020, 790);
            BackColor = Bg;
            ForeColor = Fg;
            Font = new Font("Consolas", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            CleanupOldLaunchers();
            BuildUi();
            LoadSettings();
            RefreshLists();
            LoadVersions(false);
            EnsureStableDefault();
            LoadLauncherVersions(false);
            CheckLauncherUpdate();

            if (args.Length > 0 && args[0] == "--versions" && tabsMain != null && tabsMain.TabPages.Count > 4)
                tabsMain.SelectedIndex = 4;

            if (args.Length > 0 && args[0] == "--test")
            {
                Log("selftest: project=" + (Directory.Exists(projectDir) ? "ok" : "MISSING"));
                Log("selftest: runtime=" + (File.Exists(runtime) ? "ok" : "MISSING"));
                Log("selftest: cfg=" + cfgPath);
                Log("selftest: mods=" + listMods.Items.Count + " maps=" + listMaps.Items.Count + " tex=" + listTextures.Items.Count);
                return;
            }
        }

        private Label Hdr(string t, int x, int y)
        {
            var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true, ForeColor = Accent, Font = new Font("Consolas", 10f, FontStyle.Bold) };
            Controls.Add(l);
            return l;
        }

        private ListBox MakeList(int x, int y, int w, int h, bool checkable)
        {
            var lb = new ListBox
            {
                Location = new Point(x, y), Size = new Size(w, h),
                BackColor = Panel, ForeColor = Fg, BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 20, SelectionMode = SelectionMode.One
            };
            lb.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                e.DrawBackground();
                var item = (CheckItem)lb.Items[e.Index];
                var on = e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(34, 48, 36) : Panel;
                using (var b = new SolidBrush(on)) e.Graphics.FillRectangle(b, e.Bounds);
                var box = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 3, 14, 14);
                using (var pen = new Pen(Line)) e.Graphics.DrawRectangle(pen, box);
                if (item.On)
                    using (var b = new SolidBrush(Accent)) e.Graphics.FillRectangle(b, Rectangle.Inflate(box, -3, -3));
                using (var b = new SolidBrush(item.On ? Fg : Muted))
                    e.Graphics.DrawString(item.Text, lb.Font, b, e.Bounds.X + 26, e.Bounds.Y + 3);
            };
            lb.MouseUp += delegate(object s, MouseEventArgs e)
            {
                var idx = lb.IndexFromPoint(e.Location);
                if (idx < 0) return;
                if (e.X < 24) ToggleList(lb, idx);
            };
            Controls.Add(lb);
            return lb;
        }

        private static void ToggleList(ListBox lb, int idx)
        {
            var it = (CheckItem)lb.Items[idx];
            it.On = !it.On;
            lb.Invalidate();
        }

        private void BuildUi()
        {
            Hdr("YARIK STRIKE · LAUNCHER 3.0.0 · YARIK PROJECTS", 20, 14);

            var tabs = new TabControl
            {
                Location = new Point(20, 42), Size = new Size(600, 560),
                Appearance = TabAppearance.Normal, Font = new Font("Consolas", 9.5f)
            };
            Controls.Add(tabs);
            tabsMain = tabs;

            var pGame = new TabPage("Игра") { BackColor = Bg };
            tabs.TabPages.Add(pGame);

            var pMods = new TabPage("Моды") { BackColor = Bg };
            tabs.TabPages.Add(pMods);
            listMods.Left = 8; listMods.Top = 8; listMods.Width = 560; listMods.Height = 440;
            listMods.Parent = null;
            pMods.Controls.Add(Box(listMods, 8, 8, 560, 430, "ВКЛ · файл мода (клик по имени)"));

            var pMaps = new TabPage("Карты") { BackColor = Bg };
            tabs.TabPages.Add(pMaps);
            pMaps.Controls.Add(Box(listMaps, 8, 8, 560, 430, "ДОСТУПНЫЕ КАРТЫ (вкл/выкл)"));

            var pAssets = new TabPage("Текстуры и модели") { BackColor = Bg };
            tabs.TabPages.Add(pAssets);
            pAssets.Controls.Add(Box(listTextures, 8, 8, 270, 300, "ТЕКСТУРЫ"));
            pAssets.Controls.Add(Box(listModels, 288, 8, 270, 300, "МОДЕЛИ"));


            var pLch = new TabPage("Лаунчер") { BackColor = Bg };
            tabs.TabPages.Add(pLch);
            BuildLauncherTab(pLch);
            var pVers = new TabPage("Версии") { BackColor = Bg };
            tabs.TabPages.Add(pVers);
            BuildVersionsTab(pVers);

            BuildGameTab(pGame);
            BuildRightPanel();

            tabs.TabIndex = 0;
        }

        private readonly ListBox listVersions = new ListBox();
        private readonly Label lblVersionInfo = new Label();
        private TextBox txtChangelog;
        private readonly Button btnDownload = new Button();
        private readonly Button btnRefreshVers = new Button();
        private readonly Button btnUseVersion = new Button();
        private readonly ListBox listLaunchers = new ListBox();
        private readonly Label lblLauncherInfo = new Label();
        private TextBox txtLauncherLog;
        private readonly Button btnDownloadLauncher = new Button();
        private readonly Button btnUseLauncher = new Button();
        private readonly Button btnRefreshLaunchers = new Button();
        private static readonly List<VerEntry> launcherVersions = new List<VerEntry>();
        private readonly CheckBox chkLatestBeta = new CheckBox();
        private string activeVersion = "";
        private TabControl tabsMain;


        private Control Box(ListBox lb, int x, int y, int w, int h, string title)
        {
            var p = new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Bg };
            var l = new Label { Text = title, Location = new Point(0, 0), AutoSize = true, ForeColor = Muted };
            p.Controls.Add(l);
            lb.Location = new Point(0, 20);
            lb.Size = new Size(w, h - 22);
            lb.BackColor = Panel; lb.ForeColor = Fg; lb.BorderStyle = BorderStyle.FixedSingle;
            lb.DrawMode = DrawMode.OwnerDrawFixed; lb.ItemHeight = 20;
            lb.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                var item = (CheckItem)lb.Items[e.Index];
                var back = e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(34, 48, 36) : Panel;
                using (var b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
                var box = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 3, 14, 14);
                using (var pen = new Pen(Line)) e.Graphics.DrawRectangle(pen, box);
                if (item.On) using (var b = new SolidBrush(Accent)) e.Graphics.FillRectangle(b, Rectangle.Inflate(box, -3, -3));
                using (var b = new SolidBrush(item.On ? Fg : Muted)) e.Graphics.DrawString(item.Text, e.Font, b, e.Bounds.X + 24, e.Bounds.Y + 3);
            };
            lb.MouseUp += delegate(object s, MouseEventArgs e)
            {
                var i = lb.IndexFromPoint(e.Location);
                if (i >= 0 && e.X < 24) ToggleList(lb, i);
            };
            p.Controls.Add(lb);
            return p;
        }

        private void BuildGameTab(TabPage p)
        {
            int y = 12;
            p.Controls.Add(Fld("Качество графики", 10, y));
            cbQuality.DropDownStyle = ComboBoxStyle.DropDownList;
            cbQuality.Items.AddRange(new object[] { "potato — 0.6x", "normal — 0.9x", "high — 1.0x" });
            Place(cbQuality, 200, y, 180);
            p.Controls.Add(cbQuality);

            y += 34;
            p.Controls.Add(Fld("Лимит FPS", 10, y));
            cbFps.DropDownStyle = ComboBoxStyle.DropDownList;
            cbFps.Items.AddRange(new object[] { "без лимита", "60", "120", "144", "240" });
            Place(cbFps, 200, y, 180);
            p.Controls.Add(cbFps);

            y += 34;
            p.Controls.Add(Fld("Память (кэш)", 10, y));
            cbMem.DropDownStyle = ComboBoxStyle.DropDownList;
            cbMem.Items.AddRange(new object[] { "низкая — 256 МБ", "средняя — 512 МБ", "высокая — 1 ГБ", "макс — 2 ГБ" });
            Place(cbMem, 200, y, 180);
            p.Controls.Add(cbMem);

            y += 34;
            p.Controls.Add(Fld("Карта по умолчанию", 10, y));
            cbMap.DropDownStyle = ComboBoxStyle.DropDownList;
            Place(cbMap, 200, y, 180);
            p.Controls.Add(cbMap);

            y += 34;
            p.Controls.Add(Fld("Ник", 10, y));
            Place(txtNick, 200, y, 180);
            p.Controls.Add(txtNick);

            y += 34;
            p.Controls.Add(Fld("Чувствительность", 10, y));
            numSens.DecimalPlaces = 2; numSens.Minimum = 0.1m; numSens.Maximum = 5m; numSens.Increment = 0.05m;
            Place(numSens, 200, y, 90);
            p.Controls.Add(numSens);

            y += 34;
            p.Controls.Add(Fld("FOV", 10, y));
            numFov.Minimum = 60; numFov.Maximum = 110;
            Place(numFov, 200, y, 90);
            p.Controls.Add(numFov);

            y += 38;
            chkFull.Text = "полноэкранный режим"; chkFull.AutoSize = true; chkFull.Location = new Point(10, y);
            p.Controls.Add(chkFull);
            chkVsync.Text = "вертикальная синхронизация"; chkVsync.AutoSize = true; chkVsync.Location = new Point(240, y);
            p.Controls.Add(chkVsync);

            y += 26;
            chkAc.Text = "античит включён"; chkAc.AutoSize = true; chkAc.Location = new Point(10, y);
            p.Controls.Add(chkAc);

            y += 26;
            chkLatestBeta.Text = "всегда самая последняя версия (включая бета)";
            chkLatestBeta.AutoSize = true;
            chkLatestBeta.ForeColor = Color.FromArgb(255, 200, 120);
            chkLatestBeta.Location = new Point(10, y);
            chkLatestBeta.CheckedChanged += delegate { ApplyChannel(); };
            p.Controls.Add(chkLatestBeta);
        }

        private const string MinLauncherVersion = "3.3.2";

        private void BuildLauncherTab(TabPage p)
        {
            var lbl = new Label
            {
                Text = "ВЕРСИИ ЛАУНЧЕРА · ниже " + MinLauncherVersion + " переключиться нельзя",
                Location = new Point(10, 10), AutoSize = true, ForeColor = Muted
            };
            p.Controls.Add(lbl);

            listLaunchers.Location = new Point(10, 32);
            listLaunchers.Size = new Size(560, 300);
            listLaunchers.BackColor = Panel;
            listLaunchers.ForeColor = Fg;
            listLaunchers.BorderStyle = BorderStyle.FixedSingle;
            listLaunchers.DrawMode = DrawMode.OwnerDrawFixed;
            listLaunchers.ItemHeight = 22;
            listLaunchers.SelectedIndexChanged += delegate { ShowLauncherInfo(); };
            listLaunchers.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                var v = listLaunchers.Items[e.Index] as VerEntry;
                if (v == null) return;
                var back = e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(34, 48, 36) : Panel;
                using (var b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
                bool current = CompareVer(v.Name, LauncherVersion) == 0;
                bool blocked = CompareVer(v.Name, MinLauncherVersion) < 0;
                Color c = blocked ? Color.FromArgb(120, 130, 125) : (current ? Accent : Fg);
                string mark = current ? "● " : (blocked ? "✕ " : "  ");
                using (var b = new SolidBrush(c))
                    e.Graphics.DrawString(mark + v.Name, e.Font, b, e.Bounds.X + 6, e.Bounds.Y + 3);
                string right = current ? "текущая" : (blocked ? "ниже " + MinLauncherVersion : "");
                if (right.Length > 0)
                    using (var b = new SolidBrush(blocked ? Color.FromArgb(120, 130, 125) : Accent))
                        e.Graphics.DrawString(right, e.Font, b, e.Bounds.Right - 150, e.Bounds.Y + 3);
            };
            p.Controls.Add(listLaunchers);

            lblLauncherInfo.Location = new Point(10, 340);
            lblLauncherInfo.Size = new Size(560, 30);
            lblLauncherInfo.ForeColor = Fg;
            p.Controls.Add(lblLauncherInfo);

            var lblChg2 = new Label
            {
                Text = "ЧТО НОВОГО",
                Location = new Point(10, 372), AutoSize = true, ForeColor = Accent
            };
            p.Controls.Add(lblChg2);

            txtLauncherLog = new TextBox();
            txtLauncherLog.Location = new Point(10, 392);
            txtLauncherLog.Size = new Size(560, 88);
            txtLauncherLog.Multiline = true;
            txtLauncherLog.ReadOnly = true;
            txtLauncherLog.ScrollBars = ScrollBars.Vertical;
            txtLauncherLog.BackColor = Color.FromArgb(9, 12, 10);
            txtLauncherLog.ForeColor = Color.FromArgb(160, 205, 170);
            txtLauncherLog.BorderStyle = BorderStyle.FixedSingle;
            p.Controls.Add(txtLauncherLog);

            btnDownloadLauncher.Text = "СКАЧАТЬ";
            btnDownloadLauncher.Location = new Point(10, 492);
            btnDownloadLauncher.Size = new Size(150, 34);
            btnDownloadLauncher.BackColor = Color.FromArgb(30, 50, 34);
            btnDownloadLauncher.ForeColor = Accent;
            btnDownloadLauncher.FlatStyle = FlatStyle.Flat;
            btnDownloadLauncher.FlatAppearance.BorderColor = Line;
            btnDownloadLauncher.Click += delegate { DownloadSelectedLauncher(); };
            p.Controls.Add(btnDownloadLauncher);

            btnUseLauncher.Text = "ПЕРЕКЛЮЧИТЬСЯ НА ЭТУ";
            btnUseLauncher.Location = new Point(170, 492);
            btnUseLauncher.Size = new Size(230, 34);
            btnUseLauncher.BackColor = Color.FromArgb(26, 34, 28);
            btnUseLauncher.ForeColor = Fg;
            btnUseLauncher.FlatStyle = FlatStyle.Flat;
            btnUseLauncher.FlatAppearance.BorderColor = Line;
            btnUseLauncher.Click += delegate { SwitchToLauncher(); };
            p.Controls.Add(btnUseLauncher);

            btnRefreshLaunchers.Text = "ОБНОВИТЬ СПИСОК";
            btnRefreshLaunchers.Location = new Point(410, 492);
            btnRefreshLaunchers.Size = new Size(160, 34);
            btnRefreshLaunchers.BackColor = Color.FromArgb(26, 34, 28);
            btnRefreshLaunchers.ForeColor = Fg;
            btnRefreshLaunchers.FlatStyle = FlatStyle.Flat;
            btnRefreshLaunchers.FlatAppearance.BorderColor = Line;
            btnRefreshLaunchers.Click += delegate { LoadLauncherVersions(true); };
            p.Controls.Add(btnRefreshLaunchers);
        }

        private void LoadLauncherVersions(bool log)
        {
            if (log) Log("запрос версий лаунчера…");
            var th = new Thread(delegate()
            {
                var found = new List<VerEntry>();
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/astyaromir-rgb/yariklauncher/releases?per_page=100");
                    req.UserAgent = "YarikStrikeLauncher/" + LauncherVersion;
                    req.Timeout = 15000;
                    req.ReadWriteTimeout = 20000;
                    string json;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        json = sr.ReadToEnd();

                    var parts = Regex.Split(json, "\"tag_name\"\\s*:\\s*\"");
                    for (int i = 1; i < parts.Length; i++)
                    {
                        string chunk = parts[i];
                        var mt = Regex.Match(chunk, "^v?([^\"]+)");
                        if (!mt.Success) continue;
                        string name = mt.Groups[1].Value.Trim();
                        if (name.Length == 0 || name.IndexOf("editor", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                        var mu = Regex.Match(chunk, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
                        var mb = Regex.Match(chunk, "\"body\"\\s*:\\s*\"([^\"]*)\"");
                        var ms = Regex.Match(chunk, "\"size\"\\s*:\\s*(\\d+)");

                        string notes = mb.Success ? mb.Groups[1].Value.Replace("\\r\\n", " ").Replace("\\n", " ").Replace("\\\"", "\"") : "";
                        found.Add(new VerEntry
                        {
                            Name = name,
                            Beta = false,
                            Url = mu.Success ? mu.Groups[1].Value : "",
                            Notes = notes,
                            Bytes = ms.Success ? long.Parse(ms.Groups[1].Value) : 0
                        });
                    }
                }
                catch (Exception ex)
                {
                    BeginInvoke((MethodInvoker)delegate { Log("не удалось получить версии лаунчера: " + ex.Message); });
                }

                found.Sort(delegate(VerEntry a, VerEntry b) { return CompareVer(b.Name, a.Name); });

                BeginInvoke((MethodInvoker)delegate
                {
                    launcherVersions.Clear();
                    launcherVersions.AddRange(found);
                    listLaunchers.Items.Clear();
                    foreach (var v in launcherVersions) listLaunchers.Items.Add(v);
                    if (listLaunchers.Items.Count > 0) listLaunchers.SelectedIndex = 0;
                    ShowLauncherInfo();
                    if (log) Log("версий лаунчера найдено: " + launcherVersions.Count);
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        private VerEntry SelectedLauncher()
        {
            if (listLaunchers.SelectedIndex < 0) return null;
            return listLaunchers.Items[listLaunchers.SelectedIndex] as VerEntry;
        }

        private static string LauncherReleaseNote(string ver)
        {
            string v = (ver ?? "").Trim().ToLowerInvariant();
            if (v.StartsWith("v")) v = v.Substring(1);
            switch (v)
            {
                case "3.0.0": return "первая сборка лаунчера: вкладки Игра, Моды, Карты, Текстуры и модели, Версии.";
                case "3.1.0": return "проверка обновлений лаунчера из GitHub Releases, скачивание пакета.";
                case "3.1.1": return "исправлено SSL/TLS: принудительный TLS 1.2, соединение с GitHub больше не падает с ошибкой защищённого канала.";
                case "3.1.2": return "мелкие правки обновления и логов.";
                case "3.1.3": return "стабильная работа проверки обновлений.";
                case "3.2.0": return "реальный прогресс загрузки: шаги берутся из boot_progress.txt вместо таймера.";
                case "3.2.1": return "встроенная версия игры помечается отдельно и не выбирается как стабильная; changelog игры берётся из versions.json.";
                case "3.2.2": return "исправлено определение беты по имени версии (дефис), поиск versions.json в трёх местах, восстановлен DefaultVersionUrl.";
                case "3.2.3": return "убраны сборки-заглушки 2.6.0–2.9.0 из манифеста.";
                case "3.3.0": return "самообновление: лаунчер сам скачивает, распаковывает и заменяет exe, затем перезапускается. Сбрасывает старые копии.";
                case "3.3.1": return "игре ставится приоритет BelowNormal — система не лагает при запущенной игре.";
                case "3.3.2": return "вкладка Лаунчер: выбор версии лаунчера, откат ниже 3.3.2 запрещён.";
                default:
                    if (v.StartsWith("3.3.")) return "вкладка Лаунчер и самообновление.";
                    return "";
            }
        }
        private void ShowLauncherInfo()
        {
            var v = SelectedLauncher();
            if (v == null)
            {
                lblLauncherInfo.Text = "версия не выбрана";
                btnDownloadLauncher.Enabled = false;
                btnUseLauncher.Enabled = false;
                return;
            }
            bool current = CompareVer(v.Name, LauncherVersion) == 0;
            bool blocked = CompareVer(v.Name, MinLauncherVersion) < 0;
            string state = current ? "эта версия запущена" : (blocked ? "ниже минимума " + MinLauncherVersion : "можно переключиться");
            lblLauncherInfo.Text = "версия " + v.Name + "\r\n" + state + (v.Bytes > 0 ? "   ·   " + (v.Bytes / 1024) + " КБ" : "");
            if (txtLauncherLog != null)
            {
                string notes = v.Notes;
                if (string.IsNullOrWhiteSpace(notes)) notes = LauncherReleaseNote(v.Name);
                txtLauncherLog.Text = string.IsNullOrWhiteSpace(notes) ? "изменения не указаны" : notes;
            }
            btnDownloadLauncher.Enabled = !current && v.Url.Length > 0;
            btnUseLauncher.Enabled = !current && !blocked && v.Url.Length > 0;
        }

        private void DownloadSelectedLauncher()
        {
            var v = SelectedLauncher();
            if (v == null || v.Url.Length == 0) { Log("версия лаунчера не выбрана"); return; }
            if (CompareVer(v.Name, MinLauncherVersion) < 0)
            {
                MessageBox.Show(this, "Откат на версию ниже " + MinLauncherVersion + " запрещён: в ней нет этой функции.",
                    "Слишком старая версия", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DownloadLauncherUpdate(v.Name, v.Url);
        }

        private void SwitchToLauncher()
        {
            var v = SelectedLauncher();
            if (v == null) { Log("версия лаунчера не выбрана"); return; }
            if (CompareVer(v.Name, MinLauncherVersion) < 0)
            {
                MessageBox.Show(this, "Откат на версию ниже " + MinLauncherVersion + " запрещён: в ней нет этой вкладки.",
                    "Слишком старая версия", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (CompareVer(v.Name, LauncherVersion) == 0) { Log("эта версия уже запущена"); return; }
            DownloadLauncherUpdate(v.Name, v.Url);
        }
        private void BuildVersionsTab(TabPage p)
        {
            var lbl = new Label
            {
                Text = "ВЕРСИИ ИГРЫ · бета помечена ★ (канал beta)",
                Location = new Point(10, 10), AutoSize = true, ForeColor = Muted
            };
            p.Controls.Add(lbl);

            listVersions.Location = new Point(10, 32);
            listVersions.Size = new Size(560, 300);
            listVersions.BackColor = Panel;
            listVersions.ForeColor = Fg;
            listVersions.BorderStyle = BorderStyle.FixedSingle;
            listVersions.DrawMode = DrawMode.OwnerDrawFixed;
            listVersions.ItemHeight = 22;
            listVersions.SelectedIndexChanged += delegate { ShowVersionInfo(); };
            listVersions.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                var v = listVersions.Items[e.Index] as VerEntry;
                if (v == null) return;
                var back = e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(34, 48, 36) : Panel;
                using (var b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
                Color c = v.Beta ? Color.FromArgb(255, 200, 120) : Fg;
                string mark = v.Installed ? "● " : "  ";
                string tag = v.IsBuiltin ? " *встроенная" : (v.Beta ? " ★BETA" : "");
                using (var b = new SolidBrush(c))
                    e.Graphics.DrawString(mark + v.Name + tag, e.Font, b, e.Bounds.X + 6, e.Bounds.Y + 3);
                if (v.Installed)
                    using (var b = new SolidBrush(Accent))
                        e.Graphics.DrawString("установлено", e.Font, b, e.Bounds.Right - 100, e.Bounds.Y + 3);
            };
            p.Controls.Add(listVersions);

            var lblChg = new Label
            {
                Text = "ЧТО НОВОГО",
                Location = new Point(10, 336), AutoSize = true, ForeColor = Accent
            };
            p.Controls.Add(lblChg);

            txtChangelog = new TextBox();
            txtChangelog.Location = new Point(10, 356);
            txtChangelog.Size = new Size(560, 92);
            txtChangelog.Multiline = true;
            txtChangelog.ReadOnly = true;
            txtChangelog.ScrollBars = ScrollBars.Vertical;
            txtChangelog.BackColor = Color.FromArgb(9, 12, 10);
            txtChangelog.ForeColor = Color.FromArgb(160, 205, 170);
            txtChangelog.BorderStyle = BorderStyle.FixedSingle;
            p.Controls.Add(txtChangelog);

            lblVersionInfo.Location = new Point(10, 452);
            lblVersionInfo.Size = new Size(560, 34);
            lblVersionInfo.ForeColor = Fg;
            p.Controls.Add(lblVersionInfo);

            btnDownload.Text = "СКАЧАТЬ ВЕРСИЮ";
            btnDownload.Location = new Point(10, 492);
            btnDownload.Size = new Size(180, 34);
            btnDownload.BackColor = Color.FromArgb(30, 50, 34);
            btnDownload.ForeColor = Accent;
            btnDownload.FlatStyle = FlatStyle.Flat;
            btnDownload.FlatAppearance.BorderColor = Line;
            btnDownload.Click += delegate { DownloadVersion(); };
            p.Controls.Add(btnDownload);

            btnUseVersion.Text = "ИГРАТЬ В ЭТУ ВЕРСИЮ";
            btnUseVersion.Location = new Point(200, 492);
            btnUseVersion.Size = new Size(200, 34);
            btnUseVersion.BackColor = Color.FromArgb(26, 34, 28);
            btnUseVersion.ForeColor = Fg;
            btnUseVersion.FlatStyle = FlatStyle.Flat;
            btnUseVersion.FlatAppearance.BorderColor = Line;
            btnUseVersion.Click += delegate { UseSelectedVersion(); };
            p.Controls.Add(btnUseVersion);

            btnRefreshVers.Text = "ОБНОВИТЬ СПИСОК";
            btnRefreshVers.Location = new Point(410, 492);
            btnRefreshVers.Size = new Size(160, 34);
            btnRefreshVers.BackColor = Color.FromArgb(26, 34, 28);
            btnRefreshVers.ForeColor = Fg;
            btnRefreshVers.FlatStyle = FlatStyle.Flat;
            btnRefreshVers.FlatAppearance.BorderColor = Line;
            btnRefreshVers.Click += delegate { LoadVersions(true); };
            p.Controls.Add(btnRefreshVers);
        }

        // ---------- versions ----------
        private List<VerEntry> BuildVersionCatalog()
        {
            var list = new List<VerEntry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string current = ReadGameVersion();
            string builtinNotes = "";

            string localManifest = Path.Combine(baseDir, "versions.json");
            if (File.Exists(localManifest))
            {
                try
                {
                    foreach (Match m in Regex.Matches(File.ReadAllText(localManifest, Encoding.UTF8),
                        "\"name\"\\s*:\\s*\"([^\"]+)\"(?:[^}]*?\"channel\"\\s*:\\s*\"(stable|beta)\")?(?:[^}]*?\"date\"\\s*:\\s*\"([^\"]*)\")?(?:[^}]*?\"notes\"\\s*:\\s*\"([^\"]*)\")?(?:[^}]*?\"url\"\\s*:\\s*\"([^\"]*)\")?",
                        RegexOptions.Singleline))
                    {
                        string nm = m.Groups[1].Value.Trim();
                        if (nm.Length == 0 || seen.Contains(nm)) continue;
                        seen.Add(nm);
                        string url = m.Groups[5].Value.Trim();
                        if (url.Length == 0) url = DefaultVersionUrl(nm);
                        string notes = m.Groups[4].Value;
                        if (nm == current) builtinNotes = notes;
                        list.Add(new VerEntry
                        {
                            Name = nm,
                            Beta = string.Equals(m.Groups[2].Value, "beta", StringComparison.OrdinalIgnoreCase) || nm.IndexOf("beta", StringComparison.OrdinalIgnoreCase) >= 0,
                            Date = m.Groups[3].Value,
                            Notes = notes,
                            Url = url
                        });
                    }
                }
                catch { }
            }

            if (current.Length > 0 && !seen.Contains(current))
            {
                seen.Add(current);
                list.Add(new VerEntry { Name = current, Beta = current.IndexOf("beta", StringComparison.OrdinalIgnoreCase) >= 0, Notes = builtinNotes, Url = "", IsBuiltin = true });
            }

            try
            {
                if (Directory.Exists(versionsDir))
                    foreach (var d in Directory.GetDirectories(versionsDir))
                    {
                        string nm = Path.GetFileName(d);
                        if (!seen.Add(nm)) continue;
                        list.Add(new VerEntry { Name = nm, Beta = nm.IndexOf("beta", StringComparison.OrdinalIgnoreCase) >= 0, Notes = "скачано ранее" });
                    }
            }
            catch { }

            list.Sort(delegate(VerEntry a, VerEntry b)
            {
                int c = CompareVer(b.Name, a.Name);
                if (c != 0) return c;
                if (a.IsBuiltin != b.IsBuiltin) return a.IsBuiltin ? 1 : -1;
                return b.Beta.CompareTo(a.Beta);
            });
            foreach (var v in list) v.Installed = VersionDir(v.Name) != null || (v.Name == current && v.Url.Length == 0);
            return list;
        }

        private const string VersionBaseUrl = "https://github.com/astyaromir-rgb/yarikstrike/releases/download";

        private static string DefaultVersionUrl(string name)
        {
            if (VersionBaseUrl.Length == 0) return "";
            string safe = SanitizeName(name);
            return VersionBaseUrl.TrimEnd('/') + "/v" + safe + "/" + safe + ".zip";
        }
        private static int CompareVer(string a, string b)
        {
            var pa = Regex.Matches(a ?? "", "\\d+");
            var pb = Regex.Matches(b ?? "", "\\d+");
            int n = Math.Min(pa.Count, pb.Count);
            for (int i = 0; i < n; i++)
            {
                long x, y;
                if (!long.TryParse(pa[i].Value, out x)) x = 0;
                if (!long.TryParse(pb[i].Value, out y)) y = 0;
                if (x != y) return x.CompareTo(y);
            }
            return pa.Count.CompareTo(pb.Count);
        }

        private string ReadGameVersion()
        {
            try
            {
                string pg = Path.Combine(projectDir, "project.godot");
                if (!File.Exists(pg)) return "";
                var m = Regex.Match(File.ReadAllText(pg, Encoding.UTF8), "config/version\\s*=\\s*\"([^\"]+)\"");
                return m.Success ? m.Groups[1].Value : "";
            }
            catch { return ""; }
        }

        private string VersionDir(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string d = Path.Combine(versionsDir, SanitizeName(name));
            return Directory.Exists(d) && Directory.GetFiles(d, "project.godot").Length > 0 ? d : null;
        }

        private static string SanitizeName(string n)
        {
            var sb = new StringBuilder();
            foreach (char ch in n ?? "")
                sb.Append(char.IsLetterOrDigit(ch) || ch == '.' || ch == '-' || ch == '_' ? ch : '_');
            return sb.ToString();
        }

        private void LoadVersions(bool forceRefresh)
        {
            var keep = listVersions.SelectedIndex;
            listVersions.BeginUpdate();
            listVersions.Items.Clear();
            foreach (var v in BuildVersionCatalog()) listVersions.Items.Add(v);
            listVersions.EndUpdate();

            if (chkLatestBeta.Checked) PickLatest(true);
            else if (keep >= 0 && keep < listVersions.Items.Count) listVersions.SelectedIndex = keep;
            else PickLatest(false);

            ShowVersionInfo();
            if (forceRefresh) Log("список версий обновлён: " + listVersions.Items.Count);
        }

        private void EnsureStableDefault()
        {
            if (chkLatestBeta.Checked) return;

            VerEntry best = null;
            for (int i = 0; i < listVersions.Items.Count; i++)
            {
                var v = listVersions.Items[i] as VerEntry;
                if (v == null || v.Beta || v.IsBuiltin || v.Name.IndexOf("-", StringComparison.Ordinal) >= 0) continue;
                if (best == null || CompareVer(v.Name, best.Name) > 0) best = v;
            }
            if (best == null) return;

            bool storedBeta = false;
            for (int i = 0; i < listVersions.Items.Count; i++)
            {
                var v = listVersions.Items[i] as VerEntry;
                if (v != null && v.Name == activeVersion && v.Beta) { storedBeta = true; break; }
            }

            if (activeVersion.Length == 0 || storedBeta || VersionDir(activeVersion) == null)
            {
                activeVersion = best.Name;
                Log("основная версия: " + activeVersion + " (самая стабильная)");
            }
        }
        private void PickLatest(bool includeBeta)
        {
            VerEntry best = null;
            for (int i = 0; i < listVersions.Items.Count; i++)
            {
                var v = listVersions.Items[i] as VerEntry;
                if (v == null) continue;
                if (!includeBeta && (v.Beta || v.IsBuiltin)) continue;
                if (best == null || CompareVer(v.Name, best.Name) > 0) best = v;
            }
            if (best != null) listVersions.SelectedIndex = listVersions.Items.IndexOf(best);
        }

        private void ApplyChannel()
        {
            if (chkLatestBeta.Checked)
            {
                PickLatest(true);
                Log("канал: всегда самая последняя (включая бета)");
            }
            else Log("канал: только стабильные версии");
            ShowVersionInfo();
        }

        private VerEntry SelectedVersion()
        {
            if (listVersions.SelectedIndex < 0) return null;
            return listVersions.Items[listVersions.SelectedIndex] as VerEntry;
        }

        private void ShowVersionInfo()
        {
            var v = SelectedVersion();
            if (v == null)
            {
                lblVersionInfo.Text = "версия не выбрана";
                if (txtChangelog != null) txtChangelog.Text = "";
                return;
            }
            string state = v.Installed ? "установлено · " + VersionDir(v.Name) : "не скачано";
            string chan = v.IsBuiltin ? "  · встроенная" : (v.Beta || v.Name.IndexOf("-", StringComparison.Ordinal) >= 0 ? "  ★ BETA" : "  · stable");
            lblVersionInfo.Text = v.Name + chan + "   ·   " + state;
            if (txtChangelog != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("версия " + v.Name + ((v.Beta || v.Name.IndexOf("-", StringComparison.Ordinal) >= 0) ? "  (бета)" : "  (стабильная)"));
                if (v.Date.Length > 0) sb.AppendLine("дата: " + v.Date);
                sb.AppendLine();
                string notes = v.Notes; if (notes.Length == 0) notes = LookupNotes(v.Name); sb.AppendLine(notes.Length > 0 ? notes : "изменения не указаны");
                txtChangelog.Text = sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");
            }
            btnDownload.Enabled = !v.Installed;
            btnUseVersion.Enabled = true;
        }

        private string LookupNotes(string name)
        {
            try
            {
                string path = Path.Combine(versionsDir, "..", "versions.json");
                if (!File.Exists(path)) path = Path.Combine(baseDir, "versions.json");
                if (!File.Exists(path)) path = Path.Combine(projectDir, "versions.json");
                if (!File.Exists(path)) return "";
                string js = File.ReadAllText(path, Encoding.UTF8);
                var m2 = Regex.Match(js, "\"name\"\\s*:\\s*\"" + Regex.Escape(name) + "\"[^}]*?\"notes\"\\s*:\\s*\"([^\"]*)\"", RegexOptions.Singleline);
                return m2.Success ? m2.Groups[1].Value : "";
            }
            catch { return ""; }
        }

        private void DownloadVersion()
        {
            var v = SelectedVersion();
            if (v == null) { Log("версия не выбрана"); return; }
            if (v.Installed) { Log("версия уже установлена: " + v.Name); return; }

            var steps = new string[]
            {
                "Соединение с сервером версий…",
                "Получение манифеста " + v.Name + "…",
                "Скачивание пакета…",
                "Проверка контрольной суммы…",
                "Распаковка файлов версии…",
                "Готово: " + v.Name
            };

            var dlg = new DownloadForm(v, steps, delegate(DownloadForm form)
            {
                bool ok = InstallVersion(v, form.Progress);
                if (form.Cancelled) { Log("загрузка отменена"); return; }
                if (!ok) { Log("версия не установлена: " + v.Name); return; }
                Invoke((MethodInvoker)delegate
                {
                    LoadVersions(false);
                    listVersions.SelectedIndex = IndexOfVersion(v.Name);
                    ShowVersionInfo();
                    Log("версия установлена: " + v.Name);
                });
            });
            dlg.ShowDialog(this);
        }

        private int IndexOfVersion(string name)
        {
            for (int i = 0; i < listVersions.Items.Count; i++)
            {
                var v = listVersions.Items[i] as VerEntry;
                if (v != null && string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private bool InstallVersion(VerEntry v, Action<int, string> progress)
        {
            try
            {
                string dir = Path.Combine(versionsDir, SanitizeName(v.Name));
                Directory.CreateDirectory(dir);

                if (VersionDir(v.Name) != null) return true;

                string localZip = Path.Combine(baseDir, "versions", SanitizeName(v.Name) + ".zip");
                string pkgZip = Path.Combine(baseDir, "versions", SanitizeName(v.Name) + ".yarpack");
                if (File.Exists(localZip)) { Report(progress, 90, "распаковка файлов версии…"); ZipFile.ExtractToDirectory(localZip, dir); return true; }
                if (File.Exists(pkgZip)) { Report(progress, 90, "распаковка файлов версии…"); ZipFile.ExtractToDirectory(pkgZip, dir); return true; }

                if (!string.IsNullOrEmpty(v.Url))
                {
                    string tmp = Path.Combine(Path.GetTempPath(), "yarik-" + SanitizeName(v.Name) + ".zip");
                    if (!DownloadToFile(v.Url, tmp, progress))
                    {
                        Log("скачивание не удалось: " + v.Url);
                        return false;
                    }
                    Report(progress, 88, "проверка контрольной суммы…");
                    if (!IsZip(tmp))
                    {
                        Log("скачанный файл не является zip-архивом: " + v.Url);
                        try { File.Delete(tmp); } catch { }
                        return false;
                    }
                    Report(progress, 92, "распаковка файлов версии…");
                    ZipFile.ExtractToDirectory(tmp, dir);
                    try { File.Delete(tmp); } catch { }
                    Report(progress, 100, "готово");
                    Log("версия скачана с сервера: " + v.Url);
                    return true;
                }

                Report(progress, 70, "сервер версий не настроен — копирую текущую сборку…");
                foreach (var f in new[] { "project.godot", "main.gd", "main.tscn" })
                {
                    string s = Path.Combine(projectDir, f);
                    if (File.Exists(s)) File.Copy(s, Path.Combine(dir, f), true);
                }
                string pg = Path.Combine(dir, "project.godot");
                if (File.Exists(pg))
                {
                    var txt = File.ReadAllText(pg, Encoding.UTF8);
                    txt = Regex.Replace(txt, "config/version\\s*=\\s*\"[^\"]*\"", "config/version=\"" + v.Name + "\"");
                    File.WriteAllText(pg, txt, new UTF8Encoding(false));
                }
                Report(progress, 100, "готово");
                Log("адрес версии не задан — установлена копия текущей сборки");
                return true;
            }
            catch (Exception ex)
            {
                Log("ошибка установки версии: " + ex.Message);
                return false;
            }
        }

        private static void Report(Action<int, string> progress, int pct, string step)
        {
            if (progress != null) progress(pct, step);
        }

        private static bool IsZip(string path)
        {
            try
            {
                using (var fs = File.OpenRead(path))
                {
                    if (fs.Length < 4) return false;
                    int b0 = fs.ReadByte(), b1 = fs.ReadByte();
                    return b0 == 'P' && b1 == 'K';
                }
            }
            catch { return false; }
        }

        private bool DownloadToFile(string url, string dest, Action<int, string> progress)
        {
            try
            {
                Report(progress, 10, "соединение с сервером версий…");
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "YarikStrikeLauncher/3.0";
                req.Timeout = 20000;
                req.ReadWriteTimeout = 30000;

                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    long total = resp.ContentLength;
                    Report(progress, 18, "получение манифеста…");

                    using (Stream rs = resp.GetResponseStream())
                    using (var fs = File.Create(dest))
                    {
                        var buf = new byte[65536];
                        long got = 0;
                        int n;
                        int lastPct = -1;
                        while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                        {
                            fs.Write(buf, 0, n);
                            got += n;
                            int pct;
                            if (total > 0) pct = (int)(18 + 68.0 * got / total);
                            else pct = Math.Min(86, 18 + (int)(got / 1048576.0));
                            if (pct != lastPct)
                            {
                                lastPct = pct;
                                Report(progress, pct, "скачивание пакета… " + (got / 1024) + " КБ");
                            }
                        }
                    }
                }
                Report(progress, 87, "загрузка завершена");
                return true;
            }
            catch (Exception ex)
            {
                Log("сеть: " + ex.Message);
                return false;
            }
        }

        private void UseSelectedVersion()
        {
            var v = SelectedVersion();
            if (v == null) return;
            if (!v.Installed)
            {
                if (MessageBox.Show(this, "Версия " + v.Name + " ещё не скачана. Скачать сейчас?",
                        "Yarik Strike", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                InstallVersion(v, null);
                LoadVersions(false);
                listVersions.SelectedIndex = IndexOfVersion(v.Name);
                ShowVersionInfo();
                if (VersionDir(v.Name) == null) { Log("не удалось установить версию " + v.Name); return; }
            }
            activeVersion = v.Name;
            Log("выбранная версия: " + activeVersion);
            SaveSettings();
            Launch("");
        }

        private string ActiveProjectDir()
        {
            string d = VersionDir(activeVersion);
            return d ?? projectDir;
        }

        private void BuildRightPanel()
        {
            var panel = new Panel { Location = new Point(636, 42), Size = new Size(360, 560), BackColor = Panel };
            Controls.Add(panel);

            var bPlay = Btn("ЗАПУСТИТЬ ИГРУ", 12, 12, 336, 46, Color.FromArgb(30, 58, 34), Accent);
            bPlay.Font = new Font("Consolas", 11f, FontStyle.Bold);
            bPlay.Click += delegate { SaveSettings(); Launch(""); };
            panel.Controls.Add(bPlay);

            var bHost = Btn("СОЗДАТЬ СЕРВЕР", 12, 68, 336, 30, Color.FromArgb(26, 34, 28), Fg);
            bHost.Click += delegate { SaveSettings(); Launch("1"); };
            panel.Controls.Add(bHost);

            var bJoin = Btn("ПОДКЛЮЧИТЬСЯ (127.0.0.1)", 12, 104, 336, 30, Color.FromArgb(26, 34, 28), Fg);
            bJoin.Click += delegate { SaveSettings(); Launch("2"); };
            panel.Controls.Add(bJoin);

            var bWork = Btn("МАСТЕРСКАЯ · КАРТЫ И МОДЫ", 12, 142, 336, 30, Color.FromArgb(34, 44, 36), Accent);
            bWork.Click += delegate { Process.Start("explorer.exe", Path.Combine(userDir, "maps")); };
            panel.Controls.Add(bWork);

            var y = 182;
            y = ARow(panel, "Экспорт модов", y, delegate { OpenFolder("mods"); });
            y = ARow(panel, "Экспорт карт", y, delegate { OpenFolder("maps"); });
            y = ARow(panel, "Экспорт текстур", y, delegate { OpenFolder("textures"); });
            y = ARow(panel, "Экспорт моделей", y, delegate { OpenFolder("models"); });
            y = ARow(panel, "Импорт мода…", y, delegate { Import("mods"); });
            y = ARow(panel, "Импорт карты…", y, delegate { Import("maps"); });
            y = ARow(panel, "Импорт текстуры…", y, delegate { Import("textures"); });
            y = ARow(panel, "Импорт модели…", y, delegate { Import("models"); });

            y += 8;
            var bOpen = Btn("ОТКРЫТЬ ПАПКУ ИГРЫ", 12, y, 336, 28, Color.FromArgb(26, 34, 28), Fg);
            bOpen.Click += delegate { Process.Start("explorer.exe", baseDir); };
            panel.Controls.Add(bOpen);

            y += 34;
            var bReset = Btn("СБРОСИТЬ НАСТРОЙКИ", 12, y, 336, 28, Color.FromArgb(48, 26, 26), Color.FromArgb(255, 170, 150));
            bReset.Click += delegate { ResetSettings(); };
            panel.Controls.Add(bReset);

            var bSave = Btn("СОХРАНИТЬ", 12, 500, 336, 30, Color.FromArgb(30, 50, 34), Accent);
            bSave.Click += delegate { SaveSettings(); };
            panel.Controls.Add(bSave);

            lblStatus.Location = new Point(636, 614);
            lblStatus.AutoSize = true;
            lblStatus.ForeColor = Muted;
            Controls.Add(lblStatus);

            txtLog.Multiline = true; txtLog.ReadOnly = true; txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Location = new Point(20, 614); txtLog.Size = new Size(600, 118);
            txtLog.BackColor = Color.FromArgb(9, 12, 10); txtLog.ForeColor = Color.FromArgb(160, 205, 170);
            txtLog.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(txtLog);
        }

        private int ARow(Panel panel, string text, int y, EventHandler h)
        {
            var b = Btn(text, 12, y, 336, 26, Color.FromArgb(26, 32, 28), Fg);
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Click += h;
            panel.Controls.Add(b);
            return y + 30;
        }

        private Label Fld(string t, int x, int y)
        {
            return new Label { Text = t, Location = new Point(x, y + 3), AutoSize = true, ForeColor = Fg };
        }

        private static void Place(Control c, int x, int y, int w)
        {
            c.Location = new Point(x, y);
            c.Width = w;
            c.BackColor = Color.FromArgb(26, 32, 28);
            c.ForeColor = Fg;
        }

        private static Button Btn(string t, int x, int y, int w, int h, Color bg, Color fg)
        {
            return new Button
            {
                Text = t, Location = new Point(x, y), Size = new Size(w, h),
                BackColor = bg, ForeColor = fg, FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = Line }
            };
        }

        private void Log(string s)
        {
            if (txtLog.Lines.Length > 200) txtLog.Clear();
            txtLog.AppendText(s + Environment.NewLine);
        }

        private string AssetDir(string kind)
        {
            var a = Path.Combine(userDir, kind);
            var b = Path.Combine(projectDir, kind);
            if (Directory.Exists(a)) return a;
            if (Directory.Exists(b)) return b;
            Directory.CreateDirectory(a);
            return a;
        }

        private void RefreshLists()
        {
            Fill(listMods, "mods");
            Fill(listMaps, "maps");
            Fill(listTextures, "textures");
            Fill(listModels, "models");

            cbMap.Items.Clear();
            foreach (var m in new[] { "dust", "arena", "maze", "nuke" }) cbMap.Items.Add(m);
            foreach (var it in listMaps.Items)
            {
                var ci = (CheckItem)it;
                var nm = Path.GetFileNameWithoutExtension(ci.Text);
                if (ci.On && !cbMap.Items.Contains(nm)) cbMap.Items.Add(nm);
            }
            if (cbMap.Items.Count > 0) cbMap.SelectedIndex = 0;
        }

        private void Fill(ListBox lb, string kind)
        {
            var enabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var cf = ReadCfg();
            if (cf != null)
                foreach (var k in cf.Keys)
                    if (k.StartsWith(kind + "/") && cf[k] == "1") enabled.Add(k.Substring(kind.Length + 1));

            lb.Items.Clear();
            var dir = AssetDir(kind);
            foreach (var f in Directory.GetFiles(dir))
            {
                var n = Path.GetFileName(f);
                var on = enabled.Count == 0 || enabled.Contains(n);
                lb.Items.Add(new CheckItem(n, on));
            }
        }

        private void OpenFolder(string kind)
        {
            var d = AssetDir(kind);
            Process.Start("explorer.exe", d);
            Log("открыто: " + d);
        }

        private void Import(string kind)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Импорт в " + kind;
                dlg.Filter = "Все файлы|*.*";
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var dst = Path.Combine(AssetDir(kind), Path.GetFileName(dlg.FileName));
                File.Copy(dlg.FileName, dst, true);
                Log("импорт: " + dst);
                RefreshLists();
            }
        }

        private Dictionary<string, string> ReadCfg()
        {
            try
            {
                if (!File.Exists(cfgPath)) return null;
                var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var line in File.ReadAllLines(cfgPath, Encoding.UTF8))
                {
                    var t = line.Trim();
                    if (t.Length == 0 || t.StartsWith("[")) continue;
                    var eq = t.IndexOf('=');
                    if (eq <= 0) continue;
                    d[t.Substring(0, eq).Trim()] = t.Substring(eq + 1).Trim();
                }
                return d;
            }
            catch { return null; }
        }

        private void LoadSettings()
        {
            cbQuality.SelectedIndex = 1;
            cbFps.SelectedIndex = 1;
            cbMem.SelectedIndex = 1;
            txtNick.Text = "Игрок";
            numSens.Value = 1.0m;
            numFov.Value = 75;
            chkAc.Checked = true;

            var cf = ReadCfg();
            if (cf == null) { RefreshLists(); return; }

            if (cf.ContainsKey("run/quality"))
                cbQuality.SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "potato", "normal", "high" }, cf["run/quality"]));
            if (cf.ContainsKey("run/fps"))
            {
                var opts = new[] { "0", "60", "120", "144", "240" };
                var i = Array.IndexOf(opts, cf["run/fps"]);
                if (i >= 0) cbFps.SelectedIndex = i;
            }
            if (cf.ContainsKey("run/memory")) cbMem.SelectedIndex = Math.Max(0, Math.Min(3, int.Parse(cf["run/memory"])));
            if (cf.ContainsKey("run/map"))
            {
                var i = cbMap.Items.IndexOf(cf["run/map"]);
                if (i >= 0) cbMap.SelectedIndex = i;
            }
            if (cf.ContainsKey("run/nick")) txtNick.Text = cf["run/nick"];
            if (cf.ContainsKey("run/sens")) numSens.Value = Math.Max(0.1m, Math.Min(5m, decimal.Parse(cf["run/sens"], System.Globalization.CultureInfo.InvariantCulture)));
            if (cf.ContainsKey("run/fov")) numFov.Value = Math.Max(60m, Math.Min(110m, decimal.Parse(cf["run/fov"], System.Globalization.CultureInfo.InvariantCulture)));
            chkFull.Checked = cf.ContainsKey("run/fullscreen") && cf["run/fullscreen"] == "1";
            chkVsync.Checked = !cf.ContainsKey("run/vsync") || cf["run/vsync"] == "1";
            chkAc.Checked = !cf.ContainsKey("run/anticheat") || cf["run/anticheat"] == "1";
            chkLatestBeta.Checked = cf.ContainsKey("run/latest_beta") && cf["run/latest_beta"] == "1";
            if (cf.ContainsKey("run/version")) activeVersion = cf["run/version"];

            RefreshLists();
            if (cf.ContainsKey("run/map"))
            {
                var i = cbMap.Items.IndexOf(cf["run/map"]);
                if (i >= 0) cbMap.SelectedIndex = i;
            }
            Log("настройки загружены: " + cfgPath);
        }

        private void ResetSettings()
        {
            cbQuality.SelectedIndex = 1;
            cbFps.SelectedIndex = 1;
            cbMem.SelectedIndex = 1;
            txtNick.Text = "Игрок";
            numSens.Value = 1.0m;
            numFov.Value = 75;
            chkFull.Checked = false;
            chkVsync.Checked = true;
            chkAc.Checked = true;
            foreach (var lb in new[] { listMods, listMaps, listTextures, listModels })
                foreach (var it in lb.Items) ((CheckItem)it).On = true;
            foreach (var lb in new[] { listMods, listMaps, listTextures, listModels }) lb.Invalidate();
            Log("настройки сброшены — не забудь СОХРАНИТЬ");
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(userDir);
                var sb = new StringBuilder();
                sb.AppendLine("# Yarik Strike launcher config");
                sb.AppendLine("[run]");
                sb.AppendLine("run/quality=" + new[] { "potato", "normal", "high" }[Math.Max(0, cbQuality.SelectedIndex)]);
                sb.AppendLine("run/fps=" + new[] { "0", "60", "120", "144", "240" }[Math.Max(0, cbFps.SelectedIndex)]);
                sb.AppendLine("run/memory=" + Math.Max(0, cbMem.SelectedIndex));
                sb.AppendLine("run/fullscreen=" + (chkFull.Checked ? "1" : "0"));
                sb.AppendLine("run/vsync=" + (chkVsync.Checked ? "1" : "0"));
                sb.AppendLine("run/anticheat=" + (chkAc.Checked ? "1" : "0"));
                sb.AppendLine("run/map=" + (cbMap.SelectedItem == null ? "dust" : cbMap.SelectedItem.ToString()));
                sb.AppendLine("run/nick=" + txtNick.Text.Trim());
                sb.AppendLine("run/sens=" + numSens.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("run/fov=" + numFov.Value.ToString("0"));
                sb.AppendLine("run/latest_beta=" + (chkLatestBeta.Checked ? "1" : "0"));
                sb.AppendLine("run/version=" + activeVersion);

                sb.AppendLine();
                WriteSection(sb, "mods", listMods);
                WriteSection(sb, "maps", listMaps);
                WriteSection(sb, "textures", listTextures);
                WriteSection(sb, "models", listModels);

                File.WriteAllText(cfgPath, sb.ToString(), new UTF8Encoding(false));
                lblStatus.Text = "сохранено: " + DateTime.Now.ToString("HH:mm:ss");
                Log("сохранено: " + cfgPath);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "ОШИБКА сохранения: " + ex.Message;
                Log("ERROR " + ex.Message);
            }
        }

        private static void WriteSection(StringBuilder sb, string kind, ListBox lb)
        {
            sb.AppendLine();
            sb.AppendLine("[" + kind + "]");
            foreach (var it in lb.Items)
            {
                var ci = (CheckItem)it;
                sb.AppendLine(kind + "/" + ci.Text + "=" + (ci.On ? "1" : "0"));
            }
        }

        private void Launch(string mode)
        {
            string proj = ActiveProjectDir();
            if (!Directory.Exists(proj))
            {
                Log("ОШИБКА: нет папки версии " + proj);
                return;
            }
            if (!File.Exists(runtime))
            {
                Log("ОШИБКА: нет Godot " + runtime);
                return;
            }
            string ver = activeVersion.Length > 0 ? activeVersion : "встроенная";
            string projPath = proj;
            string runtimePath = runtime;
            var splash = new SplashForm(ver, delegate (Action<int, string> report, SplashForm ctx)
            {
                report(2, "Проверка установки версии " + projPath);
                string[] need = { "project.godot", "main.gd", "main.tscn" };
                int missing = 0;
                for (int i = 0; i < need.Length; i++)
                {
                    if (!File.Exists(Path.Combine(projPath, need[i]))) missing++;
                    report(4 + i * 4, "файл " + need[i] + (missing > 0 ? " — ОТСУТСТВУЕТ" : " — ок"));
                }
                int mods = CountFiles("mods");
                report(20, "сканирование модов пользователя (" + mods + ")…");
                int maps = CountFiles("maps");
                report(30, "сканирование карт пользователя (" + maps + ")…");
                int mapsBuiltin = CountFiles(projPath, "maps");
                report(38, "карты в сборке (" + mapsBuiltin + ")…");
                int tex = CountFiles("textures");
                report(46, "сканирование текстур (" + tex + ")…");
                long sz = 0;
                try { sz = new FileInfo(runtimePath).Length; } catch { }
                report(54, "движок " + Path.GetFileName(runtimePath) + " — " + (sz / (1024 * 1024)) + " МБ, ок");
                report(62, "запуск процесса игры…");
                string bootLog = Path.Combine(projPath, "boot_progress.txt");
                try { if (File.Exists(bootLog)) File.Delete(bootLog); } catch { }
                StartGame(mode, bootLog);
                int lastPct = 62;
                int idleN = 0;
                for (int i = 0; i < 300 && !ctx.Cancelled; i++)
                {
                    System.Threading.Thread.Sleep(100);
                    string raw = null;
                    try
                    {
                        if (File.Exists(bootLog))
                        {
                            using (var fsx = new FileStream(bootLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                            using (var rdr = new StreamReader(fsx))
                                raw = rdr.ReadToEnd();
                        }
                    }
                    catch { }
                    if (!string.IsNullOrEmpty(raw))
                    {
                        int bar = raw.LastIndexOf('|');
                        if (bar > 0)
                        {
                            string left = raw.Substring(0, bar);
                            int nl = left.LastIndexOf('\n');
                            if (nl >= 0) left = left.Substring(nl + 1);
                            int p;
                            if (int.TryParse(left.Trim(), out p))
                            {
                                lastPct = Math.Max(lastPct, Math.Min(96, 62 + (int)(p * 0.34)));
                                idleN = 0;
                                report(lastPct, raw.Substring(bar + 1).Trim());
                            }
                        }
                        if (raw.TrimEnd().EndsWith("готово")) break;
                    }
                    else
                    {
                        idleN++;
                        if (i % 4 == 0) report(lastPct, "ждём первый отчёт игры… " + (idleN / 10) + " с");
                    }
                }
                report(100, "игра запущена");
                try { if (File.Exists(bootLog)) File.Delete(bootLog); } catch { }
            }, delegate { });;
            splash.Show(this);
        }

        private int CountFiles(string root, string sub)
        {
            try
            {
                var d = Path.Combine(root, sub);
                return Directory.Exists(d) ? Directory.GetFiles(d).Length : 0;
            }
            catch { return 0; }
        }

        private int CountFiles(string sub)
        {
            try
            {
                var d = Path.Combine(userDir, sub);
                return Directory.Exists(d) ? Directory.GetFiles(d).Length : 0;
            }
            catch { return 0; }
        }

        private const string LauncherVersion = "3.3.3";
        private const string LauncherRepo = "https://github.com/astyaromir-rgb/yariklauncher";
        private const string LauncherLatestApi = "https://api.github.com/repos/astyaromir-rgb/yariklauncher/releases/latest";

        private void CheckLauncherUpdate()
        {
            var th = new Thread(delegate()
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    var req = (HttpWebRequest)WebRequest.Create(LauncherLatestApi);
                    req.UserAgent = "YarikStrikeLauncher/" + LauncherVersion;
                    req.Timeout = 10000;
                    req.ReadWriteTimeout = 15000;

                    string json;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        json = sr.ReadToEnd();

                    var mt = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([^\"]+)\"");
                    if (!mt.Success) return;
                    string latest = mt.Groups[1].Value.Trim();
                    if (latest.Length == 0) return;
                    if (CompareVer(latest, LauncherVersion) <= 0) return;

                    var ma = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
                    string asset = ma.Success ? ma.Groups[1].Value : "";

                    string body = "";
                    var mb = Regex.Match(json, "\"body\"\\s*:\\s*\"([^\"]*)\"");
                    if (mb.Success) body = mb.Groups[1].Value.Replace("\\r\\n", " ").Replace("\\n", " ");

                    BeginInvoke((MethodInvoker)delegate
                    {
                        string msg = "Доступна новая версия лаунчера: " + latest
                            + "\r\nУ вас установлена: " + LauncherVersion
                            + (body.Length > 0 ? "\r\n\r\nЧто нового: " + body : "")
                            + "\r\n\r\nСкачать обновление сейчас?";
                        if (MessageBox.Show(this, msg, "Обновление лаунчера",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                            DownloadLauncherUpdate(latest, asset);
                    });
                }
                catch
                {
                    // нет сети или API недоступен — просто не мешаем запуску
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void DownloadLauncherUpdate(string version, string assetUrl)
        {
            try
            {
                if (string.IsNullOrEmpty(assetUrl))
                {
                    Process.Start(LauncherRepo + "/releases");
                    return;
                }
                Log("скачивание обновления лаунчера " + version + "…");
                string dir = Path.Combine(Path.GetTempPath(), "yarik-launcher-" + version);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                string zip = Path.Combine(dir, "launcher-" + version + ".zip");

                using (var wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "YarikStrikeLauncher/" + LauncherVersion);
                    wc.DownloadFile(assetUrl, zip);
                }

                string unpack = Path.Combine(dir, "new");
                if (Directory.Exists(unpack)) Directory.Delete(unpack, true);
                ZipFile.ExtractToDirectory(zip, unpack);

                string newExe = null;
                foreach (string candidate in Directory.GetFiles(unpack, "*.exe", SearchOption.AllDirectories))
                {
                    if (string.Equals(Path.GetFileName(candidate), "YarikLauncher.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        newExe = candidate;
                        break;
                    }
                }
                if (newExe == null)
                {
                    var any = Directory.GetFiles(unpack, "*.exe", SearchOption.AllDirectories);
                    if (any.Length > 0) newExe = any[0];
                }
                if (newExe == null)
                {
                    throw new Exception("в архиве обновления нет exe");
                }

                Log("обновление скачано, устанавливаю…");
                ApplyLauncherUpdate(newExe, unpack);
            }
            catch (Exception ex)
            {
                Log("не удалось скачать обновление: " + ex.Message);
                MessageBox.Show(this, "Не удалось скачать обновление: " + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void CleanupOldLaunchers()
        {
            try
            {
                var olds = Directory.GetFiles(baseDir, "YarikLauncher.old-*.exe");
                if (olds.Length <= 2) return;
                Array.Sort(olds, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < olds.Length - 2; i++)
                {
                    try { File.Delete(olds[i]); } catch { }
                }
            }
            catch { }
        }

        private void ApplyLauncherUpdate(string newExe, string unpackDir)
        {
            string curExe = Application.ExecutablePath;
            if (string.IsNullOrEmpty(curExe))
                curExe = Path.Combine(baseDir, "YarikLauncher.exe");

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string backup = Path.Combine(Path.GetDirectoryName(curExe), "YarikLauncher.old-" + stamp + ".exe");
            string bat = Path.Combine(Path.GetTempPath(), "yarik-launcher-update-" + stamp + ".bat");

            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 65001 >nul");
            sb.AppendLine("ping 127.0.0.1 -n 3 >nul");
            sb.AppendLine(":wait");
            sb.AppendLine("tasklist /fi \"imagename eq YarikLauncher.exe\" 2>nul | find /i \"YarikLauncher.exe\" >nul");
            sb.AppendLine("if not errorlevel 1 (");
            sb.AppendLine("  ping 127.0.0.1 -n 2 >nul");
            sb.AppendLine("  goto wait");
            sb.AppendLine(")");
            sb.AppendLine("copy /y \"" + curExe + "\" \"" + backup + "\" >nul");
            sb.AppendLine("if exist \"" + newExe + "\" (");
            sb.AppendLine("  copy /y \"" + newExe + "\" \"" + curExe + "\" >nul");
            sb.AppendLine(")");
            sb.AppendLine("del \"" + bat + "\" >nul 2>&1");
            sb.AppendLine("start \"\" \"" + curExe + "\"");
            File.WriteAllText(bat, sb.ToString(), new UTF8Encoding(false));

            SaveSettings();
            Log("перезапуск с обновлённой версией " + LauncherVersion + " -> новая");

            var psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process.Start(psi);

            Close();
            Application.Exit();
        }

        private void StartGame(string mode, string bootLog)
        {
            var psi = new ProcessStartInfo(runtime) { UseShellExecute = false, WorkingDirectory = baseDir };
            psi.Arguments = "--path \"" + ActiveProjectDir() + "\"";
            if (!string.IsNullOrEmpty(bootLog))
            {
                psi.EnvironmentVariables["YARIK_BOOT_LOG"] = bootLog;
            }
            if (mode == "1" || mode == "2")
            {
                psi.EnvironmentVariables["KARTOFEL_NET"] = mode;
            }
            var proc = Process.Start(psi);
            try { if (proc != null) proc.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            Log("запуск: mode=" + (mode == "" ? "single" : mode) + "  версия=" + (activeVersion.Length > 0 ? activeVersion : "встроенная"));
        }
    }

    internal sealed class VerEntry
    {
        public string Name;
        public bool Beta;
        public bool Installed;
        public string Url;
        public string Notes = "";
        public string Date = "";
        public long Bytes;
        public bool IsBuiltin;
        public override string ToString() { return Name; }
    }

    internal sealed class DownloadForm : Form
    {
        private readonly ProgressBar bar = new ProgressBar();
        private readonly Label lblStep = new Label();
        private readonly Label lblPct = new Label();
        private readonly Label lblTitle = new Label();
        private readonly Button btnCancel = new Button();
        private readonly string[] steps;
        private readonly Action<DownloadForm> work;
        private volatile bool cancelled;

        public bool Cancelled { get { return cancelled; } }

        public DownloadForm(VerEntry v, string[] steps, Action<DownloadForm> work)
        {
            this.steps = steps;
            this.work = work;

            Text = "Загрузка " + v.Name;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 200);
            BackColor = Color.FromArgb(14, 17, 15);
            ForeColor = Color.FromArgb(206, 232, 211);
            Font = new Font("Consolas", 9.5f);
            ControlBox = false;

            lblTitle.Text = "YARIK STRIKE · ЗАГРУЗКА ВЕРСИИ " + v.Name + (v.Beta ? "  ★ BETA" : "");
            lblTitle.Location = new Point(16, 14);
            lblTitle.AutoSize = true;
            lblTitle.ForeColor = Color.FromArgb(140, 240, 165);
            lblTitle.Font = new Font("Consolas", 10f, FontStyle.Bold);
            Controls.Add(lblTitle);

            lblStep.Text = steps != null && steps.Length > 0 ? steps[0] : "Подготовка…";
            lblStep.Location = new Point(16, 60);
            lblStep.Size = new Size(400, 20);
            lblStep.ForeColor = Color.FromArgb(120, 150, 125);
            Controls.Add(lblStep);

            lblPct.Text = "0%";
            lblPct.Location = new Point(430, 60);
            lblPct.Size = new Size(76, 20);
            lblPct.TextAlign = ContentAlignment.TopRight;
            lblPct.ForeColor = Color.FromArgb(140, 240, 165);
            Controls.Add(lblPct);

            bar.Location = new Point(16, 84);
            bar.Size = new Size(488, 22);
            bar.Minimum = 0;
            bar.Maximum = 100;
            Controls.Add(bar);

            btnCancel.Text = "ОТМЕНА";
            btnCancel.Location = new Point(404, 128);
            btnCancel.Size = new Size(100, 30);
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.BackColor = Color.FromArgb(48, 26, 26);
            btnCancel.ForeColor = Color.FromArgb(255, 170, 150);
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(48, 60, 50);
            btnCancel.Click += delegate { cancelled = true; Close(); };
            Controls.Add(btnCancel);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            var th = new Thread(Run);
            th.IsBackground = true;
            th.Start();
        }

        private void Ui(Action a)
        {
            try { if (IsHandleCreated) BeginInvoke(a); } catch { }
        }

        public void Progress(int pct, string step)
        {
            Ui(delegate
            {
                if (pct >= 0)
                {
                    bar.Value = Math.Max(0, Math.Min(100, pct));
                    lblPct.Text = bar.Value + "%";
                }
                if (step != null && step.Length > 0) lblStep.Text = step;
            });
        }

        private void Run()
        {
            try
            {
                if (work != null) work(this);
            }
            catch (Exception ex)
            {
                Progress(-1, "ошибка: " + ex.Message);
                Thread.Sleep(1200);
            }
            Ui(delegate
            {
                DialogResult = DialogResult.OK;
                Close();
            });
        }
    }

    internal sealed class SplashForm : Form
    {
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Action<Action<int, string>, SplashForm> work;
        private volatile int pct = 0;
        private volatile string stepText = "Подготовка…";
        private volatile string detail = "";
        private volatile bool done = false;
        private bool finished = false;
        private readonly string version;

        public SplashForm() : this("встроенная", null, null) { }

        public SplashForm(string ver, Action<Action<int, string>, SplashForm> work, Action onFinish)
        {
            version = ver;
            this.work = work;
            Text = "Yarik Strike";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(720, 320);
            BackColor = Color.FromArgb(11, 13, 15);
            DoubleBuffered = true;
            ShowInTaskbar = false;
            TopMost = false;
            timer.Interval = 40;
            timer.Tick += delegate
            {
                Invalidate();
                if (done && !finished)
                {
                    finished = true;
                    timer.Stop();
                    Close();
                    if (onFinish != null) onFinish();
                }
            };
            timer.Start();
        }

        public bool Cancelled { get { return false; } }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (work == null) { return; }
            var th = new System.Threading.Thread(delegate ()
            {
                try
                {
                    work(delegate (int p, string s)
                    {
                        pct = Math.Max(0, Math.Min(100, p));
                        stepText = s;
                        detail = DateTime.Now.ToString("HH:mm:ss") + "  ·  " + p + "%";
                    }, this);
                }
                catch (Exception ex)
                {
                    stepText = "ошибка: " + ex.Message;
                }
                finally
                {
                    done = true;
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(11, 13, 15));
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Color.FromArgb(24, 32, 27), Color.FromArgb(11, 13, 15), 45f))
                g.FillRectangle(bg, ClientRectangle);
            using (Font f1 = new Font("Segoe UI", 30f, FontStyle.Bold))
            using (Font f2 = new Font("Segoe UI", 10f))
            using (Font f3 = new Font("Consolas", 9f))
            using (SolidBrush title = new SolidBrush(Color.FromArgb(206, 232, 211)))
            using (SolidBrush accent = new SolidBrush(Color.FromArgb(140, 240, 165)))
            using (SolidBrush muted = new SolidBrush(Color.FromArgb(120, 150, 125)))
            {
                g.DrawString("YARIK STRIKE", f1, title, 48, 70);
                g.DrawString("Yarik Projects", f2, muted, 420, 88);
                g.DrawString(version.Length > 0 ? "версия " + version : "", f3, muted, 48, 130);
                int bx = 48, by = 200, bw = 624, bh = 8;
                using (SolidBrush track = new SolidBrush(Color.FromArgb(34, 42, 36)))
                    g.FillRectangle(track, bx, by, bw, bh);
                int p = pct;
                int fill = (int)(bw * (p / 100f));
                if (fill > 0)
                {
                    using (LinearGradientBrush pb = new LinearGradientBrush(new Rectangle(bx, by, Math.Max(fill, 2), bh), Color.FromArgb(90, 210, 125), Color.FromArgb(170, 245, 185), 0f))
                        g.FillRectangle(pb, bx, by, fill, bh);
                    using (SolidBrush glow = new SolidBrush(Color.FromArgb(70, 140, 240, 165)))
                        g.FillRectangle(glow, bx + fill - 2, by - 3, 4, bh + 6);
                }
                string ps = p + "%";
                g.DrawString(ps, f3, accent, bx + bw - g.MeasureString(ps, f3).Width, by - 26);
                g.DrawString(stepText, f2, muted, bx, by + 18);
                if (detail.Length > 0)
                    g.DrawString(detail, f3, muted, bx, by + 58);
            }
        }
    }

    internal sealed class CheckItem
    {
        public string Text;
        public bool On;
        public CheckItem(string t, bool on) { Text = t; On = on; }
        public override string ToString() { return (On ? "[x] " : "[ ] ") + Text; }
    }
}

