using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HttpTester
{
    public class MainForm : Form
    {
        private const int MaxHistory = 50;
        private readonly List<string> _history = new List<string>();

        private ComboBox _cmbMethod;
        private TextBox _txtUrl;
        private Button _btnSend;
        private TextBox _txtTimeout;
        private CheckBox _chkIgnoreCert;
        private TextBox _txtBody;
        private DataGridView _gridHeaders;
        private TabControl _tabs;
        private TextBox _txtResponse;   // 响应体
        private TextBox _txtRespHeaders; // 响应头
        private Label _lblStatus;
        private ComboBox _cmbHistory;
        private Button _btnCopyBody;
        private Button _btnSaveBody;
        private Button _btnAddHeader;
        private Button _btnDelHeader;
        private Button _btnJsonCt;
        private Button _btnFormCt;
        private bool _sending;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "HTTP 接口测试";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(980, 720);
            MinimumSize = new Size(820, 600);
            StartPosition = FormStartPosition.CenterScreen;

            var top = new Panel { Dock = DockStyle.Top, Height = 130, Padding = new Padding(8) };
            var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, WrapContents = false };
            _cmbMethod = new ComboBox { Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbMethod.Items.AddRange(new object[] { "GET", "POST", "PUT", "DELETE", "HEAD", "PATCH" });
            _cmbMethod.SelectedIndex = 0;
            _txtUrl = new TextBox { Width = 560, Left = 90, Top = 3 };
            row1.Controls.Add(_cmbMethod);
            row1.Controls.Add(new Label { Text = "URL:", AutoSize = true, Margin = new Padding(8, 8, 2, 0) });
            row1.Controls.Add(_txtUrl);
            _btnSend = new Button { Text = "发送", Width = 72 };
            _btnSend.Click += OnSend;
            row1.Controls.Add(_btnSend);

            var row2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, WrapContents = false };
            row2.Controls.Add(new Label { Text = "超时(秒):", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtTimeout = new TextBox { Width = 50, Text = "30" };
            row2.Controls.Add(_txtTimeout);
            _chkIgnoreCert = new CheckBox { Text = "忽略证书错误", AutoSize = true, Margin = new Padding(10, 6, 0, 0) };
            row2.Controls.Add(_chkIgnoreCert);
            row2.Controls.Add(new Label { Text = "历史:", AutoSize = true, Margin = new Padding(16, 8, 2, 0) });
            _cmbHistory = new ComboBox { Width = 480, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbHistory.SelectedIndexChanged += (s, e) => RestoreHistory();
            row2.Controls.Add(_cmbHistory);

            _txtBody = new TextBox
            {
                Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both,
                WordWrap = false, Font = new Font("Consolas", 9F), Text = ""
            };
            var bodyGroup = new GroupBox { Text = "请求 Body (POST/PUT/PATCH 时启用)", Dock = DockStyle.Fill };
            bodyGroup.Controls.Add(_txtBody);

            var bodyPanel = new Panel { Dock = DockStyle.Fill };
            bodyPanel.Controls.Add(bodyGroup);
            var bodyBottom = new Panel { Dock = DockStyle.Bottom, Height = 28 };
            var bodyFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            _btnJsonCt = new Button { Text = "插入 Content-Type: application/json", AutoSize = true };
            _btnJsonCt.Click += (s, e) => AddHeader("Content-Type", "application/json");
            _btnFormCt = new Button { Text = "插入 Content-Type: application/x-www-form-urlencoded", AutoSize = true };
            _btnFormCt.Click += (s, e) => AddHeader("Content-Type", "application/x-www-form-urlencoded");
            bodyFlow.Controls.Add(_btnJsonCt);
            bodyFlow.Controls.Add(_btnFormCt);
            bodyBottom.Controls.Add(bodyFlow);
            bodyPanel.Controls.Add(bodyBottom);
            bodyPanel.Controls.Add(bodyGroup);
            bodyGroup.BringToFront();

            // Header 编辑区
            _gridHeaders = new DataGridView
            {
                Dock = DockStyle.Fill, AllowUserToAddRows = true, AllowUserToDeleteRows = true,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle
            };
            _gridHeaders.Columns.Add("key", "Header 名");
            _gridHeaders.Columns.Add("value", "值");
            var gridBtnPanel = new Panel { Dock = DockStyle.Bottom, Height = 30 };
            var gridFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            _btnAddHeader = new Button { Text = "添加行", AutoSize = true };
            _btnAddHeader.Click += (s, e) => _gridHeaders.Rows.Add();
            _btnDelHeader = new Button { Text = "删除选中行", AutoSize = true };
            _btnDelHeader.Click += (s, e) =>
            {
                foreach (DataGridViewRow r in _gridHeaders.SelectedRows)
                    if (!r.IsNewRow) _gridHeaders.Rows.Remove(r);
            };
            gridFlow.Controls.Add(_btnAddHeader);
            gridFlow.Controls.Add(_btnDelHeader);
            gridBtnPanel.Controls.Add(gridFlow);

            var headerGroup = new GroupBox { Text = "请求 Headers", Dock = DockStyle.Fill };
            headerGroup.Controls.Add(_gridHeaders);
            headerGroup.Controls.Add(gridBtnPanel);
            _gridHeaders.BringToFront();

            // 左侧输入（header+body 左右分？这里上下分割）
            var splitInput = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            splitInput.Panel1.Controls.Add(headerGroup);
            splitInput.Panel2.Controls.Add(bodyPanel);
            SplitterSafety.Set(splitInput, 150);

            top.Controls.Add(row1);
            top.Controls.Add(row2);
            row1.BringToFront();

            // 结果区
            _lblStatus = new Label { Text = "就绪", AutoSize = true, Padding = new Padding(4) };
            var statusPanel = new Panel { Dock = DockStyle.Top, Height = 26 };
            statusPanel.Controls.Add(_lblStatus);

            _txtResponse = new TextBox
            {
                Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both, WordWrap = false,
                ReadOnly = true, Font = new Font("Consolas", 9F), BackColor = Color.White
            };
            _txtRespHeaders = new TextBox
            {
                Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both, WordWrap = false,
                ReadOnly = true, Font = new Font("Consolas", 9F), BackColor = Color.White
            };
            _tabs = new TabControl { Dock = DockStyle.Fill };
            var tabBody = new TabPage("响应体");
            tabBody.Controls.Add(_txtResponse);
            var tabHead = new TabPage("响应头");
            tabHead.Controls.Add(_txtRespHeaders);
            _tabs.TabPages.Add(tabBody);
            _tabs.TabPages.Add(tabHead);

            var resultBtnPanel = new Panel { Dock = DockStyle.Bottom, Height = 30 };
            var resultFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            _btnCopyBody = new Button { Text = "复制响应体", AutoSize = true, Enabled = false };
            _btnCopyBody.Click += (s, e) => { Clipboard.SetText(_txtResponse.Text); };
            _btnSaveBody = new Button { Text = "保存响应体到文件", AutoSize = true, Enabled = false };
            _btnSaveBody.Click += OnSaveBody;
            resultFlow.Controls.Add(_btnCopyBody);
            resultFlow.Controls.Add(_btnSaveBody);
            resultBtnPanel.Controls.Add(resultFlow);

            var resultPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
            resultPanel.Controls.Add(_tabs);
            resultPanel.Controls.Add(resultBtnPanel);
            resultPanel.Controls.Add(statusPanel);
            resultBtnPanel.BringToFront();
            statusPanel.BringToFront();

            var splitMain = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            splitMain.Panel1.Controls.Add(splitInput);
            splitMain.Panel2.Controls.Add(resultPanel);
            SplitterSafety.Set(splitMain, 300);

            Controls.Add(splitMain);
            Controls.Add(top);
            top.BringToFront();

            _cmbMethod.SelectedIndexChanged += (s, e) => UpdateBodyEnabled();
            UpdateBodyEnabled();
        }

        private void UpdateBodyEnabled()
        {
            string m = _cmbMethod.Text;
            _txtBody.Enabled = m == "POST" || m == "PUT" || m == "PATCH";
        }

        private void AddHeader(string k, string v)
        {
            foreach (DataGridViewRow r in _gridHeaders.Rows)
            {
                if (r.IsNewRow) continue;
                if (string.Equals(Convert.ToString(r.Cells[0].Value), k, StringComparison.OrdinalIgnoreCase))
                {
                    r.Cells[1].Value = v;
                    return;
                }
            }
            _gridHeaders.Rows.Add(k, v);
        }

        private void OnSend(object sender, EventArgs e)
        {
            if (_sending) return;
            string url = _txtUrl.Text.Trim();
            if (string.IsNullOrEmpty(url))
            {
                MessageBox.Show("请输入 URL", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int timeout;
            if (!int.TryParse(_txtTimeout.Text.Trim(), out timeout) || timeout <= 0)
            {
                MessageBox.Show("超时必须是正整数（秒）", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var headers = new List<Tuple<string, string>>();
            foreach (DataGridViewRow r in _gridHeaders.Rows)
            {
                if (r.IsNewRow) continue;
                var k = Convert.ToString(r.Cells[0].Value);
                var v = Convert.ToString(r.Cells[1].Value);
                if (!string.IsNullOrWhiteSpace(k)) headers.Add(Tuple.Create(k.Trim(), v ?? ""));
            }

            var method = _cmbMethod.Text;
            var body = _txtBody.Enabled ? _txtBody.Text : "";
            _sending = true;
            _btnSend.Enabled = false;
            _lblStatus.Text = "请求中…";

            string ignoreCert = _chkIgnoreCert.Checked ? "1" : "0";
            Task.Run(() => DoRequest(url, method, headers, body, timeout, ignoreCert == "1"))
                .ContinueWith(t => OnRequestDone(t), TaskScheduler.FromCurrentSynchronizationContext());

            AddHistory(url, method, headers, body, timeout, ignoreCert == "1");
        }

        private string DoRequest(string url, string method, List<Tuple<string, string>> headers,
            string body, int timeout, bool ignoreCert)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = method;
                req.Timeout = timeout * 1000;
                req.ReadWriteTimeout = timeout * 1000;
                req.UserAgent = "GeekHub-HttpTester/1.0";
                if (ignoreCert)
                    // 每请求级回调，不影响其他请求，无需恢复全局状态
                    req.ServerCertificateValidationCallback = (a, c, ch, err) => true;
                foreach (var h in headers)
                {
                    if (string.Equals(h.Item1, "Content-Type", StringComparison.OrdinalIgnoreCase))
                        req.ContentType = h.Item2;
                    else if (string.Equals(h.Item1, "Accept", StringComparison.OrdinalIgnoreCase))
                        req.Accept = h.Item2;
                    else if (string.Equals(h.Item1, "User-Agent", StringComparison.OrdinalIgnoreCase))
                        req.UserAgent = h.Item2;
                    else if (string.Equals(h.Item1, "Referer", StringComparison.OrdinalIgnoreCase))
                        req.Referer = h.Item2;
                    else
                        req.Headers[h.Item1] = h.Item2;
                }
                if (method == "POST" || method == "PUT" || method == "PATCH")
                {
                    var data = Encoding.UTF8.GetBytes(body ?? "");
                    req.ContentLength = data.Length;
                    using (var s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                }

                var sw = Stopwatch.StartNew();
                string statusDesc;
                long code;
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    code = (long)resp.StatusCode;
                    statusDesc = resp.StatusDescription;
                    using (var rs = resp.GetResponseStream())
                    using (var ms = new MemoryStream())
                    {
                        rs.CopyTo(ms);
                        sw.Stop();
                        return BuildResult(code, statusDesc, sw.ElapsedMilliseconds,
                            ms.ToArray(), resp.Headers, resp.ContentType);
                    }
                }
            }
            catch (WebException wex)
            {
                var resp = wex.Response as HttpWebResponse;
                if (resp != null)
                {
                    using (var rs = resp.GetResponseStream())
                    using (var ms = new MemoryStream())
                    {
                        rs.CopyTo(ms);
                        return BuildResult((long)resp.StatusCode, resp.StatusDescription, -1,
                            ms.ToArray(), resp.Headers, resp.ContentType);
                    }
                }
                throw;
            }
        }

        private string BuildResult(long code, string desc, long elapsedMs, byte[] bytes,
            WebHeaderCollection respHeaders, string contentType)
        {
            var sbHead = new StringBuilder();
            foreach (var k in respHeaders.AllKeys)
                sbHead.AppendLine(k + ": " + respHeaders[k]);

            var text = TryDecode(bytes, contentType);
            // 简易 JSON 格式化缩进
            string display = text;
            if (LooksLikeJson(text, contentType)) display = FormatJson(text);
            var headerSummary = string.Format("状态码: {0} {1}\r\n总耗时: {2} ms\r\n响应大小: {3} 字节\r\n\r\n",
                code, desc, elapsedMs < 0 ? "(见上方)" : elapsedMs.ToString(), bytes.Length);

            return headerSummary + "-----HEADERS-----\r\n" + sbHead + "-----BODY-----\r\n" + display;
        }

        private static string TryDecode(byte[] bytes, string contentType)
        {
            if (bytes == null || bytes.Length == 0) return "";
            // BOM 判断
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (contentType != null && contentType.ToLower().Contains("charset"))
            {
                try
                {
                    var enc = Encoding.GetEncoding(
                        contentType.Substring(contentType.IndexOf("charset") + 7).Split(new[] { ';', '=' },
                            StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim(' ', '"') ?? "utf-8");
                    return enc.GetString(bytes);
                }
                catch { /* 回退 utf-8 */ }
            }
            return Encoding.UTF8.GetString(bytes);
        }

        private static bool LooksLikeJson(string s, string contentType)
        {
            if (string.IsNullOrEmpty(s)) return false;
            var t = s.TrimStart();
            if (contentType != null && contentType.ToLower().Contains("json")) return true;
            return (t.StartsWith("{") && t.EndsWith("}")) || (t.StartsWith("[") && t.EndsWith("]"));
        }

        // 不引库的简易 JSON 缩进（字符串内部引号与转义感知）
        private static string FormatJson(string json)
        {
            var sb = new StringBuilder();
            int depth = 0;
            bool inStr = false, esc = false;
            foreach (var c in json)
            {
                if (inStr)
                {
                    sb.Append(c);
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') inStr = false;
                    continue;
                }
                if (c == '"') { inStr = true; sb.Append(c); continue; }
                if (c == '{' || c == '[')
                {
                    sb.Append(c);
                    sb.Append("\r\n" + new string(' ', ++depth * 2));
                }
                else if (c == '}' || c == ']')
                {
                    sb.Append("\r\n" + new string(' ', --depth * 2));
                    sb.Append(c);
                }
                else if (c == ',')
                {
                    sb.Append(c);
                    sb.Append("\r\n" + new string(' ', depth * 2));
                }
                else if (c == ':')
                {
                    sb.Append(": ");
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private void OnRequestDone(Task<string> t)
        {
            _sending = false;
            _btnSend.Enabled = true;
            if (t.IsFaulted)
            {
                var ex = t.Exception.GetBaseException();
                string msg;
                if (ex is WebException)
                {
                    msg = "网络请求失败：" + ex.Message
                        + "\n（常见原因：URL 不可达、DNS 解析失败、超时、SSL/TLS 握手失败）";
                }
                else if (ex is UriFormatException)
                    msg = "URL 格式不正确，请以 http:// 或 https:// 开头";
                else
                    msg = "请求异常：" + ex.Message;
                _lblStatus.Text = "失败";
                MessageBox.Show(msg, "请求失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var raw = t.Result;
            // 拆分展示
            int iH = raw.IndexOf("-----HEADERS-----", StringComparison.Ordinal);
            int iB = raw.IndexOf("-----BODY-----", StringComparison.Ordinal);
            _lblStatus.Text = raw.Substring(0, iH).Replace("\r\n", "  ").Trim();
            _txtRespHeaders.Text = raw.Substring(iH + 17, iB - iH - 17).Trim();
            _txtResponse.Text = raw.Substring(iB + 14).TrimStart();
            _btnCopyBody.Enabled = _btnSaveBody.Enabled = _txtResponse.Text.Length > 0;
        }

        private void OnSaveBody(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "所有文件 (*.*)|*.*|文本文件 (*.txt)|*.txt",
                FileName = "response.txt"
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try { File.WriteAllText(dlg.FileName, _txtResponse.Text, Encoding.UTF8); }
                    catch (Exception ex)
                    {
                        MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // 历史：序列化简单字符串，选中回填
        private void AddHistory(string url, string method, List<Tuple<string, string>> headers,
            string body, int timeout, bool ignoreCert)
        {
            var key = method + " " + url;
            _history.RemoveAll(h => h.Split('\u0001')[0] == key);
            _history.Insert(0, string.Join("\u0001", new[]
            {
                key, url, method, timeout.ToString(), ignoreCert ? "1" : "0", body,
                string.Join("\u0002", headers.Select(h => h.Item1 + "\u0003" + h.Item2))
            }));
            if (_history.Count > MaxHistory) _history.RemoveAt(_history.Count - 1);
            _cmbHistory.Items.Clear();
            foreach (var h in _history) _cmbHistory.Items.Add(h.Split('\u0001')[0]);
        }

        private void RestoreHistory()
        {
            if (_cmbHistory.SelectedIndex < 0 || _cmbHistory.SelectedIndex >= _history.Count) return;
            var parts = _history[_cmbHistory.SelectedIndex].Split('\u0001');
            if (parts.Length < 7) return;
            _txtUrl.Text = parts[1];
            _cmbMethod.Text = parts[2];
            _txtTimeout.Text = parts[3];
            _chkIgnoreCert.Checked = parts[4] == "1";
            _txtBody.Text = parts[5].Replace("\u0001", "");
            _gridHeaders.Rows.Clear();
            foreach (var hv in parts[6].Split('\u0002'))
            {
                var kv = hv.Split('\u0003');
                if (kv.Length == 2) _gridHeaders.Rows.Add(kv[0], kv[1]);
            }
            UpdateBodyEnabled();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
        }
    }
}
