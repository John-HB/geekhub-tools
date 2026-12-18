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
    readonly List<string[]> all = new List<string[]>();
    TextBox q;
    ComboBox brand;
    DataGridView grid;
    Label count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "家电故障代码速查";
        Font = Kit.UiFont;
        ClientSize = new Size(960, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索代码或现象", 16, 18, 110, 23));
        q = Kit.TextBox("", 130, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        Controls.Add(Kit.Label("设备类型", 366, 18, 66, 23));
        brand = Kit.ComboBox(new string[] { "全部", "空调", "洗衣机", "冰箱", "热水器", "油烟机", "洗碗机" }, 434, 15, 110);
        brand.SelectedIndexChanged += (s, e) => Filter();
        Controls.Add(brand);
        count = Kit.Label("", 560, 18, 380, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 48, 928, 500, "设备", "代码", "含义", "可能原因", "处理建议");
        Controls.Add(grid);
        foreach (string line in Data.Split('\n'))
        {
            string s = line.Trim();
            if (s.Length > 0) all.Add(s.Split('|'));
        }
        Filter();
        Label tip = Kit.Label("说明：代码含义按主流品牌通用规则整理，各品牌编号可能不同，请以说明书为准；涉及制冷剂、燃气与强电部件请找持证师傅处理。", 16, 556, 928, 40);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        string b = brand.SelectedItem == null ? "全部" : brand.SelectedItem.ToString();
        int n = 0;
        foreach (string[] r in all)
        {
            if (b != "全部" && r[0] != b) continue;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "命中 " + n + " 条 / 内置 " + all.Count + " 条";
    }

    const string Data =
"空调|E1|高压保护 / 系统压力过高|冷凝器脏堵、外机散热差、制冷剂过多|清洗冷凝器与外机翅片，检查外机周围是否遮挡\n" +
"空调|E2|防冻结保护|内机滤网脏、风机转速低、缺氟|清洗滤网与蒸发器，检查风机电容\n" +
"空调|E3|低压保护 / 缺氟|制冷剂泄漏、管路折扁、阀门未开|检查高低压阀是否全开，联系师傅查漏加氟\n" +
"空调|E4|排气温度过高|缺氟、压缩机过热、散热不良|停机 30 分钟再试，仍报错需检修压缩机\n" +
"空调|E5|过流保护|电压低、压缩机卡缸、电容失效|测量电压是否低于 198V，更换启动电容\n" +
"空调|E6|通讯故障|内外机连接线松脱、主板故障|断电重插通讯线，检查接线端子是否氧化\n" +
"空调|F1|室内环温传感器故障|传感器开路或短路|更换内机环温传感器（常见 5k/10k）\n" +
"空调|F2|室内管温传感器故障|蒸发器传感器异常|检查插头是否松动，必要时换传感器\n" +
"空调|F3|室外环温传感器故障|外机传感器异常|检查外机接线，雨后进水易发\n" +
"空调|H6|无室内机反馈 / 电机堵转|内风机故障、PG 电机线松|断电重启，检查风机插头与风轮是否卡住\n" +
"洗衣机|E1|进水异常 / 进水超时|水龙头未开、进水阀滤网堵、水压不足|检查水龙头与进水管，清洗进水阀滤网\n" +
"洗衣机|E2|排水异常 / 排水超时|排水管折弯、过滤器堵塞、排水泵故障|清理底部过滤器与排水管，检查泵是否有异物\n" +
"洗衣机|E3|门未关好 / 门锁异常|门钩未到位、门锁开关损坏|重新关门，听是否有锁扣声，必要时换门锁\n" +
"洗衣机|E4|水位传感器异常|气管脱落、传感器故障|检查水位压力管是否脱落或积水\n" +
"洗衣机|E5|电机过热 / 驱动故障|负载过重、皮带松、变频板故障|减少衣物量，检查皮带张力\n" +
"洗衣机|UE / U4|衣物不平衡|大件衣物缠绕、机器未调平|暂停后抖散衣物，调整底脚水平\n" +
"冰箱|E1|冷藏室传感器故障|传感器开路/短路|断电 5 分钟重启，仍报错换传感器\n" +
"冰箱|E2|冷冻室传感器故障|传感器异常|同上，检查冷冻室风道结冰\n" +
"冰箱|E5|化霜故障|化霜加热器或化霜传感器坏|断电化霜 24 小时后重启，反复出现需换件\n" +
"冰箱|F1|环境温度传感器故障|室温探头异常|检查门封是否漏气导致结露\n" +
"冰箱|H|高温报警|门未关严、散热差、制冷剂不足|检查门封与背部散热间隙（≥10 cm）\n" +
"热水器|E1|点火失败|燃气未通、点火针脏、水压不足|确认燃气阀开启，擦拭点火针，检查水压\n" +
"热水器|E2|意外熄火|火焰检测针积碳、风压开关动作|清洁火焰检测针，检查排烟管是否倒风\n" +
"热水器|E3|过热保护|水流量小、水垢堵塞、温控器故障|清洗进水滤网与换热器除垢\n" +
"热水器|E4|风压故障|风机不转、烟管堵塞|检查烟管出口是否被异物或积雪堵住\n" +
"热水器|E5|水温传感器故障|传感器开路/短路|断电重启，仍报错更换传感器\n" +
"油烟机|E1|电机过流|叶轮积油卡滞、电容失效|断电后清洗叶轮，检查启动电容\n" +
"油烟机|E2|转速异常|霍尔元件故障、主板异常|断电重启，检查电机插头\n" +
"油烟机|E3|油杯满 / 清洁提醒|长期未清理|清空油杯并复位（长按照明键 3 秒常见）\n" +
"洗碗机|E1|进水异常|进水阀堵、水压不足|清洗进水滤网，确认水压 ≥0.04 MPa\n" +
"洗碗机|E2|排水异常|过滤器堵、排水泵卡|清理过滤网与排水泵异物\n" +
"洗碗机|E3|加热故障|加热管或温控器坏|断电重启，仍报错需检修加热组件\n" +
"洗碗机|E4|漏水保护|门封老化、底部积水|擦干底部积水，检查门封条\n" +
"空调|CL|自清洁提示|滤网需清洗或自清洁模式|取出滤网水洗晾干，运行自清洁程序\n" +
"空调|DF|化霜中|制热时室外机结霜自动除霜|属正常现象，等待 10–15 分钟自动恢复\n" +
"冰箱|Lo|低温报警|冷冻室温度过高|检查是否刚放入大量常温食物或门未关\n" +
"通用|无显示|整机不上电|插座无电、保险丝熔断、电源板故障|先用其他电器测插座，检查漏保是否跳闸\n" +
"通用|跳闸|漏电保护动作|受潮漏电、线缆破损、加热管漏电|拔掉插头逐一排查，潮湿部位烘干后再试\n" +
"通用|异响|运行噪音大|安装不平、螺丝松动、轴承磨损|调平底脚，紧固外壳螺丝，异响持续需换轴承\n" +
"通用|漏水|机身渗水|排水管脱落、密封圈老化、内胆破损|检查排水管接口与门封，内胆问题需专业维修";
}
