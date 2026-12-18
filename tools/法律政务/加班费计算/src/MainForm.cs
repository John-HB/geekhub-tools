using System;
using System.Drawing;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class MainForm : Form
{
    private readonly TextBox salaryInput, result; private readonly ComboBox type; private readonly NumericUpDown hours; private readonly Label error, hourlyLabel;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "加班费计算"; Width = 850; Height = 580; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("按月工资 ÷（21.75 天 × 8 小时）折算时薪，再按加班类型计算。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        Panel input = new Panel(); input.Dock = DockStyle.Top; input.Height = 148; input.Padding = new Padding(18, 14, 18, 10);
        FlowLayoutPanel row = new FlowLayoutPanel(); row.Dock = DockStyle.Top; row.Height = 45;
        row.Controls.Add(Theme.Label("月工资")); salaryInput = Theme.Input(false); salaryInput.Width = 120; salaryInput.Name = "月工资"; salaryInput.Text = "10000"; row.Controls.Add(salaryInput); row.Controls.Add(Theme.Label("元"));
        row.Controls.Add(Theme.Label("加班类型")); type = new ComboBox(); type.Width = 180; type.DropDownStyle = ComboBoxStyle.DropDownList;
        type.Items.AddRange(new object[] { "工作日加班 1.5倍", "休息日加班 2倍", "法定节假日加班 3倍" }); type.SelectedIndex = 0; row.Controls.Add(type);
        row.Controls.Add(Theme.Label("小时数")); hours = new NumericUpDown(); hours.Width = 80; hours.Minimum = 0; hours.Maximum = 1000; hours.DecimalPlaces = 1; hours.Increment = 0.5M; hours.Value = 2; row.Controls.Add(hours); input.Controls.Add(row);
        hourlyLabel = Theme.Label(""); hourlyLabel.Dock = DockStyle.Top; hourlyLabel.Height = 30; hourlyLabel.ForeColor = Theme.Accent; input.Controls.Add(hourlyLabel);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 42; actions.Controls.Add(Theme.Button("计算加班费", Calculate)); actions.Controls.Add(Theme.Button("复制结果", delegate { Theme.Copy(result.Text, this); })); input.Controls.Add(actions);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 25; input.Controls.Add(error); Controls.Add(input);
        result = Theme.Input(true); result.Dock = DockStyle.Fill; result.ReadOnly = true; result.BackColor = Color.White; result.Margin = new Padding(18); Controls.Add(result);
        result.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        Label disclaimer = Theme.Label("仅供参考，具体以法律规定为准"); disclaimer.Dock = DockStyle.Bottom; disclaimer.Height = 28; disclaimer.ForeColor = Theme.ErrorColor; Controls.Add(disclaimer); Calculate(null, EventArgs.Empty);
head.BringToFront(); // 修正停靠顺序
input.BringToFront(); // 修正停靠顺序
result.BringToFront(); // 修正停靠顺序
    }
    private void Calculate(object sender, EventArgs e)
    {
        decimal salary; if (!decimal.TryParse(salaryInput.Text.Trim(), out salary) || salary <= 0) { OfficeUi.Error(error, "月工资必须是大于 0 的数字。"); return; }
        if (hours.Value <= 0) { OfficeUi.Error(error, "加班小时数必须大于 0。"); return; } OfficeUi.Error(error, "");
        decimal hourly = salary / (21.75M * 8M); decimal multiplier = type.SelectedIndex == 0 ? 1.5M : (type.SelectedIndex == 1 ? 2M : 3M); decimal amount = hourly * multiplier * hours.Value;
        hourlyLabel.Text = "折算时薪：" + hourly.ToString("0.00") + " 元/小时";
        result.Text = "加班费计算结果\r\n\r\n月工资：" + salary.ToString("0.00") + " 元\r\n折算口径：月工资 ÷（21.75 × 8）\r\n折算时薪：" + hourly.ToString("0.00") + " 元/小时\r\n加班类型：" + type.Text + "\r\n加班小时：" + hours.Value.ToString("0.#") + " 小时\r\n支付倍数：" + multiplier.ToString("0.0") + " 倍\r\n加班费：" + amount.ToString("0.00") + " 元\r\n\r\n计算说明：\r\n1. 21.75 为月计薪天数，按（365-104）÷12 计算。\r\n2. 本工具按正常月工资作为计算基数；奖金、津贴等是否计入应结合工资制度和当地规定。\r\n3. 休息日加班安排补休的，通常可不支付休息日加班费；法定节假日加班不能简单以补休替代。\r\n4. 请保留考勤、加班审批和工资支付记录。\r\n\r\n仅供参考，具体以法律规定为准";
    }
}
