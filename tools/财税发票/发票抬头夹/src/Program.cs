using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GeekHub.InvoiceTitle
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序遇到未处理的异常：\r\n" + e.Exception.Message, "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序遇到严重异常：\r\n" + (ex != null ? ex.Message : "未知错误"), "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private static readonly string CsvPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "发票抬头夹", "titles.csv");
        private static readonly string Header = "名称,税号,地址电话,开户行及账号,备注";

        private readonly List<string[]> records = new List<string[]>();
        private readonly ListView lst = new ListView();
        private readonly TextBox txtSearch = new TextBox();
        private readonly TextBox txtName = new TextBox();
        private readonly TextBox txtTax = new TextBox();
        private readonly TextBox txtAddr = new TextBox();
        private readonly TextBox txtBank = new TextBox();
        private readonly TextBox txtMemo = new TextBox();
        private readonly Label lblErr = new Label();
        private readonly Label lblStatus = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "发票抬头夹";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "搜索：", Location = new Point(16, 20), Size = new Size(50, 23) });
            txtSearch.Location = new Point(66, 17);
            txtSearch.Size = new Size(280, 23);
            txtSearch.TextChanged += (s, e) => RefreshList();
            Controls.Add(txtSearch);

            lst.View = View.Details;
            lst.FullRowSelect = true;
            lst.GridLines = true;
            lst.HideSelection = false;
            lst.Location = new Point(16, 48);
            lst.Size = new Size(430, 340);
            lst.Columns.Add("名称", 180);
            lst.Columns.Add("纳税人识别号", 150);
            lst.Columns.Add("开户行", 95);
            lst.SelectedIndexChanged += (s, e) => FillForm();
            Controls.Add(lst);

            int fx = 460, fy = 16;
            Controls.Add(new Label { Text = "名称 *", Location = new Point(fx, fy + 3), Size = new Size(90, 23) });
            txtName.Location = new Point(fx + 95, fy); txtName.Size = new Size(195, 23);
            Controls.Add(txtName);
            Controls.Add(new Label { Text = "纳税人识别号", Location = new Point(fx, fy + 33), Size = new Size(90, 23) });
            txtTax.Location = new Point(fx + 95, fy + 30); txtTax.Size = new Size(195, 23);
            Controls.Add(txtTax);
            Controls.Add(new Label { Text = "地址、电话", Location = new Point(fx, fy + 63), Size = new Size(90, 23) });
            txtAddr.Location = new Point(fx + 95, fy + 60); txtAddr.Size = new Size(195, 23);
            Controls.Add(txtAddr);
            Controls.Add(new Label { Text = "开户行及账号", Location = new Point(fx, fy + 93), Size = new Size(90, 23) });
            txtBank.Location = new Point(fx + 95, fy + 90); txtBank.Size = new Size(195, 23);
            Controls.Add(txtBank);
            Controls.Add(new Label { Text = "备注", Location = new Point(fx, fy + 123), Size = new Size(90, 23) });
            txtMemo.Location = new Point(fx + 95, fy + 120); txtMemo.Size = new Size(195, 23);
            Controls.Add(txtMemo);

            var btnAdd = new Button { Text = "新增保存", Location = new Point(fx, fy + 160), Size = new Size(90, 30) };
            btnAdd.Click += (s, e) => AddRecord();
            Controls.Add(btnAdd);
            var btnUpdate = new Button { Text = "更新选中", Location = new Point(fx + 100, fy + 160), Size = new Size(90, 30) };
            btnUpdate.Click += (s, e) => UpdateRecord();
            Controls.Add(btnUpdate);
            var btnDelete = new Button { Text = "删除选中", Location = new Point(fx + 200, fy + 160), Size = new Size(90, 30) };
            btnDelete.Click += (s, e) => DeleteRecord();
            Controls.Add(btnDelete);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(fx, fy + 200);
            Controls.Add(lblErr);

            var btnCopyAll = new Button { Text = "复制完整抬头", Location = new Point(16, 400), Size = new Size(120, 32) };
            btnCopyAll.Click += (s, e) => CopyFull();
            Controls.Add(btnCopyAll);
            var btnCopyName = new Button { Text = "复制名称", Location = new Point(146, 400), Size = new Size(90, 32) };
            btnCopyName.Click += (s, e) => CopyField(0);
            Controls.Add(btnCopyName);
            var btnCopyTax = new Button { Text = "复制税号", Location = new Point(246, 400), Size = new Size(90, 32) };
            btnCopyTax.Click += (s, e) => CopyField(1);
            Controls.Add(btnCopyTax);
            var btnImport = new Button { Text = "导入 CSV", Location = new Point(16, 442), Size = new Size(90, 30) };
            btnImport.Click += (s, e) => ImportCsv();
            Controls.Add(btnImport);
            var btnExport = new Button { Text = "导出 CSV", Location = new Point(116, 442), Size = new Size(90, 30) };
            btnExport.Click += (s, e) => ExportCsv();
            Controls.Add(btnExport);

            lblStatus.ForeColor = Color.Gray;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(220, 449);
            lblStatus.Text = "";
            Controls.Add(lblStatus);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "数据保存于 %LOCALAPPDATA%\\GeekHubTools\\发票抬头夹\\titles.csv（UTF-8）", Location = new Point(16, 486) });

            LoadCsv();
            RefreshList();
        }

        private void RefreshList()
        {
            string key = txtSearch.Text.Trim();
            lst.BeginUpdate();
            lst.Items.Clear();
            for (int i = 0; i < records.Count; i++)
            {
                string[] r = records[i];
                if (key.Length > 0 && r[0].IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0 && r[1].IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
                var it = new ListViewItem(r[0]);
                it.SubItems.Add(r[1]);
                it.SubItems.Add(r[3]);
                it.Tag = i;
                lst.Items.Add(it);
            }
            lst.EndUpdate();
            lblStatus.Text = "共 " + records.Count + " 条记录";
        }

        private void FillForm()
        {
            if (lst.SelectedItems.Count == 0) return;
            int idx = Convert.ToInt32(lst.SelectedItems[0].Tag);
            string[] r = records[idx];
            txtName.Text = r[0]; txtTax.Text = r[1]; txtAddr.Text = r[2]; txtBank.Text = r[3]; txtMemo.Text = r[4];
            lblErr.Text = "";
        }

        private void AddRecord()
        {
            if (!Validate()) return;
            records.Add(Current());
            SaveCsv();
            RefreshList();
            ClearForm();
            lblErr.Text = "";
            lblStatus.Text = "已新增，共 " + records.Count + " 条";
        }

        private void UpdateRecord()
        {
            if (lst.SelectedItems.Count == 0) { lblErr.Text = "请先在列表中选中要更新的抬头"; return; }
            if (!Validate()) return;
            int idx = Convert.ToInt32(lst.SelectedItems[0].Tag);
            records[idx] = Current();
            SaveCsv();
            RefreshList();
            lblErr.Text = "";
            lblStatus.Text = "已更新";
        }

        private void DeleteRecord()
        {
            if (lst.SelectedItems.Count == 0) { lblErr.Text = "请先在列表中选中要删除的抬头"; return; }
            int idx = Convert.ToInt32(lst.SelectedItems[0].Tag);
            if (MessageBox.Show("确定删除抬头「" + records[idx][0] + "」吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            records.RemoveAt(idx);
            SaveCsv();
            RefreshList();
            ClearForm();
            lblErr.Text = "";
            lblStatus.Text = "已删除，共 " + records.Count + " 条";
        }

        private bool Validate()
        {
            if (txtName.Text.Trim().Length == 0)
            {
                lblErr.Text = "名称不能为空";
                return false;
            }
            lblErr.Text = "";
            return true;
        }

        private string[] Current()
        {
            return new string[] { txtName.Text.Trim(), txtTax.Text.Trim(), txtAddr.Text.Trim(), txtBank.Text.Trim(), txtMemo.Text.Trim() };
        }

        private void ClearForm()
        {
            txtName.Text = ""; txtTax.Text = ""; txtAddr.Text = ""; txtBank.Text = ""; txtMemo.Text = "";
        }

        private void CopyFull()
        {
            if (lst.SelectedItems.Count == 0) { lblErr.Text = "请先在列表中选中一条抬头"; return; }
            string[] r = records[Convert.ToInt32(lst.SelectedItems[0].Tag)];
            string text = "名称：" + r[0] + "\r\n纳税人识别号：" + r[1] + "\r\n地址、电话：" + r[2] + "\r\n开户行及账号：" + r[3] + "\r\n备注：" + r[4];
            try { Clipboard.SetText(text); lblStatus.Text = "完整抬头已复制"; } catch { }
        }

        private void CopyField(int field)
        {
            if (lst.SelectedItems.Count == 0) { lblErr.Text = "请先在列表中选中一条抬头"; return; }
            string[] r = records[Convert.ToInt32(lst.SelectedItems[0].Tag)];
            if (r[field].Length == 0) { lblErr.Text = "该字段为空"; return; }
            try { Clipboard.SetText(r[field]); lblStatus.Text = "已复制"; } catch { }
        }

        private void ImportCsv()
        {
            using (var dlg = new OpenFileDialog { Filter = "CSV 文件|*.csv|所有文件|*.*", Title = "导入抬头 CSV" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    string[] lines = File.ReadAllLines(dlg.FileName, Encoding.UTF8);
                    int added = 0;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (i == 0 && lines[0].StartsWith("名称")) continue; // 跳过表头
                        if (lines[i].Trim().Length == 0) continue;
                        string[] f = ParseCsvLine(lines[i]);
                        var r = new string[5];
                        for (int j = 0; j < 5; j++) r[j] = j < f.Length ? f[j].Trim() : "";
                        if (r[0].Length == 0) continue;
                        records.Add(r);
                        added++;
                    }
                    SaveCsv();
                    RefreshList();
                    MessageBox.Show("导入完成，新增 " + added + " 条。", "导入 CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ExportCsv()
        {
            if (records.Count == 0) { MessageBox.Show("没有可导出的记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "发票抬头.csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine(Header);
                    foreach (string[] r in records)
                    {
                        sb.AppendLine(Csv(r[0]) + "," + Csv(r[1]) + "," + Csv(r[2]) + "," + Csv(r[3]) + "," + Csv(r[4]));
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("已导出 " + records.Count + " 条到：\n" + dlg.FileName, "导出 CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void LoadCsv()
        {
            try
            {
                if (!File.Exists(CsvPath)) return;
                string[] lines = File.ReadAllLines(CsvPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (i == 0 && lines[0].StartsWith("名称")) continue;
                    if (lines[i].Trim().Length == 0) continue;
                    string[] f = ParseCsvLine(lines[i]);
                    var r = new string[5];
                    for (int j = 0; j < 5; j++) r[j] = j < f.Length ? f[j] : "";
                    records.Add(r);
                }
            }
            catch { /* 首次运行无数据或文件异常时忽略 */ }
        }

        private void SaveCsv()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CsvPath));
                var sb = new StringBuilder();
                sb.AppendLine(Header);
                foreach (string[] r in records)
                {
                    sb.AppendLine(Csv(r[0]) + "," + Csv(r[1]) + "," + Csv(r[2]) + "," + Csv(r[3]) + "," + Csv(r[4]));
                }
                File.WriteAllText(CsvPath, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 手写 CSV 转义：字段含逗号/引号时加引号并把内部引号双写
        private static string Csv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOf(',') < 0 && s.IndexOf('"') < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        private static string[] ParseCsvLine(string line)
        {
            var list = new List<string>();
            var sb = new StringBuilder();
            bool inQ = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQ)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQ = false;
                    }
                    else sb.Append(c);
                }
                else if (c == '"') inQ = true;
                else if (c == ',') { list.Add(sb.ToString()); sb.Length = 0; }
                else sb.Append(c);
            }
            list.Add(sb.ToString());
            return list.ToArray();
        }
    }
}
