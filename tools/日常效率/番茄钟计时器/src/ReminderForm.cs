using System;
using System.Drawing;
using System.Media;
using System.Windows.Forms;

namespace Pomodoro
{
    /// <summary>倒计时结束时的置顶提醒窗。</summary>
    internal class ReminderForm : Form
    {
        public ReminderForm(string msg)
        {
            Text = "番茄钟提醒";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ClientSize = new Size(260, 120);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lbl = new Label
            {
                Text = msg,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold)
            };
            var btn = new Button
            {
                Text = "确定",
                Dock = DockStyle.Bottom,
                Height = 36,
                DialogResult = DialogResult.OK
            };
            Controls.Add(lbl);
            Controls.Add(btn);
            AcceptButton = btn;
        }
    }
}
