using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ExchangeCalc
{
    // 汇率条目：rate = 1 单位外币兑人民币
    public class RateItem
    {
        public string Code, Name;
        public double Rate;
        public bool IsDefault; // 未修改过则为默认参考值
    }

    public class RateStore
    {
        public List<RateItem> Items = new List<RateItem>();
        public bool UsingDefault = true;

        public static string Dir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "汇率换算器");
        }

        static readonly string[] DefCodes = { "CNY", "USD", "EUR", "JPY", "GBP", "HKD", "KRW", "SGD", "AUD", "CAD", "CHF", "MOP", "TWD", "THB", "MYR", "RUB" };
        static readonly string[] DefNames = { "人民币", "美元", "欧元", "日元", "英镑", "港币", "韩元", "新加坡元", "澳大利亚元", "加拿大元", "瑞士法郎", "澳门元", "新台币", "泰铢", "马来西亚林吉特", "俄罗斯卢布" };
        static readonly double[] DefRates = { 1, 7.10, 7.70, 0.047, 9.00, 0.91, 0.0051, 5.30, 4.70, 5.20, 7.90, 0.88, 0.22, 0.20, 1.55, 0.078 };

        public RateStore()
        {
            for (int i = 0; i < DefCodes.Length; i++)
                Items.Add(new RateItem { Code = DefCodes[i], Name = DefNames[i], Rate = DefRates[i], IsDefault = true });
            TryLoad();
        }

        void TryLoad()
        {
            try
            {
                string path = Path.Combine(Dir(), "rates.csv");
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 2) return;
                var list = new List<RateItem>();
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    var parts = lines[i].Split(',');
                    if (parts.Length < 3) continue;
                    double r;
                    if (!double.TryParse(parts[2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out r) || r <= 0) continue;
                    list.Add(new RateItem { Code = parts[0].Trim(), Name = parts[1].Trim(), Rate = r, IsDefault = false });
                }
                if (list.Count > 0) { Items = list; UsingDefault = false; }
            }
            catch { /* 读取失败则使用默认值 */ }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                string path = Path.Combine(Dir(), "rates.csv");
                var sb = new StringBuilder();
                sb.AppendLine("code,name,cny_per_1_unit");
                // 每行: 代码,名称,1单位该币种兑人民币
                foreach (var it in Items)
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", Csv(it.Code), Csv(it.Name), it.Rate.ToString("0.########", CultureInfo.InvariantCulture)));
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                UsingDefault = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存汇率表失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static string Csv(string s)
        {
            if (s != null && (s.Contains(",") || s.Contains("\""))) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s ?? "";
        }

        public RateItem Find(string code)
        {
            foreach (var it in Items) if (it.Code == code) return it;
            return null;
        }

        // 换算：amount 源币种 → 目标币种
        public double Convert(double amount, string from, string to)
        {
            var f = Find(from); var t = Find(to);
            if (f == null || t == null) return double.NaN;
            double cny = amount * f.Rate;
            return cny / t.Rate;
        }
    }

    public class MainForm : Form
    {
        RateStore store;
        TextBox txtAmount;
        ComboBox cbFrom, cbTo;
        Label lblResult, lblStamp;

        public MainForm()
        {
            Text = "汇率换算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 380);
            MinimumSize = new Size(520, 340);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            store = new RateStore();

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            txtAmount = new TextBox { Text = "100", Width = 180 };
            cbFrom = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            cbTo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            foreach (var it in store.Items)
            {
                cbFrom.Items.Add(it.Code + " " + it.Name);
                cbTo.Items.Add(it.Code + " " + it.Name);
            }
            cbFrom.SelectedIndex = Math.Min(1, cbFrom.Items.Count - 1);
            cbTo.SelectedIndex = 0;
            cbFrom.SelectedIndexChanged += (s, e) => Recalc();
            cbTo.SelectedIndexChanged += (s, e) => Recalc();
            txtAmount.TextChanged += (s, e) => Recalc();

            var pnTop = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            pnTop.Controls.Add(new Label { Text = "金额：", AutoSize = true, Margin = new Padding(0, 5, 0, 0) });
            pnTop.Controls.Add(txtAmount);
            root.Controls.Add(pnTop);

            var pnMid = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnMid.Controls.Add(new Label { Text = "源币种：", AutoSize = true, Margin = new Padding(0, 5, 0, 0) });
            pnMid.Controls.Add(cbFrom);
            var btnSwap = new Button { Text = "⇅ 交换", AutoSize = true };
            btnSwap.Click += (s, e) => { int i = cbFrom.SelectedIndex; cbFrom.SelectedIndex = cbTo.SelectedIndex; cbTo.SelectedIndex = i; };
            pnMid.Controls.Add(btnSwap);
            pnMid.Controls.Add(new Label { Text = "目标币种：", AutoSize = true, Margin = new Padding(6, 5, 0, 0) });
            pnMid.Controls.Add(cbTo);
            root.Controls.Add(pnMid);

            lblResult = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold), ForeColor = Color.DarkGreen, Margin = new Padding(0, 12, 0, 0) };
            root.Controls.Add(lblResult);

            lblStamp = new Label { AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblStamp);

            var pnBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
            var btnManage = new Button { Text = "汇率表管理", AutoSize = true };
            btnManage.Click += (s, e) => { using (var dlg = new RateManageForm(store)) dlg.ShowDialog(this); RefreshCombo(); };
            var lblNoNet = new Label { Text = "（本工具不做任何在线请求，汇率需手动更新）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(8, 6, 0, 0) };
            pnBtn.Controls.Add(btnManage);
            pnBtn.Controls.Add(lblNoNet);
            root.Controls.Add(pnBtn);

            Controls.Add(root);
            RefreshStamp();
            Recalc();
        
        UiSkin.Skin(this);
}

        void RefreshCombo()
        {
            int fi = cbFrom.SelectedIndex, ti = cbTo.SelectedIndex;
            cbFrom.Items.Clear(); cbTo.Items.Clear();
            foreach (var it in store.Items)
            {
                cbFrom.Items.Add(it.Code + " " + it.Name);
                cbTo.Items.Add(it.Code + " " + it.Name);
            }
            if (fi >= 0 && fi < cbFrom.Items.Count) cbFrom.SelectedIndex = fi;
            if (ti >= 0 && ti < cbTo.Items.Count) cbTo.SelectedIndex = ti;
            RefreshStamp();
        }

        void RefreshStamp()
        {
            lblStamp.Text = store.UsingDefault
                ? "当前为内置默认参考值（仅供参考，可在「汇率表管理」中修改）"
                : "当前为自定义汇率表（rates.csv）";
        }

        void Recalc()
        {
            try
            {
                if (cbFrom.SelectedIndex < 0 || cbTo.SelectedIndex < 0) return;
                string from = store.Items[Math.Min(cbFrom.SelectedIndex, store.Items.Count - 1)].Code;
                string to = store.Items[Math.Min(cbTo.SelectedIndex, store.Items.Count - 1)].Code;
                double amt;
                if (!double.TryParse(txtAmount.Text.Trim(), out amt) || amt < 0)
                {
                    lblResult.Text = "请输入有效金额";
                    lblResult.ForeColor = Color.Red;
                    return;
                }
                double r = store.Convert(amt, from, to);
                if (double.IsNaN(r)) { lblResult.Text = "换算失败：币种缺失"; lblResult.ForeColor = Color.Red; return; }
                lblResult.ForeColor = Color.DarkGreen;
                lblResult.Text = string.Format("{0:N2} {1} = {2:N4} {3}", amt, from, r, to);
                var f = store.Find(from); var t = store.Find(to);
                if (f != null && t != null && f.Rate > 0 && t.Rate > 0)
                {
                    double cross = f.Rate / t.Rate;
                    lblStamp.Text = (store.UsingDefault ? "默认参考值  " : "自定义汇率  ") +
                        string.Format("1 {0} = {1} {2}", from, cross.ToString("0.######", CultureInfo.InvariantCulture), to);
                }
            }
            catch (Exception ex)
            {
                lblResult.Text = "计算出错：" + ex.Message;
                lblResult.ForeColor = Color.Red;
            }
        }
    }

    // 汇率表管理小窗：双击行编辑汇率
    public class RateManageForm : Form
    {
        ListView lv;
        RateStore store;

        public RateManageForm(RateStore s)
        {
            store = s;
            Text = "汇率表管理";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(460, 460);
            MinimumSize = new Size(440, 400);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
            lv.Columns.Add("代码", 70);
            lv.Columns.Add("名称", 120);
            lv.Columns.Add("1单位兑人民币", 160);
            lv.Columns.Add("来源", 80);
            lv.DoubleClick += (s, e) => EditSelected();

            var pnBtn = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(8, 6, 0, 0) };
            var btnEdit = new Button { Text = "编辑汇率", AutoSize = true };
            btnEdit.Click += (s, e) => EditSelected();
            var btnReset = new Button { Text = "恢复默认值", AutoSize = true };
            btnReset.Click += (s, e) =>
            {
                if (MessageBox.Show("确定恢复全部为内置默认参考值？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try { File.Delete(Path.Combine(RateStore.Dir(), "rates.csv")); } catch { }
                    store.Items.Clear();
                    foreach (var it in new RateStore().Items) store.Items.Add(it);
                    store.UsingDefault = true;
                    store.Save();
                    LoadRows();
                }
            };
            var lbl = new Label { Text = "双击行可编辑汇率", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(8, 6, 0, 0) };
            pnBtn.Controls.Add(btnEdit);
            pnBtn.Controls.Add(btnReset);
            pnBtn.Controls.Add(lbl);

            Controls.Add(lv);
            Controls.Add(pnBtn);
            LoadRows();
        }

        void LoadRows()
        {
            lv.Items.Clear();
            foreach (var it in store.Items)
            {
                var row = new ListViewItem(it.Code);
                row.SubItems.Add(it.Name);
                row.SubItems.Add(it.Rate.ToString("0.########", CultureInfo.InvariantCulture));
                row.SubItems.Add(it.IsDefault ? "默认参考值" : "自定义");
                lv.Items.Add(row);
            }
        }

        void EditSelected()
        {
            if (lv.SelectedItems.Count == 0) return;
            int idx = lv.SelectedItems[0].Index;
            var item = store.Items[idx];
            var dlg = new Form
            {
                Text = "编辑汇率 - " + item.Code + " " + item.Name,
                Font = new Font("Microsoft YaHei UI", 9F),
                Size = new Size(380, 150),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false
            };
            var lbl = new Label { Text = "1 " + item.Code + " 兑人民币：", AutoSize = true, Location = new Point(16, 18) };
            var txt = new TextBox { Text = item.Rate.ToString("0.########", CultureInfo.InvariantCulture), Location = new Point(160, 14), Width = 150 };
            var btnOk = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(160, 55), Width = 70 };
            var btnCancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(240, 55), Width = 70 };
            btnOk.Click += (s2, e2) =>
            {
                double r;
                if (!double.TryParse(txt.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out r) || r <= 0)
                {
                    MessageBox.Show("请输入大于 0 的数字。", "输入无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    dlg.DialogResult = DialogResult.None;
                }
            };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                item.Rate = double.Parse(txt.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture);
                item.IsDefault = false;
                store.Save();
                LoadRows();
            }
        }
    }
}
