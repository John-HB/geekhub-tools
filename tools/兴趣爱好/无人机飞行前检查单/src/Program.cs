using System;
using System.Collections.Generic;
using System.Drawing;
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
    static readonly string[] Groups = new string[] { "飞行器", "遥控与图传", "环境与场地", "法规与准备" };
    static readonly string[][] Items = new string[][] {
        new string[] { "桨叶无裂纹、无变形，螺丝紧固", "电池电量 ≥ 90%，无鼓包", "机身与云台无异物、镜头洁净", "固件与限飞数据库已更新", "存储卡有余量、格式正确" },
        new string[] { "遥控器电量充足，摇杆回中正常", "天线展开，图传信号正常", "手机/平板电量与支架牢固", "返航高度与失联行为已设定" },
        new string[] { "风速 ≤ 8 m/s（约 5 级），无强阵风", "无雨雪，能见度良好", "起飞点开阔，远离人群与高压线", "GPS 卫星数 ≥ 12，指南针已校准" },
        new string[] { "确认不在禁飞区/限高区（查官方地图）", "已完成实名登记，机身在册", "起降区已清场并设置观察员", "已告知同行者应急降落点" }
    };
    readonly List<CheckBox> boxes = new List<CheckBox>();
    Label progress;
    Button reset;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "无人机飞行前检查单";
        Font = Kit.UiFont;
        ClientSize = new Size(820, 660);
        StartPosition = FormStartPosition.CenterScreen;
        int x = 20, y = 16;
        for (int g = 0; g < Groups.Length; g++)
        {
            Label l = Kit.Label("■ " + Groups[g], x, y, 300, 24);
            l.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            Controls.Add(l);
            y += 28;
            foreach (string item in Items[g])
            {
                CheckBox cb = new CheckBox();
                cb.Text = item;
                cb.Location = new Point(x + 12, y);
                cb.Size = new Size(740, 24);
                cb.Font = Kit.UiFont;
                cb.CheckedChanged += (s, e) => Update1();
                boxes.Add(cb);
                Controls.Add(cb);
                y += 26;
            }
            y += 8;
        }
        progress = Kit.Label("", 20, y + 8, 480, 28);
        progress.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        progress.ForeColor = Color.SeaGreen;
        Controls.Add(progress);
        reset = Kit.Button("全部清除", 520, y + 6, 100, (s, e) => { foreach (CheckBox c in boxes) c.Checked = false; });
        Controls.Add(reset);
        Controls.Add(Kit.Button("全部确认", 630, y + 6, 100, (s, e) => { foreach (CheckBox c in boxes) c.Checked = true; }));
        Label tip = Kit.Label("提醒：任一项未通过都不要起飞；电池温度低于 10℃ 时先预热，起飞后先在 2-3 米高度悬停 10 秒确认姿态稳定。", 20, y + 48, 760, 60);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        Update1();
    }

    void Update1()
    {
        int done = 0;
        foreach (CheckBox c in boxes) if (c.Checked) done++;
        progress.Text = "已完成 " + done + " / " + boxes.Count + (done == boxes.Count ? "    ✔ 可以起飞" : "    尚有未确认项");
        progress.ForeColor = done == boxes.Count ? Color.SeaGreen : (done == 0 ? Color.Firebrick : Color.DarkOrange);
    }
}
