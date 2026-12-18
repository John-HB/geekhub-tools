using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SciCalc
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class MainForm : Form
    {
        TextBox _txtExpr;
        Label _lblResult;
        ListBox _lstHistory;
        CheckBox _chkDegree;
        readonly List<string> _history = new List<string>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "科学计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(660, 480);
            KeyPreview = true;

            var top = new Panel { Dock = DockStyle.Top, Height = 118, Padding = new Padding(8) };
            _txtExpr = new TextBox { Dock = DockStyle.Top, Font = new Font("Consolas", 15F), Text = "1+2*3^2-sqrt(16)" };
            _lblResult = new Label { Dock = DockStyle.Top, Height = 44, Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), ForeColor = Color.FromArgb(40, 90, 160), Text = "输入表达式后回车或点「＝」", TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(2, 8, 0, 0) };
            var row = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 2, 0, 0) };
            var btnEq = new Button { Text = "＝  计算", Width = 90, Height = 27, BackColor = Color.FromArgb(70, 130, 220), ForeColor = Color.White };
            _chkDegree = new CheckBox { Text = "角度模式（sin/cos/tan 用度）", AutoSize = true, Padding = new Padding(4, 6, 0, 0), Checked = true };
            row.Controls.Add(btnEq);
            row.Controls.Add(_chkDegree);
            top.Controls.Add(_lblResult);
            top.Controls.Add(row);
            top.Controls.Add(_txtExpr);
            _txtExpr.BringToFront();
            row.BringToFront();
            _lblResult.BringToFront();

            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 340, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 4, 0, 0) };
            string[] keys = { "7", "8", "9", "/", "(", ")", "4", "5", "6", "*", "^", "%", "1", "2", "3", "-", "sin", "cos", "tan", "+", "0", ".", "pi", "e", "sqrt", "ln", "log", "abs", "C", "←" };
            foreach (var k in keys)
            {
                var b = new Button { Text = k, Width = k == "C" || k == "←" ? 100 : 50, Height = 34, Margin = new Padding(1) };
                if (k == "C") b.BackColor = Color.FromArgb(250, 220, 220);
                b.Click += KeyClick;
                btnPanel.Controls.Add(b);
            }

            var rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 6, 4) };
            var lblHis = new Label { Dock = DockStyle.Top, Height = 22, Text = "历史记录（点击回填）", ForeColor = Color.Gray };
            _lstHistory = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9.5F) };
            rightPanel.Controls.Add(_lstHistory);
            rightPanel.Controls.Add(lblHis);

            Controls.Add(rightPanel);
            Controls.Add(btnPanel);
            Controls.Add(top);

            btnEq.Click += (s, e) => DoCalc();
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { DoCalc(); e.Handled = true; } };
            _lstHistory.Click += (s, e) => { if (_lstHistory.SelectedItem != null) _txtExpr.Text = ExtractExpr(_lstHistory.SelectedItem.ToString()); };
        }

        static string ExtractExpr(string hist)
        {
            int idx = hist.IndexOf(" = ");
            return idx > 0 ? hist.Substring(0, idx) : hist;
        }

        void KeyClick(object sender, EventArgs e)
        {
            var b = (Button)sender;
            string k = b.Text;
            if (k == "C") { _txtExpr.Clear(); return; }
            if (k == "←")
            {
                if (_txtExpr.SelectionLength > 0) _txtExpr.SelectedText = "";
                else if (_txtExpr.Text.Length > 0 && _txtExpr.SelectionStart > 0)
                {
                    int p = _txtExpr.SelectionStart - 1;
                    _txtExpr.Text = _txtExpr.Text.Remove(p, 1);
                    _txtExpr.SelectionStart = p;
                }
                return;
            }
            _txtExpr.SelectedText = k;
            _txtExpr.Focus();
        }

        void DoCalc()
        {
            try
            {
                string result = Evaluator.Eval(_txtExpr.Text.Trim(), _chkDegree.Checked);
                _lblResult.Text = "= " + result;
                _lblResult.ForeColor = Color.FromArgb(40, 90, 160);
                _history.Insert(0, _txtExpr.Text.Trim() + " = " + result);
                if (_history.Count > 100) _history.RemoveAt(_history.Count - 1);
                _lstHistory.Items.Clear();
                foreach (var h in _history) _lstHistory.Items.Add(h);
            }
            catch (CalcException ce)
            {
                _lblResult.Text = "✗ " + ce.Message;
                _lblResult.ForeColor = Color.Firebrick;
            }
            catch (Exception ex)
            {
                _lblResult.Text = "✗ " + ex.Message;
                _lblResult.ForeColor = Color.Firebrick;
            }
        }
    }
}
