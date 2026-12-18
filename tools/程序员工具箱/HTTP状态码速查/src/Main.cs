using System;
using System.Drawing;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) =>
            MessageBox.Show("发生错误：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("发生未处理异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    TextBox txtSearch;
    ListView lv;
    // 代码 | 名称 | 中文说明
    static readonly string[][] Data = new string[][] {
        new[]{ "100", "Continue", "继续，客户端应继续发送请求体" },
        new[]{ "101", "Switching Protocols", "切换协议，如升级到 WebSocket" },
        new[]{ "102", "Processing", "处理中，服务器已收到并正在处理" },
        new[]{ "103", "Early Hints", "早期提示，提前告知可预加载资源" },
        new[]{ "200", "OK", "请求成功" },
        new[]{ "201", "Created", "已创建，常见于 POST 创建资源成功" },
        new[]{ "202", "Accepted", "已接受，处理尚未完成（异步任务）" },
        new[]{ "203", "Non-Authoritative Information", "非权威信息，返回的是元数据副本" },
        new[]{ "204", "No Content", "无内容，成功但无返回体（常用于 DELETE）" },
        new[]{ "205", "Reset Content", "重置内容，客户端应重置表单" },
        new[]{ "206", "Partial Content", "部分内容，Range 断点续传成功" },
        new[]{ "207", "Multi-Status", "多状态，WebDAV 批量操作结果" },
        new[]{ "226", "IM Used", "增量修改已应用（Delta 编码）" },
        new[]{ "300", "Multiple Choices", "多种选择，需客户端自行选择地址" },
        new[]{ "301", "Moved Permanently", "永久重定向，搜索引擎更新索引" },
        new[]{ "302", "Found", "临时重定向" },
        new[]{ "303", "See Other", "参见其他，用 GET 访问新地址" },
        new[]{ "304", "Not Modified", "未修改，缓存有效（协商缓存命中）" },
        new[]{ "305", "Use Proxy", "使用代理（已弃用）" },
        new[]{ "307", "Temporary Redirect", "临时重定向，保持原请求方法" },
        new[]{ "308", "Permanent Redirect", "永久重定向，保持原请求方法" },
        new[]{ "400", "Bad Request", "请求参数或格式错误" },
        new[]{ "401", "Unauthorized", "未认证，需要登录或令牌（常与 WWW-Authenticate 搭配）" },
        new[]{ "402", "Payment Required", "需要付款（保留状态码，未启用）" },
        new[]{ "403", "Forbidden", "禁止访问，服务器拒绝执行（权限不足）" },
        new[]{ "404", "Not Found", "资源不存在" },
        new[]{ "405", "Method Not Allowed", "请求方法不被允许" },
        new[]{ "406", "Not Acceptable", "无法满足 Accept 头要求的内容" },
        new[]{ "407", "Proxy Authentication Required", "需要代理认证" },
        new[]{ "408", "Request Timeout", "请求超时，客户端发送过慢" },
        new[]{ "409", "Conflict", "请求冲突，如并发修改或版本冲突" },
        new[]{ "410", "Gone", "资源已永久删除" },
        new[]{ "411", "Length Required", "缺少 Content-Length 头" },
        new[]{ "412", "Precondition Failed", "前置条件失败（If-Match 等）" },
        new[]{ "413", "Payload Too Large", "请求体过大，服务器拒绝处理" },
        new[]{ "414", "URI Too Long", "请求 URL 过长" },
        new[]{ "415", "Unsupported Media Type", "不支持的媒体类型（Content-Type 错误）" },
        new[]{ "416", "Range Not Satisfiable", "请求的范围无法满足" },
        new[]{ "417", "Expectation Failed", "Expect 头要求无法满足" },
        new[]{ "418", "I'm a teapot", "我是一个茶壶（愚人节彩蛋 RFC 2324）" },
        new[]{ "421", "Misdirected Request", "请求被错误路由到不处理该域的服务器" },
        new[]{ "422", "Unprocessable Entity", "无法处理的实体，语义错误（常用于校验失败）" },
        new[]{ "423", "Locked", "资源已锁定（WebDAV）" },
        new[]{ "426", "Upgrade Required", "需要升级协议" },
        new[]{ "428", "Precondition Required", "要求提供前置条件头" },
        new[]{ "429", "Too Many Requests", "请求过多，触发限流（配合 Retry-After）" },
        new[]{ "431", "Request Header Fields Too Large", "请求头字段过大" },
        new[]{ "451", "Unavailable For Legal Reasons", "因法律原因不可用" },
        new[]{ "500", "Internal Server Error", "服务器内部错误（代码异常）" },
        new[]{ "501", "Not Implemented", "功能未实现，服务器不支持该方法" },
        new[]{ "502", "Bad Gateway", "网关错误，上游服务返回无效响应" },
        new[]{ "503", "Service Unavailable", "服务不可用，维护中或过载" },
        new[]{ "504", "Gateway Timeout", "网关超时，上游服务未及时响应" },
        new[]{ "505", "HTTP Version Not Supported", "不支持的 HTTP 版本" },
        new[]{ "507", "Insufficient Storage", "存储空间不足（WebDAV）" },
        new[]{ "508", "Loop Detected", "检测到循环（WebDAV）" },
        new[]{ "511", "Network Authentication Required", "需要网络认证，常见于公共 WiFi 认证页" },
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "HTTP状态码速查";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "搜索：", Left = 12, Top = 14, Width = 50, AutoSize = true };
        txtSearch = new TextBox { Left = 66, Top = 10, Width = 380 };
        var lTip = new Label { Text = "双击行复制「代码 - 名称 中文说明」", Left = 460, Top = 14, Width = 280, ForeColor = Color.Gray, AutoSize = true };

        lv = new ListView { Left = 12, Top = 44, Width = 724, Height = 490, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = false };
        lv.Columns.Add("代码", 70);
        lv.Columns.Add("英文名称", 260);
        lv.Columns.Add("中文说明", 380);
        lv.DoubleClick += (s, e) => CopySel();

        Controls.AddRange(new Control[] { l1, txtSearch, lTip, lv });
        txtSearch.TextChanged += (s, e) => Fill("");
        Load += (s, e) => Fill("");
    }

    void Fill(string _)
    {
        string q = txtSearch.Text.Trim().ToLower();
        lv.BeginUpdate();
        lv.Items.Clear();
        foreach (var row in Data)
        {
            if (q.Length > 0 && !(row[0].Contains(q) || row[1].ToLower().Contains(q) || row[2].Contains(txtSearch.Text.Trim()))) continue;
            var it = new ListViewItem(row);
            int code = int.Parse(row[0]);
            // 类别着色
            if (code < 200) it.ForeColor = Color.RoyalBlue;
            else if (code < 300) it.ForeColor = Color.Green;
            else if (code < 400) it.ForeColor = Color.DarkOrange;
            else if (code < 500) it.ForeColor = Color.Firebrick;
            else it.ForeColor = Color.DarkRed;
            if (code >= 500 && code < 600) it.ForeColor = Color.Purple;
            lv.Items.Add(it);
        }
        lv.EndUpdate();
    }

    void CopySel()
    {
        if (lv.SelectedItems.Count == 0) return;
        var it = lv.SelectedItems[0];
        string s = it.Text + " - " + it.SubItems[1].Text + " " + it.SubItems[2].Text;
        try { Clipboard.SetText(s); } catch { }
        Text = "HTTP状态码速查（已复制：" + s + "）";
    }
}
