using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace YarikEditor
{
    internal sealed class CmdWizardForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(12, 15, 13);
        private static readonly Color Fg = Color.FromArgb(206, 232, 211);
        private static readonly Color Accent = Color.FromArgb(140, 240, 165);
        private static readonly Color Muted = Color.FromArgb(120, 150, 125);

        private static readonly string Known =
            "help clear status god noclip fly bhop sv_cheats sv_infinite_ammo infammo mod_dmg mod_nodelay mod_inf " +
            "sv_anticheat fps_max cl_showfps fov sensitivity map gamemode restart bot_add bot_kick spawn portals " +
            "thirdperson tp ent_remove_all split bind unbind binds logs logpath nick weapon";

        private readonly string modsDir;
        private readonly string cmdsPath = "cmds.cfg";

        private readonly ListBox list = new ListBox();
        private readonly TextBox nameBox = new TextBox();
        private readonly TextBox paramsBox = new TextBox();
        private readonly TextBox bodyBox = new TextBox();
        private readonly TextBox descBox = new TextBox();
        private readonly Label status = new Label();

        private readonly List<string[]> items = new List<string[]>();

        public CmdWizardForm(string modsDir)
        {
            this.modsDir = modsDir;
            Text = "Редактор консоли — свои команды";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1020, 720);
            MinimumSize = new Size(900, 640);
            BackColor = Bg;
            ForeColor = Fg;
            Font = new Font("Consolas", 9.5f);

            Controls.Add(new Label
            {
                Text = "РЕДАКТОР КОНСОЛИ  ·  свои команды игры с параметрами",
                Location = new Point(12, 10), AutoSize = true, ForeColor = Accent,
                Font = new Font("Consolas", 11f, FontStyle.Bold)
            });

            Controls.Add(new Label { Text = "МОИ КОМАНДЫ", Location = new Point(12, 40), AutoSize = true, ForeColor = Accent });
            list.Location = new Point(12, 62);
            list.Size = new Size(280, 470);
            list.BackColor = Color.FromArgb(26, 32, 28);
            list.ForeColor = Fg;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.SelectedIndexChanged += delegate { SelectItem(); };
            Controls.Add(list);

            Controls.Add(MkBtn("НОВАЯ", 12, 540, 88, 26, Color.FromArgb(26, 32, 28), Fg, delegate { ClearForm(); }));
            Controls.Add(MkBtn("СОХРАНИТЬ", 106, 540, 110, 26, Color.FromArgb(30, 58, 34), Accent, delegate { SaveItem(); }));
            Controls.Add(MkBtn("УДАЛИТЬ", 222, 540, 70, 26, Color.FromArgb(48, 26, 26), Color.FromArgb(255, 170, 150), delegate { DeleteItem(); }));
            Controls.Add(MkBtn("ОТКРЫТЬ ПАПКУ", 12, 570, 280, 26, Color.FromArgb(26, 32, 28), Fg, delegate
            {
                try { System.Diagnostics.Process.Start("explorer.exe", modsDir); } catch { }
            }));

            int x = 308;
            Controls.Add(new Label { Text = "ИМЯ КОМАНДЫ (без пробелов)", Location = new Point(x, 40), AutoSize = true, ForeColor = Accent });
            nameBox.Location = new Point(x, 62);
            nameBox.Size = new Size(300, 24);
            StyleText(nameBox);
            Controls.Add(nameBox);

            Controls.Add(new Label { Text = "ПАРАМЕТРЫ через запятую", Location = new Point(x + 316, 40), AutoSize = true, ForeColor = Accent });
            paramsBox.Location = new Point(x + 316, 62);
            paramsBox.Size = new Size(380, 24);
            StyleText(paramsBox);
            Controls.Add(paramsBox);

            Controls.Add(new Label { Text = "ТЕЛО КОМАНДЫ — строки консоли игры ($имя подставляет параметр)", Location = new Point(x, 96), AutoSize = true, ForeColor = Accent });
            bodyBox.Location = new Point(x, 118);
            bodyBox.Size = new Size(696, 150);
            bodyBox.Multiline = true;
            bodyBox.ScrollBars = ScrollBars.Vertical;
            StyleText(bodyBox);
            Controls.Add(bodyBox);

            Controls.Add(new Label { Text = "ЧТО БУДЕТ ДЕЛАТЬ КОМАНДА — простыми словами (уйдёт нейросети)", Location = new Point(x, 276), AutoSize = true, ForeColor = Accent });
            descBox.Location = new Point(x, 298);
            descBox.Size = new Size(696, 90);
            descBox.Multiline = true;
            descBox.ScrollBars = ScrollBars.Vertical;
            StyleText(descBox);
            Controls.Add(descBox);

            Controls.Add(MkBtn("СОБРАТЬ БЕЗ НЕЙРОСЕТИ", x, 398, 214, 28, Color.FromArgb(26, 32, 28), Fg, delegate { GenerateLocal(); }));
            Controls.Add(MkBtn("ОТПРАВИТЬ НЕЙРОСЕТИ", x + 222, 398, 220, 28, Color.FromArgb(30, 58, 34), Accent, delegate { GenerateAi(); }));
            Controls.Add(MkBtn("ПРОВЕРИТЬ", x + 450, 398, 120, 28, Color.FromArgb(26, 32, 28), Fg, delegate { Validate(); }));

            Controls.Add(new Label { Text = "ИТОГ — что запишется в команду", Location = new Point(x, 434), AutoSize = true, ForeColor = Accent });
            previewBox.Location = new Point(x, 456);
            previewBox.Size = new Size(696, 200);
            previewBox.Multiline = true;
            previewBox.ReadOnly = true;
            previewBox.ScrollBars = ScrollBars.Vertical;
            StyleText(previewBox);
            Controls.Add(previewBox);

            status.Location = new Point(12, 604);
            status.Size = new Size(992, 40);
            status.ForeColor = Muted;
            Controls.Add(status);

            Controls.Add(MkBtn("ПЕРЕЗАГРУЗИТЬ", 12, 650, 160, 26, Color.FromArgb(26, 32, 28), Fg, delegate { LoadItems(); }));
            Controls.Add(MkBtn("ЗАКРЫТЬ", 180, 650, 120, 26, Color.FromArgb(26, 32, 28), Fg, delegate { Close(); }));

            LoadItems();
            SetStatus("команд сохранено: " + items.Count + " · файл: " + cmdsPath);
        }

        private readonly TextBox previewBox = new TextBox();

        private static Button MkBtn(string text, int x, int y, int w, int h, Color bg, Color fg, EventHandler handler)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(w, h),
                BackColor = bg, ForeColor = fg, FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = Color.FromArgb(48, 60, 50) }
            };
            b.Click += handler;
            return b;
        }

        private static void StyleText(Control c)
        {
            c.BackColor = Color.FromArgb(26, 32, 28);
            c.ForeColor = Fg;
        }

        private void SetStatus(string s) { status.Text = s; }

        private string CmdsFile
        {
            get
            {
                string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(Path.Combine(Path.Combine(Path.Combine(baseDir, "Godot"), "app_userdata"), "Yarik Strike"), cmdsPath);
            }
        }

        private static List<string> ParseParams(string text)
        {
            var res = new List<string>();
            foreach (string p in text.Split(','))
            {
                string q = p.Trim();
                if (q.Length > 0) res.Add(q);
            }
            return res;
        }

        private void LoadItems()
        {
            items.Clear();
            list.Items.Clear();
            string path = CmdsFile;
            if (File.Exists(path))
            {
                try
                {
                    string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                    string curName = null, curParams = "", curBody = "", curDesc = "";
                    var body = new List<string>();
                    bool inBody = false;
                    foreach (string raw in lines)
                    {
                        string ln = raw;
                        if (ln.StartsWith("[cmd_"))
                        {
                            if (curName != null) items.Add(new[] { curName, curParams, Join(body), curDesc });
                            curName = null; curParams = ""; curDesc = ""; body.Clear(); inBody = false;
                            continue;
                        }
                        if (inBody)
                        {
                            if (ln == "\"") { inBody = false; continue; }
                            string t = ln;
                            if (t.StartsWith("\"") && t.EndsWith("\"") && t.Length >= 2) t = t.Substring(1, t.Length - 2);
                            body.Add(t.Replace("\\n", "\n").Replace("\\\"", "\""));
                            continue;
                        }
                        int eq = ln.IndexOf('=');
                        if (eq < 0) continue;
                        string key = ln.Substring(0, eq).Trim();
                        string val = ln.Substring(eq + 1).Trim();
                        bool quoted = val.StartsWith("\"") && val.EndsWith("\"") && val.Length >= 2;
                        if (key == "name") curName = quoted ? Unq(val) : val;
                        else if (key == "params") curParams = quoted ? Unq(val) : val;
                        else if (key == "desc") curDesc = quoted ? Unq(val) : val;
                        else if (key == "body")
                        {
                            if (quoted && val.Length >= 2) body.Add(Unq(val));
                            else { inBody = true; }
                        }
                    }
                    if (curName != null) items.Add(new[] { curName, curParams, Join(body), curDesc });
                }
                catch (Exception ex)
                {
                    SetStatus("не прочитать cmds.cfg: " + ex.Message);
                }
            }
            foreach (string[] it in items)
                list.Items.Add(it[0] + (it[1].Length == 0 ? "" : " [" + it[1] + "]"));
        }

        private static string Join(List<string> lines) { return string.Join("\n", lines.ToArray()); }

        private static string Unq(string v)
        {
            string s = v.Substring(1, v.Length - 2);
            return s.Replace("\\n", "\n").Replace("\\\"", "\"");
        }

        private void SelectItem()
        {
            int i = list.SelectedIndex;
            if (i < 0 || i >= items.Count) return;
            nameBox.Text = items[i][0];
            paramsBox.Text = items[i][1];
            bodyBox.Text = items[i][2];
            descBox.Text = items[i][3];
            RefreshPreview();
            SetStatus("открыта команда: " + items[i][0]);
        }

        private void ClearForm()
        {
            list.SelectedIndex = -1;
            nameBox.Text = "";
            paramsBox.Text = "";
            bodyBox.Text = "";
            descBox.Text = "";
            previewBox.Text = "";
            SetStatus("новая команда — заполни поля, потом СОХРАНИТЬ");
        }

        private void SaveItem()
        {
            string name = nameBox.Text.Trim().ToLower();
            name = name.Replace(" ", "_");
            if (name.Length == 0) { SetStatus("впиши имя команды"); return; }
            string body = bodyBox.Text.Trim();
            if (body.Length == 0) { SetStatus("тело команды пустое — напиши хотя бы одну строку консоли"); return; }

            var found = items.FindAll(x => x[0] == name);
            if (found.Count > 0) items.Remove(found[0]);
            items.Add(new[] { name, paramsBox.Text.Trim(), body, descBox.Text.Trim() });

            if (WriteCmdsFile())
            {
                list.Items.Clear();
                foreach (string[] it in items)
                    list.Items.Add(it[0] + (it[1].Length == 0 ? "" : " [" + it[1] + "]"));
                SetStatus("сохранено: " + name + " → " + CmdsFile);
            }
        }

        private bool WriteCmdsFile()
        {
            var sb = new StringBuilder();
            sb.Append("[meta]\n");
            sb.Append("count=" + items.Count + "\n");
            int idx = 0;
            foreach (string[] it in items)
            {
                string sec = "cmd_" + idx;
                idx++;
                sb.Append("[" + sec + "]\n");
                sb.Append("name=\"" + Esc(it[0]) + "\"\n");
                sb.Append("params=\"" + Esc(it[1]) + "\"\n");
                sb.Append("desc=\"" + Esc(it[3]) + "\"\n");
                string[] lines = it[2].Replace("\r\n", "\n").Split('\n');
                if (lines.Length == 1)
                {
                    sb.Append("body=\"" + Esc(lines[0]) + "\"\n");
                }
                else
                {
                    sb.Append("body={\n");
                    foreach (string ln in lines) sb.Append(ln + "\n");
                    sb.Append("}\n");
                }
            }
            try
            {
                string path = CmdsFile;
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex)
            {
                SetStatus("не сохранить: " + ex.Message);
                return false;
            }
        }

        private static string Esc(string v)
        {
            return v.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private void DeleteItem()
        {
            int i = list.SelectedIndex;
            if (i < 0 || i >= items.Count) { SetStatus("выбери команду слева"); return; }
            string nm = items[i][0];
            if (MessageBox.Show("Удалить команду " + nm + "?", "Редактор консоли", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            items.RemoveAt(i);
            if (WriteCmdsFile())
            {
                ClearForm();
                LoadItems();
                SetStatus("удалена: " + nm);
            }
        }

        private void RefreshPreview()
        {
            string name = nameBox.Text.Trim().ToLower().Replace(" ", "_");
            if (name.Length == 0) name = "<имя>";
            var prm = ParseParams(paramsBox.Text);
            var sb = new StringBuilder();
            sb.AppendLine("команда: " + name + (prm.Count == 0 ? "" : " <" + string.Join("> <", prm.ToArray()) + ">"));
            sb.AppendLine();
            sb.AppendLine("чтобы выполнить в консоли игры:");
            sb.AppendLine("  " + name + (prm.Count == 0 ? "" : " " + string.Join(" ", ToStars(prm.Count))));
            sb.AppendLine();
            sb.AppendLine("тело:");
            foreach (string ln in bodyBox.Text.Replace("\r\n", "\n").Split('\n'))
            {
                if (ln.Trim().Length == 0) continue;
                sb.AppendLine("  " + ln.Trim());
            }
            previewBox.Text = sb.ToString();
        }

        private static string[] ToStars(int n)
        {
            var a = new string[n];
            for (int i = 0; i < n; i++) a[i] = "<параметр" + (i + 1) + ">";
            return a;
        }

        private void Validate()
        {
            int ok = 0, unknown = 0;
            var unk = new List<string>();
            foreach (string ln in bodyBox.Text.Replace("\r\n", "\n").Split('\n'))
            {
                string s = ln.Trim();
                if (s.Length == 0 || s.StartsWith("#")) continue;
                string word = s.Split(' ')[0].ToLower();
                if (word.StartsWith("$")) { ok++; continue; }
                if ((" " + Known + " ").Contains(" " + word + " ")) ok++;
                else if (items.Exists(z => z[0] == word)) ok++;
                else { unknown++; unk.Add(word); }
            }
            if (unknown == 0) SetStatus("всё в порядке: " + ok + " строк понимает игра");
            else SetStatus("распознано " + ok + ", неизвестных " + unknown + ": " + string.Join(", ", unk.ToArray()) + " — проверь названия в help");
        }

        private void GenerateLocal()
        {
            string desc = descBox.Text.Trim().ToLower();
            if (desc.Length == 0) { SetStatus("опиши словами, что должна делать команда"); return; }

            string name = nameBox.Text.Trim().ToLower().Replace(" ", "_");
            if (name.Length == 0)
            {
                name = Regex.Replace(desc, "[^a-zа-я0-9]+", "_").Trim('_');
                if (name.Length > 18) name = name.Substring(0, 18);
                if (name.Length == 0) name = "mycmd";
                nameBox.Text = name;
            }

            var lines = new List<string>();
            double dmg = NumberNear(desc, "урон|дамаг|damage");
            double hp = NumberNear(desc, "hp|хп|здоров");
            double spd = NumberNear(desc, "скорост|speed");
            double fovv = NumberNear(desc, "fov|обзор");
            bool wantsStop = desc.Contains("выключ") || desc.Contains("отключ") || desc.Contains("убрать");
            bool wantsOn = desc.Contains("включ") || desc.Contains("дать") || desc.Contains("вруб");

            if (dmg > 0) lines.Add("mod_dmg " + Num(dmg));
            if (hp > 0) lines.Add("god");
            if (spd > 0) { lines.Add("noclip"); lines.Add("fov " + Num(Math.Min(110, 70 + spd))); }
            if (fovv > 0) lines.Add("fov " + Num(fovv));
            if (desc.Contains("патрон") || desc.Contains("ammo")) lines.Add("sv_infinite_ammo " + (wantsStop ? "0" : "1"));
            if (desc.Contains("бог") || desc.Contains("бессмерт")) lines.Add("god");
            if (desc.Contains("полёт") || desc.Contains("летат") || desc.Contains("noclip") || desc.Contains("сквозь стен")) lines.Add("noclip");
            if (desc.Contains("бот") && (wantsStop || desc.Contains("убр") || desc.Contains("удал"))) lines.Add("bot_kick");
            else if (desc.Contains("бот")) { lines.Add("bot_add"); lines.Add("bot_add"); lines.Add("bot_add"); }
            if (desc.Contains("антчит") || desc.Contains("античит")) lines.Add("sv_anticheat " + (wantsStop ? "0" : "1"));
            if (desc.Contains("чит")) lines.Add("sv_cheats " + (wantsOn && !wantsStop ? "1" : "0"));
            if (desc.Contains("fps")) lines.Add("fps_max " + (wantsStop ? "0" : "144"));
            if (desc.Contains("перезапуск") || desc.Contains("рестарт")) lines.Add("restart");
            if (desc.Contains("от третьего") || desc.Contains("третье лицо")) lines.Add("thirdperson");

            if (lines.Count == 0)
            {
                SetStatus("не понял описание — перечисли операции явнее (урон, патроны, noclip, боты, fov, fps…) или отправь нейросети");
                return;
            }

            bodyBox.Text = string.Join("\n", lines.ToArray());
            if (paramsBox.Text.Trim().Length == 0) paramsBox.Text = "";
            RefreshPreview();
            SetStatus("собрано локально: " + lines.Count + " строк · СОХРАНИТЬ — запишет в cmds.cfg");
        }

        private static double NumberNear(string text, string words)
        {
            Match m = Regex.Match(text, "(" + words + ")[^0-9]{0,12}([0-9]+(?:[.,][0-9]+)?)");
            if (m.Success)
            {
                string v = m.Groups[2].Value.Replace(',', '.');
                double d;
                if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
            }
            Match m2 = Regex.Match(text, "([0-9]+(?:[.,][0-9]+)?)\\s*(" + words + ")");
            if (m2.Success)
            {
                string v = m2.Groups[1].Value.Replace(',', '.');
                double d;
                if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
            }
            return 0;
        }

        private static string Num(double d)
        {
            return Math.Abs(d - Math.Round(d)) < 0.0001 ? ((int)Math.Round(d)).ToString() : d.ToString("0.##");
        }

        private void GenerateAi()
        {
            string desc = descBox.Text.Trim();
            if (desc.Length == 0) { SetStatus("опиши словами, что должна делать команда"); return; }

            string prompt =
                "Ты помогаешь собрать консольную команду для игры на Godot. Верни ТОЛЬКО строки консоли игры, без пояснений и без markdown.\n" +
                "Доступные команды: " + Known + "\n" +
                "Правила: одна строка = одна команда; параметры подставляй числом; если нужна переменная, пиши $имя.\n" +
                "Имя команды: " + (nameBox.Text.Trim().Length == 0 ? "(придумай)" : nameBox.Text.Trim()) + "\n" +
                "Параметры: " + (paramsBox.Text.Trim().Length == 0 ? "нет" : paramsBox.Text.Trim()) + "\n" +
                "Что должна делать: " + desc + "\n";

            string answer = AskAi(prompt);
            if (answer == null)
            {
                GenerateLocal();
                return;
            }
            var lines = new List<string>();
            foreach (string raw in answer.Replace("\r\n", "\n").Split('\n'))
            {
                string s = raw.Trim().Trim('`');
                s = s.TrimStart('-', '*', ' ');
                if (s.Length == 0) continue;
                if (s.StartsWith("#")) continue;
                if (s.ToLower().StartsWith("команда")) continue;
                lines.Add(s);
            }
            if (lines.Count == 0)
            {
                SetStatus("нейросеть не вернула строк — собрано локально");
                GenerateLocal();
                return;
            }
            bodyBox.Text = string.Join("\n", lines.ToArray());
            RefreshPreview();
            Validate();
            SetStatus("нейросеть собрала " + lines.Count + " строк · проверь и нажми СОХРАНИТЬ");
        }

        private string AskAi(string prompt)
        {
            string key = Environment.GetEnvironmentVariable("YARIK_AI_KEY");
            string url = Environment.GetEnvironmentVariable("YARIK_AI_URL");
            if (key == null || key.Trim().Length == 0 || url == null || url.Trim().Length == 0)
            {
                SetStatus("ключ нейросети не настроен (YARIK_AI_KEY / YARIK_AI_URL) — собрано локально");
                return null;
            }
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Headers["Authorization"] = "Bearer " + key;
                req.Timeout = 60000;
                string json = "{\"model\":\"" + (Environment.GetEnvironmentVariable("YARIK_AI_MODEL") ?? "GigaChat") + "\",\"messages\":[{\"role\":\"user\",\"content\":\"" + JsEsc(prompt) + "\"}]}";
                byte[] data = Encoding.UTF8.GetBytes(json);
                req.ContentLength = data.Length;
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string body = sr.ReadToEnd();
                    Match m = Regex.Match(body, "\"content\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    if (m.Success) return Regex.Unescape(m.Groups[1].Value);
                    return null;
                }
            }
            catch (Exception ex)
            {
                SetStatus("нейросеть недоступна (" + ex.Message + ") — собрано локально");
                return null;
            }
        }

        private static string JsEsc(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }
    }
}
