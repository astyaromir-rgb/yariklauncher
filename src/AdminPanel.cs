using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace YarikAdminAddon
{
    internal sealed class AdminPanel
    {
        private const string ManifestRepoPath = "https://api.github.com/repos/astyaromir-rgb/yarikstrike/contents/versions.json";

        private TabPage adminTab;
        private ListBox adminVersions;
        private TextBox adminName;
        private TextBox adminNotes;
        private ComboBox adminKind;
        private TextBox txtToken;
        private TextBox txtPushLog;
        private List<string[]> adminData;

        private readonly string baseDir;
        private readonly Func<string, Button> mkBtn;
        private readonly Action<string> log;

        public AdminPanel(string baseDir, Func<string, Button> mkBtn, Action<string> log)
        {
            this.baseDir = baseDir;
            this.mkBtn = mkBtn;
            this.log = log;
        }

        public void Build(TabPage p)
        {
            adminTab = p;

            p.Controls.Add(new Label
            {
                Text = "УПРАВЛЕНИЕ ВЕРСИЯМИ · служебная",
                Location = new Point(10, 8),
                AutoSize = true,
                ForeColor = Color.FromArgb(120, 180, 255)
            });

            adminVersions = new ListBox();
            adminVersions.Location = new Point(10, 30);
            adminVersions.Size = new Size(280, 300);
            adminVersions.BackColor = Color.FromArgb(22, 28, 38);
            adminVersions.ForeColor = Color.FromArgb(220, 232, 245);
            adminVersions.BorderStyle = BorderStyle.FixedSingle;
            adminVersions.DrawMode = DrawMode.OwnerDrawFixed;
            adminVersions.ItemHeight = 20;
            adminVersions.DrawItem += AdminDraw;
            adminVersions.SelectedIndexChanged += delegate { Select(); };
            p.Controls.Add(adminVersions);

            p.Controls.Add(new Label { Text = "название", Location = new Point(300, 30), AutoSize = true, ForeColor = Color.FromArgb(180, 200, 220) });
            adminName = new TextBox();
            adminName.Location = new Point(300, 50);
            adminName.Size = new Size(270, 40);
            adminName.Multiline = true;
            adminName.BackColor = Color.FromArgb(12, 16, 22);
            adminName.ForeColor = Color.FromArgb(220, 232, 245);
            adminName.Font = new Font("Consolas", 9.5f);
            p.Controls.Add(adminName);

            p.Controls.Add(new Label { Text = "changelog", Location = new Point(300, 96), AutoSize = true, ForeColor = Color.FromArgb(180, 200, 220) });
            adminNotes = new TextBox();
            adminNotes.Location = new Point(300, 116);
            adminNotes.Size = new Size(270, 120);
            adminNotes.Multiline = true;
            adminNotes.ScrollBars = ScrollBars.Vertical;
            adminNotes.BackColor = Color.FromArgb(12, 16, 22);
            adminNotes.ForeColor = Color.FromArgb(220, 232, 245);
            adminNotes.Font = new Font("Consolas", 9.5f);
            p.Controls.Add(adminNotes);

            p.Controls.Add(new Label { Text = "статус", Location = new Point(300, 242), AutoSize = true, ForeColor = Color.FromArgb(180, 200, 220) });
            adminKind = new ComboBox();
            adminKind.Location = new Point(300, 262);
            adminKind.Size = new Size(270, 24);
            adminKind.DropDownStyle = ComboBoxStyle.DropDownList;
            adminKind.Items.AddRange(new object[] { "релиз (stable)", "бета (beta)", "ОГРОМНОЕ ОБНОВЛЕНИЕ (huge)" });
            adminKind.SelectedIndex = 0;
            p.Controls.Add(adminKind);

            var bSave = mkBtn("СОХРАНИТЬ");
            bSave.Text = "СОХРАНИТЬ";
            bSave.Location = new Point(300, 294);
            bSave.Size = new Size(270, 28);
            bSave.BackColor = Color.FromArgb(28, 44, 66);
            bSave.ForeColor = Color.FromArgb(120, 180, 255);
            bSave.Click += delegate { Save(); };
            p.Controls.Add(bSave);

            var bReload = mkBtn("ОБНОВИТЬ");
            bReload.Text = "ОБНОВИТЬ СПИСОК";
            bReload.Location = new Point(10, 340);
            bReload.Size = new Size(280, 26);
            bReload.BackColor = Color.FromArgb(22, 28, 38);
            bReload.ForeColor = Color.FromArgb(220, 232, 245);
            bReload.Click += delegate { Load(); };
            p.Controls.Add(bReload);

            var bPush = mkBtn("ЗАЛИТЬ");
            bPush.Text = "ЗАЛИТЬ НА СЕРВЕР";
            bPush.Location = new Point(10, 370);
            bPush.Size = new Size(280, 28);
            bPush.BackColor = Color.FromArgb(30, 52, 44);
            bPush.ForeColor = Color.FromArgb(140, 240, 165);
            bPush.Click += delegate { Push(); };
            p.Controls.Add(bPush);

            var bCheck = mkBtn("ПРОВЕРИТЬ СВЯЗЬ");
            bCheck.Text = "ПРОВЕРИТЬ ТОКЕН И СВЯЗЬ";
            bCheck.Location = new Point(300, 370);
            bCheck.Size = new Size(270, 28);
            bCheck.BackColor = Color.FromArgb(30, 40, 54);
            bCheck.ForeColor = Color.FromArgb(150, 190, 240);
            bCheck.Click += delegate { VerifyConnection(); };
            p.Controls.Add(bCheck);

            p.Controls.Add(new Label { Text = "токен GitHub (один раз)", Location = new Point(10, 404), AutoSize = true, ForeColor = Color.FromArgb(180, 200, 220) });
            txtToken = new TextBox();
            txtToken.Location = new Point(10, 424);
            txtToken.Size = new Size(280, 24);
            txtToken.UseSystemPasswordChar = true;
            txtToken.BackColor = Color.FromArgb(12, 16, 22);
            txtToken.ForeColor = Color.FromArgb(220, 232, 245);
            txtToken.Font = new Font("Consolas", 9f);
            txtToken.Text = LoadToken();
            p.Controls.Add(txtToken);

            txtPushLog = new TextBox();
            txtPushLog.Location = new Point(10, 454);
            txtPushLog.Size = new Size(560, 70);
            txtPushLog.Multiline = true;
            txtPushLog.ReadOnly = true;
            txtPushLog.ScrollBars = ScrollBars.Vertical;
            txtPushLog.BackColor = Color.FromArgb(9, 12, 10);
            txtPushLog.ForeColor = Color.FromArgb(120, 180, 255);
            txtPushLog.Font = new Font("Consolas", 8.5f);
            p.Controls.Add(txtPushLog);

            Load();
        }

        private void AdminDraw(object s, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var v = adminVersions.Items[e.Index] as string[];
            if (v == null) return;

            bool sel = (e.State & DrawItemState.Selected) != 0;
            var back = sel ? Color.FromArgb(40, 58, 86) : Color.FromArgb(22, 28, 38);
            using (var b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);

            var col = KindColor(v[1]);
            int x = e.Bounds.X + 6;

            if (v[1] == "huge")
            {
                using (var c = new SolidBrush(col)) e.Graphics.FillEllipse(c, x, e.Bounds.Y + 5, 10, 10);
                x += 16;
            }
            else if (v[1] == "beta")
            {
                using (var c = new SolidBrush(Color.FromArgb(255, 200, 120)))
                    e.Graphics.DrawString("*", e.Font, c, x, e.Bounds.Y + 2);
                x += 12;
            }

            using (var c = new SolidBrush(col))
                e.Graphics.DrawString(v[0], e.Font, c, x, e.Bounds.Y + 3);
        }

        private static Color KindColor(string kind)
        {
            if (kind == "huge") return Color.FromArgb(90, 165, 255);
            if (kind == "beta") return Color.FromArgb(255, 200, 120);
            return Color.FromArgb(220, 232, 245);
        }

        private string ManifestPath()
        {
            return Path.Combine(baseDir, "versions.json");
        }

        public void Load()
        {
            adminData = new List<string[]>();
            adminVersions.Items.Clear();

            string path = ManifestPath();
            if (!File.Exists(path)) { PushLog("НЕТ ФАЙЛА: " + path); MessageBox.Show(this.adminTab, "нет versions.json по пути " + path, "админка: нет манифеста"); return; }

            string text = File.ReadAllText(path, Encoding.UTF8);
            string pattern = "\\{\\s*\"name\"\\s*:\\s*\"([^\"]*)\"\\s*,\\s*\"channel\"\\s*:\\s*\"([^\"]*)\"\\s*,\\s*\"date\"\\s*:\\s*\"([^\"]*)\"\\s*,\\s*\"notes\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"(?:[^}]*?\"url\"\\s*:\\s*\"([^\"]*)\")?";

            foreach (Match m in Regex.Matches(text, pattern, RegexOptions.Singleline))
            {
                var row = new string[] { m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value, m.Groups[5].Value };
                adminData.Add(row);
                adminVersions.Items.Add(row);
            }

            PushLog("версий для управления: " + adminData.Count);
            if (adminData.Count == 0) { PushLog("ВЕРСИЙ НЕ НАЙДЕНО — формат versions.json не подошёл"); MessageBox.Show(this.adminTab, "в versions.json не найдено ни одной версии.\nФайл: " + path, "админка: список пуст"); }
        }

        private void Select()
        {
            int i = adminVersions.SelectedIndex;
            if (adminData == null || i < 0 || i >= adminData.Count) return;

            var v = adminData[i];
            adminName.Text = v[0];
            adminNotes.Text = v[3].Replace("\\n", "\n").Replace("\\\"", "\"");
            adminKind.SelectedIndex = v[1] == "huge" ? 2 : (v[1] == "beta" ? 1 : 0);
        }

        private void Save()
        {
            try
            {
                int i = adminVersions.SelectedIndex;
                if (adminData == null || i < 0 || i >= adminData.Count)
                {
                    Fail("версия не выбрана", "сначала выбери версию в списке слева, потом меняй название и changelog.");
                    return;
                }

                string name = adminName.Text.Trim();
                if (name.Length == 0)
                {
                    Fail("пустое название", "название версии не может быть пустым.");
                    return;
                }

                string kind = adminKind.SelectedIndex == 2 ? "huge" : (adminKind.SelectedIndex == 1 ? "beta" : "stable");
                adminData[i][0] = name;
                adminData[i][1] = kind;
                adminData[i][3] = adminNotes.Text.Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\"", "\\\"");

                WriteManifest();
                adminVersions.Items[i] = adminData[i];
                adminVersions.Invalidate();
                PushLog("сохранено локально: " + name + " (" + kind + ")");
                log("сохранено: " + name + " (" + kind + ")");
            }
            catch (Exception ex)
            {
                Fail("сохранить не удалось", ex.GetType().Name + ": " + ex.Message + "\n\nфайл: " + ManifestPath());
            }
        }

        private void WriteManifest()
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"product\": \"Yarik Strike\",");
            sb.AppendLine("  \"schema\": 1,");
            sb.AppendLine("  \"updated\": \"" + DateTime.Now.ToString("yyyy-MM-dd") + "\",");
            sb.AppendLine("  \"versions\": [");

            for (int i = 0; i < adminData.Count; i++)
            {
                var v = adminData[i];
                sb.Append("    { \"name\": \"" + v[0] + "\", \"channel\": \"" + v[1] + "\", \"date\": \"" + v[2] + "\", \"notes\": \"" + v[3] + "\", \"url\": \"" + v[4] + "\" }");
                sb.AppendLine(i == adminData.Count - 1 ? "" : ",");
            }

            sb.AppendLine("  ]");
            sb.AppendLine("}");
            File.WriteAllText(ManifestPath(), sb.ToString(), new UTF8Encoding(false));
            log("versions.json обновлён локально");
        }

        private string TokenPath()
        {
            return Path.Combine(baseDir, "admin-token.txt");
        }

        private string LoadToken()
        {
            try
            {
                string p = TokenPath();
                if (File.Exists(p)) return File.ReadAllText(p, Encoding.UTF8).Trim();
            }
            catch { }
            return "";
        }

        private void Push()
        {
            string token = txtToken == null ? "" : txtToken.Text.Trim();
            if (token.Length == 0)
            {
                Fail("нет токена", "в поле токена пусто. вставь токен github с правом repo.\nесли старый отозван — создай новый.");
                return;
            }
            try { File.WriteAllText(TokenPath(), token, new UTF8Encoding(false)); }
            catch (Exception ex) { PushLog("токен не сохранён в файл: " + ex.Message); }

            if (adminData == null || adminData.Count == 0)
            {
                Fail("список версий пуст", "в админке не загружено ни одной версии — заливать нечего.\nнажми «обновить список». файл: " + ManifestPath());
                return;
            }

            try { WriteManifest(); }
            catch (Exception ex)
            {
                Fail("локально не сохранилось", "не удалось записать " + ManifestPath() + "\n" + ex.GetType().Name + ": " + ex.Message);
                return;
            }

            string local;
            try
            {
                local = File.ReadAllText(ManifestPath(), Encoding.UTF8);
                PushLog("локально записано: " + local.Length + " символов");
            }
            catch (Exception ex)
            {
                Fail("файл не читается", ex.Message);
                return;
            }

            try
            {
                string bakDir = Path.Combine(Path.GetDirectoryName(ManifestPath()), "backup");
                Directory.CreateDirectory(bakDir);
                string bakName = "versions-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json";
                File.WriteAllText(Path.Combine(bakDir, bakName), local, new UTF8Encoding(false));
                PushLog("бэкап: backup/" + bakName);
            }
            catch (Exception ex) { PushLog("бэкап не сделан: " + ex.Message); }

            string sha = "";
            PushLog("запрос versions.json с github...");
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(ManifestRepoPath);
                req.UserAgent = "YarikStrikeLauncher";
                req.Headers["Authorization"] = "token " + token;
                req.Timeout = 20000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    var mm = Regex.Match(sr.ReadToEnd(), "\"sha\"\\s*:\\s*\"([a-f0-9]+)\"");
                    if (mm.Success) sha = mm.Groups[1].Value;
                }
            }
            catch (WebException wex) { Fail("github не отдал файл", Describe(wex)); return; }
            catch (Exception ex) { Fail("ошибка чтения с github", ex.Message); return; }

            if (sha.Length == 0)
            {
                Fail("нет sha", "github ответил без sha — файл versions.json не найден или нет прав.");
                return;
            }

            string json = "{" +
                "\"message\":\"versions.json: правка из админки\"," +
                "\"content\":\"" + Convert.ToBase64String(Encoding.UTF8.GetBytes(local)) + "\"," +
                "\"encoding\":\"base64\"," +
                "\"sha\":\"" + sha + "\"}";

            try
            {
                var put = (HttpWebRequest)WebRequest.Create(ManifestRepoPath);
                put.Method = "PUT";
                put.UserAgent = "YarikStrikeLauncher";
                put.ContentType = "application/json; charset=utf-8";
                put.Headers["Authorization"] = "token " + token;
                put.Timeout = 30000;
                byte[] data = Encoding.UTF8.GetBytes(json);
                put.ContentLength = data.Length;
                using (var st = put.GetRequestStream()) st.Write(data, 0, data.Length);
                using (var resp = (HttpWebResponse)put.GetResponse())
                {
                    PushLog("ЗАЛИТО на github: " + (int)resp.StatusCode + " " + resp.StatusDescription);
                }
                log("versions.json залит на GitHub");
                MessageBox.Show(adminTab, "versions.json залит на github.\nверсий: " + adminData.Count, "админка: успех");
            }
            catch (WebException wex) { Fail("github не принял файл", Describe(wex)); }
            catch (Exception ex) { Fail("ошибка заливки", ex.Message); }
        }

        private string Describe(WebException wex)
        {
            if (wex.Status == WebExceptionStatus.NameResolutionFailure) return "нет интернета или dns не отвечает — проверь подключение.";
            if (wex.Status == WebExceptionStatus.Timeout) return "github не ответил вовремя — сеть медленная или что-то блокирует.";
            if (wex.Status == WebExceptionStatus.TrustFailure || wex.Status == WebExceptionStatus.SecureChannelFailure)
                return "проблема с tls/сертификатом — обнови лаунчер или проверь время на пк.";
            var resp = wex.Response as HttpWebResponse;
            if (resp == null) return wex.Message;
            string body = "";
            try { using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) body = sr.ReadToEnd(); } catch { }
            int code = (int)resp.StatusCode;
            if (code == 401) return "http 401: токен неверный или отозван — сделай новый токен.";
            if (code == 403) return "http 403: нет прав. токену нужно право repo (contents: write).\n" + Shorten(body);
            if (code == 404) return "http 404: файл versions.json не найден в репозитории.";
            if (code == 409) return "http 409: файл изменился на github — нажми «обновить список» и повтори.";
            if (code == 422) return "http 422: github отклонил данные.\n" + Shorten(body);
            return "http " + code + ": " + Shorten(body);
        }

        private string Shorten(string v)
        {
            if (v == null) return "";
            v = v.Replace("\r", " ").Replace("\n", " ");
            return v.Length > 300 ? v.Substring(0, 300) : v;
        }

        private void Fail(string title, string text)
        {
            PushLog(title.ToUpper() + ": " + (text == null ? "" : text.Replace("\n", " | ")));
            MessageBox.Show(adminTab, text, "админка: " + title);
        }

        private void VerifyConnection()
        {
            string token = txtToken == null ? "" : txtToken.Text.Trim();
            if (token.Length == 0)
            {
                Fail("нет токена", "в поле токена пусто. вставь токен github с правом repo.");
                return;
            }
            PushLog("проверка токена...");
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/user");
                req.UserAgent = "YarikStrikeLauncher";
                req.Headers["Authorization"] = "token " + token;
                req.Timeout = 15000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string body = sr.ReadToEnd();
                    var mm = Regex.Match(body, "\"login\"\\s*:\\s*\"([^\"]+)\"");
                    string login = mm.Success ? mm.Groups[1].Value : "?";
                    PushLog("токен рабочий: " + login);
                    MessageBox.Show(adminTab, "токен рабочий, пользователь: " + login + "\nсеть есть.", "админка: связь есть");
                }
            }
            catch (WebException wex) { Fail("связь/токен", Describe(wex)); }
            catch (Exception ex) { Fail("проверка связи", ex.Message); }
        }

        private void PushLog(string s)
        {
            if (txtPushLog == null) return;
            if (txtPushLog.Lines.Length > 60) txtPushLog.Clear();
            txtPushLog.AppendText(s + Environment.NewLine);
        }
    }
}
