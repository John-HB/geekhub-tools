using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

// 分镜脚本模板：表格编辑 + 导出 CSV + 复制表格文本
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private DataGridView grid;
    private Label lblStat, lblHint;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "分镜脚本模板";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(880, 560);
        Size = new Size(960, 600);

        grid = new DataGridView
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        grid.SetBounds(12, 12, ClientSize.Width - 24, ClientSize.Height - 12 - 100);

        var c1 = new DataGridViewTextBoxColumn { Name = "镜号", HeaderText = "镜号", ReadOnly = true, Width = 50 };
        var c2 = new DataGridViewComboBoxColumn { Name = "景别", HeaderText = "景别", Width = 80, FlatStyle = FlatStyle.Flat };
        c2.Items.AddRange(new object[] { "远景", "全景", "中景", "近景", "特写", "空镜" });
        var c3 = new DataGridViewTextBoxColumn { Name = "画面描述", HeaderText = "画面描述", Width = 320 };
        var c4 = new DataGridViewTextBoxColumn { Name = "台词旁白", HeaderText = "台词/旁白", Width = 260 };
        var c5 = new DataGridViewTextBoxColumn { Name = "时长秒", HeaderText = "时长(秒)", Width = 80 };
        grid.Columns.AddRange(new DataGridViewColumn[] { c1, c2, c3, c4, c5 });
        grid.DataError += (s, e) => { }; // 下拉列空值静默处理

        // 按钮区
        var btnAdd = new Button { Text = "添加一行", Location = new Point(12, 0), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 86 };
        btnAdd.Click += (s, e) => AddRow();
        var btnDel = new Button { Text = "删除选中行", Location = new Point(106, 0), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 96 };
        btnDel.Click += (s, e) => DeleteRow();
        var btnCsv = new Button { Text = "导出 CSV", Location = new Point(210, 0), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 90 };
        btnCsv.Click += (s, e) => ExportCsv();
        var btnCopy = new Button { Text = "复制表格文本", Location = new Point(308, 0), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 106 };
        btnCopy.Click += (s, e) => CopyText();
        var btnClear = new Button { Text = "清空", Location = new Point(422, 0), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 60 };
        btnClear.Click += (s, e) =>
        {
            if (grid.Rows.Count == 0) return;
            if (MessageBox.Show("确定清空全部分镜？" + "共 " + grid.Rows.Count + " 行", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                grid.Rows.Clear();
                UpdateStat();
            }
        };
        lblStat = new Label { Text = "", AutoSize = true, Location = new Point(500, 6), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, ForeColor = Color.Gray };
        lblHint = new Label { Text = "", AutoSize = true, Location = new Point(500, 28), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, ForeColor = Color.Firebrick };

        var btnPanel = new Panel { Height = 40, Dock = DockStyle.Bottom };
        btnPanel.Controls.AddRange(new Control[] { btnAdd, btnDel, btnCsv, btnCopy, btnClear, lblStat, lblHint });
        Controls.Add(grid);
        Controls.Add(btnPanel);

        for (int i = 0; i < 5; i++) AddRow();
        grid.CellValueChanged += (s, e) => UpdateStat();
        UpdateStat();
    }

    private void AddRow()
    {
        int idx = grid.Rows.Add();
        grid.Rows[idx].Cells["镜号"].Value = idx + 1;
        grid.Rows[idx].Cells["景别"].Value = "中景";
        UpdateStat();
    }

    private void Renumber()
    {
        for (int i = 0; i < grid.Rows.Count; i++)
            grid.Rows[i].Cells["镜号"].Value = i + 1;
    }

    private void DeleteRow()
    {
        if (grid.SelectedRows.Count == 0)
        {
            lblHint.Text = "请先点击行首选中要删除的行";
            return;
        }
        int no = grid.SelectedRows[0].Index + 1;
        if (MessageBox.Show("确定删除第 " + no + " 行分镜？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            grid.Rows.RemoveAt(grid.SelectedRows[0].Index);
            Renumber();
            lblHint.Text = "";
            UpdateStat();
        }
    }

    // 读取某格文本；时长不合法返回 -1 并记录
    private string CellText(int r, string col)
    {
        var v = grid.Rows[r].Cells[col].Value;
        return v == null ? "" : v.ToString();
    }

    private void UpdateStat()
    {
        int total = 0;
        bool bad = false;
        for (int i = 0; i < grid.Rows.Count; i++)
        {
            string s = CellText(i, "时长秒").Trim();
            if (s.Length == 0) continue;
            int v;
            if (int.TryParse(s, out v) && v >= 0) total += v;
            else bad = true;
        }
        lblStat.Text = "共 " + grid.Rows.Count + " 个分镜，总时长约 " + total + " 秒（" + (total / 60) + "分" + total % 60 + "秒）";
        lblHint.Text = bad ? "存在非法时长，导出时会按 0 秒处理" : "";
    }

    private static string Esc(string s)
    {
        if (s == null) s = "";
        if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    private void ExportCsv()
    {
        UpdateStat();
        using (var dlg = new SaveFileDialog
        {
            Filter = "CSV 文件|*.csv",
            FileName = "分镜脚本.csv",
            AddExtension = true
        })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            var sb = new StringBuilder();
            sb.AppendLine("镜号,景别,画面描述,台词/旁白,时长(秒)");
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                string sec = CellText(i, "时长秒").Trim();
                int v;
                if (!(int.TryParse(sec, out v) && v >= 0)) v = 0;
                sb.AppendLine(Esc((i + 1).ToString()) + "," + Esc(CellText(i, "景别")) + "," +
                              Esc(CellText(i, "画面描述")) + "," + Esc(CellText(i, "台词旁白")) + "," + Esc(v.ToString()));
            }
            try
            {
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                lblHint.ForeColor = Color.Gray;
                lblHint.Text = "已导出：" + dlg.FileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void CopyText()
    {
        UpdateStat();
        var sb = new StringBuilder();
        sb.AppendLine("镜号\t景别\t画面描述\t台词/旁白\t时长(秒)");
        for (int i = 0; i < grid.Rows.Count; i++)
            sb.AppendLine((i + 1) + "\t" + CellText(i, "景别") + "\t" + CellText(i, "画面描述") + "\t" + CellText(i, "台词旁白") + "\t" + CellText(i, "时长秒"));
        try
        {
            Clipboard.SetText(sb.ToString());
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "表格文本已复制";
        }
        catch (Exception ex)
        {
            MessageBox.Show("复制失败：" + ex.Message, "提示");
        }
    }
}
