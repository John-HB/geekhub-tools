using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class ClauseRule { public string Name; public string[] Keywords; public ClauseRule(string name, params string[] words) { Name=name; Keywords=words; } }

internal sealed class MainForm : Form
{
    private readonly TextBox contract, result; private readonly Label error;
    private readonly List<ClauseRule> rules = new List<ClauseRule>
    {
        new ClauseRule("合同主体", "甲方", "乙方", "出卖人", "买受人", "出租方", "承租方", "用人单位", "劳动者"),
        new ClauseRule("标的", "标的", "货物", "服务", "租赁物", "房屋", "产品", "工作内容"),
        new ClauseRule("价款金额", "价款", "价格", "金额", "费用", "租金", "工资", "报酬"),
        new ClauseRule("付款方式", "支付", "付款", "转账", "现金", "结算", "银行账户"),
        new ClauseRule("履行期限", "期限", "履行期", "交付日期", "开工", "竣工", "服务期"),
        new ClauseRule("交付履行", "交付", "交货", "提供", "履行", "安装", "运输"),
        new ClauseRule("验收检验", "验收", "检验", "确认", "异议", "质量要求", "质量标准"),
        new ClauseRule("违约责任", "违约", "赔偿", "违约金", "损失", "责任"),
        new ClauseRule("争议解决", "争议", "仲裁", "诉讼", "管辖", "人民法院"),
        new ClauseRule("合同解除", "解除", "终止", "变更", "协商一致"),
        new ClauseRule("不可抗力", "不可抗力", "自然灾害", "政府行为"),
        new ClauseRule("签署生效", "签字", "盖章", "签署", "生效", "一式"),
        new ClauseRule("保密条款", "保密", "商业秘密", "信息披露"),
        new ClauseRule("通知送达", "通知", "送达", "地址", "电子邮件")
    };
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "合同条款检查"; Width = 1120; Height = 760; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("粘贴合同正文，检查关键条款关键词并定位首次出现位置；结果仅供初步筛查。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill; SplitterSafety.Set(split, 570); split.Panel1MinSize = 450; split.Panel2MinSize = 420;
 Panel left = split.Panel1; left.Padding = new Padding(10); Label l = Theme.Label("合同正文"); l.Dock = DockStyle.Top; l.Height = 26; left.Controls.Add(l);
        contract = Theme.Input(true); contract.Dock = DockStyle.Fill; contract.BackColor = Color.White; left.Controls.Add(contract);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 44; actions.Controls.Add(Theme.Button("开始检查", Check)); actions.Controls.Add(Theme.Button("清空", delegate { contract.Clear(); result.Clear(); })); left.Controls.Add(actions);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 24; left.Controls.Add(error);
 Panel right = split.Panel2; right.Padding = new Padding(10); Label r = Theme.Label("检查结果与原文定位"); r.Dock = DockStyle.Top; r.Height = 26; right.Controls.Add(r);
        result = Theme.Input(true); result.Dock = DockStyle.Fill; result.ReadOnly = true; result.BackColor = Color.White; right.Controls.Add(result);
        FlowLayoutPanel rightActions = new FlowLayoutPanel(); rightActions.Dock = DockStyle.Bottom; rightActions.Height = 44; rightActions.Controls.Add(Theme.Button("复制报告", delegate { Theme.Copy(result.Text, this); })); right.Controls.Add(rightActions); Controls.Add(split);
        Label disclaimer = Theme.Label("仅供参考，具体以法律规定为准"); disclaimer.Dock = DockStyle.Bottom; disclaimer.Height = 28; disclaimer.ForeColor = Theme.ErrorColor; Controls.Add(disclaimer);
        split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }
    private void Check(object sender, EventArgs e)
    {
        string text = contract.Text; if (string.IsNullOrWhiteSpace(text)) { OfficeUi.Error(error, "请先粘贴合同正文。"); return; } OfficeUi.Error(error, "");
        StringBuilder sb = new StringBuilder(); List<string> missing = new List<string>(); int present = 0;
        foreach (ClauseRule rule in rules)
        {
            int best = -1, position = -1; string keyword = "";
            foreach (string word in rule.Keywords) { int p = text.IndexOf(word, StringComparison.OrdinalIgnoreCase); if (p >= 0 && (best < 0 || p < best)) { best = p; position = p; keyword = word; } }
            if (position >= 0)
            {
                present++; int line = 1; for (int i = 0; i < position; i++) if (text[i] == '\n') line++;
                int lineStart = text.LastIndexOf('\n', position - 1) + 1; int lineEnd = text.IndexOf('\n', position); if (lineEnd < 0) lineEnd = text.Length;
                string lineText = text.Substring(lineStart, Math.Max(0, lineEnd - lineStart)).Trim().Replace('\r', ' '); if (lineText.Length > 90) lineText = lineText.Substring(0, 90) + "…";
                sb.AppendLine("✓ " + rule.Name + "：命中“" + keyword + "”，第 " + line + " 行，字符位置 " + (position + 1)); sb.AppendLine("  " + lineText);
            }
            else { missing.Add(rule.Name); sb.AppendLine("✗ " + rule.Name + "：未命中关键词"); }
        }
        sb.Insert(0, "合同关键词检查报告\r\n已命中：" + present + " / " + rules.Count + "；待核对：" + missing.Count + "\r\n" + (missing.Count == 0 ? "全部关键类别均有命中，但仍需核对条款是否完整有效。\r\n" : "缺失类别：" + string.Join("、", missing.ToArray()) + "\r\n") + "\r\n");
        sb.AppendLine(); sb.AppendLine("提示：关键词缺失不等于一定没有相关条款；同义词或特殊表达可能未命中。"); sb.AppendLine("仅供参考，具体以法律规定为准"); result.Text = sb.ToString();
    }
}
