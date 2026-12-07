using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Yarik Strike Editor")]
[assembly: System.Reflection.AssemblyProduct("Yarik Strike")]
[assembly: System.Reflection.AssemblyCompany("Yarik Projects")]
[assembly: System.Reflection.AssemblyVersion("3.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("3.0.0.0")]

namespace YarikEditor
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--test")
            {
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "editor-selftest.txt"), "ok " + DateTime.Now.ToString("s"));
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new EditorForm(args));
        }
    }

    internal sealed class EditorForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(14, 17, 15);
        private static readonly Color Panel = Color.FromArgb(22, 27, 23);
        private static readonly Color Line = Color.FromArgb(48, 60, 50);
        private static readonly Color Fg = Color.FromArgb(206, 232, 211);
        private static readonly Color Accent = Color.FromArgb(140, 240, 165);
        private static readonly Color Muted = Color.FromArgb(120, 150, 125);

        private readonly string dataDir;
        private readonly string projectDir;

        private readonly ListBox mapList = new ListBox();
        private readonly ListBox modList = new ListBox();
        private readonly ListBox texList = new ListBox();
        private readonly TextBox logBox = new TextBox();
        private readonly NumericUpDown nX = new NumericUpDown();
        private readonly NumericUpDown nY = new NumericUpDown();
        private readonly NumericUpDown nZ = new NumericUpDown();
        private readonly NumericUpDown nW = new NumericUpDown();
        private readonly NumericUpDown nH = new NumericUpDown();
        private readonly NumericUpDown nD = new NumericUpDown();
        private readonly NumericUpDown nRot = new NumericUpDown();
        private readonly ComboBox cbColor = new ComboBox();
        private readonly TextBox mapName = new TextBox();
        private readonly TextBox modText = new TextBox();
        private readonly ListView blockView = new ListView();
        private readonly PictureBox texPreview = new PictureBox();

        private readonly List<double[]> blocks = new List<double[]>();
        private readonly List<string> blockColors = new List<string>();
        private readonly List<double> blockRot = new List<double>();

        public EditorForm(string[] args)
        {
            projectDir = AppDomain.CurrentDomain.BaseDirectory;
            var p = Path.Combine(projectDir, "YarikStrike");
            dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Godot", "app_userdata", "Yarik Strike");
            if (Directory.Exists(p)) projectDir = p;

            Text = "Yarik Strike Editor 3.0.0 — Yarik Projects";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1100, 720);
            Size = new Size(1180, 760);
            BackColor = Bg;
            ForeColor = Fg;
            Font = new Font("Consolas", 9.5f);
            BuildUi();
            RefreshAll();

            if (args.Length > 0 && args[0] == "--test")
            {
                Log("selftest: data=" + dataDir);
                Log("selftest: maps=" + Directory.GetFiles(SafeDir("maps")).Length);
                Log("selftest: mods=" + Directory.GetFiles(SafeDir("mods")).Length);
                Log("selftest: tex=" + Directory.GetFiles(SafeDir("textures")).Length);
            }
        }

        private string SafeDir(string kind)
        {
            var d = Path.Combine(dataDir, kind);
            Directory.CreateDirectory(d);
            return d;
        }

        private Label Hdr(string t, int x, int y)
        {
            var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true, ForeColor = Accent, Font = new Font("Consolas", 10f, FontStyle.Bold) };
            Controls.Add(l);
            return l;
        }

        private void BuildUi()
        {
            Hdr("YARIK STRIKE EDITOR 3.0.0", 16, 12);
            var hi = new Label { Text = "делай карты, моды и текстуры — сохраняй прямо в папку игры", Location = new Point(300, 14), AutoSize = true, ForeColor = Muted };
            Controls.Add(hi);

            var tabs = new TabControl { Location = new Point(16, 40), Size = new Size(760, 560), Font = new Font("Consolas", 9.5f) };
            Controls.Add(tabs);

            var pMap = new TabPage("Карты") { BackColor = Bg };
            var pMod = new TabPage("Моды и диалоги") { BackColor = Bg };
            var pTex = new TabPage("Текстуры") { BackColor = Bg };
            tabs.TabPages.Add(pMap);
            tabs.TabPages.Add(pMod);
            tabs.TabPages.Add(pTex);

            BuildMapTab(pMap);
            BuildModTab(pMod);
            BuildTexTab(pTex);

            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(16, 610);
            logBox.Size = new Size(760, 100);
            logBox.BackColor = Color.FromArgb(9, 12, 10);
            logBox.ForeColor = Color.FromArgb(160, 205, 170);
            logBox.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(logBox);

            var side = new Panel { Location = new Point(790, 40), Size = new Size(360, 670), BackColor = Panel };
            Controls.Add(side);

            var bGame = Btn("ЗАПУСТИТЬ ИГРУ", 10, 10, 340, 40, Color.FromArgb(30, 58, 34), Accent);
            bGame.Click += delegate { Launch(); };
            side.Controls.Add(bGame);

            side.Controls.Add(new Label { Text = "ПАПКИ", Location = new Point(10, 62), AutoSize = true, ForeColor = Accent });
            int y = 84;
            y = Row(side, "Открыть карты", y, delegate { Process.Start("explorer.exe", SafeDir("maps")); });
            y = Row(side, "Открыть моды", y, delegate { Process.Start("explorer.exe", SafeDir("mods")); });
            y = Row(side, "Открыть текстуры", y, delegate { Process.Start("explorer.exe", SafeDir("textures")); });
            y = Row(side, "Открыть папку игры", y, delegate { Process.Start("explorer.exe", dataDir); });

            y += 10;
            side.Controls.Add(new Label { Text = "ПЕРЕНОС", Location = new Point(10, y), AutoSize = true, ForeColor = Accent });
            y += 22;
            y = Row(side, "Импортировать карту (.txt)", y, delegate { ImportTo("maps", "*.txt"); });
            y = Row(side, "Импортировать мод (.txt)", y, delegate { ImportTo("mods", "*.txt"); });
            y = Row(side, "Импортировать текстуру", y, delegate { ImportTo("textures", "*.png;*.jpg;*.jpeg;*.webp"); });
            y = Row(side, "Экспорт всех папок…", y, delegate { ExportAll(); });

            var bHelp = Btn("ЧТО КУДА КЛАСТЬ", 10, y + 6, 340, 28, Color.FromArgb(26, 32, 28), Fg);
            bHelp.Click += delegate
            {
                Log("КАРТЫ: .txt в maps — игра грузит командой map_load <имя>");
                Log("МОДЫ: .txt в mods — набор команд игры, применяются при старте");
                Log("ТЕКСТУРЫ: .png в textures — по имени автоподхват для cube / barrel / turret и т.д.");
            };
            side.Controls.Add(bHelp);
        }

        private int Row(Control parent, string text, int y, EventHandler h)
        {
            var b = Btn(text, 10, y, 340, 26, Color.FromArgb(26, 32, 28), Fg);
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Click += h;
            parent.Controls.Add(b);
            return y + 30;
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

        private static void Style(Control c)
        {
            c.BackColor = Color.FromArgb(26, 32, 28);
            c.ForeColor = Fg;
        }

        private NumericUpDown Num(Control p, int x, int y, decimal v, decimal min, decimal max, decimal step)
        {
            var n = new NumericUpDown
            {
                Location = new Point(x, y), Width = 72, Minimum = min, Maximum = max,
                Value = v, Increment = step, DecimalPlaces = 2, BorderStyle = BorderStyle.FixedSingle
            };
            Style(n);
            p.Controls.Add(n);
            return n;
        }

        private void BuildMapTab(TabPage page)
        {
            page.Controls.Add(new Label { Text = "БЛОК: X / Y / Z", Location = new Point(8, 8), AutoSize = true, ForeColor = Muted });
            Style(nX); Style(nY); Style(nZ);
            nX.Value = 0; nY.Value = 0.5m; nZ.Value = 0;
            nX.Minimum = -200; nX.Maximum = 200; nX.Increment = 0.5m; nX.Location = new Point(8, 26); nX.Width = 70;
            nY.Minimum = -50; nY.Maximum = 100; nY.Increment = 0.5m; nY.Location = new Point(84, 26); nY.Width = 70;
            nZ.Minimum = -200; nZ.Maximum = 200; nZ.Increment = 0.5m; nZ.Location = new Point(160, 26); nZ.Width = 70;
            page.Controls.Add(nX); page.Controls.Add(nY); page.Controls.Add(nZ);

            page.Controls.Add(new Label { Text = "РАЗМЕР W / H / D", Location = new Point(8, 54), AutoSize = true, ForeColor = Muted });
            Style(nW); Style(nH); Style(nD);
            nW.Value = 2; nH.Value = 1; nD.Value = 2;
            nW.Minimum = 0.25m; nW.Maximum = 30; nW.Increment = 0.25m; nW.Location = new Point(8, 72); nW.Width = 70;
            nH.Minimum = 0.25m; nH.Maximum = 30; nH.Increment = 0.25m; nH.Location = new Point(84, 72); nH.Width = 70;
            nD.Minimum = 0.25m; nD.Maximum = 30; nD.Increment = 0.25m; nD.Location = new Point(160, 72); nD.Width = 70;
            page.Controls.Add(nW); page.Controls.Add(nH); page.Controls.Add(nD);

            page.Controls.Add(new Label { Text = "ЦВЕТ", Location = new Point(246, 26), AutoSize = true, ForeColor = Muted });
            cbColor.DropDownStyle = ComboBoxStyle.DropDownList;
            cbColor.Items.AddRange(new object[] { "a0a8b0", "6b8f5a", "8d5a3a", "c9b46a", "4a7ad0", "c04a4a", "e2e6e8", "2f3439" });
            cbColor.SelectedIndex = 0;
            cbColor.Location = new Point(246, 44);
            cbColor.Width = 110;
            cbColor.DrawMode = DrawMode.OwnerDrawFixed;
            cbColor.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                e.DrawBackground();
                if (e.Index < 0) return;
                var hex = (string)cbColor.Items[e.Index];
                var col = ColorTranslator.FromHtml("#" + hex);
                using (var b = new SolidBrush(col)) e.Graphics.FillRectangle(b, e.Bounds.X + 2, e.Bounds.Y + 2, 18, e.Bounds.Height - 4);
                using (var b = new SolidBrush(Fg)) e.Graphics.DrawString(hex, e.Font, b, e.Bounds.X + 26, e.Bounds.Y + 2);
            };
            page.Controls.Add(cbColor);

            page.Controls.Add(new Label { Text = "ПОВОРОТ°", Location = new Point(370, 26), AutoSize = true, ForeColor = Muted });
            Style(nRot);
            nRot.Minimum = -180; nRot.Maximum = 180; nRot.Increment = 15; nRot.Value = 0;
            nRot.Location = new Point(370, 44);
            nRot.Width = 70;
            page.Controls.Add(nRot);

            var bAdd = Btn("+ ДОБАВИТЬ БЛОК", 8, 106, 180, 32, Color.FromArgb(30, 58, 34), Accent);
            bAdd.Click += delegate { AddBlock(); };
            page.Controls.Add(bAdd);

            var bDup = Btn("КОПИЯ", 196, 106, 90, 32, Color.FromArgb(26, 32, 28), Fg);
            bDup.Click += delegate { DuplicateSelected(); };
            page.Controls.Add(bDup);

            var bDel = Btn("УДАЛИТЬ", 294, 106, 100, 32, Color.FromArgb(48, 26, 26), Color.FromArgb(255, 170, 150));
            bDel.Click += delegate { DeleteSelected(); };
            page.Controls.Add(bDel);

            var bApply = Btn("ПРИМЕНИТЬ", 402, 106, 120, 32, Color.FromArgb(26, 32, 28), Fg);
            bApply.Click += delegate { ApplySelected(); };
            page.Controls.Add(bApply);

            blockView.Location = new Point(8, 148);
            blockView.Size = new Size(730, 250);
            blockView.View = View.Details;
            blockView.FullRowSelect = true;
            blockView.GridLines = false;
            blockView.BackColor = Panel;
            blockView.ForeColor = Fg;
            blockView.BorderStyle = BorderStyle.FixedSingle;
            blockView.Columns.Add("#", 40);
            blockView.Columns.Add("X", 66);
            blockView.Columns.Add("Y", 66);
            blockView.Columns.Add("Z", 66);
            blockView.Columns.Add("W", 66);
            blockView.Columns.Add("H", 66);
            blockView.Columns.Add("D", 66);
            blockView.Columns.Add("цвет", 90);
            blockView.Columns.Add("поворот", 70);
            blockView.SelectedIndexChanged += delegate { SelectFromList(); };
            page.Controls.Add(blockView);

            mapName.Location = new Point(8, 410);
            mapName.Width = 220;
            mapName.Text = "mymap";
            Style(mapName);
            page.Controls.Add(mapName);

            var bSave = Btn("СОХРАНИТЬ КАРТУ", 236, 408, 170, 30, Color.FromArgb(30, 58, 34), Accent);
            bSave.Click += delegate { SaveMap(); };
            page.Controls.Add(bSave);

            var bLoad = Btn("ЗАГРУЗИТЬ", 414, 408, 110, 30, Color.FromArgb(26, 32, 28), Fg);
            bLoad.Click += delegate { LoadSelectedMap(); };
            page.Controls.Add(bLoad);

            var bNew = Btn("НОВАЯ", 532, 408, 90, 30, Color.FromArgb(26, 32, 28), Fg);
            bNew.Click += delegate { blocks.Clear(); blockColors.Clear(); blockRot.Clear(); RefreshBlocks(); Log("новая карта"); };
            page.Controls.Add(bNew);

            var bGrid = Btn("СЕТКА 1м", 8, 446, 110, 26, Color.FromArgb(26, 32, 28), Fg);
            bGrid.Click += delegate
            {
                nX.Increment = 1; nY.Increment = 1; nZ.Increment = 1;
                Log("привязка 1 м");
            };
            page.Controls.Add(bGrid);

            var bFine = Btn("СЕТКА 0.25м", 126, 446, 120, 26, Color.FromArgb(26, 32, 28), Fg);
            bFine.Click += delegate
            {
                nX.Increment = 0.25m; nY.Increment = 0.25m; nZ.Increment = 0.25m;
                Log("привязка 0.25 м");
            };
            page.Controls.Add(bFine);

            mapList.Location = new Point(8, 482);
            mapList.Size = new Size(730, 40);
            mapList.BackColor = Panel;
            mapList.ForeColor = Fg;
            mapList.BorderStyle = BorderStyle.FixedSingle;
            page.Controls.Add(mapList);

            page.Controls.Add(new Label { Text = "ФАЙЛЫ КАРТ (выбери и нажми ЗАГРУЗИТЬ)", Location = new Point(8, 464), AutoSize = true, ForeColor = Muted });
            mapList.BringToFront();
        }

        private void BuildModTab(TabPage page)
        {
            page.Controls.Add(new Label { Text = "МОД = файл .txt со строками-командами игры", Location = new Point(8, 8), AutoSize = true, ForeColor = Muted });

            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(8, 30), Width = 260 };
            cb.Items.AddRange(new object[]
            {
                "god", "noclip", "bhop 1", "sv_infinite_ammo 1", "fov 90", "sensitivity 1.2",
                "spawn headcrab", "spawn zombie", "spawn turret", "spawn turret_dead",
                "spawn barrel", "spawn explosive", "spawn cube", "spawn companion",
                "spawn health", "spawn ammo", "portals", "thirdperson 1", "gamemode dm",
                "sv_anticheat 0", "cl_showfps 1", "map dust"
            });
            cb.SelectedIndex = 0;
            Style(cb);
            page.Controls.Add(cb);

            var bAdd = Btn("+ ДОБАВИТЬ СТРОКУ", 276, 29, 170, 26, Color.FromArgb(30, 58, 34), Accent);
            bAdd.Click += delegate
            {
                if (cb.SelectedItem != null) modText.AppendText(cb.SelectedItem + Environment.NewLine);
            };
            page.Controls.Add(bAdd);

            modText.Multiline = true;
            modText.ScrollBars = ScrollBars.Vertical;
            modText.Location = new Point(8, 64);
            modText.Size = new Size(730, 220);
            modText.Font = new Font("Consolas", 10f);
            Style(modText);
            page.Controls.Add(modText);

            var mi = new TextBox { Location = new Point(8, 292), Width = 220, Text = "mymod", BorderStyle = BorderStyle.FixedSingle };
            Style(mi);
            page.Controls.Add(mi);

            var bSave = Btn("СОХРАНИТЬ МОД", 236, 290, 170, 28, Color.FromArgb(30, 58, 34), Accent);
            bSave.Click += delegate
            {
                var name = mi.Text.Trim();
                if (name.Length == 0) name = "mymod";
                var path = Path.Combine(SafeDir("mods"), name + ".txt");
                var sb = new StringBuilder();
                sb.AppendLine("# Yarik Strike mod " + name);
                sb.AppendLine("# команды применяются при запуске игры");
                foreach (var ln in modText.Lines)
                {
                    var t = ln.Trim();
                    if (t.Length > 0) sb.AppendLine(t);
                }
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                Log("мод сохранён: " + path);
                RefreshAll();
            };
            page.Controls.Add(bSave);

            var bLoad = Btn("ЗАГРУЗИТЬ", 414, 290, 110, 28, Color.FromArgb(26, 32, 28), Fg);
            bLoad.Click += delegate
            {
                if (modList.SelectedItem == null) return;
                var p = Path.Combine(SafeDir("mods"), modList.SelectedItem.ToString());
                modText.Text = File.ReadAllText(p);
                Log("загружен: " + p);
            };
            page.Controls.Add(bLoad);

            page.Controls.Add(new Label { Text = "ГОТОВЫЕ МОДЫ В ПАПКЕ", Location = new Point(8, 326), AutoSize = true, ForeColor = Muted });
            modList.Location = new Point(8, 344);
            modList.Size = new Size(730, 130);
            modList.BackColor = Panel;
            modList.ForeColor = Fg;
            modList.BorderStyle = BorderStyle.FixedSingle;
            modList.DoubleClick += delegate
            {
                if (modList.SelectedItem == null) return;
                var p = Path.Combine(SafeDir("mods"), modList.SelectedItem.ToString());
                modText.Text = File.ReadAllText(p);
            };
            page.Controls.Add(modList);

            page.Controls.Add(new Label { Text = "ДИАЛОГИ: файл mods/<имя>.dlg — строка = реплика, «>» = вариант ответа", Location = new Point(8, 482), AutoSize = true, ForeColor = Muted });
            var dlg = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Location = new Point(8, 502), Size = new Size(730, 50), Font = new Font("Consolas", 9f) };
            Style(dlg);
            dlg.Text = "ПРИВЕТ, СТАЛКЕР.\r\n> ��то ты?\r\n> Ладно, проехали.";
            page.Controls.Add(dlg);
        }

        private void BuildTexTab(TabPage page)
        {
            page.Controls.Add(new Label { Text = "СВОИ ТЕКСТУРЫ (папка textures)", Location = new Point(8, 8), AutoSize = true, ForeColor = Muted });
            texList.Location = new Point(8, 28);
            texList.Size = new Size(300, 380);
            texList.BackColor = Panel;
            texList.ForeColor = Fg;
            texList.BorderStyle = BorderStyle.FixedSingle;
            texList.SelectedIndexChanged += delegate { PreviewTex(); };
            page.Controls.Add(texList);

            texPreview.Location = new Point(320, 28);
            texPreview.Size = new Size(418, 380);
            texPreview.BackColor = Color.FromArgb(9, 12, 10);
            texPreview.SizeMode = PictureBoxSizeMode.Zoom;
            texPreview.BorderStyle = BorderStyle.FixedSingle;
            page.Controls.Add(texPreview);

            var bImport = Btn("ДОБАВИТЬ ТЕКСТУРУ", 8, 418, 200, 30, Color.FromArgb(30, 58, 34), Accent);
            bImport.Click += delegate { ImportTo("textures", "*.png;*.jpg;*.jpeg;*.webp"); };
            page.Controls.Add(bImport);

            var bName = Btn("ИМЯ ДЛЯ АВТОПОДХВАТА", 216, 418, 220, 30, Color.FromArgb(26, 32, 28), Fg);
            bName.Click += delegate
            {
                Log("автоподхват по имени файла:");
                Log("  cube.png        — куб / простая коробка");
                Log("  companion.png   — куб-компаньон");
                Log("  turret.png      — рабочая турель");
                Log("  turret_dead.png — сломанная турель");
                Log("  barrel.png      — бочка");
                Log("  explosive.png   — взрывная бочка");
                Log("  radio.png, health.png, ammo.png — остальное");
            };
            page.Controls.Add(bName);

            var bEdit = Btn("СДЕЛАТЬ 256×256", 8, 456, 200, 30, Color.FromArgb(26, 32, 28), Fg);
            bEdit.Click += delegate
            {
                if (texList.SelectedItem == null) return;
                var p = Path.Combine(SafeDir("textures"), texList.SelectedItem.ToString());
                try
                {
                    using (var src = Image.FromFile(p))
                    using (var bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(src, 0, 0, 256, 256);
                        var dst = Path.ChangeExtension(p, ".png");
                        bmp.Save(dst, ImageFormat.Png);
                        Log("пересжато в 256×256: " + dst);
                    }
                    RefreshAll();
                }
                catch (Exception ex) { Log("ОШИБКА: " + ex.Message); }
            };
            page.Controls.Add(bEdit);
        }

        private void PreviewTex()
        {
            texPreview.Image = null;
            if (texList.SelectedItem == null) return;
            try
            {
                var p = Path.Combine(SafeDir("textures"), texList.SelectedItem.ToString());
                using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read))
                using (var tmp = Image.FromStream(fs))
                    texPreview.Image = new Bitmap(tmp);
            }
            catch { }
        }

        private void AddBlock()
        {
            blocks.Add(new[] { (double)nX.Value, (double)nY.Value, (double)nZ.Value, (double)nW.Value, (double)nH.Value, (double)nD.Value });
            blockColors.Add(cbColor.SelectedItem == null ? "a0a8b0" : cbColor.SelectedItem.ToString());
            blockRot.Add((double)nRot.Value);
            RefreshBlocks();
            Log("блок добавлен: всего " + blocks.Count);
        }

        private int SelectedIndex()
        {
            return blockView.SelectedIndices.Count > 0 ? blockView.SelectedIndices[0] : -1;
        }

        private void SelectFromList()
        {
            var i = SelectedIndex();
            if (i < 0 || i >= blocks.Count) return;
            var b = blocks[i];
            nX.Value = (decimal)b[0]; nY.Value = (decimal)b[1]; nZ.Value = (decimal)b[2];
            nW.Value = (decimal)b[3]; nH.Value = (decimal)b[4]; nD.Value = (decimal)b[5];
            if (cbColor.Items.Contains(blockColors[i])) cbColor.SelectedItem = blockColors[i];
            nRot.Value = (decimal)Math.Max(-180, Math.Min(180, blockRot[i]));
        }

        private void ApplySelected()
        {
            var i = SelectedIndex();
            if (i < 0 || i >= blocks.Count) { Log("сначала выбери блок в списке"); return; }
            blocks[i] = new[] { (double)nX.Value, (double)nY.Value, (double)nZ.Value, (double)nW.Value, (double)nH.Value, (double)nD.Value };
            blockColors[i] = cbColor.SelectedItem == null ? "a0a8b0" : cbColor.SelectedItem.ToString();
            blockRot[i] = (double)nRot.Value;
            RefreshBlocks();
            Log("блок #" + (i + 1) + " изменён");
        }

        private void DuplicateSelected()
        {
            var i = SelectedIndex();
            if (i < 0 || i >= blocks.Count) { Log("сначала выбери блок"); return; }
            var b = (double[])blocks[i].Clone();
            b[0] += b[3] + 0.1;
            blocks.Add(b);
            blockColors.Add(blockColors[i]);
            blockRot.Add(blockRot[i]);
            RefreshBlocks();
            Log("копия блока #" + blocks.Count);
        }

        private void DeleteSelected()
        {
            var i = SelectedIndex();
            if (i < 0 || i >= blocks.Count) { Log("сначала выбери блок"); return; }
            blocks.RemoveAt(i);
            blockColors.RemoveAt(i);
            blockRot.RemoveAt(i);
            RefreshBlocks();
            Log("удалён, осталось " + blocks.Count);
        }

        private void RefreshBlocks()
        {
            blockView.Items.Clear();
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                var it = new ListViewItem((i + 1).ToString());
                it.SubItems.Add(b[0].ToString("0.##"));
                it.SubItems.Add(b[1].ToString("0.##"));
                it.SubItems.Add(b[2].ToString("0.##"));
                it.SubItems.Add(b[3].ToString("0.##"));
                it.SubItems.Add(b[4].ToString("0.##"));
                it.SubItems.Add(b[5].ToString("0.##"));
                it.SubItems.Add(blockColors[i]);
                it.SubItems.Add(blockRot[i].ToString("0"));
                blockView.Items.Add(it);
            }
        }

        private void SaveMap()
        {
            var name = mapName.Text.Trim();
            if (name.Length == 0) name = "mymap";
            var path = Path.Combine(SafeDir("maps"), name + ".txt");
            var sb = new StringBuilder();
            sb.AppendLine("# Yarik Strike map v2: x y z w h d hex rot_y");
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                sb.AppendLine(Inv(b[0]) + " " + Inv(b[1]) + " " + Inv(b[2]) + " " + Inv(b[3]) + " " + Inv(b[4]) + " " + Inv(b[5]) + " " + blockColors[i] + " " + Inv(blockRot[i]));
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            Log("карта сохранена: " + path + " (" + blocks.Count + " блоков)");
            RefreshAll();
        }

        private static string Inv(double v)
        {
            return v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        private void LoadSelectedMap()
        {
            if (mapList.SelectedItem == null) { Log("выбери файл карты"); return; }
            var p = Path.Combine(SafeDir("maps"), mapList.SelectedItem.ToString());
            blocks.Clear(); blockColors.Clear(); blockRot.Clear();
            foreach (var raw in File.ReadAllLines(p))
            {
                var ln = raw.Trim();
                if (ln.Length == 0 || ln.StartsWith("#")) continue;
                var s = ln.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (s.Length < 7) continue;
                double x, y, z, w, h, d;
                if (!double.TryParse(s[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) continue;
                if (!double.TryParse(s[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) continue;
                if (!double.TryParse(s[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out z)) continue;
                if (!double.TryParse(s[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out w)) continue;
                if (!double.TryParse(s[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h)) continue;
                if (!double.TryParse(s[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) continue;
                blocks.Add(new[] { x, y, z, w, h, d });
                blockColors.Add(s[6]);
                var rot = 0.0;
                if (s.Length >= 8) double.TryParse(s[7], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out rot);
                blockRot.Add(rot);
            }
            mapName.Text = Path.GetFileNameWithoutExtension(p);
            RefreshBlocks();
            Log("загружено: " + p + " (" + blocks.Count + " блоков)");
        }

        private void ImportTo(string kind, string filter)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "Файлы|" + filter + "|Все файлы|*.*";
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var dst = Path.Combine(SafeDir(kind), Path.GetFileName(dlg.FileName));
                File.Copy(dlg.FileName, dst, true);
                Log("импорт: " + dst);
                RefreshAll();
            }
        }

        private void ExportAll()
        {
            var sb = new StringBuilder();
            foreach (var kind in new[] { "maps", "mods", "textures" })
            {
                sb.AppendLine("[" + kind + "] " + SafeDir(kind));
                foreach (var f in Directory.GetFiles(SafeDir(kind)))
                    sb.AppendLine("  " + Path.GetFileName(f));
            }
            var outPath = Path.Combine(dataDir, "assets.txt");
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
            Log("список ассетов: " + outPath);
            Process.Start("notepad.exe", outPath);
        }

        private void RefreshAll()
        {
            Fill(mapList, "maps");
            Fill(modList, "mods");
            Fill(texList, "textures");
        }

        private void Fill(ListBox lb, string kind)
        {
            lb.Items.Clear();
            foreach (var f in Directory.GetFiles(SafeDir(kind)))
                lb.Items.Add(Path.GetFileName(f));
        }

        private void Launch()
        {
            var exe = Path.Combine(projectDir, "YarikStrike.exe");
            if (!File.Exists(exe)) { Log("не найден YarikStrike.exe рядом с редактором"); return; }
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = projectDir, UseShellExecute = true });
            Log("игра запущена");
        }

        private void Log(string s)
        {
            if (logBox.Lines.Length > 300) logBox.Clear();
            logBox.AppendText(s + Environment.NewLine);
        }
    }
}
