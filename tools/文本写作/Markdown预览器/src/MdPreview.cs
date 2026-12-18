using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MdPreview
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class MainForm : Form
    {
        TextBox _txtSrc;
        WebBrowser _web;
        Timer _debounce;
        SplitContainer _split;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "Markdown 预览器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1100, 700);

            var menu = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 6, 0, 0) };
            var btnOpen = new Button { Text = "打开 .md", Width = 90, Height = 26 };
            var btnExport = new Button { Text = "导出 HTML", Width = 90, Height = 26 };
            var btnCopy = new Button { Text = "复制 HTML", Width = 90, Height = 26 };
            menu.Controls.AddRange(new Control[] { btnOpen, btnExport, btnCopy });

            _split = new SplitContainer { Dock = DockStyle.Fill};
            SplitterSafety.Set(_split, 540);
            _txtSrc = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 10.5F), WordWrap = false, Text = "# Markdown 预览器\r\n\r\n支持语法子集：**粗体**、*斜体*、`行内代码`\r\n\r\n- 无序列表\r\n- 第二项\r\n\r\n1. 有序列表\r\n2. 第二项\r\n\r\n> 引用块\r\n\r\n| 列A | 列B |\r\n|---|---|\r\n| 1 | 2 |\r\n\r\n```csharp\r\nint x = 1; // 代码块\r\n```\r\n\r\n[链接](https://example.com)  ---\r\n" };
            _web = new WebBrowser { Dock = DockStyle.Fill, AllowNavigation = true };
            _split.Panel1.Controls.Add(_txtSrc);
            _split.Panel2.Controls.Add(_web);

            Controls.Add(_split);
            Controls.Add(menu);

            _debounce = new Timer { Interval = 300 };
            _debounce.Tick += (s, e) => { _debounce.Stop(); Render(); };
            _txtSrc.TextChanged += (s, e) => _debounce.Start();

            btnOpen.Click += (s, e) => Open();
            btnExport.Click += (s, e) => Export(false);
            btnCopy.Click += (s, e) => Export(true);

            Render();
        }

        void Open()
        {
            using (var dlg = new OpenFileDialog { Filter = "Markdown|*.md;*.markdown;*.txt|全部|*.*" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var bytes = File.ReadAllBytes(dlg.FileName);
                    string text;
                    try { text = new UTF8Encoding(false, true).GetString(bytes); }
                    catch { text = Encoding.GetEncoding("GB18030").GetString(bytes); }
                    _txtSrc.Text = text;
                }
                catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
            }
        }

        void Export(bool copy)
        {
            string html = BuildFullHtml(MarkdownToHtml(_txtSrc.Text));
            try
            {
                if (copy)
                {
                    Clipboard.SetText(html);
                    MessageBox.Show("HTML 已复制到剪贴板", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    using (var dlg = new SaveFileDialog { Filter = "HTML 文件|*.html", FileName = "preview.html" })
                    {
                        if (dlg.ShowDialog() != DialogResult.OK) return;
                        File.WriteAllText(dlg.FileName, html, new UTF8Encoding(false));
                        MessageBox.Show("已导出：" + dlg.FileName, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("操作失败：" + ex.Message, "错误"); }
        }

        void Render()
        {
            try { _web.DocumentText = BuildFullHtml(MarkdownToHtml(_txtSrc.Text)); }
            catch { }
        }

        static string BuildFullHtml(string body)
        {
            return "<!DOCTYPE html><html><head><meta charset='utf-8'><style>" +
                   "body{font-family:'Microsoft YaHei UI',sans-serif;max-width:860px;margin:24px auto;padding:0 20px;color:#2c3e50;line-height:1.65}" +
                   "h1,h2,h3{border-bottom:1px solid #e0e4e8;padding-bottom:6px;color:#1a3c6e}" +
                   "code{background:#f2f4f7;padding:1px 5px;border-radius:3px;font-family:Consolas,monospace}" +
                   "pre{background:#282c34;color:#abb2bf;padding:12px;border-radius:6px;overflow:auto}pre code{background:none;color:inherit}" +
                   "blockquote{border-left:4px solid #7fa8d9;margin:0;padding:2px 14px;background:#f5f8fc;color:#51607a}" +
                   "table{border-collapse:collapse}th,td{border:1px solid #ccd4de;padding:5px 12px}th{background:#eef2f7}" +
                   "hr{border:none;border-top:1px solid #d5dbe3}" +
                   "</style></head><body>" + body + "</body></html>";
        }

        // 手写 Markdown → HTML 子集转换
        internal static string MarkdownToHtml(string src)
        {
            var lines = src.Replace("\r\n", "\n").Split('\n');
            var outLines = new StringBuilder();
            bool inCode = false, inQuote = false, inUl = false, inOl = false, inTable = false;
            var codeBuf = new StringBuilder();

            Action CloseLists = () =>
            {
                if (inUl) { outLines.Append("</ul>"); inUl = false; }
                if (inOl) { outLines.Append("</ol>"); inOl = false; }
                if (inQuote) { outLines.Append("</blockquote>"); inQuote = false; }
                if (inTable) { outLines.Append("</tbody></table>"); inTable = false; }
            };

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.TrimStart().StartsWith("```"))
                {
                    if (inCode) { outLines.Append("<pre><code>").Append(Esc(codeBuf.ToString())).Append("</code></pre>"); codeBuf.Clear(); inCode = false; }
                    else { CloseLists(); inCode = true; }
                    continue;
                }
                if (inCode) { codeBuf.Append(line).Append('\n'); continue; }

                string t = line.Trim();
                if (t.Length == 0) { CloseLists(); continue; }

                // 表格
                if (t.Contains("|") && i + 1 < lines.Length && System.Text.RegularExpressions.Regex.IsMatch(lines[i + 1].Trim(), @"^\|?[\s:|-]+\|?[\s:|-]*$") && t.StartsWith("|"))
                {
                    CloseLists();
                    var headCells = SplitRow(t);
                    outLines.Append("<table><thead><tr>");
                    foreach (var c in headCells) outLines.Append("<th>").Append(Inline(c)).Append("</th>");
                    outLines.Append("</tr></thead><tbody>");
                    inTable = true;
                    i++; // 跳过分隔行
                    continue;
                }
                if (inTable && t.StartsWith("|"))
                {
                    var cells = SplitRow(t);
                    outLines.Append("<tr>");
                    foreach (var c in cells) outLines.Append("<td>").Append(Inline(c)).Append("</td>");
                    outLines.Append("</tr>");
                    continue;
                }
                if (inTable) { outLines.Append("</tbody></table>"); inTable = false; }

                // 标题
                if (t.StartsWith("#"))
                {
                    int lv = 0;
                    while (lv < t.Length && t[lv] == '#') lv++;
                    if (lv <= 6 && lv < t.Length && (t[lv] == ' '))
                    {
                        CloseLists();
                        outLines.Append("<h").Append(lv).Append(">").Append(Inline(t.Substring(lv).Trim())).Append("</h").Append(lv).Append(">");
                        continue;
                    }
                }

                // 分隔线
                if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^(-{3,}|\*{3,}|_{3,})$")) { CloseLists(); outLines.Append("<hr>"); continue; }

                // 引用
                if (t.StartsWith(">"))
                {
                    if (!inQuote) { CloseLists(); outLines.Append("<blockquote>"); inQuote = true; }
                    outLines.Append("<p>").Append(Inline(t.Substring(1).Trim())).Append("</p>");
                    continue;
                }

                // 列表
                var mUl = System.Text.RegularExpressions.Regex.Match(t, @"^[-*+]\s+(.*)$");
                var mOl = System.Text.RegularExpressions.Regex.Match(t, @"^\d+[.)]\s+(.*)$");
                if (mUl.Success)
                {
                    if (inOl) { outLines.Append("</ol>"); inOl = false; }
                    if (!inUl) { CloseLists(); outLines.Append("<ul>"); inUl = true; }
                    outLines.Append("<li>").Append(Inline(mUl.Groups[1].Value)).Append("</li>");
                    continue;
                }
                if (mOl.Success)
                {
                    if (inUl) { outLines.Append("</ul>"); inUl = false; }
                    if (!inOl) { CloseLists(); outLines.Append("<ol>"); inOl = true; }
                    outLines.Append("<li>").Append(Inline(mOl.Groups[1].Value)).Append("</li>");
                    continue;
                }

                CloseLists();
                outLines.Append("<p>").Append(Inline(t)).Append("</p>");
            }
            if (inCode) outLines.Append("<pre><code>").Append(Esc(codeBuf.ToString())).Append("</code></pre>");
            CloseLists();
            return outLines.ToString();
        }

        static string[] SplitRow(string row)
        {
            string t = row.Trim();
            if (t.StartsWith("|")) t = t.Substring(1);
            if (t.EndsWith("|")) t = t.Substring(0, t.Length - 1);
            return t.Split('|');
        }

        static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;"); }

        static string Inline(string s)
        {
            string r = Esc(s);
            r = System.Text.RegularExpressions.Regex.Replace(r, @"!\[([^\]]*)\]\(([^)\s]+)\)", m =>
                "<img alt='" + m.Groups[1].Value.Replace("'", "") + "' src='" + m.Groups[2].Value.Replace("'", "%27") + "'>");
            r = System.Text.RegularExpressions.Regex.Replace(r, @"\[([^\]]+)\]\(([^)\s]+)\)", m =>
                "<a href='" + m.Groups[2].Value.Replace("'", "%27") + "'>" + m.Groups[1].Value + "</a>");
            r = System.Text.RegularExpressions.Regex.Replace(r, @"\*\*([^*]+)\*\*", "<b>$1</b>");
            r = System.Text.RegularExpressions.Regex.Replace(r, @"(?<!\*)\*([^*]+)\*(?!\*)", "<i>$1</i>");
            r = System.Text.RegularExpressions.Regex.Replace(r, "`([^`]+)`", "<code>$1</code>");
            return r;
        }
    }
}
