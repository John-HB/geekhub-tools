using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ExifViewer
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }
        private static void ShowError(Exception ex)
        {
            MessageBox.Show("读取失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "照片EXIF查看器", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly ListView list = new ListView();
        private readonly Label info = new Label();
        private readonly Label error = new Label();
        private Image image;
        private string imagePath;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "照片EXIF查看器"; ClientSize = new Size(800, 560);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(640, 430);
            BackColor = Color.FromArgb(247, 249, 252);

            var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, Padding = new Padding(16, 12, 16, 8) };
            var open = new Button { Text = "选择照片", Location = new Point(16, 12), Size = new Size(100, 34), Font = uiFont, FlatStyle = FlatStyle.System };
            open.Click += Open;
            var copy = new Button { Text = "复制全部", Location = new Point(128, 12), Size = new Size(100, 34), Font = uiFont, FlatStyle = FlatStyle.System };
            copy.Click += CopyAll;
            var hint = new Label { Text = "只读取拍摄信息，不会修改或上传照片", AutoSize = true, Location = new Point(255, 21), ForeColor = Color.FromArgb(80, 90, 105) };
            top.Controls.AddRange(new Control[] { open, copy, hint }); Controls.Add(top);

            info.Dock = DockStyle.Top; info.Height = 40; info.Text = "尚未打开照片"; info.Padding = new Padding(16, 8, 8, 4);
            info.BackColor = Color.FromArgb(235, 242, 252); Controls.Add(info);
            error.Dock = DockStyle.Bottom; error.Height = 28; error.ForeColor = Color.Red; error.Padding = new Padding(16, 4, 8, 2); Controls.Add(error);

            list.Dock = DockStyle.Fill; list.View = System.Windows.Forms.View.Details; list.FullRowSelect = true; list.GridLines = true;
            list.Columns.Add("拍摄参数", 170); list.Columns.Add("内容", 540); list.Font = uiFont;
            LayoutSafety.FillLastColumn(list);
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable; Controls.Add(list);
top.BringToFront(); // 修正停靠顺序
info.BringToFront(); // 修正停靠顺序
list.BringToFront(); // 修正停靠顺序
            list.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
            AllowDrop = true; DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) => { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null && f.Length > 0) LoadPhoto(f[0]); };
        }

        private void Open(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog { Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff|所有文件|*.*" })
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadPhoto(dlg.FileName);
        }

        private void LoadPhoto(string path)
        {
            error.Text = "";
            Image next = null;
            try
            {
                using (var source = Image.FromFile(path)) next = new Bitmap(source);
                var items = next.PropertyItems.ToList();
                var old = image; image = next; imagePath = path;
                list.BeginUpdate(); list.Items.Clear();
                if (items.Count == 0)
                {
                    list.Items.Add(new ListViewItem(new[] { "EXIF 状态", "该图片不包含 EXIF 拍摄信息，可能已被编辑软件移除。" }));
                    info.Text = Path.GetFileName(path) + "（未检测到 EXIF）";
                }
                else
                {
                    AddRow("拍摄时间", GetText(items, 0x9003));
                    AddRow("相机厂商", GetText(items, 0x010F));
                    AddRow("相机型号", GetText(items, 0x0110));
                    AddRow("焦距", FormatLength(items, 0x920A));
                    AddRow("光圈", FormatAperture(items, 0x829D));
                    AddRow("快门", FormatExposure(items, 0x829A));
                    AddRow("ISO 感光度", GetText(items, 0x8827));
                    AddRow("曝光补偿", FormatBias(items, 0x9204));
                    AddRow("方向", GetText(items, 0x0112));
                    string gps = ReadGps(items);
                    AddRow("GPS 位置", string.IsNullOrEmpty(gps) ? "未记录" : gps);
                    AddRow("原始 EXIF 字段数", items.Count.ToString());
                    info.Text = string.Format("{0}　｜　{1} × {2} px　｜　共 {3} 个 EXIF 字段", Path.GetFileName(path), image.Width, image.Height, items.Count);
                }
                list.EndUpdate();
                if (old != null) old.Dispose();
            }
            catch (Exception ex)
            {
                list.EndUpdate();
                if (next != null) next.Dispose();
                error.Text = "无法读取图片：" + ex.Message;
            }
        }

        private void AddRow(string key, string value)
        {
            list.Items.Add(new ListViewItem(new[] { key, string.IsNullOrWhiteSpace(value) ? "未记录" : value }));
        }

        private static PropertyItem Find(System.Collections.Generic.List<PropertyItem> items, int id)
        {
            return items.FirstOrDefault(p => p.Id == id);
        }

        private static string GetText(System.Collections.Generic.List<PropertyItem> items, int id)
        {
            var p = Find(items, id); if (p == null) return "";
            if (p.Type == 2) return Encoding.ASCII.GetString(p.Value).TrimEnd('\0', ' ', '\r', '\n');
            if (p.Type == 3 && p.Value.Length >= 2) return BitConverter.ToUInt16(p.Value, 0).ToString(CultureInfo.InvariantCulture);
            if (p.Type == 4 && p.Value.Length >= 4) return BitConverter.ToUInt32(p.Value, 0).ToString(CultureInfo.InvariantCulture);
            return BitConverter.ToString(p.Value);
        }

        private static uint ReadNumber(System.Collections.Generic.List<PropertyItem> items, int id)
        {
            var p = Find(items, id); if (p == null || p.Value.Length < 4) return 0;
            return p.Type == 3 ? BitConverter.ToUInt16(p.Value, 0) : BitConverter.ToUInt32(p.Value, 0);
        }

        private static double Rational(byte[] b, int offset)
        {
            if (b.Length < offset + 8) return 0;
            uint n = BitConverter.ToUInt32(b, offset), d = BitConverter.ToUInt32(b, offset + 4);
            return d == 0 ? 0 : (double)n / d;
        }

        private static string FormatLength(System.Collections.Generic.List<PropertyItem> items, int id)
        {
            var p = Find(items, id); if (p == null) return "";
            double v = p.Type == 5 ? Rational(p.Value, 0) : ReadNumber(items, id);
            return v > 0 ? v.ToString("0.##") + " mm" : "";
        }

        private static string FormatAperture(System.Collections.Generic.List<PropertyItem> items, int id)
        {
            var p = Find(items, id); if (p == null) return "";
            double v = p.Type == 5 ? Rational(p.Value, 0) : ReadNumber(items, id);
            return v > 0 ? "f/" + v.ToString("0.##") : "";
        }

        private static string FormatExposure(System.Collections.Generic.List<PropertyItem> items, int id)
        {
            var p = Find(items, id); if (p == null) return "";
            double v = p.Type == 5 ? Rational(p.Value, 0) : ReadNumber(items, id);
            if (v <= 0) return "";
            return v < 1 ? "1/" + (1.0 / v).ToString("0.##") + " 秒" : v.ToString("0.##") + " 秒";
        }

        private static string FormatBias(System.Collections.Generic.List<PropertyItem> items, int id)
        {
            var p = Find(items, id); if (p == null) return "";
            double v = p.Type == 10 ? (p.Value.Length >= 4 ? BitConverter.ToInt32(p.Value, 0) / 1000.0 : 0) : (p.Type == 5 ? Rational(p.Value, 0) : 0);
            return v > 0 ? "+" + v.ToString("0.##") + " EV" : v.ToString("0.##") + " EV";
        }

        private static string ReadGps(System.Collections.Generic.List<PropertyItem> items)
        {
            var lat = Find(items, 0x0002); var lon = Find(items, 0x0004);
            var latRef = GetText(items, 0x0001); var lonRef = GetText(items, 0x0003);
            if (lat == null || lon == null || lat.Type != 5 || lon.Type != 5 || lat.Value.Length < 24 || lon.Value.Length < 24) return "";
            double la = Rational(lat.Value, 0) + Rational(lat.Value, 8) / 60.0 + Rational(lat.Value, 16) / 3600.0;
            double lo = Rational(lon.Value, 0) + Rational(lon.Value, 8) / 60.0 + Rational(lon.Value, 16) / 3600.0;
            if (latRef.StartsWith("S", StringComparison.OrdinalIgnoreCase)) la = -la;
            if (lonRef.StartsWith("W", StringComparison.OrdinalIgnoreCase)) lo = -lo;
            return string.Format(CultureInfo.InvariantCulture, "{0:0.000000}, {1:0.000000}（{2}）", la, lo, latRef + lonRef);
        }

        private void CopyAll(object sender, EventArgs e)
        {
            if (list.Items.Count == 0) { error.Text = "请先打开一张照片。"; return; }
            var sb = new StringBuilder();
            foreach (ListViewItem item in list.Items) sb.AppendLine(item.SubItems[0].Text + "：" + item.SubItems[1].Text);
            try { Clipboard.SetText(sb.ToString()); error.ForeColor = Color.DarkGreen; error.Text = "已复制全部 EXIF 信息。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (image != null) image.Dispose(); uiFont.Dispose(); base.OnFormClosed(e);
        }
    }
}
