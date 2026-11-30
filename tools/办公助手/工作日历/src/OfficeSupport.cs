using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GeekHubTools
{
    public static class OfficeUi
    {
        public static Label Error(Label label, string message)
        {
            label.Text = message; label.ForeColor = message.Length == 0 ? SystemColors.ControlText : Theme.ErrorColor;
            return label;
        }
        public static bool Required(Label error, params object[] boxes)
        {
            foreach (object raw in boxes)
            {
                TextBox box = raw as TextBox;
                if (box != null && string.IsNullOrWhiteSpace(box.Text)) { Error(error, "请填写：" + (box.Name.Length > 0 ? box.Name : "必填项") + "。"); box.Focus(); return false; }
            }
            Error(error, ""); return true;
        }
        public static DateTime Monday(DateTime date)
        {
            int offset = ((int)date.DayOfWeek + 6) % 7;
            return date.Date.AddDays(-offset);
        }
        public static bool ConfirmDelete(Control owner, string title)
        {
            return MessageBox.Show(owner, "确定删除“" + title + "”吗？此操作不可撤销。", "删除确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }
        public static bool SaveText(string toolName, string defaultName, string content, Control owner)
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*";
            dialog.FileName = defaultName; dialog.InitialDirectory = Store.Folder(toolName);
            dialog.Title = "保存文本";
            if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
            try { File.WriteAllText(dialog.FileName, content, new UTF8Encoding(false)); return true; }
            catch (Exception ex) { MessageBox.Show(owner, "保存失败：" + ex.Message); return false; }
        }
        public static bool SaveCsv(string toolName, string defaultName, string content, Control owner)
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "CSV 文件 (*.csv)|*.csv"; dialog.FileName = defaultName;
            dialog.InitialDirectory = Store.Folder(toolName); dialog.Title = "导出 CSV";
            if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
            try { File.WriteAllText(dialog.FileName, content, new UTF8Encoding(false)); return true; }
            catch (Exception ex) { MessageBox.Show(owner, "导出失败：" + ex.Message); return false; }
        }
        public static string BuildCsv(IEnumerable<string[]> rows)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string[] row in rows) { for (int i = 0; i < row.Length; i++) { if (i > 0) sb.Append(','); sb.Append(Csv.Escape(row[i])); } sb.Append("\r\n"); }
            return sb.ToString();
        }
    }
}
