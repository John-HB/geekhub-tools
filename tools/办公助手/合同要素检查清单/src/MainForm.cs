using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class CheckElement { public string Title, Detail; public CheckBox Box; public CheckElement(string title, string detail, CheckBox box) { Title=title; Detail=detail; Box=box; } }

internal sealed class MainForm : Form
{
    private const string ToolName = "合同要素检查清单";
    private readonly ComboBox contractType; private readonly List<CheckElement> checks = new List<CheckElement>(); private readonly TextBox report; private readonly Label error;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1050; Height = 780; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("按合同类型逐项勾选要素，自动生成缺失项报告。检查不能替代律师审阅。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
 Panel top = new Panel(); top.Dock = DockStyle.Top; top.Height = 48; top.Padding = new Padding(10, 6, 10, 6);
        top.Controls.Add(Theme.Label("合同类型")); contractType = new ComboBox(); contractType.Location = new Point(90, 8); contractType.Width = 190; contractType.DropDownStyle = ComboBoxStyle.DropDownList;
        contractType.Items.AddRange(new object[] { "请选择", "买卖合同", "租赁合同", "服务合同", "劳动合同", "借款合同", "技术合同" }); contractType.SelectedIndex = 0; top.Controls.Add(contractType);
        error = Theme.Label(""); error.Location = new Point(300, 10); error.Width = 600; top.Controls.Add(error); Controls.Add(top);
        SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill; SplitterSafety.Set(split, 610); split.Panel1MinSize = 480; split.Panel2MinSize = 350;
        TableLayoutPanel checkPanel = new TableLayoutPanel(); checkPanel.Dock = DockStyle.Fill; checkPanel.ColumnCount = 2; checkPanel.Padding = new Padding(12); checkPanel.AutoScroll = true;
        checkPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); checkPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        AddCheck(checkPanel, 0, "合同主体", "明确各方名称、证件号、住所和联系方式");
        AddCheck(checkPanel, 1, "标的", "写清货物、服务、租赁物或工作的具体内容");
        AddCheck(checkPanel, 2, "数量与质量", "约定数量、规格、标准和质量要求");
        AddCheck(checkPanel, 3, "价款与支付", "明确总价、单价、币种、付款时间和方式");
        AddCheck(checkPanel, 4, "发票与税费", "明确发票类型及税费承担");
        AddCheck(checkPanel, 5, "履行期限", "约定开始、结束和关键时间节点");
        AddCheck(checkPanel, 6, "履行地点", "约定交付、服务或验收地点");
        AddCheck(checkPanel, 7, "交付与验收", "明确交付方式、验收标准和异议期限");
        AddCheck(checkPanel, 8, "双方权利义务", "分别列明各方应承担的义务");
        AddCheck(checkPanel, 9, "保密条款", "约定保密信息范围、期限和违约责任");
        AddCheck(checkPanel, 10, "知识产权", "明确成果归属、许可和使用范围");
        AddCheck(checkPanel, 11, "违约责任", "约定违约金或损失赔偿计算方式");
        AddCheck(checkPanel, 12, "合同解除", "约定解除条件、程序和后果");
        AddCheck(checkPanel, 13, "不可抗力", "约定通知、证明和后果处理");
        AddCheck(checkPanel, 14, "争议解决", "明确诉讼或仲裁及有管辖权的机构");
        AddCheck(checkPanel, 15, "通知与送达", "约定联系地址、电子邮箱和送达方式");
        AddCheck(checkPanel, 16, "生效与份数", "明确生效条件、份数和持有方式");
        AddCheck(checkPanel, 17, "签署信息", "签字盖章、法定代表人和签署日期完整");
        split.Panel1.Controls.Add(checkPanel);
 Panel right = split.Panel2; right.Padding = new Padding(12); Label rl = Theme.Label("缺失项报告"); rl.Dock = DockStyle.Top; rl.Height = 28; right.Controls.Add(rl);
        report = Theme.Input(true); report.Dock = DockStyle.Fill; report.ReadOnly = true; report.BackColor = Color.White; right.Controls.Add(report);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 46;
        actions.Controls.Add(Theme.Button("生成报告", Generate)); actions.Controls.Add(Theme.Button("全部勾选", delegate { foreach (CheckElement c in checks) c.Box.Checked = true; }));
        actions.Controls.Add(Theme.Button("清空", delegate { foreach (CheckElement c in checks) c.Box.Checked = false; })); actions.Controls.Add(Theme.Button("复制", delegate { Theme.Copy(report.Text, this); })); right.Controls.Add(actions); Controls.Add(split);
        Label disclaimer = Theme.Label("仅供参考，具体以法律规定为准"); disclaimer.Dock = DockStyle.Bottom; disclaimer.Height = 28; disclaimer.ForeColor = Theme.ErrorColor; Controls.Add(disclaimer);
head.BringToFront(); // 修正停靠顺序
top.BringToFront(); // 修正停靠顺序
split.BringToFront(); // 修正停靠顺序
        split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }
    private void AddCheck(TableLayoutPanel panel, int index, string title, string detail)
    {
        CheckBox box = new CheckBox(); box.Text = title + "\n" + detail; box.AutoSize = false; box.Width = 275; box.Height = 48; box.Dock = DockStyle.Fill; box.TextAlign = ContentAlignment.MiddleLeft; box.Padding = new Padding(4, 2, 4, 2);
        panel.Controls.Add(box, index % 2, index / 2); checks.Add(new CheckElement(title, detail, box));
    }
    private void Generate(object sender, EventArgs e)
    {
        if (contractType.SelectedIndex <= 0) { OfficeUi.Error(error, "请先选择合同类型。"); return; } OfficeUi.Error(error, "");
        List<CheckElement> missing = checks.FindAll(x => !x.Box.Checked); StringBuilder sb = new StringBuilder();
        sb.AppendLine("合同要素检查清单"); sb.AppendLine("合同类型：" + contractType.Text); sb.AppendLine("已检查：" + checks.Count + " 项；缺失：" + missing.Count + " 项");
        sb.AppendLine(); if (missing.Count == 0) sb.AppendLine("通用要素已全部勾选，但仍需核对条款表述和实际履行风险。");
        else { sb.AppendLine("缺失要素："); foreach (CheckElement c in missing) sb.AppendLine("□ " + c.Title + "：" + c.Detail); }
        sb.AppendLine(); sb.AppendLine("风险提示："); sb.AppendLine("1. 检查金额、日期、主体名称和签署页是否一致。"); sb.AppendLine("2. 对免除自身责任、限制对方权利的格式条款重点审阅。");
        sb.AppendLine("3. 重大或高金额合同建议由专业律师结合交易背景审核。"); sb.AppendLine(); sb.AppendLine("仅供参考，具体以法律规定为准");
        report.Text = sb.ToString();
    }
}
