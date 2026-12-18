using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class MainForm : Form
{
    private readonly ComboBox duration; private readonly NumericUpDown actual; private readonly TextBox result; private readonly Label error, limitLabel;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "试用期权益计算"; Width = 820; Height = 570; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("依据常见固定期限劳动合同规则，对比合同期限对应的试用期上限。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        Panel input = new Panel(); input.Dock = DockStyle.Top; input.Height = 130; input.Padding = new Padding(18, 14, 18, 10);
        FlowLayoutPanel row = new FlowLayoutPanel(); row.Dock = DockStyle.Top; row.Height = 46;
        row.Controls.Add(Theme.Label("合同期限")); duration = new ComboBox(); duration.Width = 180; duration.DropDownStyle = ComboBoxStyle.DropDownList;
        duration.Items.AddRange(new object[] { "3个月（不满1年）", "1年（不满3年）", "3年以上" }); duration.SelectedIndex = 0; row.Controls.Add(duration);
        row.Controls.Add(Theme.Label("实际试用期")); actual = new NumericUpDown(); actual.Width = 90; actual.Minimum = 0; actual.Maximum = 36; actual.DecimalPlaces = 1; actual.Increment = 0.5M; actual.Value = 1; row.Controls.Add(actual);
        row.Controls.Add(Theme.Label("个月")); input.Controls.Add(row);
        limitLabel = Theme.Label(""); limitLabel.Dock = DockStyle.Top; limitLabel.Height = 32; limitLabel.ForeColor = Theme.Accent; input.Controls.Add(limitLabel);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 42; actions.Controls.Add(Theme.Button("计算并检查", Calculate)); input.Controls.Add(actions);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 25; input.Controls.Add(error); Controls.Add(input);
        Label rl = Theme.Label("计算结果与权益提示"); rl.Dock = DockStyle.Top; rl.Height = 30; rl.Padding = new Padding(18, 5, 18, 0); Controls.Add(rl);
        result = Theme.Input(true); result.Dock = DockStyle.Fill; result.ReadOnly = true; result.BackColor = Color.White; result.Margin = new Padding(18); Controls.Add(result);
        FlowLayoutPanel bottom = new FlowLayoutPanel(); bottom.Dock = DockStyle.Bottom; bottom.Height = 46; bottom.Padding = new Padding(15, 4, 15, 4); bottom.Controls.Add(Theme.Button("复制结果", delegate { Theme.Copy(result.Text, this); })); Controls.Add(bottom);
        result.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        Label disclaimer = Theme.Label("仅供参考，具体以法律规定为准"); disclaimer.Dock = DockStyle.Bottom; disclaimer.Height = 28; disclaimer.ForeColor = Theme.ErrorColor; Controls.Add(disclaimer); Calculate(null, EventArgs.Empty);
head.BringToFront(); // 修正停靠顺序
input.BringToFront(); // 修正停靠顺序
rl.BringToFront(); // 修正停靠顺序
result.BringToFront(); // 修正停靠顺序
    }
    private decimal Limit()
    {
        if (duration.SelectedIndex == 0) return 1;
        if (duration.SelectedIndex == 1) return 2;
        return 6;
    }
    private void Calculate(object sender, EventArgs e)
    {
        decimal limit = Limit(), value = actual.Value; limitLabel.Text = "该类合同期限的试用期上限：" + limit.ToString("0.#") + " 个月";
        if (value <= 0) { OfficeUi.Error(error, "实际试用期必须大于 0 个月。"); return; } OfficeUi.Error(error, "");
        bool over = value > limit; if (over) error.Text = "提示：实际试用期超过该类合同的法定上限 " + (value - limit).ToString("0.#") + " 个月。"; else error.Text = "实际试用期未超过该类合同期限的常见上限。";
        StringBuilder sb = new StringBuilder(); sb.AppendLine("试用期权益计算结果"); sb.AppendLine("合同期限：" + duration.Text); sb.AppendLine("实际试用期：" + value.ToString("0.#") + " 个月"); sb.AppendLine("试用期上限：" + limit.ToString("0.#") + " 个月");
        sb.AppendLine(over ? "检查结果：超过该类合同期限的法定试用期上限。" : "检查结果：未超过该类合同期限的试用期上限。");
        sb.AppendLine(); sb.AppendLine("权益提示："); sb.AppendLine("1. 同一用人单位与同一劳动者只能约定一次试用期。"); sb.AppendLine("2. 试用期包含在劳动合同期限内。"); sb.AppendLine("3. 试用期工资不得低于本单位相同岗位最低档工资或劳动合同约定工资的80%，且不得低于当地最低工资标准。");
        sb.AppendLine("4. 以完成一定工作任务为期限或期限不满3个月的劳动合同，不得约定试用期。"); sb.AppendLine("5. 超出法定上限的约定可能被认定无效，并可涉及赔偿，请保留合同和工资记录。");
        sb.AppendLine(); sb.AppendLine("仅供参考，具体以法律规定为准"); result.Text = sb.ToString();
    }
}
