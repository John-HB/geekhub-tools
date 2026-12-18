using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class RentalCheck { public string Title, Risk; public CheckBox Box; public RentalCheck(string t, string r, CheckBox b) { Title=t; Risk=r; Box=b; } }

internal sealed class MainForm : Form
{
    private readonly List<RentalCheck> checks = new List<RentalCheck>(); private readonly TextBox report; private readonly Label error;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "租房合同要点"; Width = 1080; Height = 800; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("逐项核对租房合同，未勾选项将进入风险提示清单。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill; SplitterSafety.Set(split, 650); split.Panel1MinSize = 500; split.Panel2MinSize = 350;
        TableLayoutPanel panel = new TableLayoutPanel(); panel.Dock = DockStyle.Fill; panel.AutoScroll = true; panel.ColumnCount = 2; panel.Padding = new Padding(10);
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Add(panel, 0, "租赁期限", "明确起止日期和续租方式"); Add(panel, 1, "租金金额", "写明每月租金及大小写金额是否一致");
        Add(panel, 2, "押金", "明确金额、退还条件和扣除情形"); Add(panel, 3, "支付方式", "约定收款账户、转账备注和支付周期");
        Add(panel, 4, "水电燃气", "明确计价、结算和欠费处理"); Add(panel, 5, "物业网络", "明确物业费、网费由谁承担");
        Add(panel, 6, "维修责任", "区分自然损耗、设施故障和人为损坏"); Add(panel, 7, "退租", "约定提前通知、验房和押金退还时限");
        Add(panel, 8, "提前解约", "写明解除条件和违约责任"); Add(panel, 9, "房屋用途", "确认居住、办公等用途是否允许");
        Add(panel, 10, "交付标准", "列明家具家电、数量和使用状态"); Add(panel, 11, "交接清单", "拍照留证并双方签字确认物品状态");
        Add(panel, 12, "出租权限", "核对产权或转租授权"); Add(panel, 13, "转租分租", "明确是否允许及同意程序");
        Add(panel, 14, "费用税费", "约定租赁相关税费承担"); Add(panel, 15, "进入房屋", "约定出租人检查、维修进入的条件");
        Add(panel, 16, "安全责任", "明确用电用气、消防和物品损坏责任"); Add(panel, 17, "隐私与安保", "避免无必要的个人信息过度收集");
        Add(panel, 18, "违约责任", "核对双方违约金是否对等、合理"); Add(panel, 19, "争议解决", "明确管辖法院或合法仲裁约定");
        split.Panel1.Controls.Add(panel);
 Panel right = split.Panel2; right.Padding = new Padding(12); Label rl = Theme.Label("风险提示清单"); rl.Dock = DockStyle.Top; rl.Height = 28; right.Controls.Add(rl);
        report = Theme.Input(true); report.Dock = DockStyle.Fill; report.ReadOnly = true; report.BackColor = Color.White; right.Controls.Add(report);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 46;
        actions.Controls.Add(Theme.Button("生成清单", Generate)); actions.Controls.Add(Theme.Button("全部勾选", delegate { foreach (RentalCheck c in checks) c.Box.Checked = true; })); actions.Controls.Add(Theme.Button("清空", delegate { foreach (RentalCheck c in checks) c.Box.Checked = false; })); actions.Controls.Add(Theme.Button("复制", delegate { Theme.Copy(report.Text, this); })); right.Controls.Add(actions); Controls.Add(split);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 25; Controls.Add(error);
        Label disclaimer = Theme.Label("仅供参考，具体以法律规定为准"); disclaimer.Dock = DockStyle.Bottom; disclaimer.Height = 28; disclaimer.ForeColor = Theme.ErrorColor; Controls.Add(disclaimer);
        split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }
    private void Add(TableLayoutPanel panel, int index, string title, string risk)
    {
        CheckBox b = new CheckBox(); b.Text = title + "\n" + risk; b.AutoSize = false; b.Width = 300; b.Height = 50; b.Dock = DockStyle.Fill; b.TextAlign = ContentAlignment.MiddleLeft; b.Padding = new Padding(5, 2, 5, 2);
        panel.Controls.Add(b, index % 2, index / 2); checks.Add(new RentalCheck(title, risk, b));
    }
    private void Generate(object sender, EventArgs e)
    {
        int checkedCount = checks.FindAll(x => x.Box.Checked).Count; StringBuilder sb = new StringBuilder(); sb.AppendLine("租房合同要点检查清单"); sb.AppendLine("已核对：" + checkedCount + " / " + checks.Count); sb.AppendLine();
        if (checkedCount == 0) { OfficeUi.Error(error, "尚未勾选任何已核对项目。"); }
        else { OfficeUi.Error(error, ""); }
        sb.AppendLine("建议进一步核对："); foreach (RentalCheck c in checks) if (!c.Box.Checked) sb.AppendLine("□ " + c.Title + "：" + c.Risk);
        sb.AppendLine(); sb.AppendLine("签约前建议："); sb.AppendLine("1. 核验出租人身份和房屋权属或授权。"); sb.AppendLine("2. 对房屋现状、表计读数和家具家电拍照留证。"); sb.AppendLine("3. 租金、押金支付保留可追溯记录。"); sb.AppendLine("4. 不轻信口头承诺，变更内容尽量书面确认。");
        sb.AppendLine(); sb.AppendLine("仅供参考，具体以法律规定为准"); report.Text = sb.ToString();
    }
}
