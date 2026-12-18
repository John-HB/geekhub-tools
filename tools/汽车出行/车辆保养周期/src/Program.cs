using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Maintenance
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
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "车辆保养周期", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class MaintenanceItem
    {
        public string Name;
        public int Km;
        public int Months;
        public string Note;
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly TextBox model = new TextBox();
        private readonly NumericUpDown currentKm = new NumericUpDown();
        private readonly NumericUpDown lastKm = new NumericUpDown();
        private readonly DateTimePicker lastDate = new DateTimePicker();
        private readonly DataGridView table = new DataGridView();
        private readonly Label error = new Label();
        private readonly Label summary = new Label();
        private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "车辆保养周期");
        private bool loading;

        private static readonly MaintenanceItem[] Items = {
            new MaintenanceItem { Name = "发动机机油", Km = 5000, Months = 6, Note = "以车辆手册为准，全合成可适当延长" },
            new MaintenanceItem { Name = "机油滤清器", Km = 5000, Months = 6, Note = "通常随机油更换" },
            new MaintenanceItem { Name = "空气滤清器", Km = 10000, Months = 12, Note = "多尘环境应缩短周期" },
            new MaintenanceItem { Name = "空调滤清器", Km = 10000, Months = 12, Note = "异味明显时提前检查" },
            new MaintenanceItem { Name = "刹车油", Km = 40000, Months = 24, Note = "检测含水量并按手册更换" },
            new MaintenanceItem { Name = "发动机防冻液", Km = 40000, Months = 24, Note = "检查冰点、液位与渗漏" },
            new MaintenanceItem { Name = "火花塞", Km = 30000, Months = 24, Note = "不同材质周期差异较大" },
            new MaintenanceItem { Name = "变速箱油", Km = 60000, Months = 48, Note = "CVT/DCT/AT 要求不同" },
            new MaintenanceItem { Name = "正时皮带", Km = 80000, Months = 96, Note = "仅适用于皮带车型，断裂风险高" },
            new MaintenanceItem { Name = "轮胎", Km = 50000, Months = 60, Note = "结合老化裂纹、花纹深度判断" }
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "车辆保养周期"; ClientSize = new Size(950, 690);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(820, 600);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "车辆保养周期", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "里程或时间任一先到即提示保养；内置周期仅供参考，请以车辆手册和车况为准。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);

            var l1 = new Label { Text = "车型", Location = new Point(25, 94), AutoSize = true }; model.Location = new Point(72, 88); model.Width = 190; Controls.Add(l1); Controls.Add(model);
            var l2 = new Label { Text = "当前里程（km）", Location = new Point(285, 94), AutoSize = true }; currentKm.Location = new Point(400, 88); currentKm.Width = 110; currentKm.Maximum = 2000000; Controls.Add(l2); Controls.Add(currentKm);
            var l3 = new Label { Text = "上次保养里程", Location = new Point(535, 94), AutoSize = true }; lastKm.Location = new Point(642, 88); lastKm.Width = 110; lastKm.Maximum = 2000000; Controls.Add(l3); Controls.Add(lastKm);
            var l4 = new Label { Text = "上次保养日期", Location = new Point(25, 137), AutoSize = true }; lastDate.Location = new Point(132, 131); lastDate.Width = 130; lastDate.Format = DateTimePickerFormat.Custom; lastDate.CustomFormat = "yyyy-MM-dd"; Controls.Add(l4); Controls.Add(lastDate);
            var calc = MakeButton("检查保养状态", 285, 129, 135, 34); calc.Click += (s, e) => Check();
            var record = MakeButton("记录本次保养", 434, 129, 145, 34); record.Click += RecordDone;
            var save = MakeButton("保存设置", 593, 129, 115, 34); save.Click += (s, e) => SaveSettings();

            summary.Location = new Point(25, 180); summary.Size = new Size(900, 45); summary.Text = "输入车辆信息后点击“检查保养状态”。"; summary.ForeColor = Color.FromArgb(30, 58, 95);
            Controls.Add(summary);

            table.Location = new Point(25, 235); table.Size = new Size(900, 380); table.Font = uiFont;
            table.AutoGenerateColumns = false; table.AllowUserToAddRows = false; table.ReadOnly = true;
            table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "保养项目", Width = 150 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "周期", Width = 125 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "下次里程", Width = 120 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "下次日期", Width = 120 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "状态", Width = 110 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "说明", Width = 250 });
            LayoutSafety.FillLastColumn(table);
            Controls.Add(table);
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(27, 635); Controls.Add(error);
            LoadSettings(); Check();
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private bool ValidateInput()
        {
            error.Text = "";
            if (model.Text.Trim().Length == 0) { error.Text = "请填写车型名称。"; model.BackColor = Color.MistyRose; return false; }
            model.BackColor = Color.White;
            if (currentKm.Value <= 0) { error.Text = "当前里程必须大于 0。"; return false; }
            if (lastKm.Value > currentKm.Value) { error.Text = "上次保养里程不能大于当前里程。"; return false; }
            if (lastDate.Value.Date > DateTime.Today) { error.Text = "上次保养日期不能晚于今天。"; return false; }
            return true;
        }

        private void Check()
        {
            if (!ValidateInput()) return;
            double current = (double)currentKm.Value;
            var rows = Items.Select(item => {
                DateTime nextDate = SafeAddMonths(lastDate.Value.Date, item.Months);
                int remainingKm = (int)Math.Max(0, Math.Ceiling(lastKm.Value + item.Km - currentKm.Value));
                int days = (nextDate - DateTime.Today).Days;
                string status = remainingKm == 0 || days <= 0 ? "应立即保养" : (remainingKm <= 1000 || days <= 30 ? "即将到期" : "正常");
                return new { Item = item, NextDate = nextDate, RemainingKm = remainingKm, Days = days, Status = status };
            }).OrderBy(x => x.Status == "应立即保养" ? 0 : x.Status == "即将到期" ? 1 : 2).ThenBy(x => x.RemainingKm).ToList();
            table.Rows.Clear();
            foreach (var x in rows)
            {
                int i = table.Rows.Add(x.Item.Name, x.Item.Km + " km / " + x.Item.Months + " 个月", (lastKm.Value + x.Item.Km).ToString("N0"), x.NextDate.ToString("yyyy-MM-dd"), x.Status, x.Item.Note);
                table.Rows[i].DefaultCellStyle.BackColor = x.Status == "应立即保养" ? Color.FromArgb(255, 235, 235) : x.Status == "即将到期" ? Color.FromArgb(255, 247, 220) : Color.White;
            }
            int urgent = rows.Count(x => x.Status == "应立即保养"); int soon = rows.Count(x => x.Status == "即将到期");
            summary.Text = urgent > 0 ? string.Format("有 {0} 项已到期，请尽快安排保养。另有 {1} 项将在 1000 km 或 30 天内到期。", urgent, soon) :
                soon > 0 ? string.Format("当前无已到期项目，有 {0} 项即将到期。", soon) : "当前所有项目均在建议周期内。";
        }

        private static DateTime SafeAddMonths(DateTime date, int months)
        {
            try { return date.AddMonths(months); } catch { return date.AddDays(months * 30); }
        }

        private void RecordDone(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;
            if (MessageBox.Show(this, "确认已在当前日期完成常规保养吗？这将把上次保养日期设为今天、里程设为当前里程。", "记录保养", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            lastKm.Value = currentKm.Value; lastDate.Value = DateTime.Today; SaveSettings(); Check(); error.ForeColor = Color.DarkGreen; error.Text = "保养记录已更新并保存。";
        }

        private void SaveSettings()
        {
            if (!ValidateInput()) return;
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllLines(Path.Combine(folder, "settings.txt"), new[] { model.Text.Trim(), currentKm.Value.ToString(CultureInfo.InvariantCulture), lastKm.Value.ToString(CultureInfo.InvariantCulture), lastDate.Value.ToString("yyyy-MM-dd") }, new System.Text.UTF8Encoding(false));
                error.ForeColor = Color.DarkGreen; error.Text = "车辆与保养设置已保存。";
            }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "保存失败：" + ex.Message; }
        }

        private void LoadSettings()
        {
            loading = true;
            try
            {
                string path = Path.Combine(folder, "settings.txt");
                if (File.Exists(path))
                {
                    var lines = File.ReadAllLines(path);
                    if (lines.Length >= 4)
                    {
                        model.Text = lines[0]; decimal km, last;
                        if (decimal.TryParse(lines[1], NumberStyles.Float, CultureInfo.InvariantCulture, out km)) currentKm.Value = km;
                        if (decimal.TryParse(lines[2], NumberStyles.Float, CultureInfo.InvariantCulture, out last)) lastKm.Value = last;
                        DateTime d; if (DateTime.TryParseExact(lines[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d)) lastDate.Value = d;
                    }
                }
            }
            catch (Exception ex) { error.Text = "读取设置失败：" + ex.Message; }
            finally { loading = false; }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!loading && ValidateInput()) SaveSettings();
            uiFont.Dispose(); base.OnFormClosing(e);
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
