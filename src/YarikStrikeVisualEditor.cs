using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Yarik Strike Visual Editor")]
[assembly: System.Reflection.AssemblyProduct("Yarik Strike")]
[assembly: System.Reflection.AssemblyCompany("Yarik Projects")]
[assembly: System.Reflection.AssemblyVersion("3.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("3.1.0.0")]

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
            Application.Run(new EditorForm());
        }
    }

    internal struct Vec
    {
        public double X, Y, Z;
        public Vec(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static Vec operator +(Vec a, Vec b) { return new Vec(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec operator -(Vec a, Vec b) { return new Vec(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec operator *(Vec a, double k) { return new Vec(a.X * k, a.Y * k, a.Z * k); }
        public double Dot(Vec b) { return X * b.X + Y * b.Y + Z * b.Z; }
        public double Len() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public Vec Norm() { double l = Len(); return l < 1e-9 ? new Vec(0, 0, 0) : new Vec(X / l, Y / l, Z / l); }
        public static Vec Cross(Vec a, Vec b) { return new Vec(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
    }

    internal sealed class Block
    {
        public double X, Y, Z, W, H, D, Rot;
        public string Color = "a0a8b0";
        public Block Clone() { return (Block)MemberwiseClone(); }
    }


    internal sealed class Viewport : Panel
    {
        public EditorForm Ed;
        public Viewport()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            BackColor = Color.FromArgb(16, 20, 17);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Ed != null) Ed.RenderViewport(e.Graphics, ClientSize);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (Ed != null) Ed.ViewMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (Ed != null) Ed.ViewMouseUp(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Ed != null) Ed.ViewMouseMove(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (Ed != null) Ed.ViewWheel(e.Delta, e.Location);
        }
    }

    internal sealed class PaletteBox : Control
    {
        public string Selected = "a0a8b0";
        public event EventHandler Changed;

        public static readonly string[] Swatches = BuildSwatches();

        private static string[] BuildSwatches()
        {
            var list = new List<string>();
            string[] gray = { "ffffff", "f7f9fa", "f2f4f5", "e2e6e8", "d0d5d8", "bcc2c6", "a7aeb3", "929aa0", "7d858c", "687078", "545c64", "404850", "2f3439", "22272b", "16191c", "0b0d0f", "000000" };
            list.AddRange(gray);
            string[] light1 = { "fff0e0", "ffe3cc", "ffd4b8", "ffc4a3", "ffb28c", "ff9e73", "f78a5a", "e87344" };
            string[] light2 = { "fffbe0", "fdf2c0", "fbe79c", "f8dc78", "f5d058", "efc038", "e2ac20", "cc9610" };
            string[] light3 = { "f2ffe0", "e4fcc4", "d2f6a4", "bcec82", "a4de60", "88c840", "6aac28", "4f9018" };
            string[] light4 = { "e0fff4", "c4fae8", "a4f2d8", "84e8c4", "62d8ae", "40c496", "28a87c", "168c64" };
            string[] light5 = { "e0f8ff", "c4eefa", "a4e2f5", "82d4ee", "60c2e4", "40aad4", "2890bc", "1276a2" };
            string[] light6 = { "e8eeff", "cdd8fc", "b0c2f8", "92aaf2", "7490e8", "5676d8", "3e5cc2", "2844a8" };
            string[] light7 = { "f4e8ff", "e6d2fc", "d4b8f8", "c09cf2", "aa80e8", "9064d8", "7448c2", "5a32a8" };
            string[] light8 = { "ffe8f4", "fcd2e8", "f8b8da", "f29cca", "e87eb8", "d860a4", "c2448e", "a82c78" };
            string[] light9 = { "ffe8e8", "fcd0d0", "f8b4b4", "f29696", "e87676", "d85858", "c03e3e", "a62828" };
            list.AddRange(light1); list.AddRange(light2); list.AddRange(light3);
            list.AddRange(light4); list.AddRange(light5); list.AddRange(light6);
            list.AddRange(light7); list.AddRange(light8); list.AddRange(light9);
            string[] row1 = { "f2d5c4", "e8b89a", "d99a72", "c47c50", "a85c34", "8a421f", "6b3016", "4a200e" };
            string[] row2 = { "f5e2a8", "f0cf72", "e8b83c", "d9a012", "b8800a", "946605", "6e4a03", "4a3002" };
            string[] row3 = { "d9f0a8", "bce07a", "9ac84c", "7aab2a", "5c8a18", "446b10", "2f4c0a", "1f3305" };
            string[] row4 = { "b8f0d2", "82dfb4", "4ac48f", "24a471", "147a54", "0c5a3d", "084028", "042a1a" };
            string[] row5 = { "b0e8f0", "7ad4e8", "42b4d0", "2290b0", "146c88", "0c4e64", "083644", "04222c" };
            string[] row6 = { "c0d0f8", "93aae8", "6384d4", "4261b4", "2c4490", "1e3068", "142146", "0c1428" };
            string[] row7 = { "d8c0f0", "b795e0", "9469c8", "7448a8", "553080", "3c205c", "28133e", "170a24" };
            string[] row8 = { "f0c0e0", "e093c8", "c464a8", "a04488", "7c2f68", "5a1f4a", "3c1430", "240a1c" };
            string[] row9 = { "f0b8b8", "e08888", "c85a5a", "a83a3a", "862626", "661a1a", "461010", "2a0808" };
            list.AddRange(row1); list.AddRange(row2); list.AddRange(row3);
            list.AddRange(row4); list.AddRange(row5); list.AddRange(row6);
            list.AddRange(row7); list.AddRange(row8); list.AddRange(row9);
            string[] skin = { "ffe0c4", "f0c49a", "d9a274", "b87a4c", "8f5a32", "6b4020", "4a2a12" };
            string[] metal = { "f2f5f7", "d8dde0", "b0b8bc", "8a9296", "646c70", "424a4e", "2a3134" };
            string[] wood = { "e0c49a", "c49a6a", "a87848", "8a5c30", "6b4422", "4a2e16", "2e1c0c" };
            string[] neon = { "ff5cf0", "5cf0ff", "5cff8c", "f0ff5c", "ff9c5c", "9c5cff" };
            list.AddRange(skin); list.AddRange(metal); list.AddRange(wood); list.AddRange(neon);
            return list.ToArray();
        }

        private const int Cols = 8;
        private const int CellW = 40;
        private const int CellH = 20;
        private const int MaxRows = 13;

        public PaletteBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            RowsVisible = MaxRows;
            Size = new Size(Cols * CellW + 2, MaxRows * CellH + 2);
            Cursor = Cursors.Hand;
        }

        public int RowsVisible { get; set; }

        private int scrollRow = 0;

        private int TotalRows { get { return (Swatches.Length + Cols - 1) / Cols; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.FromArgb(18, 22, 19));
            int shown = Math.Min(TotalRows - scrollRow, RowsVisible);
            for (int i = 0; i < Swatches.Length; i++)
            {
                int c = i % Cols, r = i / Cols - scrollRow;
                if (r < 0) continue;
                if (r >= shown) break;
                int cx = c * CellW + 1;
                int cy = r * CellH + 1;
                Color col = ColorTranslator.FromHtml("#" + Swatches[i]);
                using (SolidBrush b = new SolidBrush(col)) g.FillRectangle(b, cx, cy, CellW - 2, CellH - 2);
                if (Swatches[i] == Selected)
                {
                    using (Pen p = new Pen(Color.FromArgb(140, 240, 165), 2f)) g.DrawRectangle(p, cx + 1, cy + 1, CellW - 4, CellH - 4);
                }
            }
            if (TotalRows > RowsVisible)
            {
                int barH = Math.Max(18, Height * RowsVisible / TotalRows);
                int barY = Height * scrollRow / TotalRows;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 110, 95))) g.FillRectangle(b, Width - 5, barY, 4, barH);
            }
            using (Pen p = new Pen(Color.FromArgb(48, 60, 50))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int c = (e.X - 1) / CellW;
            int r = (e.Y - 1) / CellH;
            if (c < 0 || c >= Cols || r < 0) return;
            int idx = (r + scrollRow) * Cols + c;
            if (idx < 0 || idx >= Swatches.Length) return;
            Selected = Swatches[idx];
            Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int maxScroll = Math.Max(0, TotalRows - RowsVisible);
            if (maxScroll <= 0) return;
            int next = scrollRow + (e.Delta > 0 ? -1 : 1);
            next = Math.Max(0, Math.Min(maxScroll, next));
            if (next == scrollRow) return;
            scrollRow = next;
            Invalidate();
        }
    }

    internal sealed class EditorForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(12, 15, 13);
        private static readonly Color PanelBg = Color.FromArgb(22, 27, 23);
        private static readonly Color LineCol = Color.FromArgb(48, 60, 50);
        private static readonly Color Fg = Color.FromArgb(206, 232, 211);
        private static readonly Color Accent = Color.FromArgb(140, 240, 165);
        private static readonly Color Muted = Color.FromArgb(120, 150, 125);

        private readonly string dataDir;
        private readonly string projectDir;

        private readonly Viewport view = new Viewport();
        private readonly TextBox logBox = new TextBox();
        private readonly ListBox mapList = new ListBox();
        private readonly TextBox mapName = new TextBox();
        private readonly ComboBox cbColor = new ComboBox();
        private readonly PaletteBox palette = new PaletteBox();
        private readonly NumericUpDown nX = new NumericUpDown();
        private readonly NumericUpDown nY = new NumericUpDown();
        private readonly NumericUpDown nZ = new NumericUpDown();
        private readonly NumericUpDown nW = new NumericUpDown();
        private readonly NumericUpDown nH = new NumericUpDown();
        private readonly NumericUpDown nD = new NumericUpDown();
        private readonly NumericUpDown nRot = new NumericUpDown();
        private readonly Label modeLabel = new Label();
        private Panel tools;
        private Panel side;
        private Panel sidePanel;
        private readonly List<ToolButton> toolButtons = new List<ToolButton>();

        private readonly List<Block> blocks = new List<Block>();
        private int selected = -1;
        private string mode = "place";
        private double yaw = 0.85, pitch = 0.45, dist = 26;
        private Vec target = new Vec(0, 0, 0);
        private double level = 0;
        private double snap = 0.5;
        private Vec spawn = new Vec(0, 0, 30);
        private bool hasSpawn = false;
        private bool pickingSpawn = false;
        private bool orbiting, panning, moving, resizing;
        private bool flyMode = false;
        private readonly HashSet<Keys> heldKeys = new HashSet<Keys>();
        private readonly System.Windows.Forms.Timer flyTimer = new System.Windows.Forms.Timer();
        private DateTime flyLast = DateTime.Now;
        private bool gizmoDrag;
        private int gizmoAxis = -1;
        private Point gizmoStart;
        private double gX0, gY0, gZ0;
        private double gRot0, gRotVal;
        private double gAnchorX, gAnchorY, gAnchorZ;
        private Point lastMouse;
        private Point resizeStart;
        private double rW, rH, rD, rX, rZ, rY;
        private double rzRot, rzCS, rzSN;
        private int rzCorner = -1;
        private bool rzNegW, rzNegD;
        private bool rzHasPrev;
        private double rzPrevDragX, rzPrevDragY;
        private readonly List<List<Block>> undoStack = new List<List<Block>>();
        private readonly List<List<Block>> redoStack = new List<List<Block>>();
        private readonly List<int> undoSelected = new List<int>();
        private readonly List<int> redoSelected = new List<int>();

        public EditorForm()
        {
            projectDir = AppDomain.CurrentDomain.BaseDirectory;
            var proj = Path.Combine(projectDir, "YarikStrike");
            if (Directory.Exists(proj)) projectDir = proj;
            dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Godot", "app_userdata", "Yarik Strike");

            Text = "Yarik Strike Visual Editor 3.1 — Yarik Projects";
            StartPosition = FormStartPosition.CenterScreen;
            var wa = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(1280, wa.Width - 24), Math.Min(820, wa.Height - 24));
            MinimumSize = new Size(1000, 620);
            BackColor = Bg;
            ForeColor = Fg;
            Font = new Font("Consolas", 9.5f);
            KeyPreview = true;
            BuildUi();
            RefreshMaps();
            Log("3D-редактор: ЛКМ ставит блок · СКМ — орбита · Shift+СКМ/ПКМ — панорама · колесо — зум к курсору · F — полёт (WASD/QE)");
        }

        private string SafeDir(string kind)
        {
            var d = Path.Combine(dataDir, kind);
            Directory.CreateDirectory(d);
            return d;
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = PanelBg };
            Controls.Add(top);
            top.Controls.Add(new Label { Text = "YARIK STRIKE VISUAL EDITOR", Location = new Point(12, 10), AutoSize = true, ForeColor = Accent, Font = new Font("Consolas", 11f, FontStyle.Bold) });
            var hint = new Label { Text = "ЛКМ — поставить · СКМ — орбита · Shift+СКМ / ПКМ — панорама · колесо — зум к курсору · F — полёт (WASD/QE) · G — двигать · R — поворот · Del — удалить", Location = new Point(300, 12), AutoSize = true, ForeColor = Muted };
            top.Controls.Add(hint);

            view.Ed = this;
            view.Dock = DockStyle.Fill;
            view.BackColor = Color.FromArgb(16, 20, 17);

            tools = new Panel { Dock = DockStyle.Right, Width = 52, BackColor = PanelBg };
            tools.Paint += StripPaint;
            BuildToolStrip();

            side = new Panel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = PanelBg };
            sidePanel = new Panel { Dock = DockStyle.Right, Width = 396, BackColor = PanelBg, AutoScroll = true };
            sidePanel.Controls.Add(side);
            sidePanel.Paint += StripPaint;

            Controls.Add(view);
            Controls.Add(sidePanel);
            Controls.Add(tools);

            view.BringToFront();
            tools.BringToFront();
            view.BringToFront();

            int y = 10;
            side.Controls.Add(new Label { Text = "БЛОК", Location = new Point(10, y), AutoSize = true, ForeColor = Accent });
            y += 22;

            side.Controls.Add(new Label { Text = "X", Location = new Point(10, y + 3), AutoSize = true, ForeColor = Fg });
            styleNum(nX, 34, y, 0, -25000, 25000, 0.5m); side.Controls.Add(nX);
            side.Controls.Add(new Label { Text = "Y", Location = new Point(112, y + 3), AutoSize = true, ForeColor = Fg });
            styleNum(nY, 136, y, 0.5m, -2000, 2000, 0.5m); side.Controls.Add(nY);
            side.Controls.Add(new Label { Text = "Z", Location = new Point(214, y + 3), AutoSize = true, ForeColor = Fg });
            styleNum(nZ, 238, y, 0, -25000, 25000, 0.5m); side.Controls.Add(nZ);
            y += 30;

            side.Controls.Add(new Label { Text = "W", Location = new Point(10, y + 3), AutoSize = true, ForeColor = Fg });
            styleNum(nW, 34, y, 2, 0.25m, 8000, 0.25m); side.Controls.Add(nW);
            side.Controls.Add(new Label { Text = "H", Location = new Point(112, y + 3), AutoSize = true, ForeColor = Fg });
            styleNum(nH, 136, y, 1, 0.25m, 8000, 0.25m); side.Controls.Add(nH);
            side.Controls.Add(new Label { Text = "D", Location = new Point(214, y + 3), AutoSize = true, ForeColor = Fg });
            styleNum(nD, 238, y, 2, 0.25m, 8000, 0.25m); side.Controls.Add(nD);
            y += 30;

            side.Controls.Add(new Label { Text = "поворот°", Location = new Point(10, y), AutoSize = true, ForeColor = Muted });
            styleNum(nRot, 90, y - 3, 0, -180, 180, 15); side.Controls.Add(nRot);
            y += 30;

            cbColor.DropDownStyle = ComboBoxStyle.DropDownList;
            cbColor.Items.AddRange(new object[] { "a0a8b0", "6b8f5a", "8d5a3a", "c9b46a", "4a7ad0", "c04a4a", "e2e6e8", "2f3439", "7a4a2a", "a8382a" });
            cbColor.SelectedIndex = 0;
            palette.Location = new Point(10, y);
            palette.RowsVisible = 7;
            palette.Height = 7 * 20 + 2;
            palette.Width = 336;
            palette.Selected = cbColor.SelectedItem == null ? "a0a8b0" : cbColor.SelectedItem.ToString();
            palette.Changed += delegate
            {
                cbColor.SelectedItem = palette.Selected;
                if (selected >= 0 && selected < blocks.Count)
                {
                    blocks[selected].Color = palette.Selected;
                    view.Invalidate();
                    Log("цвет блока #" + (selected + 1) + " → " + palette.Selected);
                }
            };
            side.Controls.Add(palette);
            y += palette.Height + 8;

            side.Controls.Add(btn("ПРИМЕНИТЬ К ВЫБРАННОМУ", 10, y, 336, 28, Color.FromArgb(30, 58, 34), Accent, delegate { ApplyToSelected(); }));
            y += 34;
            side.Controls.Add(btn("ДОБАВИТЬ БЛОК (по центру вида)", 10, y, 336, 26, Color.FromArgb(26, 32, 28), Fg, delegate { AddAtViewCenter(); }));
            y += 30;
            side.Controls.Add(btn("КОПИЯ ВЫБРАННОГО", 10, y, 162, 26, Color.FromArgb(26, 32, 28), Fg, delegate { DuplicateSelected(); }));
            side.Controls.Add(btn("УДАЛИТЬ", 180, y, 166, 26, Color.FromArgb(48, 26, 26), Color.FromArgb(255, 170, 150), delegate { DeleteSelected(); }));
            y += 32;

            modeLabel.Location = new Point(10, y);
            modeLabel.AutoSize = false;
            modeLabel.Size = new Size(336, 20);
            modeLabel.AutoEllipsis = true;
            modeLabel.ForeColor = Color.FromArgb(255, 210, 120);
            side.Controls.Add(modeLabel);
            updateModeLabel();
            y += 24;

            side.Controls.Add(new Label { Text = "СЕТКА", Location = new Point(10, y), AutoSize = true, ForeColor = Accent });
            y += 22;
            side.Controls.Add(btn("0.25 м", 10, y, 106, 24, Color.FromArgb(26, 32, 28), Fg, delegate { snap = 0.25; Log("сетка 0.25 м"); }));
            side.Controls.Add(btn("0.5 м", 120, y, 106, 24, Color.FromArgb(26, 32, 28), Fg, delegate { snap = 0.5; Log("сетка 0.5 м"); }));
            side.Controls.Add(btn("1 м", 230, y, 116, 24, Color.FromArgb(26, 32, 28), Fg, delegate { snap = 1.0; Log("сетка 1 м"); }));
            y += 32;

            side.Controls.Add(new Label { Text = "КАРТА", Location = new Point(10, y), AutoSize = true, ForeColor = Accent });
            y += 22;
            mapName.Text = "mymap";
            mapName.Location = new Point(10, y);
            mapName.Width = 200;
            mapName.BackColor = Color.FromArgb(26, 32, 28);
            mapName.ForeColor = Fg;
            mapName.BorderStyle = BorderStyle.FixedSingle;
            side.Controls.Add(mapName);
            side.Controls.Add(btn("СОХРАНИТЬ", 220, y - 1, 126, 24, Color.FromArgb(30, 58, 34), Accent, delegate { SaveMap(); }));
            y += 30;

            mapList.Location = new Point(10, y);
            mapList.Size = new Size(336, 72);
            mapList.BackColor = Color.FromArgb(26, 32, 28);
            mapList.ForeColor = Fg;
            mapList.BorderStyle = BorderStyle.FixedSingle;
            side.Controls.Add(mapList);
            y += 84;

            side.Controls.Add(btn("ЗАГРУЗИТЬ ВЫБРАННУЮ", 10, y, 204, 24, Color.FromArgb(26, 32, 28), Fg, delegate { LoadSelectedMap(); }));
            side.Controls.Add(btn("НОВАЯ", 220, y, 126, 24, Color.FromArgb(26, 32, 28), Fg, delegate { PushUndo(); blocks.Clear(); selected = -1; view.Invalidate(); Log("новая карта"); }));
            y += 32;

            side.Controls.Add(btn("ОРИГИНАЛЬНЫЕ КАРТЫ", 10, y, 336, 26, Color.FromArgb(26, 44, 30), Color.FromArgb(200, 240, 190), delegate { OpenStockMaps(); }));
            y += 32;

            side.Controls.Add(btn("ИМПОРТ ИЗ BLENDER (.obj)", 10, y, 336, 26, Color.FromArgb(28, 38, 52), Color.FromArgb(190, 220, 255), delegate { ImportFromBlender(); }));
            y += 32;

            side.Controls.Add(btn("ОТКРЫТЬ ПАПКУ КАРТ", 10, y, 204, 24, Color.FromArgb(26, 32, 28), Fg, delegate { Process.Start("explorer.exe", SafeDir("maps")); }));
            side.Controls.Add(btn("ЗАПУСТИТЬ ИГРУ", 220, y, 126, 24, Color.FromArgb(30, 58, 34), Accent, delegate { LaunchGame(); }));
            y += 30;

            side.Controls.Add(btn("РЕДАКТОР МОДОВ", 10, y, 336, 30, Color.FromArgb(30, 58, 34), Accent, delegate { OpenModEditor(); }));
            y += 38;

            side.Controls.Add(new Label { Text = "КОНСОЛЬ (свои команды)", Location = new Point(10, y), AutoSize = true, ForeColor = Accent });
            y += 22;
            side.Controls.Add(btn("РЕДАКТОР КОНСОЛИ", 10, y, 336, 30, Color.FromArgb(30, 58, 34), Accent, delegate { OpenCmdEditor(); }));
            y += 38;

            side.Size = new Size(356, y);
            side.Resize += delegate { LayoutPanels(); };

            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(10, 656);
            logBox.Size = new Size(1248, 96);
            logBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.FromArgb(9, 12, 10);
            logBox.ForeColor = Color.FromArgb(160, 205, 170);
            logBox.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(logBox);

            KeyDown += delegate(object sender, KeyEventArgs e) { OnKey(e.KeyCode); };
            KeyUp += delegate(object sender, KeyEventArgs e) { heldKeys.Remove(e.KeyCode); };
            flyTimer.Interval = 16;
            flyTimer.Tick += delegate { FlyTick(); };
            flyTimer.Start();
            Resize += delegate { LayoutPanels(); };
            Shown += delegate { LayoutPanels(); AutoLoadLatestMap(); };
        }

        private void AutoLoadLatestMap()
        {
            try
            {
                string dir = SafeDir("maps");
                FileInfo best = null;
                foreach (string f in Directory.GetFiles(dir, "*.txt"))
                {
                    FileInfo fi = new FileInfo(f);
                    if (best == null || fi.LastWriteTime > best.LastWriteTime) best = fi;
                }
                if (best == null) return;
                mapList.SelectedItem = best.Name;
                LoadSelectedMap();
            }
            catch (Exception ex)
            {
                Log("не удалось открыть карту: " + ex.Message);
            }
        }

        private void LayoutPanels()
        {
            if (view == null || sidePanel == null || logBox == null) return;
            int w = sidePanel.Width > 0 ? sidePanel.Width : 376;
            int cw = ClientSize.Width, ch = ClientSize.Height;
            if (cw < 200 || ch < 150) return;
            view.Left = 0;
            view.Top = 40;
            view.Width = Math.Max(120, cw - w - 52);
            view.Height = Math.Max(120, ch - 40 - 108);
            logBox.Left = 10;
            logBox.Width = Math.Max(120, view.Width - 20);
            logBox.Top = Math.Max(40, ch - 108);
            logBox.Height = Math.Max(40, ch - logBox.Top - 12);
            logBox.BringToFront();
        }

        private void BuildToolStrip()
        {
            string[] keys = { "P", "S", "M", "Z", "E", "X", "K", "C" };
            string[] tips = { "P — поставить блок", "S — выбрать", "M — двигать", "Z — размер", "E — точка спавна", "X — удалить", "K — копия", "C — цвет" };
            var tip = new ToolTip();
            tip.BackColor = Color.FromArgb(24, 30, 26);
            tip.ForeColor = Fg;
            for (int i = 0; i < keys.Length; i++)
            {
                int idx = i;
                var b = new ToolButton();
                b.Icon = i;
                b.Size = new Size(44, 40);
                b.Location = new Point(4, 8 + i * 44);
                b.BackColor = Color.FromArgb(24, 30, 26);
                b.Click += delegate { ToolClick(idx); };
                tip.SetToolTip(b, tips[i]);
                tools.Controls.Add(b);
                toolButtons.Add(b);
            }
            UpdateToolHighlight();
        }

        private class ToolButton : Control
        {
            public int Icon = 0;
            public bool Active = false;

            public ToolButton()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Cursor = Cursors.Hand;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color bg = Active ? Color.FromArgb(46, 78, 56) : Color.FromArgb(24, 30, 26);
                using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, 0, 0, Width, Height);
                using (Pen p = new Pen(Active ? Accent : LineCol, 1f)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
                Color ic = Active ? Accent : Color.FromArgb(178, 196, 184);
                using (Pen p = new Pen(ic, 1.8f)) PaintIcon(g, Icon, p, ic);
            }

            private static void PaintIcon(Graphics g, int kind, Pen p, Color c)
            {
                int cx = 22, cy = 20;
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                switch (kind)
                {
                    case 0:
                        g.DrawRectangle(p, cx - 9, cy - 8, 14, 14);
                        g.DrawLine(p, cx - 9, cy - 8, cx - 3, cy - 14);
                        g.DrawLine(p, cx + 5, cy - 8, cx + 11, cy - 14);
                        g.DrawLine(p, cx - 3, cy - 14, cx + 11, cy - 14);
                        break;
                    case 1:
                        {
                            Point[] arrow = { new Point(cx - 4, cy - 10), new Point(cx + 8, cy + 1), new Point(cx + 1, cy + 3), new Point(cx + 4, cy + 11), new Point(cx - 1, cy + 12), new Point(cx - 4, cy + 4), new Point(cx - 10, cy + 8) };
                            g.DrawPolygon(p, arrow);
                        }
                        break;
                    case 2:
                        g.DrawLine(p, cx - 10, cy, cx + 10, cy);
                        g.DrawLine(p, cx - 10, cy, cx - 5, cy - 5);
                        g.DrawLine(p, cx - 10, cy, cx - 5, cy + 5);
                        g.DrawLine(p, cx + 10, cy, cx + 5, cy - 5);
                        g.DrawLine(p, cx + 10, cy, cx + 5, cy + 5);
                        g.DrawLine(p, cx, cy - 10, cx, cy + 10);
                        break;
                    case 3:
                        g.DrawRectangle(p, cx - 10, cy - 8, 16, 16);
                        using (SolidBrush sb = new SolidBrush(c)) g.FillRectangle(sb, cx + 6, cy + 4, 5, 5);
                        break;
                    case 4:
                        {
                            using (SolidBrush sb = new SolidBrush(Color.FromArgb(40, c))) g.FillEllipse(sb, cx - 3, cy - 12, 6, 6);
                            g.DrawEllipse(p, cx - 3, cy - 12, 6, 6);
                            g.DrawLine(p, cx, cy - 6, cx, cy + 2);
                            g.DrawLine(p, cx - 4, cy + 2, cx, cy + 11);
                            g.DrawLine(p, cx + 4, cy + 2, cx, cy + 11);
                            g.DrawLine(p, cx - 4, cy + 2, cx + 4, cy + 2);
                        }
                        break;
                    case 5:
                        g.DrawLine(p, cx - 7, cy - 7, cx + 7, cy + 7);
                        g.DrawLine(p, cx + 7, cy - 7, cx - 7, cy + 7);
                        g.DrawEllipse(p, cx - 10, cy - 10, 20, 20);
                        break;
                    case 6:
                        g.DrawRectangle(p, cx - 11, cy - 9, 12, 12);
                        g.DrawRectangle(p, cx - 1, cy - 1, 12, 12);
                        break;
                    case 7:
                        {
                            using (SolidBrush sb = new SolidBrush(ColorTranslator.FromHtml("#c04a4a"))) g.FillEllipse(sb, cx - 10, cy - 6, 10, 10);
                            using (SolidBrush sb = new SolidBrush(ColorTranslator.FromHtml("#4a7ad0"))) g.FillEllipse(sb, cx - 2, cy - 10, 10, 10);
                            using (SolidBrush sb = new SolidBrush(ColorTranslator.FromHtml("#c9b46a"))) g.FillEllipse(sb, cx - 1, cy + 0, 9, 9);
                        }
                        break;
                }
            }
        }

        private void ToolClick(int i)
        {
            switch (i)
            {
                case 0: SetMode("place"); break;
                case 1: SetMode("select"); break;
                case 2: SetMode("move"); break;
                case 3: SetMode("resize"); break;
                case 4: pickingSpawn = true; updateModeLabel(); Log("тыкни лкм по полу — это точка спавна"); break;
                case 5: DeleteSelected(); break;
                case 6: DuplicateSelected(); break;
                case 7: view.Invalidate(); Log("цвет: " + (cbColor.SelectedItem != null ? cbColor.SelectedItem.ToString() : "нет")); break;
            }
            UpdateToolHighlight();
        }

        private void SetMode(string m)
        {
            mode = m;
            updateModeLabel();
            Log("режим: " + m);
        }

        private string clip = "";

        private void EditSelected(string m)
        {
            mode = m;
            updateModeLabel();
            if (selected < 0 || selected >= blocks.Count)
            {
                Log("режим " + m + " — тыкни по блоку, он сам начнёт двигаться");
                return;
            }
            Log("режим " + m + " — блок #" + (selected + 1) + " уже выбран, тяни мышью");
        }

        private void CopySelected()
        {
            if (selected < 0 || selected >= blocks.Count) { Log("сначала выбери блок"); return; }
            Block b = blocks[selected];
            clip = inv(b.X) + " " + inv(b.Y) + " " + inv(b.Z) + " " + inv(b.W) + " " + inv(b.H) + " " + inv(b.D) + " " + b.Color + " " + inv(b.Rot);
            Log("блок #" + (selected + 1) + " скопирован — Ctrl+V вставит");
        }

        private void PasteBlock()
        {
            if (clip.Length == 0) { Log("буфер пуст — Ctrl+C копирует выбранный блок"); return; }
            string[] p = clip.Split(' ');
            if (p.Length < 7) { Log("буфер испорчен"); return; }
            PushUndo();
            Block b = new Block();
            b.X = double.Parse(p[0], CultureInfo.InvariantCulture) + snap;
            b.Y = double.Parse(p[1], CultureInfo.InvariantCulture);
            b.Z = double.Parse(p[2], CultureInfo.InvariantCulture) + snap;
            b.W = double.Parse(p[3], CultureInfo.InvariantCulture);
            b.H = double.Parse(p[4], CultureInfo.InvariantCulture);
            b.D = double.Parse(p[5], CultureInfo.InvariantCulture);
            b.Color = p[6];
            b.Rot = p.Length >= 8 ? double.Parse(p[7], CultureInfo.InvariantCulture) : 0;
            blocks.Add(b);
            selected = blocks.Count - 1;
            nX.Value = (decimal)b.X; nY.Value = (decimal)b.Y; nZ.Value = (decimal)b.Z;
            nW.Value = (decimal)b.W; nH.Value = (decimal)b.H; nD.Value = (decimal)b.D;
            palette.Selected = b.Color;
            palette.Invalidate();
            view.Invalidate();
            Log("вставлен блок #" + blocks.Count);
        }


        private void UpdateToolHighlight()
        {
            for (int i = 0; i < toolButtons.Count; i++)
            {
                bool on = (i == 0 && mode == "place") || (i == 1 && mode == "select") || (i == 2 && mode == "move") || (i == 3 && mode == "resize") || (i == 4 && pickingSpawn);
                toolButtons[i].Active = on;
                toolButtons[i].Invalidate();
            }
        }

        private void StripPaint(object sender, PaintEventArgs e)
        {
            var ctl = (Panel)sender;
            using (Pen p = new Pen(Color.FromArgb(206, 232, 211), 3f))
            {
                if (ctl == tools)
                {
                    e.Graphics.DrawLine(p, 0, 0, 0, ctl.Height);
                }
                else
                {
                    e.Graphics.DrawRectangle(p, 1, 1, ctl.Width - 3, ctl.Height - 3);
                }
            }
        }

        private void updateModeLabel()
        {
            string t = mode == "place" ? "режим: СТАВИТЬ" : (mode == "select" ? "режим: ВЫБИРАТЬ" : (mode == "resize" ? "режим: РАЗМЕР" : "режим: ДВИГАТЬ"));
            modeLabel.Text = t + "  (Tab — переключить, G — двигать, P — точка спавна)" + (hasSpawn ? "  ·  спавн " + inv(spawn.X) + "," + inv(spawn.Z) : "");
        }

        private static Button btn(string text, int x, int y, int w, int hh, Color bg, Color fg, EventHandler handler)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(w, hh),
                BackColor = bg, ForeColor = fg, FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = LineCol }
            };
            b.Click += handler;
            return b;
        }

        private static void styleNum(NumericUpDown n, int x, int y, decimal v, decimal min, decimal max, decimal step)
        {
            n.Location = new Point(x, y);
            n.Width = 68;
            n.Minimum = min;
            n.Maximum = max;
            n.Value = v;
            n.Increment = step;
            n.DecimalPlaces = 2;
            n.BackColor = Color.FromArgb(26, 32, 28);
            n.ForeColor = Fg;
            n.BorderStyle = BorderStyle.FixedSingle;
        }

        // ---------- camera ----------
        private Vec Eye()
        {
            return target + new Vec(
                dist * Math.Cos(pitch) * Math.Sin(yaw),
                dist * Math.Sin(pitch),
                dist * Math.Cos(pitch) * Math.Cos(yaw));
        }

        private void Basis(out Vec fwd, out Vec right, out Vec up)
        {
            fwd = (target - Eye()).Norm();
            right = Vec.Cross(fwd, new Vec(0, 1, 0)).Norm();
            if (right.Len() < 1e-6) right = new Vec(1, 0, 0);
            up = Vec.Cross(right, fwd).Norm();
        }

        private bool ClipProject(Vec[] quad, Size sz, out PointF[] pts, out double depth)
        {
            pts = null;
            depth = 0;

            Vec eye = Eye();
            Vec fwd, right, up;
            Basis(out fwd, out right, out up);
            double f = sz.Height / (2.0 * Math.Tan(50.0 * Math.PI / 360.0));
            const double NEAR = 0.06;

            var poly = new List<double[]>(quad.Length + 2);
            for (int i = 0; i < quad.Length; i++)
            {
                Vec d = quad[i] - eye;
                poly.Add(new double[] { d.Dot(right), d.Dot(up), d.Dot(fwd) });
            }

            var clip = new List<double[]>(quad.Length + 3);
            for (int i = 0; i < poly.Count; i++)
            {
                double[] a = poly[i];
                double[] b = poly[(i + 1) % poly.Count];
                bool ain = a[2] >= NEAR;
                bool bin = b[2] >= NEAR;
                if (ain) clip.Add(a);
                if (ain != bin)
                {
                    double t = (NEAR - a[2]) / (b[2] - a[2]);
                    clip.Add(new double[]
                    {
                        a[0] + (b[0] - a[0]) * t,
                        a[1] + (b[1] - a[1]) * t,
                        NEAR
                    });
                }
            }

            if (clip.Count < 3) return false;

            pts = new PointF[clip.Count];
            double sum = 0;
            for (int i = 0; i < clip.Count; i++)
            {
                double z = clip[i][2];
                pts[i] = new PointF(
                    (float)(sz.Width * 0.5 + f * clip[i][0] / z),
                    (float)(sz.Height * 0.5 - f * clip[i][1] / z));
                sum += z;
            }
            depth = sum / clip.Count;
            return true;
        }

        private bool Project(Vec p, Size sz, out PointF sp, out double z)
        {
            Vec eye = Eye();
            Vec fwd, right, up;
            Basis(out fwd, out right, out up);
            Vec v = p - eye;
            z = v.Dot(fwd);
            double f = sz.Height / (2.0 * Math.Tan(50.0 * Math.PI / 360.0));
            if (z < 0.08)
            {
                sp = new PointF(0, 0);
                return false;
            }
            sp = new PointF(
                (float)(sz.Width * 0.5 + f * v.Dot(right) / z),
                (float)(sz.Height * 0.5 - f * v.Dot(up) / z));
            return true;
        }

        private Vec Ray(Point m, Size sz)
        {
            Vec eye = Eye();
            Vec fwd, right, up;
            Basis(out fwd, out right, out up);
            double f = sz.Height / (2.0 * Math.Tan(50.0 * Math.PI / 360.0));
            double nx = (m.X - sz.Width * 0.5) / f;
            double ny = -(m.Y - sz.Height * 0.5) / f;
            return (right * nx + up * ny + fwd).Norm();
        }

        private static double SnapValue(double v, double s)
        {
            return s <= 0.001 ? v : Math.Round(v / s) * s;
        }

        // ---------- rendering ----------
        public void RenderViewport(Graphics g, Size sz)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(2, sz.Width), Math.Max(2, sz.Height)),
                Color.FromArgb(19, 24, 20), Color.FromArgb(9, 12, 10), 90f))
                g.FillRectangle(bg, 0, 0, sz.Width, sz.Height);

            DrawGrid(g, sz);

            var faces = new List<Face>();
            for (int i = 0; i < blocks.Count; i++)
                AddBlockFaces(faces, blocks[i], i == selected, sz);

            faces.Sort(delegate(Face a, Face b) { return b.Depth.CompareTo(a.Depth); });
            foreach (Face f in faces) DrawFace(g, f);

            if (selected >= 0 && selected < blocks.Count) DrawSelectionOutline(g, sz);

            PointF sp;
            double zz;
            if (Project(new Vec(0, 0, 0), sz, out sp, out zz))
            {
                using (Pen p = new Pen(Color.FromArgb(255, 90, 90))) g.DrawLine(p, sp.X - 8, sp.Y, sp.X + 8, sp.Y);
                using (Pen p = new Pen(Color.FromArgb(90, 160, 255))) g.DrawLine(p, sp.X, sp.Y - 8, sp.X, sp.Y + 8);
            }

            if (selected >= 0 && selected < blocks.Count) DrawGizmo(g, sz);

            using (SolidBrush b = new SolidBrush(Color.FromArgb(220, 240, 225)))
            using (Font fnt = new Font("Consolas", 9f))
            {
                g.DrawString("блоков: " + blocks.Count + "   масштаб: " + dist.ToString("0") + " м", fnt, b, 10, 8);
                if (selected >= 0 && selected < blocks.Count)
                {
                    Block s = blocks[selected];
                    g.DrawString("выбран #" + (selected + 1) + "  x=" + s.X.ToString("0.##") + "  y=" + s.Y.ToString("0.##") + "  z=" + s.Z.ToString("0.##"), fnt, b, 10, 24);
                }
            }
        }

        private const int GizmoNone = -1, GizmoX = 0, GizmoY = 1, GizmoZ = 2, GizmoRot = 3;
        private const int GizmoCorner0 = 10, GizmoCorner1 = 11, GizmoCorner2 = 12, GizmoCorner3 = 13, GizmoTopH = 14;
        private const float RotRingR = 46f;
        private int gizmoHover = GizmoNone;
        private int gizmoCorner = -1;
        private double gW0, gH0, gD0;

        private PointF GizmoCenter(Size sz)
        {
            if (selected < 0 || selected >= blocks.Count) return new PointF(-999, -999);
            Block b = blocks[selected];
            PointF sp;
            double z;
            if (!Project(new Vec(b.X, b.Y + b.H * 0.5, b.Z), sz, out sp, out z)) return new PointF(-999, -999);
            return sp;
        }

        private void DrawGizmo(Graphics g, Size sz)
        {
            Block b = blocks[selected];
            PointF c = GizmoCenter(sz);
            if (c.X < -900) return;

            const double ARM = 2.2;
            Vec[] dirs = { new Vec(1, 0, 0), new Vec(0, 1, 0), new Vec(0, 0, 1) };
            Color[] cols = { Color.FromArgb(235, 80, 80), Color.FromArgb(90, 215, 110), Color.FromArgb(90, 150, 245) };
            bool isMove = mode == "move" || mode == "resize";

            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (mode == "move" || (mode == "select" && false))
            {
                for (int i = 0; i < 3; i++)
                {
                    Vec baseP = new Vec(b.X, b.Y + b.H * 0.5, b.Z);
                    Vec tipP = baseP + dirs[i] * ARM;
                    PointF a, t;
                    double z1, z2;
                    if (!Project(baseP, sz, out a, out z1) || !Project(tipP, sz, out t, out z2)) continue;
                    bool hot = gizmoHover == i;
                    Color cc = hot ? Color.White : cols[i];
                    using (Pen p = new Pen(cc, hot ? 4f : 2.6f)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawLine(p, a, t); }
                    DrawArrowHead(g, a, t, cc, hot);
                }
            }

            if (mode == "resize")
            {
                double rad = b.Rot * Math.PI / 180.0;
                double hw = b.W * 0.5, hd = b.D * 0.5;
                double cs = Math.Cos(rad), sn = Math.Sin(rad);
                double[][] corners = { new[]{ -hw, -hd }, new[]{ hw, -hd }, new[]{ hw, hd }, new[]{ -hw, hd } };
                for (int i = 0; i < 4; i++)
                {
                    double lx = corners[i][0], lz = corners[i][1];
                    Vec wp = new Vec(b.X + lx * cs - lz * sn, b.Y + b.H * 0.5, b.Z + lx * sn + lz * cs);
                    PointF q;
                    double z;
                    if (!Project(wp, sz, out q, out z)) continue;
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(240, 240, 240))) g.FillRectangle(sb, q.X - 5, q.Y - 5, 10, 10);
                    using (Pen p = new Pen(Color.FromArgb(60, 70, 60), 1.4f)) g.DrawRectangle(p, q.X - 5, q.Y - 5, 10, 10);
                }
            }

            bool rotOn = mode == "move";
            if (rotOn)
            {
                bool hot = gizmoHover == GizmoRot;
                using (Pen p = new Pen(hot ? Color.FromArgb(255, 220, 90) : Color.FromArgb(150, 200, 255), hot ? 3f : 1.8f))
                {
                    p.DashStyle = hot ? DashStyle.Solid : DashStyle.Dot;
                    g.DrawEllipse(p, c.X - RotRingR, c.Y - RotRingR, RotRingR * 2, RotRingR * 2);
                }
                double rr = b.Rot * Math.PI / 180.0;
                float hx = c.X + (float)(Math.Cos(rr) * RotRingR);
                float hy = c.Y + (float)(Math.Sin(rr) * RotRingR);
                using (SolidBrush sb = new SolidBrush(hot ? Color.FromArgb(255, 220, 90) : Color.FromArgb(150, 200, 255)))
                    g.FillEllipse(sb, hx - 4.5f, hy - 4.5f, 9, 9);
            }

            if (mode == "select" || mode == "move")
            {
                using (Pen p = new Pen(Color.FromArgb(255, 220, 90), 1.6f))
                {
                    p.DashStyle = DashStyle.Dash;
                    g.DrawEllipse(p, c.X - 9, c.Y - 9, 18, 18);
                }
            }
        }

        private void DrawArrowHead(Graphics g, PointF a, PointF t, Color cc, bool hot)
        {
            float dx = t.X - a.X, dy = t.Y - a.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) return;
            dx /= len; dy /= len;
            float size = hot ? 14f : 11f;
            PointF p1 = new PointF(t.X - dx * size + dy * size * 0.5f, t.Y - dy * size - dx * size * 0.5f);
            PointF p2 = new PointF(t.X - dx * size - dy * size * 0.5f, t.Y - dy * size + dx * size * 0.5f);
            using (SolidBrush b = new SolidBrush(cc)) g.FillPolygon(b, new PointF[] { t, p1, p2 });
        }

        private int NearestCorner(Point m)
        {
            if (selected < 0 || selected >= blocks.Count) return 1;
            Block b = blocks[selected];
            double rad = b.Rot * Math.PI / 180.0;
            double hw = b.W * 0.5, hd = b.D * 0.5;
            double cs = Math.Cos(rad), sn = Math.Sin(rad);
            double[][] corners = { new[] { -hw, -hd }, new[] { hw, -hd }, new[] { hw, hd }, new[] { -hw, hd } };
            int best = 1;
            double bd = double.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                double lx = corners[i][0], lz = corners[i][1];
                Vec wp = new Vec(b.X + lx * cs - lz * sn, b.Y + b.H * 0.5, b.Z + lx * sn + lz * cs);
                PointF q;
                double z;
                if (!Project(wp, view.ClientSize, out q, out z)) continue;
                double dx = m.X - q.X, dy = m.Y - q.Y;
                double d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private static double SafeSnap(double v, double s)
        {
            if (s <= 0) return v;
            double q = Math.Round(v / s) * s;
            return Math.Abs(q) < 1e-9 ? 0 : q;
        }

        private int GizmoHit(Point m, Size sz)
        {
            if (selected < 0 || selected >= blocks.Count) return GizmoNone;
            Block b = blocks[selected];
            PointF c = GizmoCenter(sz);
            if (c.X < -900) return GizmoNone;

            if (mode == "resize")
            {
                double rad = b.Rot * Math.PI / 180.0;
                double hw = b.W * 0.5, hd = b.D * 0.5;
                double cs = Math.Cos(rad), sn = Math.Sin(rad);
                double[][] corners = { new[] { -hw, -hd }, new[] { hw, -hd }, new[] { hw, hd }, new[] { -hw, hd } };
                for (int i = 0; i < 4; i++)
                {
                    double lx = corners[i][0], lz = corners[i][1];
                    Vec wp = new Vec(b.X + lx * cs - lz * sn, b.Y + b.H * 0.5, b.Z + lx * sn + lz * cs);
                    PointF q;
                    double z;
                    if (!Project(wp, sz, out q, out z)) continue;
                    if (Math.Abs(m.X - q.X) < 11 && Math.Abs(m.Y - q.Y) < 11) return GizmoCorner0 + i;
                }
                PointF tq;
                double tz;
                if (Project(new Vec(b.X, b.Y + b.H, b.Z), sz, out tq, out tz) && Math.Abs(m.X - tq.X) < 11 && Math.Abs(m.Y - tq.Y) < 11)
                    return GizmoTopH;
            }

            if (mode == "move")
            {
                double ddx = m.X - c.X, ddy = m.Y - c.Y;
                double d = Math.Sqrt(ddx * ddx + ddy * ddy);
                if (Math.Abs(d - RotRingR) < 13) return GizmoRot;
            }

            if (mode != "move" && mode != "select") return GizmoNone;
            const double ARM = 2.2;
            Vec[] dirs = { new Vec(1, 0, 0), new Vec(0, 1, 0), new Vec(0, 0, 1) };
            for (int i = 0; i < 3; i++)
            {
                Vec baseP = new Vec(b.X, b.Y + b.H * 0.5, b.Z);
                Vec tipP = baseP + dirs[i] * ARM;
                PointF a, t;
                double z1, z2;
                if (!Project(baseP, sz, out a, out z1) || !Project(tipP, sz, out t, out z2)) continue;
                double dd = DistToSeg(m, a, t);
                if (dd < 12) return i;
            }
            return GizmoNone;
        }

        private static double DistToSeg(Point m, PointF a, PointF b)
        {
            double ax = a.X, ay = a.Y, bx = b.X, by = b.Y;
            double dx = bx - ax, dy = by - ay;
            double l2 = dx * dx + dy * dy;
            if (l2 < 1e-9) return Math.Sqrt((m.X - ax) * (m.X - ax) + (m.Y - ay) * (m.Y - ay));
            double t = ((m.X - ax) * dx + (m.Y - ay) * dy) / l2;
            if (t < 0) t = 0; if (t > 1) t = 1;
            double px = ax + t * dx, py = ay + t * dy;
            return Math.Sqrt((m.X - px) * (m.X - px) + (m.Y - py) * (m.Y - py));
        }

        private void DrawGrid(Graphics g, Size sz)
        {
            int half = 20;
            if (dist > 30) half = (int)Math.Min(400, Math.Ceiling(dist * 1.6));
            using (Pen p = new Pen(Color.FromArgb(38, 48, 40)))
            using (Pen pa = new Pen(Color.FromArgb(70, 90, 74)))
            {
                for (int i = -half; i <= half; i++)
                {
                    PointF a, bb;
                    double z;
                    if (Project(new Vec(i, 0, -half), sz, out a, out z) && Project(new Vec(i, 0, half), sz, out bb, out z))
                        g.DrawLine(i == 0 ? pa : p, a, bb);
                    if (Project(new Vec(-half, 0, i), sz, out a, out z) && Project(new Vec(half, 0, i), sz, out bb, out z))
                        g.DrawLine(i == 0 ? pa : p, a, bb);
                }
            }
        }

        private sealed class Face
        {
            public PointF[] Pts;
            public double Depth;
            public Color Fill;
            public Color FillTop;
            public Color Edge;
            public bool Hi;
            public int Order;
        }

        private sealed class BlockDraw
        {
            public double Depth;
            public readonly List<Face> Faces = new List<Face>();
        }

        private void DrawFace(Graphics g, Face f)
        {
            if (f.Pts == null || f.Pts.Length < 3) return;

            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < f.Pts.Length; i++)
            {
                if (f.Pts[i].Y < minY) minY = f.Pts[i].Y;
                if (f.Pts[i].Y > maxY) maxY = f.Pts[i].Y;
            }

            if (maxY - minY > 1.5f)
            {
                using (LinearGradientBrush br = new LinearGradientBrush(
                    new RectangleF(f.Pts[0].X - 1, minY - 1, 3, (maxY - minY) + 2),
                    f.FillTop, f.Fill, 90f))
                    g.FillPolygon(br, f.Pts);
            }
            else
            {
                using (SolidBrush br = new SolidBrush(f.Fill)) g.FillPolygon(br, f.Pts);
            }

            if (f.Edge.A > 0)
            {
                using (Pen p = new Pen(f.Edge, f.Hi ? 2.2f : 1.1f))
                {
                    p.LineJoin = LineJoin.Round;
                    g.DrawPolygon(p, f.Pts);
                }
            }
        }

        private static Color Shade(Color c, double k, int maxShift)
        {
            int d = (int)Math.Round(maxShift * (k - 1.0));
            return Color.FromArgb(
                clamp(c.R + d),
                clamp(c.G + d),
                clamp(c.B + d));
        }

        private void AddBlockFaces(List<Face> outList, Block b, bool hi, Size sz)
        {
            Color baseCol;
            try { baseCol = ColorTranslator.FromHtml("#" + b.Color); }
            catch { baseCol = Color.Gray; }

            double hw = b.W * 0.5, hd = b.D * 0.5;
            double rad = b.Rot * Math.PI / 180.0;
            double cs = Math.Cos(rad), sn = Math.Sin(rad);

            Vec[] local = new Vec[8];
            int k = 0;
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = 0; iy <= 1; iy++)
                    for (int iz = -1; iz <= 1; iz += 2)
                    {
                        double lx = ix * hw, lz = iz * hd;
                        double wx = b.X + lx * cs - lz * sn;
                        double wz = b.Z + lx * sn + lz * cs;
                        local[k++] = new Vec(wx, b.Y + iy * b.H, wz);
                    }

            int[][] faces =
            {
                new[] { 0, 1, 3, 2 },
                new[] { 4, 6, 7, 5 },
                new[] { 0, 4, 5, 1 },
                new[] { 2, 3, 7, 6 },
                new[] { 0, 2, 6, 4 },
                new[] { 1, 5, 7, 3 }
            };

            Vec eye = Eye();
            Vec light = new Vec(0.42, 0.82, 0.39).Norm();

            for (int fi = 0; fi < faces.Length; fi++)
            {
                Vec[] quad = new Vec[4];
                for (int q = 0; q < 4; q++) quad[q] = local[faces[fi][q]];

                Vec n = Vec.Cross(quad[1] - quad[0], quad[3] - quad[0]).Norm();
                Vec center = (quad[0] + quad[1] + quad[2] + quad[3]) * 0.25;
                if (n.Dot(eye - center) <= 0) continue;

                PointF[] pts;
                double depth;
                if (!ClipProject(quad, sz, out pts, out depth)) continue;

                double lam = n.Dot(light);
                double shade = 0.55 + 0.55 * Math.Max(0.0, lam);
                if (lam < 0.0) shade = 0.55 + 0.18 * lam;
                shade = Math.Max(0.28, Math.Min(1.18, shade));

                Color faceCol = Shade(baseCol, shade, 46);

                double distF = Math.Max(1.0, (center - eye).Len());
                double fog = Math.Min(0.42, Math.Max(0.0, (distF - 22.0) / 150.0));
                if (fog > 0.001)
                {
                    Color fogCol = Color.FromArgb(16, 20, 17);
                    faceCol = Color.FromArgb(
                        clamp((int)(faceCol.R + (fogCol.R - faceCol.R) * fog)),
                        clamp((int)(faceCol.G + (fogCol.G - faceCol.G) * fog)),
                        clamp((int)(faceCol.B + (fogCol.B - faceCol.B) * fog)));
                }

                if (hi)
                {
                    faceCol = Color.FromArgb(
                        clamp(Math.Min(255, faceCol.R + 22)),
                        clamp(Math.Min(255, faceCol.G + 22)),
                        clamp(Math.Min(255, faceCol.B + 22)));
                }

                Face f = new Face();
                f.Pts = pts;
                f.Depth = depth * 0.25;
                f.Fill = faceCol;
                f.FillTop = Shade(faceCol, 1.10, 20);
                f.Edge = hi
                    ? Color.FromArgb(230, 255, 225, 130)
                    : Color.FromArgb(70, 8, 11, 9);
                f.Hi = hi;
                f.Order = fi;
                outList.Add(f);
            }
        }

        private static int clamp(int v)
        {
            return v < 0 ? 0 : (v > 255 ? 255 : v);
        }

        private void DrawSelectionOutline(Graphics g, Size sz)
        {
            Block b = blocks[selected];
            double hw = b.W * 0.5, hd = b.D * 0.5;
            double rad = b.Rot * Math.PI / 180.0;
            double cs = Math.Cos(rad), sn = Math.Sin(rad);

            Vec[] local = new Vec[8];
            int k = 0;
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = 0; iy <= 1; iy++)
                    for (int iz = -1; iz <= 1; iz += 2)
                    {
                        double lx = ix * hw, lz = iz * hd;
                        local[k++] = new Vec(
                            b.X + lx * cs - lz * sn,
                            b.Y + iy * b.H,
                            b.Z + lx * sn + lz * cs);
                    }

            int[][] edges =
            {
                new[] { 0, 1 }, new[] { 1, 3 }, new[] { 3, 2 }, new[] { 2, 0 },
                new[] { 4, 5 }, new[] { 5, 7 }, new[] { 7, 6 }, new[] { 6, 4 },
                new[] { 0, 4 }, new[] { 1, 5 }, new[] { 2, 6 }, new[] { 3, 7 }
            };

            PointF[] pts = new PointF[local.Length];
            bool[] ok = new bool[local.Length];
            for (int i = 0; i < local.Length; i++)
            {
                double z;
                ok[i] = Project(local[i], sz, out pts[i], out z);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen shadow = new Pen(Color.FromArgb(90, 40, 30, 0), 4.4f))
            using (Pen p = new Pen(Color.FromArgb(255, 226, 120), 2.2f))
            {
                p.LineJoin = LineJoin.Round;
                shadow.LineJoin = LineJoin.Round;
                foreach (int[] e in edges)
                {
                    if (!ok[e[0]] || !ok[e[1]]) continue;
                    g.DrawLine(shadow, pts[e[0]], pts[e[1]]);
                    g.DrawLine(p, pts[e[0]], pts[e[1]]);
                }
            }
        }

        // ---------- interaction ----------
        public void ViewMouseDown(MouseEventArgs e)
        {
            lastMouse = e.Location;
            if (e.Button == MouseButtons.Middle)
            {
                if ((Control.ModifierKeys & Keys.Shift) != 0) panning = true;
                else orbiting = true;
                return;
            }
            if (e.Button == MouseButtons.Right) { panning = true; return; }
            if (e.Button == MouseButtons.Left)
            {
                if (mode == "place")
                {
                    Vec dir = Ray(e.Location, view.ClientSize);
                    if (Math.Abs(dir.Y) > 1e-5)
                    {
                        double t = (level - Eye().Y) / dir.Y;
                        if (t > 0)
                        {
                            Vec p = Eye() + dir * t;
                            AddBlock(SnapValue(p.X, snap), level, SnapValue(p.Z, snap));
                        }
                    }
                }
                else
                {
                    int gz = GizmoHit(e.Location, view.ClientSize);
                    if (gz != GizmoNone && selected >= 0 && selected < blocks.Count)
                    {
                        PushUndo();
                        gizmoAxis = gz;
                        gizmoDrag = true;
                        gizmoStart = e.Location;
                        Block gb = blocks[selected];
                        gX0 = gb.X; gY0 = gb.Y; gZ0 = gb.Z;
                        gW0 = gb.W; gH0 = gb.H; gD0 = gb.D;
                        gRotVal = gb.Rot;
                        PointF gc = GizmoCenter(view.ClientSize);
                        gRot0 = Math.Atan2(e.Y - gc.Y, e.X - gc.X);
                        return;
                    }

                    int hit = Pick(e.Location);
                    selected = hit;
                    if (hit >= 0)
                    {
                        Block s = blocks[hit];
                        nX.Value = (decimal)s.X; nY.Value = (decimal)s.Y; nZ.Value = (decimal)s.Z;
                        nW.Value = (decimal)s.W; nH.Value = (decimal)s.H; nD.Value = (decimal)s.D;
                        nRot.Value = (decimal)s.Rot;
                        cbColor.SelectedItem = s.Color;
                        palette.Selected = s.Color;
                        palette.Invalidate();
                        Log("выбран блок #" + (hit + 1));
                        if (mode == "move") { PushUndo(); moving = true; }
                        else if (mode == "resize")
                        {
                            PushUndo();
                            resizing = true;
                            resizeStart = e.Location;
                            rW = s.W; rH = s.H; rD = s.D; rX = s.X; rZ = s.Z; rY = s.Y;
                            rzCorner = GizmoHit(e.Location, view.ClientSize);
                            if (rzCorner < GizmoCorner0) rzCorner = GizmoCorner0 + NearestCorner(e.Location);
                            int rci = rzCorner - GizmoCorner0;
                            rzNegW = (rci == 1 || rci == 2);
                            rzNegD = (rci == 2 || rci == 3);
                            rzRot = s.Rot * Math.PI / 180.0;
                            rzCS = Math.Cos(rzRot); rzSN = Math.Sin(rzRot);
                            rzHasPrev = false; rzPrevDragX = 0; rzPrevDragY = 0;
                        }
                    }
                    view.Invalidate();
                }
            }
        }

        public void ViewMouseUp(MouseEventArgs e)
        {
            orbiting = false;
            panning = false;
            moving = false;
            resizing = false;
            gizmoDrag = false;
            gizmoAxis = -1;
        }

        private void ApplyGizmoDrag(MouseEventArgs e)
        {
            if (selected < 0 || selected >= blocks.Count) return;
            Block b = blocks[selected];
            Size sz = view.ClientSize;
            PointF c = GizmoCenter(sz);

            if (gizmoAxis == GizmoRot)
            {
                double now = Math.Atan2(e.Y - c.Y, e.X - c.X);
                double deg = (now - gRot0) * 180.0 / Math.PI;
                double val = gRotVal + deg;
                while (val > 180) val -= 360;
                while (val < -180) val += 360;
                b.Rot = Math.Round(val / 5.0) * 5.0;
                nRot.Value = (decimal)b.Rot;
                view.Invalidate();
                return;
            }

            if (gizmoAxis >= GizmoTopH)
            {
                double val = gH0 + (gizmoStart.Y - e.Y) * (dist / 26.0) * 0.02;
                b.H = Math.Max(0.25, SnapValue(val, 0.25));
                b.Y = gY0;
                nH.Value = (decimal)b.H;
                nY.Value = (decimal)b.Y;
                view.Invalidate();
                return;
            }

            if (gizmoAxis >= GizmoCorner0)
            {
                int ci = gizmoAxis - GizmoCorner0;
                double sgnX = (ci == 1 || ci == 2) ? 1 : -1;
                double sgnZ = (ci == 2 || ci == 3) ? 1 : -1;
                double rad = b.Rot * Math.PI / 180.0;
                double cs = Math.Cos(rad), sn = Math.Sin(rad);

                PointF c0, c1;
                double z0, z1;
                Vec anchor = new Vec(gX0 - sgnX * gW0 * 0.5 * cs + sgnZ * gD0 * 0.5 * sn,
                                     gY0 + b.H * 0.5,
                                     gZ0 - sgnX * gW0 * 0.5 * sn - sgnZ * gD0 * 0.5 * cs);
                if (!Project(anchor, sz, out c0, out z0)) return;
                Vec probe = new Vec(anchor.X + cs, anchor.Y, anchor.Z + sn);
                if (!Project(probe, sz, out c1, out z1)) return;
                double ux = c1.X - c0.X, uy = c1.Y - c0.Y;
                double ul = Math.Sqrt(ux * ux + uy * uy);
                if (ul < 0.001) return;
                double mx = e.X - c0.X, my = e.Y - c0.Y;
                double along = (mx * ux + my * uy) / ul;
                double newW = Math.Max(0.25, SnapValue(Math.Abs(along) / ul, 0.25));

                Vec probe2 = new Vec(anchor.X + sn, anchor.Y, anchor.Z - cs);
                PointF c2;
                double z2;
                if (!Project(probe2, sz, out c2, out z2)) return;
                double vx = c2.X - c0.X, vy = c2.Y - c0.Y;
                double vl = Math.Sqrt(vx * vx + vy * vy);
                if (vl > 0.001)
                {
                    double along2 = (mx * vx + my * vy) / vl;
                    double newD = Math.Max(0.25, SnapValue(Math.Abs(along2) / vl, 0.25));
                    b.W = newW;
                    b.D = newD;
                }
                else b.W = newW;

                b.X = gX0 + sgnX * (b.W - gW0) * 0.5 * cs - sgnZ * (b.D - gD0) * 0.5 * sn;
                b.Z = gZ0 + sgnX * (b.W - gW0) * 0.5 * sn + sgnZ * (b.D - gD0) * 0.5 * cs;

                nW.Value = (decimal)b.W;
                nD.Value = (decimal)b.D;
                nX.Value = (decimal)b.X;
                nZ.Value = (decimal)b.Z;
                view.Invalidate();
                return;
            }

            Vec dir = gizmoAxis == GizmoX ? new Vec(1, 0, 0) : (gizmoAxis == GizmoY ? new Vec(0, 1, 0) : new Vec(0, 0, 1));
            Vec center = new Vec(gX0, gY0 + b.H * 0.5, gZ0);
            PointF p0, p1;
            double zz0, zz1;
            if (!Project(center, sz, out p0, out zz0) || !Project(center + dir, sz, out p1, out zz1)) return;
            double sx = p1.X - p0.X, sy = p1.Y - p0.Y;
            double su = Math.Sqrt(sx * sx + sy * sy);
            if (su < 0.001) return;
            double amount = ((e.X - gizmoStart.X) * (sx / su) + (e.Y - gizmoStart.Y) * (sy / su)) / su;

            if (gizmoAxis == GizmoX) b.X = SnapValue(gX0 + amount, snap);
            else if (gizmoAxis == GizmoY) b.Y = Math.Max(0, SnapValue(gY0 + amount, snap));
            else b.Z = SnapValue(gZ0 + amount, snap);

            nX.Value = (decimal)b.X;
            nY.Value = (decimal)b.Y;
            nZ.Value = (decimal)b.Z;
            view.Invalidate();
        }

        public void ViewMouseMove(MouseEventArgs e)
        {
            int dx = e.X - lastMouse.X;
            int dy = e.Y - lastMouse.Y;
            lastMouse = e.Location;

            if (!orbiting && !panning && !moving && !resizing && !gizmoDrag)
            {
                int h = GizmoHit(e.Location, view.ClientSize);
                if (h != gizmoHover)
                {
                    gizmoHover = h;
                    view.Cursor = h != GizmoNone ? Cursors.SizeAll : Cursors.Default;
                    view.Invalidate();
                }
            }

            if (orbiting)
            {
                yaw -= dx * 0.01;
                pitch = Math.Max(-1.4, Math.Min(1.4, pitch + dy * 0.008));
                view.Invalidate();
            }
            else if (panning)
            {
                Vec fwd, right, up;
                Basis(out fwd, out right, out up);
                target = target - right * (dx * dist * 0.0016) + up * (dy * dist * 0.0016);
                view.Invalidate();
            }
            else if (gizmoDrag)
            {
                ApplyGizmoDrag(e);
            }
            else if (moving && selected >= 0 && selected < blocks.Count)
            {
                Vec dir = Ray(e.Location, view.ClientSize);
                if (Math.Abs(dir.Y) > 1e-5)
                {
                    Block s = blocks[selected];
                    double t = (s.Y - Eye().Y) / dir.Y;
                    if (t > 0)
                    {
                        Vec p = Eye() + dir * t;
                        s.X = SnapValue(p.X, snap);
                        s.Z = SnapValue(p.Z, snap);
                        nX.Value = (decimal)s.X;
                        nZ.Value = (decimal)s.Z;
                        view.Invalidate();
                    }
                }
            }
            else if (resizing && selected >= 0 && selected < blocks.Count)
            {
                Block s = blocks[selected];
                double rawMx = e.X - resizeStart.X;
                double rawMy = e.Y - resizeStart.Y;

                double zoom = dist / 26.0;
                double k = 0.01 * zoom;

                double dW, dD;
                MoveResize(s, rawMx, rawMy, k, out dW, out dD);

                nW.Value = (decimal)s.W;
                nD.Value = (decimal)s.D;
                nX.Value = (decimal)s.X;
                nZ.Value = (decimal)s.Z;
                view.Invalidate();
            }
        }

        private void MoveResize(Block s, double rawMx, double rawMy, double k, out double dW, out double dD)
        {
            dW = 0; dD = 0;

            double curOffX = (s.X - rX) * rzCS + (s.Z - rZ) * rzSN;
            double curOffZ = -(s.X - rX) * rzSN + (s.Z - rZ) * rzCS;

            double ax = rzNegW ? -rW * 0.5 : rW * 0.5;
            double az = rzNegD ? -rD * 0.5 : rD * 0.5;
            double axc = ax + curOffX;
            double azc = az + curOffZ;

            double dirX = rzNegW ? -1 : 1;
            double dirZ = rzNegD ? -1 : 1;
            double rawW = rW + dirX * (rawMx - rzPrevDragX) * k;
            double rawD = rD + dirZ * (rawMy - rzPrevDragY) * k;

            double nW = Math.Max(0.25, SafeSnap(rawW, snap));
            double nD = Math.Max(0.25, SafeSnap(rawD, snap));

            if (Math.Abs(nW - rawW) <= 0.249) rzPrevDragX = rawMx;
            if (Math.Abs(nD - rawD) <= 0.249) rzPrevDragY = rawMy;
            rzHasPrev = true;

            double farX = rzNegW ? 1 : -1;
            double farZ = rzNegD ? 1 : -1;
            double xo = axc - farX * nW * 0.5;
            double zo = azc - farZ * nD * 0.5;

            dW = nW - s.W;
            dD = nD - s.D;

            s.W = nW;
            s.D = nD;
            s.X = rX + xo * rzCS - zo * rzSN;
            s.Z = rZ + xo * rzSN + zo * rzCS;
        }

        public void ViewWheel(int delta, Point at)
        {
            double factor = delta > 0 ? 0.88 : 1.14;
            double nd = Math.Max(2, Math.Min(1200, dist * factor));
            Vec dir = Ray(at, view.ClientSize);
            Vec hover = Eye() + dir * dist;
            target = target + (hover - target) * ((1.0 - factor) * 0.55);
            dist = nd;
            view.Invalidate();
        }

        private void FlyTick()
        {
            DateTime now = DateTime.Now;
            double dt = (now - flyLast).TotalSeconds;
            flyLast = now;
            if (!flyMode || !ContainsFocus) return;
            if (dt <= 0.0) return;
            if (dt > 0.25) dt = 0.25;

            Vec fwd, right, up;
            Basis(out fwd, out right, out up);

            double speed = 16.0;
            if ((Control.ModifierKeys & Keys.Shift) != 0) speed = 55.0;
            if ((Control.ModifierKeys & Keys.Control) != 0) speed = 5.0;

            Vec move = new Vec(0, 0, 0);
            if (heldKeys.Contains(Keys.W)) move = move + fwd;
            if (heldKeys.Contains(Keys.S)) move = move - fwd;
            if (heldKeys.Contains(Keys.D)) move = move + right;
            if (heldKeys.Contains(Keys.A)) move = move - right;
            if (heldKeys.Contains(Keys.E)) move = move + new Vec(0, 1, 0);
            if (heldKeys.Contains(Keys.Q)) move = move - new Vec(0, 1, 0);
            if (move.Len() < 1e-6) return;

            target = target + move.Norm() * (speed * dt);
            view.Invalidate();
        }

        public void OnKey(Keys k)
        {
            heldKeys.Add(k);
            if (k == Keys.F && Control.ModifierKeys == Keys.None)
            {
                flyMode = !flyMode;
                Log(flyMode
                    ? "полёт включён: WASD — движение, Q/E — вниз/вверх, Shift — быстро, Ctrl — медленно, F — выход"
                    : "полёт выключен");
                return;
            }
            if (flyMode && (k == Keys.W || k == Keys.A || k == Keys.S || k == Keys.D || k == Keys.Q || k == Keys.E))
                return;
            if (k == Keys.Tab)
            {
                mode = mode == "place" ? "select" : "place";
                updateModeLabel();
                Log("режим: " + mode);
                return;
            }
            if (k == Keys.G)
            {
                EditSelected("move");
                return;
            }
            if (k == Keys.S) { EditSelected("select"); return; }
            if (k == Keys.M) { EditSelected("resize"); return; }
            if (k == Keys.B) { SetMode("place"); return; }
            if (k == Keys.V && Control.ModifierKeys == Keys.Control) { PasteBlock(); return; }
            if (k == Keys.C && Control.ModifierKeys == Keys.Control) { CopySelected(); return; }
            if (k == Keys.R)
            {
                Rotate(15);
                return;
            }
            if (k == Keys.Z && Control.ModifierKeys == Keys.Control) { Undo(); return; }
            if (k == Keys.Y && Control.ModifierKeys == Keys.Control) { Redo(); return; }
            if (k == Keys.S && Control.ModifierKeys == Keys.Control) { SaveMap(); return; }
            if (k == Keys.NumPad1) { yaw = 0; pitch = 0; view.Invalidate(); Log("вид: спереди"); return; }
            if (k == Keys.NumPad3) { yaw = Math.PI / 2; pitch = 0; view.Invalidate(); Log("вид: справа"); return; }
            if (k == Keys.NumPad7) { yaw = 0; pitch = 1.45; view.Invalidate(); Log("вид: сверху"); return; }
            if (k == Keys.NumPad0) { yaw = 0.85; pitch = 0.45; dist = 26; view.Invalidate(); Log("вид: сброс"); return; }
            if (k == Keys.P) { pickingSpawn = !pickingSpawn; updateModeLabel(); Log(pickingSpawn ? "тыкни лкм по полу — это точка спавна" : "выбор спавна отменён"); return; }
            if (k == Keys.E && Control.ModifierKeys == Keys.Shift) { DuplicateSelected(); return; }
            if (k == Keys.Delete) { DeleteSelected(); return; }
            if (k == Keys.D && Control.ModifierKeys == Keys.Control) { DuplicateSelected(); return; }
            if (k == Keys.D1) { level = Math.Max(0, level - 1); Log("уровень Y=" + level); }
            if (k == Keys.D2) { level = Math.Min(30, level + 1); Log("уровень Y=" + level); }
        }

        private int Pick(Point m)
        {
            int best = -1;
            double bestD = 34;
            Size sz = view.ClientSize;
            for (int i = 0; i < blocks.Count; i++)
            {
                Block b = blocks[i];
                PointF sp;
                double z;
                if (!Project(new Vec(b.X, b.Y + b.H * 0.5, b.Z), sz, out sp, out z)) continue;
                double d = Math.Sqrt((sp.X - m.X) * (sp.X - m.X) + (sp.Y - m.Y) * (sp.Y - m.Y));
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private void AddBlock(double x, double y, double z)
        {
            PushUndo();
            Block b = new Block();
            b.X = x; b.Y = y; b.Z = z;
            b.W = (double)nW.Value; b.H = (double)nH.Value; b.D = (double)nD.Value;
            b.Rot = (double)nRot.Value;
            b.Color = cbColor.SelectedItem == null ? "a0a8b0" : cbColor.SelectedItem.ToString();
            blocks.Add(b);
            selected = blocks.Count - 1;
            nX.Value = (decimal)b.X; nY.Value = (decimal)b.Y; nZ.Value = (decimal)b.Z;
            Log("блок добавлен: " + b.X.ToString("0.##") + " " + b.Y.ToString("0.##") + " " + b.Z.ToString("0.##"));
            view.Invalidate();
        }

        private void AddAtViewCenter()
        {
            AddBlock(SnapValue(target.X, snap), level, SnapValue(target.Z, snap));
        }

        private void ImportFromBlender()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Импорт из Blender — выбери .obj";
                dlg.Filter = "Blender OBJ (*.obj)|*.obj|Все файлы (*.*)|*.*";
                try { dlg.InitialDirectory = SafeDir("maps"); } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                ImportObj(dlg.FileName);
            }
        }

        private static double Num(string s)
        {
            double v = 0.0;
            double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private void ImportObj(string path)
        {
            var verts = new List<Vec>();
            var groups = new Dictionary<string, List<int>>();
            var order = new List<string>();
            string cur = "объект";
            groups[cur] = new List<int>();
            order.Add(cur);

            try
            {
                foreach (string raw in File.ReadLines(path))
                {
                    string ln = raw.Trim();
                    if (ln.Length < 2) continue;

                    if (ln[0] == 'v' && ln.Length > 1 && (ln[1] == ' ' || ln[1] == '\t'))
                    {
                        string[] p = ln.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (p.Length >= 4) verts.Add(new Vec(Num(p[1]), Num(p[2]), Num(p[3])));
                    }
                    else if ((ln[0] == 'o' || ln[0] == 'g') && ln.Length > 1 && (ln[1] == ' ' || ln[1] == '\t'))
                    {
                        cur = ln.Substring(2).Trim();
                        if (cur.Length == 0) cur = "объект";
                        if (!groups.ContainsKey(cur)) { groups[cur] = new List<int>(); order.Add(cur); }
                    }
                    else if (ln[0] == 'f' && ln.Length > 1 && (ln[1] == ' ' || ln[1] == '\t'))
                    {
                        if (!groups.ContainsKey(cur)) { groups[cur] = new List<int>(); order.Add(cur); }
                        List<int> g = groups[cur];
                        string[] p = ln.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int i = 1; i < p.Length; i++)
                        {
                            string tok = p[i];
                            int slash = tok.IndexOf('/');
                            if (slash >= 0) tok = tok.Substring(0, slash);
                            int idx;
                            if (!int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out idx)) continue;
                            idx = idx < 0 ? verts.Count + idx : idx - 1;
                            if (idx >= 0 && idx < verts.Count) g.Add(idx);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log("не удалось прочитать .obj: " + ex.Message);
                return;
            }

            if (verts.Count == 0) { Log("в .obj нет вершин"); return; }

            string[] palette = { "a0a8b0", "d8d2c0", "8a8f7a", "6b7a8c", "b0906a", "7a8a72" };
            PushUndo();

            int added = 0;
            int gi = 0;
            Log("импорт " + Path.GetFileName(path) + ": вершин " + verts.Count + ", групп " + order.Count);

            foreach (string name in order)
            {
                List<int> idxs = groups[name];
                if (idxs.Count == 0) continue;

                double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
                double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
                foreach (int i in idxs)
                {
                    Vec v = verts[i];
                    if (v.X < minX) minX = v.X;
                    if (v.X > maxX) maxX = v.X;
                    if (v.Y < minY) minY = v.Y;
                    if (v.Y > maxY) maxY = v.Y;
                    if (v.Z < minZ) minZ = v.Z;
                    if (v.Z > maxZ) maxZ = v.Z;
                }

                double w = maxX - minX, hh = maxY - minY, dd = maxZ - minZ;
                if (w < 0.05 && hh < 0.05 && dd < 0.05) continue;

                Block nb = new Block();
                nb.X = (minX + maxX) * 0.5;
                nb.Z = (minZ + maxZ) * 0.5;
                nb.Y = minY;
                nb.W = Math.Max(0.05, w);
                nb.H = Math.Max(0.05, hh);
                nb.D = Math.Max(0.05, dd);
                nb.Rot = 0.0;
                nb.Color = palette[gi % palette.Length];
                gi++;
                blocks.Add(nb);
                added++;
            }

            selected = blocks.Count - 1;
            view.Invalidate();
            Log("импортировано блоков: " + added + " — каждый объект Blender стал блоком по габаритам");
            if (added == 0) Log("подходящих объектов нет: меши должны лежать отдельными объектами (o/g)");
        }

        private void ApplyToSelected()
        {
            if (selected < 0 || selected >= blocks.Count) { Log("сначала выбери блок (Tab -> ЛКМ)"); return; }
            PushUndo();
            Block b = blocks[selected];
            b.X = (double)nX.Value; b.Y = (double)nY.Value; b.Z = (double)nZ.Value;
            b.W = (double)nW.Value; b.H = (double)nH.Value; b.D = (double)nD.Value;
            b.Rot = (double)nRot.Value;
            if (cbColor.SelectedItem != null) b.Color = cbColor.SelectedItem.ToString();
            Log("блок #" + (selected + 1) + " изменён");
            view.Invalidate();
        }

        private void Rotate(double deg)
        {
            if (selected < 0 || selected >= blocks.Count) return;
            Block b = blocks[selected];
            b.Rot += deg;
            nRot.Value = (decimal)Math.Max(-180, Math.Min(180, b.Rot));
            view.Invalidate();
        }

        private void DuplicateSelected()
        {
            if (selected < 0 || selected >= blocks.Count) { Log("сначала выбери блок"); return; }
            PushUndo();
            Block s = blocks[selected];
            Block c = new Block();
            c.X = s.X + s.W + 0.2; c.Y = s.Y; c.Z = s.Z;
            c.W = s.W; c.H = s.H; c.D = s.D; c.Rot = s.Rot; c.Color = s.Color;
            blocks.Add(c);
            selected = blocks.Count - 1;
            view.Invalidate();
            Log("копия блока");
        }

        private void DeleteSelected()
        {
            if (selected < 0 || selected >= blocks.Count) { Log("сначала выбери блок"); return; }
            PushUndo();
            blocks.RemoveAt(selected);
            selected = -1;
            view.Invalidate();
            Log("удалён");
        }

        private void PushUndo()
        {
            var snap = new List<Block>();
            foreach (Block b in blocks) snap.Add(b.Clone());
            undoStack.Add(snap);
            undoSelected.Add(selected);
            if (undoStack.Count > 100) { undoStack.RemoveAt(0); undoSelected.RemoveAt(0); }
            redoStack.Clear();
            redoSelected.Clear();
        }

        private void Undo()
        {
            if (undoStack.Count == 0) { Log("отменять нечего"); return; }
            var snap = new List<Block>();
            foreach (Block b in blocks) snap.Add(b.Clone());
            redoStack.Add(snap);
            redoSelected.Add(selected);
            int n = undoStack.Count - 1;
            blocks.Clear();
            foreach (Block b in undoStack[n]) blocks.Add(b.Clone());
            selected = Math.Min(n < undoSelected.Count ? undoSelected[n] : -1, blocks.Count - 1);
            undoStack.RemoveAt(n);
            if (n < undoSelected.Count) undoSelected.RemoveAt(n);
            view.Invalidate();
            Log("отмена · блоков: " + blocks.Count);
        }

        private void Redo()
        {
            if (redoStack.Count == 0) { Log("повторять нечего"); return; }
            var snap = new List<Block>();
            foreach (Block b in blocks) snap.Add(b.Clone());
            undoStack.Add(snap);
            undoSelected.Add(selected);
            int n = redoStack.Count - 1;
            blocks.Clear();
            foreach (Block b in redoStack[n]) blocks.Add(b.Clone());
            selected = Math.Min(n < redoSelected.Count ? redoSelected[n] : -1, blocks.Count - 1);
            redoStack.RemoveAt(n);
            if (n < redoSelected.Count) redoSelected.RemoveAt(n);
            view.Invalidate();
            Log("повтор · блоков: " + blocks.Count);
        }

        // ---------- files ----------
        private void SaveMap()
        {
            string name = mapName.Text.Trim();
            if (name.Length == 0) name = "mymap";
            string path = Path.Combine(SafeDir("maps"), name + ".txt");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Yarik Strike map v2: x y z w h d hex rot_y");
            if (hasSpawn) sb.AppendLine("# spawn " + inv(spawn.X) + " " + inv(spawn.Y) + " " + inv(spawn.Z));
            foreach (Block b in blocks)
            {
                sb.AppendLine(inv(b.X) + " " + inv(b.Y) + " " + inv(b.Z) + " " + inv(b.W) + " " + inv(b.H) + " " + inv(b.D) + " " + b.Color + " " + inv(b.Rot));
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            Log("карта сохранена: " + path + " (" + blocks.Count + " блоков)");
            RefreshMaps();
        }

        private static string inv(double v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void LoadSelectedMap()
        {
            if (mapList.SelectedItem == null) { Log("выбери файл в списке"); return; }
            string p = Path.Combine(SafeDir("maps"), mapList.SelectedItem.ToString());
            blocks.Clear();
            selected = -1;
            hasSpawn = false;
            foreach (string raw in File.ReadAllLines(p))
            {
                string ln = raw.Trim();
                if (ln.StartsWith("# spawn"))
                {
                    string[] sp = ln.Substring(6).Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    double sx = spawn.X, sy = spawn.Y, sz = spawn.Z;
                    if (sp.Length >= 3 && double.TryParse(sp[0], NumberStyles.Float, CultureInfo.InvariantCulture, out sx)
                        && double.TryParse(sp[1], NumberStyles.Float, CultureInfo.InvariantCulture, out sy)
                        && double.TryParse(sp[2], NumberStyles.Float, CultureInfo.InvariantCulture, out sz))
                    {
                        spawn = new Vec(sx, sy, sz);
                        hasSpawn = true;
                    }
                    continue;
                }
                if (ln.Length == 0 || ln.StartsWith("#")) continue;
                string[] s = ln.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (s.Length < 7) continue;
                Block b = new Block();
                if (!double.TryParse(s[0], NumberStyles.Float, CultureInfo.InvariantCulture, out b.X)) continue;
                if (!double.TryParse(s[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b.Y)) continue;
                if (!double.TryParse(s[2], NumberStyles.Float, CultureInfo.InvariantCulture, out b.Z)) continue;
                if (!double.TryParse(s[3], NumberStyles.Float, CultureInfo.InvariantCulture, out b.W)) continue;
                if (!double.TryParse(s[4], NumberStyles.Float, CultureInfo.InvariantCulture, out b.H)) continue;
                if (!double.TryParse(s[5], NumberStyles.Float, CultureInfo.InvariantCulture, out b.D)) continue;
                b.Color = s[6];
                if (s.Length >= 8) double.TryParse(s[7], NumberStyles.Float, CultureInfo.InvariantCulture, out b.Rot);
                blocks.Add(b);
            }
            mapName.Text = Path.GetFileNameWithoutExtension(p);
            view.Invalidate();
            Log("загружено: " + p + " (" + blocks.Count + " блоков)");
        }

        private void RefreshMaps()
        {
            mapList.Items.Clear();
            foreach (string f in Directory.GetFiles(SafeDir("maps")))
                mapList.Items.Add(Path.GetFileName(f));
        }

        private void OpenStockMaps()
        {
            using (var f = new StockMapForm(ReadStockMaps(), stockSpawns))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    LoadStockMap(f.ChosenName, f.ChosenBlocks, f.ChosenSpawn);
                }
            }
        }

        internal void LoadStockMap(string name, List<Block> list, Vec? sp)
        {
            PushUndo();
            blocks.Clear();
            blocks.AddRange(list);
            selected = -1;
            if (sp.HasValue) { spawn = sp.Value; hasSpawn = true; }
            mapName.Text = name;
            view.Invalidate();
            Log("открыта оригинальная карта: " + name + " (" + blocks.Count + " блоков) — правь и сохраняй под своим именем");
        }

        private Dictionary<string, List<Block>> ReadStockMaps()
        {
            var res = new Dictionary<string, List<Block>>();
            var spawns = new Dictionary<string, Vec>();
            string path = Path.Combine(projectDir, "main.gd");
            if (!File.Exists(path))
            {
                string alt = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "YarikStrike", "main.gd"));
                if (File.Exists(alt)) path = alt;
            }
            if (!File.Exists(path))
            {
                Log("не найден main.gd — оригинальные карты недоступны");
                return res;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            string cur = null;
            foreach (string raw in lines)
            {
                string ln = raw.Trim();
                Match mfn = Regex.Match(ln, @"^func\s+_map_([a-z0-9_]+)\s*\(");
                if (mfn.Success)
                {
                    cur = mfn.Groups[1].Value;
                    res[cur] = new List<Block>();
                    continue;
                }
                Match msp = Regex.Match(ln, @"^""([a-z0-9_]+)""\s*:\s*return\s*\[(Vector3\([^\]]*)\]");
                if (msp.Success)
                {
                    Match v = Regex.Match(msp.Groups[2].Value, @"Vector3\(\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\)");
                    if (v.Success)
                    {
                        double sx, sy, sz;
                        if (double.TryParse(v.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out sx)
                            && double.TryParse(v.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out sy)
                            && double.TryParse(v.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out sz))
                            spawns[msp.Groups[1].Value] = new Vec(sx, sy, sz);
                    }
                    continue;
                }
                if (cur == null) continue;
                if (!ln.StartsWith("a.append(_b(")) continue;
                Match mb = Regex.Match(ln, @"_b\(\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*""([0-9a-fA-F]+)""\s*\)");
                if (!mb.Success) continue;
                var b = new Block { Color = mb.Groups[7].Value };
                double.TryParse(mb.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b.X);
                double.TryParse(mb.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b.Y);
                double.TryParse(mb.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b.Z);
                double.TryParse(mb.Groups[4].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b.W);
                double.TryParse(mb.Groups[5].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b.H);
                double.TryParse(mb.Groups[6].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b.D);
                res[cur].Add(b);
            }
            foreach (string k in spawns.Keys) stockSpawns[k] = spawns[k];
            return res;
        }

        private readonly Dictionary<string, Vec> stockSpawns = new Dictionary<string, Vec>();

        private void OpenModEditor()
        {
            string mods = Path.Combine(dataDir, "mods");
            try
            {
                Directory.CreateDirectory(mods);
            }
            catch (Exception ex)
            {
                Log("не создать папку модов: " + ex.Message);
                return;
            }
            using (var f = new ModEditorForm(mods))
            {
                f.ShowDialog(this);
            }
            Log("моды сохранены в " + mods + " — игра подхватит их при старте");
        }

        private void OpenCmdEditor()
        {
            try
            {
                Directory.CreateDirectory(SafeDir("mods"));
            }
            catch (Exception ex)
            {
                Log("не создать папку: " + ex.Message);
                return;
            }
            using (var f = new CmdWizardForm(SafeDir("mods")))
            {
                f.ShowDialog(this);
            }
            Log("команды сохранены в cmds.cfg — игра подхватит при старте");
        }

        private void LaunchGame()

        {
            string exe = Path.Combine(projectDir, "YarikStrike.exe");
            if (!File.Exists(exe)) { Log("не найден YarikStrike.exe"); return; }
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = projectDir, UseShellExecute = true });
            Log("игра запущена");
        }

        private void Log(string s)
        {
            if (logBox.Lines.Length > 400) logBox.Clear();
            logBox.AppendText(s + Environment.NewLine);
        }
    }

    internal sealed class ModEditorForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(12, 15, 13);
        private static readonly Color PanelBg = Color.FromArgb(22, 27, 23);
        private static readonly Color LineCol = Color.FromArgb(48, 60, 50);
        private static readonly Color Fg = Color.FromArgb(206, 232, 211);
        private static readonly Color Accent = Color.FromArgb(140, 240, 165);
        private static readonly Color Muted = Color.FromArgb(120, 150, 125);
        private static readonly Color Warn = Color.FromArgb(255, 170, 120);

        private static readonly string[][] Cmds =
        {
            new[] { "god", "" },
            new[] { "noclip", "" },
            new[] { "fly", "" },
            new[] { "bhop", "0|1" },
            new[] { "sv_cheats", "0|1" },
            new[] { "sv_infinite_ammo", "0|1" },
            new[] { "infammo", "0|1" },
            new[] { "mod_dmg", "80" },
            new[] { "mod_nodelay", "0|1" },
            new[] { "mod_inf", "0|1" },
            new[] { "sv_anticheat", "0|1" },
            new[] { "fps_max", "0" },
            new[] { "cl_showfps", "0|1" },
            new[] { "fov", "90" },
            new[] { "sensitivity", "1.0" },
            new[] { "gamemode", "dm|free" },
            new[] { "map", "dust|arena|maze|nuke" },
            new[] { "restart", "" },
            new[] { "bot_add", "" },
            new[] { "bot_kick", "" },
            new[] { "spawn", "cube|companion|barrel|explosive|headcrab|zombie|combine|turret|radio|health|ammo" },
            new[] { "portals", "" },
            new[] { "thirdperson", "" },
            new[] { "tp", "" },
            new[] { "nick", "имя" },
            new[] { "split", "0|1" },
            new[] { "bind", "<клавиша> <команда>" }
        };

        private static readonly string[][] Presets =
        {
            new[] { "бесконечные патроны + быстрый огонь", "sv_infinite_ammo 1\nmod_nodelay 1\nmod_inf 1" },
            new[] { "сильный урон", "mod_dmg 200" },
            new[] { "тренировка с ботами", "mod_inf 1\nbot_add\nbot_add\nbot_add" },
            new[] { "свободный полёт", "god\nnoclip\ngamemode free" },
            new[] { "вид от третьего лица", "thirdperson" },
            new[] { "читерский набор", "sv_cheats 1\ngod\nnoclip\nsv_infinite_ammo 1" },
            new[] { "отключить античит", "sv_anticheat 0" },
            new[] { "портал-пушка на арене", "portals\nmap arena" }
        };

        private readonly string modsDir;
        private readonly ListBox modsList = new ListBox();
        private readonly TextBox nameBox = new TextBox();
        private readonly ListBox stepsList = new ListBox();
        private readonly ComboBox cmdBox = new ComboBox();
        private readonly TextBox argsBox = new TextBox();
        private readonly TextBox freeBox = new TextBox();
        private readonly TextBox preview = new TextBox();
        private readonly Label status = new Label();

        public ModEditorForm(string modsDir)
        {
            this.modsDir = modsDir;
            Directory.CreateDirectory(modsDir);

            Text = "Редактор модов — Yarik Projects";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1000, 680);
            MinimumSize = new Size(860, 560);
            BackColor = Bg;
            ForeColor = Fg;
            Font = new Font("Consolas", 9.5f);
            KeyPreview = true;

            var title = new Label
            {
                Text = "РЕДАКТОР МОДОВ  ·  строки ниже = консольные команды игры",
                Location = new Point(12, 10), AutoSize = true, ForeColor = Accent,
                Font = new Font("Consolas", 11f, FontStyle.Bold)
            };
            Controls.Add(title);

            Controls.Add(new Label { Text = "МОДЫ В ПАПКЕ", Location = new Point(12, 40), AutoSize = true, ForeColor = Accent });
            modsList.Location = new Point(12, 62);
            modsList.Size = new Size(250, 470);
            StyleList(modsList);
            modsList.SelectedIndexChanged += delegate { LoadSelected(); };
            Controls.Add(modsList);

            Controls.Add(MkBtn("ОБНОВИТЬ СПИСОК", 12, 540, 250, 26, Color.FromArgb(26, 32, 28), Fg, delegate { RefreshMods(); }));
            Controls.Add(MkBtn("ОТКРЫТЬ ПАПКУ МОДОВ", 12, 570, 250, 26, Color.FromArgb(26, 32, 28), Fg, delegate
            {
                try { Process.Start("explorer.exe", modsDir); } catch { }
            }));

            Controls.Add(new Label { Text = "ИМЯ ФАЙЛА", Location = new Point(276, 40), AutoSize = true, ForeColor = Accent });
            nameBox.Location = new Point(276, 62);
            nameBox.Size = new Size(250, 24);
            StyleText(nameBox);
            nameBox.Text = "mymod";
            Controls.Add(nameBox);
            Controls.Add(MkBtn("СОХРАНИТЬ", 536, 61, 140, 26, Color.FromArgb(30, 58, 34), Accent, delegate { SaveMod(); }));
            Controls.Add(MkBtn("НОВЫЙ", 686, 61, 110, 26, Color.FromArgb(26, 32, 28), Fg, delegate { NewMod(); }));
            Controls.Add(MkBtn("УДАЛИТЬ ФАЙЛ", 806, 61, 160, 26, Color.FromArgb(48, 26, 26), Color.FromArgb(255, 170, 150), delegate { DeleteMod(); }));

            Controls.Add(new Label { Text = "КОМАНДА (можно писать свою, список — подсказка)", Location = new Point(276, 98), AutoSize = true, ForeColor = Accent });
            cmdBox.Location = new Point(276, 120);
            cmdBox.Size = new Size(230, 24);
            cmdBox.DropDownStyle = ComboBoxStyle.DropDown;
            StyleText(cmdBox);
            foreach (string[] c in Cmds) cmdBox.Items.Add(c[0]);
            cmdBox.Text = "god";
            cmdBox.SelectedIndexChanged += delegate
            {
                int i = cmdBox.SelectedIndex;
                if (i >= 0 && i < Cmds.Length) argsBox.Text = Cmds[i][1];
            };
            Controls.Add(cmdBox);

            Controls.Add(new Label { Text = "ПАРАМЕТРЫ", Location = new Point(516, 98), AutoSize = true, ForeColor = Accent });
            argsBox.Location = new Point(516, 120);
            argsBox.Size = new Size(200, 24);
            StyleText(argsBox);
            Controls.Add(argsBox);
            Controls.Add(MkBtn("ДОБАВИТЬ В МОД", 724, 119, 160, 26, Color.FromArgb(30, 58, 34), Accent, delegate { AddStep(); }));

            stepsList.Location = new Point(276, 158);
            stepsList.Size = new Size(430, 300);
            StyleList(stepsList);
            stepsList.SelectedIndexChanged += delegate { ShowSelectedStep(); };
            stepsList.DoubleClick += delegate { UpdateStep(); };
            Controls.Add(stepsList);

            Controls.Add(MkBtn("↑ ВЫШЕ", 716, 158, 100, 26, Color.FromArgb(26, 32, 28), Fg, delegate { MoveStep(-1); }));
            Controls.Add(MkBtn("↓ НИЖЕ", 824, 158, 100, 26, Color.FromArgb(26, 32, 28), Fg, delegate { MoveStep(1); }));
            Controls.Add(MkBtn("ЗАМЕНИТЬ", 716, 190, 208, 26, Color.FromArgb(26, 32, 28), Fg, delegate { UpdateStep(); }));
            Controls.Add(MkBtn("УБРАТЬ", 716, 222, 208, 26, Color.FromArgb(48, 26, 26), Color.FromArgb(255, 170, 150), delegate { RemoveStep(); }));
            Controls.Add(MkBtn("ОЧИСТИТЬ ВСЁ", 716, 254, 208, 26, Color.FromArgb(48, 26, 26), Color.FromArgb(255, 170, 150), delegate
            {
                if (stepsList.Items.Count == 0) return;
                if (MessageBox.Show("Убрать все команды из мода?", "Моды", MessageBoxButtons.YesNo) == DialogResult.Yes) RefreshPreview();
            }));

            Controls.Add(new Label { Text = "ГОТОВЫЕ НАБОРЫ", Location = new Point(716, 292), AutoSize = true, ForeColor = Accent });
            var presetBox = new ComboBox { Location = new Point(716, 314), Size = new Size(208, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            StyleText(presetBox);
            foreach (string[] p in Presets) presetBox.Items.Add(p[0]);
            presetBox.SelectedIndex = 0;
            Controls.Add(presetBox);
            Controls.Add(MkBtn("ДОБАВИТЬ НАБОР", 716, 346, 208, 26, Color.FromArgb(26, 32, 28), Fg, delegate
            {
                int i = presetBox.SelectedIndex;
                if (i < 0) return;
                AddLines(Presets[i][1]);
                SetStatus("добавлен набор: " + Presets[i][0]);
            }));

            Controls.Add(new Label { Text = "СВОЯ КОМАНДА — пиши как в консоли игры, одна строка = одна команда", Location = new Point(276, 466), AutoSize = true, ForeColor = Accent });
            freeBox.Location = new Point(276, 488);
            freeBox.Size = new Size(690, 62);
            freeBox.Multiline = true;
            freeBox.ScrollBars = ScrollBars.Vertical;
            freeBox.AcceptsReturn = true;
            StyleText(freeBox);
            Controls.Add(freeBox);
            Controls.Add(MkBtn("ДОБАВИТЬ ЭТИ СТРОКИ", 276, 556, 220, 26, Color.FromArgb(30, 58, 34), Accent, delegate { AddFreeLines(); }));

            Controls.Add(new Label { Text = "ФАЙЛ МОДА (что увидит игра)", Location = new Point(276, 590), AutoSize = true, ForeColor = Accent });
            preview.Location = new Point(276, 612);
            preview.Size = new Size(690, 84);
            preview.Multiline = true;
            preview.ReadOnly = true;
            preview.ScrollBars = ScrollBars.Vertical;
            StyleText(preview);
            Controls.Add(preview);

            status.Location = new Point(276, 700);
            status.Size = new Size(690, 22);
            status.ForeColor = Muted;
            status.AutoEllipsis = true;
            Controls.Add(status);

            Controls.Add(MkBtn("ПРОВЕРИТЬ", 12, 700, 130, 26, Color.FromArgb(26, 32, 28), Fg, delegate { ValidateMod(); }));
            Controls.Add(MkBtn("ЗАКРЫТЬ", 154, 700, 108, 26, Color.FromArgb(26, 32, 28), Fg, delegate { Close(); }));

            RefreshMods();
            SetStatus("команд в моде: 0 · всё сохраняется в " + modsDir);
        }

        private static Button MkBtn(string text, int x, int y, int w, int h, Color bg, Color fg, EventHandler handler)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(w, h),
                BackColor = bg, ForeColor = fg, FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = LineCol }
            };
            b.Click += handler;
            return b;
        }

        private static void StyleText(Control c)
        {
            c.BackColor = Color.FromArgb(26, 32, 28);
            c.ForeColor = Fg;
        }

        private static void StyleList(ListBox l)
        {
            l.BackColor = Color.FromArgb(26, 32, 28);
            l.ForeColor = Fg;
            l.BorderStyle = BorderStyle.FixedSingle;
        }

        private void SetStatus(string s)
        {
            status.Text = s;
        }

        private void RefreshMods()
        {
            string keep = modsList.SelectedItem == null ? "" : modsList.SelectedItem.ToString();
            modsList.Items.Clear();
            try
            {
                foreach (string f in Directory.GetFiles(modsDir, "*.txt"))
                    modsList.Items.Add(Path.GetFileName(f));
            }
            catch (Exception ex)
            {
                SetStatus("не прочитать папку: " + ex.Message);
            }
            if (keep.Length > 0)
            {
                for (int i = 0; i < modsList.Items.Count; i++)
                    if (modsList.Items[i].ToString() == keep) { modsList.SelectedIndex = i; break; }
            }
            RefreshPreview();
        }

        private void LoadSelected()
        {
            if (modsList.SelectedItem == null) return;
            string fn = modsList.SelectedItem.ToString();
            string path = Path.Combine(modsDir, fn);
            try
            {
                stepsList.Items.Clear();
                foreach (string raw in File.ReadAllLines(path))
                {
                    string ln = raw.Trim();
                    if (ln.Length == 0 || ln.StartsWith("#")) continue;
                    stepsList.Items.Add(ln);
                }
                nameBox.Text = Path.GetFileNameWithoutExtension(fn);
                RefreshPreview();
                SetStatus("открыт " + fn + " · команд: " + stepsList.Items.Count);
            }
            catch (Exception ex)
            {
                SetStatus("не открыть: " + ex.Message);
            }
        }

        private void NewMod()
        {
            stepsList.Items.Clear();
            nameBox.Text = "mymod";
            RefreshPreview();
            SetStatus("новый мод — добавь команды и сохрани");
        }

        private void AddStep()
        {
            string raw = cmdBox.Text == null ? "" : cmdBox.Text.Trim();
            if (raw.Length == 0) return;
            if (raw.IndexOf(' ') >= 0)
            {
                stepsList.Items.Add(raw);
                RefreshPreview();
                SetStatus("добавлено: " + raw);
                return;
            }
            string arg = argsBox.Text.Trim();
            string line = arg.Length == 0 ? raw : raw + " " + arg;
            stepsList.Items.Add(line);
            RefreshPreview();
            SetStatus("добавлено: " + line);
        }

        private void AddFreeLines()
        {
            if (freeBox.Text.Trim().Length == 0) { SetStatus("впиши строки команд в поле выше"); return; }
            int n = 0;
            foreach (string ln in freeBox.Text.Split('\n'))
            {
                string s = ln.Trim();
                if (s.Length == 0) continue;
                stepsList.Items.Add(s);
                n++;
            }
            freeBox.Text = "";
            RefreshPreview();
            SetStatus("добавлено своих строк: " + n);
        }

        private void AddLines(string block)
        {
            foreach (string ln in block.Split('\n'))
            {
                string s = ln.Trim();
                if (s.Length > 0) stepsList.Items.Add(s);
            }
            RefreshPreview();
        }

        private void ShowSelectedStep()
        {
            if (stepsList.SelectedItem == null) return;
            string line = stepsList.SelectedItem.ToString();
            int sp = line.IndexOf(' ');
            string cmd = sp < 0 ? line : line.Substring(0, sp);
            string arg = sp < 0 ? "" : line.Substring(sp + 1).Trim();
            cmdBox.Text = cmd;
            argsBox.Text = arg;
        }

        private void UpdateStep()
        {
            int i = stepsList.SelectedIndex;
            if (i < 0) { SetStatus("выбери строку в списке"); return; }
            string raw = cmdBox.Text == null ? "" : cmdBox.Text.Trim();
            if (raw.Length == 0) return;
            string line;
            if (raw.IndexOf(' ') >= 0) line = raw;
            else
            {
                string arg = argsBox.Text.Trim();
                line = arg.Length == 0 ? raw : raw + " " + arg;
            }
            stepsList.Items[i] = line;
            stepsList.SelectedIndex = i;
            RefreshPreview();
            SetStatus("строка " + (i + 1) + " заменена");
        }

        private void RemoveStep()
        {
            int i = stepsList.SelectedIndex;
            if (i < 0) { SetStatus("выбери строку в списке"); return; }
            stepsList.Items.RemoveAt(i);
            RefreshPreview();
            SetStatus("строка удалена");
        }

        private void MoveStep(int delta)
        {
            int i = stepsList.SelectedIndex;
            int j = i + delta;
            if (i < 0 || j < 0 || j >= stepsList.Items.Count) return;
            object a = stepsList.Items[i];
            stepsList.Items[i] = stepsList.Items[j];
            stepsList.Items[j] = a;
            stepsList.SelectedIndex = j;
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# yarik strike mod");
            foreach (object o in stepsList.Items) sb.AppendLine(o.ToString());
            preview.Text = sb.ToString();
        }

        private void ValidateMod()
        {
            int ok = 0, unknown = 0;
            foreach (object o in stepsList.Items)
            {
                string line = o.ToString();
                int sp = line.IndexOf(' ');
                string cmd = sp < 0 ? line : line.Substring(0, sp);
                bool known = false;
                for (int i = 0; i < Cmds.Length; i++) if (Cmds[i][0] == cmd) { known = true; break; }
                if (known) ok++; else unknown++;
            }
            if (unknown == 0) SetStatus("всё в порядке: " + ok + " команд понимает игра");
            else SetStatus("распознано " + ok + ", неизвестных " + unknown + " — игра их молча пропустит");
        }

        private void SaveMod()
        {
            string name = nameBox.Text.Trim();
            if (name.Length == 0) { SetStatus("впиши имя файла"); return; }
            foreach (char bad in Path.GetInvalidFileNameChars()) name = name.Replace(bad, '_');
            if (name.EndsWith(".txt")) name = name.Substring(0, name.Length - 4);
            string path = Path.Combine(modsDir, name + ".txt");
            var sb = new StringBuilder();
            sb.AppendLine("# yarik strike mod — " + name);
            sb.AppendLine("# сохранено " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            foreach (object o in stepsList.Items) sb.AppendLine(o.ToString());
            try
            {
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                SetStatus("сохранено: " + path);
                RefreshMods();
                for (int i = 0; i < modsList.Items.Count; i++)
                    if (modsList.Items[i].ToString() == name + ".txt") { modsList.SelectedIndex = i; break; }
            }
            catch (Exception ex)
            {
                SetStatus("не сохранить: " + ex.Message);
            }
        }

        private void DeleteMod()
        {
            if (modsList.SelectedItem == null) { SetStatus("выбери мод в списке слева"); return; }
            string fn = modsList.SelectedItem.ToString();
            if (MessageBox.Show("Удалить " + fn + "?", "Моды", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try
            {
                File.Delete(Path.Combine(modsDir, fn));
                stepsList.Items.Clear();
                SetStatus("удалён: " + fn);
                RefreshMods();
            }
            catch (Exception ex)
            {
                SetStatus("не удалить: " + ex.Message);
            }
        }
    }
}








