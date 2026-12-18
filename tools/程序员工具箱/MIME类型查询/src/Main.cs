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
    Label lblCount;
    // 扩展名|MIME
    static readonly string[][] Data = new string[][] {
        new[]{ "html", "text/html" }, new[]{ "htm", "text/html" }, new[]{ "css", "text/css" },
        new[]{ "csv", "text/csv" }, new[]{ "txt", "text/plain" }, new[]{ "md", "text/markdown" },
        new[]{ "xml", "application/xml" }, new[]{ "js", "text/javascript" }, new[]{ "mjs", "text/javascript" },
        new[]{ "ts", "video/mp2t" }, new[]{ "jsx", "text/jsx" }, new[]{ "json", "application/json" },
        new[]{ "map", "application/json" }, new[]{ "yaml", "application/yaml" }, new[]{ "yml", "application/yaml" },
        new[]{ "toml", "application/toml" }, new[]{ "ini", "text/plain" }, new[]{ "log", "text/plain" },
        new[]{ "rtf", "application/rtf" }, new[]{ "ics", "text/calendar" }, new[]{ "sql", "application/sql" },
        new[]{ "pdf", "application/pdf" }, new[]{ "doc", "application/msword" },
        new[]{ "docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
        new[]{ "xls", "application/vnd.ms-excel" },
        new[]{ "xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
        new[]{ "ppt", "application/vnd.ms-powerpoint" },
        new[]{ "pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation" },
        new[]{ "odt", "application/vnd.oasis.opendocument.text" },
        new[]{ "ods", "application/vnd.oasis.opendocument.spreadsheet" },
        new[]{ "epub", "application/epub+zip" }, new[]{ "mobi", "application/x-mobipocket-ebook" },
        new[]{ "jpg", "image/jpeg" }, new[]{ "jpeg", "image/jpeg" }, new[]{ "png", "image/png" },
        new[]{ "gif", "image/gif" }, new[]{ "webp", "image/webp" }, new[]{ "bmp", "image/bmp" },
        new[]{ "svg", "image/svg+xml" }, new[]{ "ico", "image/vnd.microsoft.icon" },
        new[]{ "tif", "image/tiff" }, new[]{ "tiff", "image/tiff" }, new[]{ "heic", "image/heic" },
        new[]{ "avif", "image/avif" }, new[]{ "psd", "image/vnd.adobe.photoshop" },
        new[]{ "ai", "application/postscript" }, new[]{ "raw", "image/x-raw" },
        new[]{ "mp3", "audio/mpeg" }, new[]{ "wav", "audio/wav" }, new[]{ "ogg", "audio/ogg" },
        new[]{ "oga", "audio/ogg" }, new[]{ "flac", "audio/flac" }, new[]{ "aac", "audio/aac" },
        new[]{ "m4a", "audio/mp4" }, new[]{ "opus", "audio/opus" }, new[]{ "wma", "audio/x-ms-wma" },
        new[]{ "mid", "audio/midi" }, new[]{ "midi", "audio/midi" }, new[]{ "aiff", "audio/aiff" },
        new[]{ "mp4", "video/mp4" }, new[]{ "m4v", "video/x-m4v" }, new[]{ "avi", "video/x-msvideo" },
        new[]{ "mkv", "video/x-matroska" }, new[]{ "mov", "video/quicktime" }, new[]{ "webm", "video/webm" },
        new[]{ "wmv", "video/x-ms-wmv" }, new[]{ "flv", "video/x-flv" }, new[]{ "mpeg", "video/mpeg" },
        new[]{ "mpg", "video/mpeg" }, new[]{ "3gp", "video/3gpp" },
        new[]{ "zip", "application/zip" }, new[]{ "rar", "application/vnd.rar" }, new[]{ "7z", "application/x-7z-compressed" },
        new[]{ "gz", "application/gzip" }, new[]{ "tar", "application/x-tar" }, new[]{ "bz2", "application/x-bzip2" },
        new[]{ "xz", "application/x-xz" }, new[]{ "iso", "application/x-iso9660-image" },
        new[]{ "dmg", "application/x-apple-diskimage" }, new[]{ "jar", "application/java-archive" },
        new[]{ "apk", "application/vnd.android.package-archive" }, new[]{ "msi", "application/x-msdownload" },
        new[]{ "exe", "application/x-msdownload" }, new[]{ "dll", "application/x-msdownload" },
        new[]{ "cab", "application/vnd.ms-cab-compressed" }, new[]{ "deb", "application/vnd.debian.binary-package" },
        new[]{ "rpm", "application/x-rpm" }, new[]{ "bin", "application/octet-stream" },
        new[]{ "woff", "font/woff" }, new[]{ "woff2", "font/woff2" }, new[]{ "ttf", "font/ttf" },
        new[]{ "otf", "font/otf" }, new[]{ "eot", "application/vnd.ms-fontobject" },
        new[]{ "c", "text/x-c" }, new[]{ "cpp", "text/x-c" }, new[]{ "h", "text/x-c" },
        new[]{ "cs", "text/x-csharp" }, new[]{ "go", "text/x-go" }, new[]{ "java", "text/x-java-source" },
        new[]{ "py", "text/x-python" }, new[]{ "rb", "text/x-ruby" }, new[]{ "php", "application/x-httpd-php" },
        new[]{ "rs", "text/rust" }, new[]{ "swift", "text/x-swift" }, new[]{ "kt", "text/x-kotlin" },
        new[]{ "sh", "application/x-sh" }, new[]{ "bat", "application/x-bat" }, new[]{ "ps1", "application/x-powershell" },
        new[]{ "wasm", "application/wasm" }, new[]{ "jsonld", "application/ld+json" },
        new[]{ "webmanifest", "application/manifest+json" },
        new[]{ "xhtml", "application/xhtml+xml" }, new[]{ "rss", "application/rss+xml" },
        new[]{ "atom", "application/atom+xml" },
        new[]{ "geojson", "application/geo+json" }, new[]{ "kml", "application/vnd.google-earth.kml+xml" },
        new[]{ "vcf", "text/vcard" }, new[]{ "vsd", "application/vnd.visio" },
        new[]{ "patch", "text/x-diff" }, new[]{ "diff", "text/x-diff" },
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "MIME类型查询";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "搜索扩展名或MIME（支持反查）：", Left = 12, Top = 14, Width = 220, AutoSize = true };
        txtSearch = new TextBox { Left = 240, Top = 10, Width = 300 };
        lblCount = new Label { Left = 560, Top = 14, Width = 180, ForeColor = Color.Gray, AutoSize = true };
        lblCount.Text = "共 " + Data.Length + " 条";

        lv = new ListView { Left = 12, Top = 44, Width = 724, Height = 490, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = false };
        lv.Columns.Add("扩展名", 120);
        lv.Columns.Add("MIME 类型", 590);
        lv.DoubleClick += (s, e) =>
        {
            if (lv.SelectedItems.Count == 0) return;
            try { Clipboard.SetText(lv.SelectedItems[0].Text); Text = "MIME类型查询（已复制扩展名）"; } catch { }
        };

        Controls.AddRange(new Control[] { l1, txtSearch, lblCount, lv });
        txtSearch.TextChanged += (s, e) => Fill();
        Load += (s, e) => Fill();
    }

    void Fill()
    {
        string q = txtSearch.Text.Trim().ToLower();
        lv.BeginUpdate();
        lv.Items.Clear();
        int n = 0;
        foreach (var row in Data)
        {
            // 同时匹配扩展名与MIME，实现反查
            if (q.Length > 0 && !row[0].ToLower().Contains(q) && !row[1].ToLower().Contains(q)) continue;
            var it = new ListViewItem(new string[] { row[0], row[1] });
            if (q.Length > 0 && row[0].ToLower() == q) it.ForeColor = Color.DarkBlue;
            lv.Items.Add(it);
            n++;
        }
        lv.EndUpdate();
        lblCount.Text = q.Length == 0 ? "共 " + Data.Length + " 条" : "匹配 " + n + " 条";
    }
}
