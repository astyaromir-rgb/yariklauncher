using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace YarikEditor
{
    internal sealed class StockMapForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(12, 15, 13);
        private static readonly Color Fg = Color.FromArgb(206, 232, 211);
        private static readonly Color Accent = Color.FromArgb(140, 240, 165);

        private readonly ListBox listBox = new ListBox();
        private readonly TextBox nameBox = new TextBox();
        private readonly Label info = new Label();

        private readonly string[] names;
        private readonly Dictionary<string, List<Block>> maps;
        private readonly Dictionary<string, Vec> spawns;

        public string ChosenName { get; private set; }
        public List<Block> ChosenBlocks { get; private set; }
        public Vec? ChosenSpawn { get; private set; }

        public StockMapForm(Dictionary<string, List<Block>> maps, Dictionary<string, Vec> spawns)
        {
            this.maps = maps ?? new Dictionary<string, List<Block>>();
            this.spawns = spawns ?? new Dictionary<string, Vec>();

            var keys = new List<string>(this.maps.Keys);
            keys.Sort();
            names = keys.ToArray();

            Text = "Оригинальные карты";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(520, 460);
            MinimumSize = new Size(460, 400);
            BackColor = Bg;
            ForeColor = Fg;
            Font = new Font("Consolas", 9.5f);

            Controls.Add(new Label
            {
                Text = "ВЫБЕРИ ОРИГИНАЛЬНУЮ КАРТУ",
                Location = new Point(12, 10), AutoSize = true, ForeColor = Accent,
                Font = new Font("Consolas", 11f, FontStyle.Bold)
            });

            listBox.Location = new Point(12, 40);
            listBox.Size = new Size(480, 260);
            listBox.BackColor = Color.FromArgb(26, 32, 28);
            listBox.ForeColor = Fg;
            listBox.BorderStyle = BorderStyle.FixedSingle;
            foreach (string n in names) listBox.Items.Add(n);
            if (listBox.Items.Count > 0) listBox.SelectedIndex = 0;
            listBox.SelectedIndexChanged += delegate { UpdateInfo(); };
            Controls.Add(listBox);

            Controls.Add(new Label { Text = "ИМЯ ДЛЯ ПРАВКИ", Location = new Point(12, 310), AutoSize = true, ForeColor = Accent });
            nameBox.Location = new Point(12, 332);
            nameBox.Size = new Size(480, 24);
            nameBox.BackColor = Color.FromArgb(26, 32, 28);
            nameBox.ForeColor = Fg;
            nameBox.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(nameBox);

            info.Location = new Point(12, 362);
            info.Size = new Size(480, 20);
            info.ForeColor = Color.FromArgb(120, 150, 125);
            Controls.Add(info);

            var open = new Button
            {
                Text = "ОТКРЫТЬ В РЕДАКТОРЕ", Location = new Point(12, 388), Size = new Size(240, 30),
                BackColor = Color.FromArgb(30, 58, 34), ForeColor = Accent, FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = Color.FromArgb(48, 60, 50) }
            };
            open.Click += delegate { Accept(); };
            Controls.Add(open);

            var copy = new Button
            {
                Text = "КОПИЯ + ОТКРЫТЬ", Location = new Point(260, 388), Size = new Size(232, 30),
                BackColor = Color.FromArgb(26, 32, 28), ForeColor = Fg, FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = Color.FromArgb(48, 60, 50) }
            };
            copy.Click += delegate { AcceptCopy(); };
            Controls.Add(copy);

            UpdateInfo();
        }

        private string SelectedName
        {
            get { return listBox.SelectedItem == null ? "" : listBox.SelectedItem.ToString(); }
        }

        private void UpdateInfo()
        {
            string n = SelectedName;
            if (n.Length == 0) { info.Text = "нет доступных карт"; return; }
            int cnt = maps.ContainsKey(n) ? maps[n].Count : 0;
            info.Text = "блоков: " + cnt + " · спавн: " + (spawns.ContainsKey(n) ? "свой" : "по умолчанию");
            if (nameBox.Text.Trim().Length == 0) nameBox.Text = n;
        }

        private void Accept()
        {
            string n = SelectedName;
            if (n.Length == 0) { info.Text = "выбери карту"; return; }
            ChosenName = nameBox.Text.Trim().Length == 0 ? n : nameBox.Text.Trim();
            ChosenBlocks = CloneBlocks(n);
            Vec sp;
            ChosenSpawn = spawns.TryGetValue(n, out sp) ? sp : (Vec?)null;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void AcceptCopy()
        {
            string n = SelectedName;
            if (n.Length == 0) { info.Text = "выбери карту"; return; }
            string baseName = nameBox.Text.Trim();
            if (baseName.Length == 0 || baseName == n) baseName = n + "_my";
            ChosenName = baseName;
            ChosenBlocks = CloneBlocks(n);
            Vec sp;
            ChosenSpawn = spawns.TryGetValue(n, out sp) ? sp : (Vec?)null;
            DialogResult = DialogResult.OK;
            Close();
        }

        private List<Block> CloneBlocks(string n)
        {
            var res = new List<Block>();
            if (!maps.ContainsKey(n)) return res;
            foreach (Block b in maps[n]) res.Add(b.Clone());
            return res;
        }
    }
}
