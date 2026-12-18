using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

public static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += Kit.GlobalException;
        AppDomain.CurrentDomain.UnhandledException += Kit.DomainException;
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    const string Tool = "文献格式批量转换";
    TextBox input, output;
    ComboBox style;
    CheckBox numberBox;
    Label err, count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(940, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("原始条目（每行一条：作者|题名|期刊|年|卷(期)|页码|DOI）", 16, 18, 520, 23));
        input = Kit.TextBox("", 16, 44, 440, true);
        input.Height = 470;
        input.ScrollBars = ScrollBars.Both;
        input.WordWrap = false;
        Controls.Add(input);
        Controls.Add(Kit.Label("输出格式", 476, 18, 70, 23));
        style = Kit.ComboBox(new string[] { "GB/T 7714（中文常用）", "APA 第 7 版", "MLA 第 9 版" }, 550, 15, 200);
        Controls.Add(style);
        numberBox = new CheckBox();
        numberBox.Text = "加序号（GB/T 7714 顺序编码制）";
        numberBox.Location = new Point(550, 50);
        numberBox.Size = new Size(300, 24);
        numberBox.Font = Kit.UiFont;
        Controls.Add(numberBox);
        err = Kit.ErrorLabel(476, 80, 448); Controls.Add(err);
        Controls.Add(Kit.Button("转换", 476, 112, 100, Run));
        Controls.Add(Kit.Button("复制结果", 586, 112, 100, Copy));
        Controls.Add(Kit.Button("示例", 696, 112, 80, Demo));
        count = Kit.Label("", 476, 152, 448, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        Controls.Add(Kit.Label("转换结果", 476, 180, 200, 23));
        output = Kit.TextBox("", 476, 206, 448, true);
        output.Height = 430;
        output.ReadOnly = true;
        output.ScrollBars = ScrollBars.Both;
        output.WordWrap = false;
        Controls.Add(output);
        Controls.Add(Kit.Label("说明：作者用逗号分隔，三个以上建议写全前三作者后加「等 / et al.」；字段缺失可留空，但竖线数量要保持一致。", 16, 528, 440, 60));
    }

    void Demo(object sender, EventArgs e)
    {
        input.Text =
            "张伟, 李娜, 王强|基于深度学习的短期负荷预测方法|电力系统自动化|2023|47(12)|35-42|10.7500/AEPS2023010100\r\n" +
            "Smith J, Lee K, Brown M|A survey on time series forecasting|IEEE Transactions on Power Systems|2022|37(4)|1123-1135|10.1109/TPWRS.2021.3123456";
    }

    void Copy(object sender, EventArgs e)
    {
        if (output.Text.Length == 0) { Kit.SetError(err, "还没有可复制的结果，请先转换。"); return; }
        try { Clipboard.SetText(output.Text); Kit.Info("已复制到剪贴板。"); }
        catch (Exception ex) { Kit.Error("复制失败：" + ex.Message); }
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        output.Text = "";
        string[] lines = input.Text.Replace("\r\n", "\n").Split('\n');
        StringBuilder sb = new StringBuilder();
        int n = 0, bad = 0;
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            string[] f = line.Split('|');
            if (f.Length < 6) { bad++; continue; }
            string authors = f[0].Trim(), title = f[1].Trim(), journal = f[2].Trim();
            string year = f[3].Trim(), vol = f[4].Trim(), pages = f[5].Trim();
            string doi = f.Length > 6 ? f[6].Trim() : "";
            string item;
            if (style.SelectedIndex == 0)
            {
                item = authors + ". " + title + "[J]. " + journal + ", " + year;
                if (vol.Length > 0) item += ", " + vol;
                if (pages.Length > 0) item += ": " + pages;
                item += ".";
                if (doi.Length > 0) item += " DOI:" + doi + ".";
            }
            else if (style.SelectedIndex == 1)
            {
                item = authors + " (" + year + "). " + title + ". " + journal;
                if (vol.Length > 0) item += ", " + vol;
                if (pages.Length > 0) item += ", " + pages;
                item += ".";
                if (doi.Length > 0) item += " https://doi.org/" + doi;
            }
            else
            {
                item = authors + ". \"" + title + ".\" " + journal;
                if (vol.Length > 0) item += ", vol. " + vol;
                item += ", " + year;
                if (pages.Length > 0) item += ", pp. " + pages;
                item += ".";
            }
            n++;
            sb.AppendLine(numberBox.Checked ? "[" + n + "] " + item : item);
        }
        output.Text = sb.ToString();
        count.Text = "成功 " + n + " 条" + (bad > 0 ? "，跳过字段不足的 " + bad + " 行" : "");
        if (n == 0) Kit.SetError(err, "没有解析出任何条目，请检查每行是否有 6 个以上竖线分隔字段。");
    }
}
