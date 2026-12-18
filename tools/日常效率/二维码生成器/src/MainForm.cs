using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace QrGenerator
{
    public class MainForm : Form
    {
        private readonly TextBox _txtInput = new TextBox();
        private readonly ComboBox _cboEcc = new ComboBox();
        private readonly TrackBar _trkSize = new TrackBar();
        private readonly Label _lblSize = new Label();
        private readonly Button _btnDark = new Button();
        private readonly Button _btnLight = new Button();
        private readonly CheckBox _chkFit = new CheckBox();
        private readonly Button _btnCopy = new Button();
        private readonly Button _btnSave = new Button();
        private readonly PictureBox _picBox = new PictureBox();
        private readonly Label _lblStatus = new Label();
        private readonly Timer _regenTimer = new Timer(); // 输入防抖 400ms

        private Color _dark = Color.Black;
        private Color _light = Color.White;
        private byte[] _lastPng; // 最近一次生成的 PNG 字节，供保存/复制

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            SetupUi();
            Regenerate();
        }

        private void SetupUi()
        {
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "二维码生成器";
            ClientSize = new Size(700, 470);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            var lblInput = new Label
            {
                Text = "输入内容（支持多行文本 / URL）：",
                Location = new Point(12, 12),
                AutoSize = true
            };

            _txtInput.Location = new Point(12, 34);
            _txtInput.Size = new Size(330, 150);
            _txtInput.Multiline = true;
            _txtInput.ScrollBars = ScrollBars.Vertical;
            _txtInput.TextChanged += (s, e) => RestartRegenTimer();

            var lblEcc = new Label { Text = "纠错级别：", Location = new Point(12, 198), AutoSize = true };
            _cboEcc.Location = new Point(86, 194);
            _cboEcc.Size = new Size(60, 24);
            _cboEcc.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboEcc.Items.AddRange(new object[] { "L", "M", "Q", "H" });
            _cboEcc.SelectedIndex = 1; // 默认 M
            _cboEcc.SelectedIndexChanged += (s, e) => RestartRegenTimer();

            var lblSize = new Label { Text = "模块尺寸：", Location = new Point(156, 198), AutoSize = true };
            _trkSize.Location = new Point(222, 190);
            _trkSize.Size = new Size(96, 32);
            _trkSize.Minimum = 2;
            _trkSize.Maximum = 20;
            _trkSize.Value = 8;
            _trkSize.TickStyle = TickStyle.None;
            _trkSize.ValueChanged += (s, e) => RestartRegenTimer();
            _lblSize.Location = new Point(320, 198);
            _lblSize.AutoSize = true;
            _lblSize.Text = "8";

            var lblDark = new Label { Text = "深色：", Location = new Point(12, 240), AutoSize = true };
            _btnDark.Location = new Point(60, 234);
            _btnDark.Size = new Size(46, 26);
            var lblLight = new Label { Text = "浅色：", Location = new Point(120, 240), AutoSize = true };
            _btnLight.Location = new Point(168, 234);
            _btnLight.Size = new Size(46, 26);
            _btnDark.Click += (s, e) => PickColor(ref _dark, _btnDark);
            _btnLight.Click += (s, e) => PickColor(ref _light, _btnLight);
            UpdateColorButtons();

            _chkFit.Text = "预览缩放适配";
            _chkFit.Location = new Point(12, 274);
            _chkFit.AutoSize = true;
            _chkFit.Checked = true;
            _chkFit.CheckedChanged += (s, e) => UpdateSizeMode();

            _btnCopy.Location = new Point(12, 304);
            _btnCopy.Size = new Size(100, 30);
            _btnCopy.Text = "复制图片";
            _btnCopy.Click += (s, e) => CopyImage();

            _btnSave.Location = new Point(120, 304);
            _btnSave.Size = new Size(100, 30);
            _btnSave.Text = "保存 PNG…";
            _btnSave.Click += (s, e) => SavePng();

            _lblStatus.Location = new Point(12, 348);
            _lblStatus.Size = new Size(330, 18);
            _lblStatus.ForeColor = Color.DimGray;

            _picBox.Location = new Point(360, 34);
            _picBox.Size = new Size(328, 328);
            _picBox.BorderStyle = BorderStyle.FixedSingle;
            _picBox.BackColor = Color.White;
            UpdateSizeMode();

            Controls.AddRange(new Control[]
            {
                lblInput, _txtInput, lblEcc, _cboEcc, lblSize, _trkSize, _lblSize,
                lblDark, _btnDark, lblLight, _btnLight, _chkFit,
                _btnCopy, _btnSave, _lblStatus, _picBox
            });

            _regenTimer.Interval = 400;
            _regenTimer.Tick += (s, e) => { _regenTimer.Stop(); Regenerate(); };
        }

        private void RestartRegenTimer()
        {
            _lblSize.Text = _trkSize.Value.ToString();
            _regenTimer.Stop();
            _regenTimer.Start();
        }

        private void UpdateSizeMode()
        {
            _picBox.SizeMode = _chkFit.Checked ? PictureBoxSizeMode.Zoom : PictureBoxSizeMode.CenterImage;
        }

        private void UpdateColorButtons()
        {
            _btnDark.BackColor = _dark;
            _btnDark.ForeColor = Luminance(_dark) > 0.5 ? Color.Black : Color.White;
            _btnLight.BackColor = _light;
            _btnLight.ForeColor = Luminance(_light) > 0.5 ? Color.Black : Color.White;
        }

        private static double Luminance(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        }

        private void PickColor(ref Color target, Button btn)
        {
            using (var dlg = new ColorDialog { FullOpen = true, Color = target })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    target = dlg.Color;
                    UpdateColorButtons();
                    RestartRegenTimer();
                }
            }
        }

        private QRCoder.QRCodeGenerator.ECCLevel GetEcc()
        {
            switch (_cboEcc.SelectedIndex)
            {
                case 0: return QRCoder.QRCodeGenerator.ECCLevel.L;
                case 2: return QRCoder.QRCodeGenerator.ECCLevel.Q;
                case 3: return QRCoder.QRCodeGenerator.ECCLevel.H;
                default: return QRCoder.QRCodeGenerator.ECCLevel.M;
            }
        }

        private static byte[] Rgba(Color c)
        {
            return new byte[] { c.R, c.G, c.B, 255 };
        }

        private void Regenerate()
        {
            string text = _txtInput.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                SetImage(MakePlaceholder("输入内容后自动生成二维码"));
                _lastPng = null;
                _lblStatus.Text = "等待输入…";
                return;
            }
            try
            {
                using (var gen = new QRCoder.QRCodeGenerator())
                using (var data = gen.CreateQrCode(text, GetEcc()))
                using (var qr = new QRCoder.PngByteQRCode(data))
                {
                    byte[] png = qr.GetGraphic(_trkSize.Value, Rgba(_dark), Rgba(_light), true);
                    _lastPng = png;
                    // Bitmap(Stream) 需要流保持存活，故不 dispose 流（其生命周期随 Bitmap 由 GC 管理）
                    SetImage(new Bitmap(new MemoryStream(png)));
                    _lblStatus.Text = "生成成功（" + Math.Max(1, png.Length / 1024) + " KB）";
                }
            }
            catch
            {
                _lastPng = null;
                SetImage(MakePlaceholder("生成失败：内容可能过长或包含异常数据"));
                _lblStatus.Text = "生成失败";
            }
        }

        private void SetImage(Bitmap bmp)
        {
            Image old = _picBox.Image;
            _picBox.Image = bmp;
            if (old != null) old.Dispose();
        }

        private Bitmap MakePlaceholder(string msg)
        {
            var bmp = new Bitmap(_picBox.Width, _picBox.Height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                using (var f = new Font("Microsoft YaHei UI", 10F))
                using (var b = new SolidBrush(Color.Gray))
                {
                    var sf = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    g.DrawString(msg, f, b, new RectangleF(0, 0, bmp.Width, bmp.Height), sf);
                }
            }
            return bmp;
        }

        private void CopyImage()
        {
            if (_lastPng == null)
            {
                _lblStatus.Text = "当前没有可复制的二维码";
                return;
            }
            try
            {
                Clipboard.SetImage(new Bitmap(new MemoryStream(_lastPng)));
                _lblStatus.Text = "图片已复制到剪贴板";
            }
            catch
            {
                // 剪贴板偶发被其他程序占用
                _lblStatus.Text = "复制失败（剪贴板可能被占用），请重试";
            }
        }

        private void SavePng()
        {
            if (_lastPng == null)
            {
                _lblStatus.Text = "当前没有可保存的二维码";
                return;
            }
            using (var dlg = new SaveFileDialog
            {
                Filter = "PNG 图片|*.png",
                FileName = "qrcode.png",
                DefaultExt = "png"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllBytes(dlg.FileName, _lastPng);
                    _lblStatus.Text = "已保存到 " + dlg.FileName;
                }
                catch (Exception ex)
                {
                    _lblStatus.Text = "保存失败：" + ex.Message;
                }
            }
        }
    }
}
