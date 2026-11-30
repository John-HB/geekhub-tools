using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

// CSV 读取与列选择对话框共用
static class Util
{
    public static bool TryD(string s, out double v)
    {
        v = 0;
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = s.Trim();
        bool ok = double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        return ok && !double.IsNaN(v) && !double.IsInfinity(v);
    }

    // UTF-8(含 BOM) / GBK 自动判断
    public static string ReadTextSmart(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch { return Encoding.GetEncoding(936).GetString(bytes); }
    }

    public static List<string[]> ParseCsv(string text)
    {
        var rows = new List<string[]>();
        var field = new StringBuilder();
        var row = new List<string>();
        bool inQuote = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuote)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuote = false;
                }
                else field.Append(c);
            }
            else
            {
                if (c == '"') inQuote = true;
                else if (c == ',') { row.Add(field.ToString()); field.Length = 0; }
                else if (c == '\r') { }
                else if (c == '\n') { row.Add(field.ToString()); field.Length = 0; rows.Add(row.ToArray()); row.Clear(); }
                else field.Append(c);
            }
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row.ToArray()); }
        return rows;
    }
}

// 列选择对话框：返回标签列 / 数值列下标，取消返回 null
class ColumnPickDialog : Form
{
    public int LabelCol = -1, ValueCol = -1;
    ComboBox cboLabel, cboValue;

    public ColumnPickDialog(IList<string> headers)
    {
        Text = "选择标签列与数值列";
        Font = new Font("Microsoft YaHei UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false; MinimizeBox = false;
        ClientSize = new Size(340, 150);

        new Label { Text = "标签列：", Location = new Point(16, 20), AutoSize = true, Parent = this };
        cboLabel = new ComboBox { Location = new Point(90, 16), Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, Parent = this };
        new Label { Text = "数值列：", Location = new Point(16, 56), AutoSize = true, Parent = this };
        cboValue = new ComboBox { Location = new Point(90, 52), Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, Parent = this };
        foreach (var h in headers) { cboLabel.Items.Add(h); cboValue.Items.Add(h); }
        if (cboLabel.Items.Count > 0) { cboLabel.SelectedIndex = 0; }
        if (cboValue.Items.Count > 1) cboValue.SelectedIndex = 1;
        else if (cboValue.Items.Count == 1) cboValue.SelectedIndex = 0;

        var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(160, 104), Width = 75, Parent = this };
        new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(245, 104), Width = 75, Parent = this };
        AcceptButton = ok;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK)
        {
            LabelCol = cboLabel.SelectedIndex;
            ValueCol = cboValue.SelectedIndex;
        }
    }
}
