using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 烘焙换算：圆模尺寸（面积比）+ 温度 °C↔°F + 克↔杯↔盎司
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private ComboBox cboFrom, cboTo;
    private NumericUpDown numRef;
    private Label lblMold;
    private TextBox txtC, txtF;
    private bool updatingTemp;
    private ComboBox cboIng;
    private TextBox txtGram, txtCup;
    private Label lblOz;
    private bool updatingIng;
    private Label lblHint;

    // 常见食材：每杯克数（手写预设）
    private static readonly string[][] Ingredients =
    {
        new[] { "低筋面粉", "120" }, new[] { "中筋面粉", "130" }, new[] { "细砂糖", "200" },
        new[] { "糖粉", "150" }, new[] { "红糖(压实)", "220" }, new[] { "黄油", "227" },
        new[] { "牛奶", "244" }, new[] { "淡奶油", "240" }, new[] { "水", "240" },
        new[] { "全蛋液", "240" }, new[] { "蜂蜜", "340" }, new[] { "可可粉", "110" },
        new[] { "玉米淀粉", "128" }, new[] { "燕麦片", "90" }, new[] { "碎坚果", "120" }
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "烘焙换算";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 620);
        Size = new Size(660, 640);

        // 一、模具换算
        var gb1 = new GroupBox { Text = "① 圆模尺寸换算（按底面积比）", Location = new Point(15, 12), Size = new Size(620, 150) };
        var l1 = new Label { Text = "原模具：", AutoSize = true, Location = new Point(18, 34) };
        cboFrom = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(80, 30), Width = 90 };
        var l2 = new Label { Text = "目标模具：", AutoSize = true, Location = new Point(200, 34) };
        cboTo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(280, 30), Width = 90 };
        foreach (var inch in new[] { "6寸", "7寸", "8寸", "9寸", "10寸", "12寸" })
        {
            cboFrom.Items.Add(inch);
            cboTo.Items.Add(inch);
        }
        cboFrom.SelectedIndex = 0;
        cboTo.SelectedIndex = 2;
        var l3 = new Label { Text = "原配方参考量(克)：", AutoSize = true, Location = new Point(18, 70) };
        numRef = new NumericUpDown { Location = new Point(140, 66), Width = 90, Minimum = 1, Maximum = 100000, Value = 100 };
        lblMold = new Label { Text = "", AutoSize = true, Location = new Point(18, 104), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
        cboFrom.SelectedIndexChanged += (s, e) => MoldCalc();
        cboTo.SelectedIndexChanged += (s, e) => MoldCalc();
        numRef.ValueChanged += (s, e) => MoldCalc();
        gb1.Controls.AddRange(new Control[] { l1, cboFrom, l2, cboTo, l3, numRef, lblMold });

        // 二、温度换算
        var gb2 = new GroupBox { Text = "② 温度换算 °C ↔ °F", Location = new Point(15, 170), Size = new Size(620, 90) };
        var l4 = new Label { Text = "摄氏度 °C：", AutoSize = true, Location = new Point(18, 36) };
        txtC = new TextBox { Location = new Point(100, 32), Width = 100, Text = "180" };
        var l5 = new Label { Text = "华氏度 °F：", AutoSize = true, Location = new Point(240, 36) };
        txtF = new TextBox { Location = new Point(322, 32), Width = 100, Text = "356" };
        txtC.TextChanged += (s, e) => TempCalc(false);
        txtF.TextChanged += (s, e) => TempCalc(true);
        gb2.Controls.AddRange(new Control[] { l4, txtC, l5, txtF });

        // 三、重量↔体积
        var gb3 = new GroupBox { Text = "③ 克 ↔ 杯 ↔ 盎司（按食材密度）", Location = new Point(15, 268), Size = new Size(620, 130) };
        var l6 = new Label { Text = "食材：", AutoSize = true, Location = new Point(18, 32) };
        cboIng = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(70, 28), Width = 160 };
        foreach (var ing in Ingredients) cboIng.Items.Add(ing[0]);
        cboIng.SelectedIndex = 0;
        var l7 = new Label { Text = "克数：", AutoSize = true, Location = new Point(18, 68) };
        txtGram = new TextBox { Location = new Point(70, 64), Width = 100, Text = "200" };
        var l8 = new Label { Text = "杯数：", AutoSize = true, Location = new Point(200, 68) };
        txtCup = new TextBox { Location = new Point(252, 64), Width = 100, Text = "1.67" };
        lblOz = new Label { Text = "≈ 7.05 盎司", AutoSize = true, Location = new Point(380, 68), ForeColor = Color.Gray };
        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(18, 96) };
        txtGram.TextChanged += (s, e) => IngCalc(false);
        txtCup.TextChanged += (s, e) => IngCalc(true);
        cboIng.SelectedIndexChanged += (s, e) => { if (!updatingIng) IngCalc(false); };
        gb3.Controls.AddRange(new Control[] { l6, cboIng, l7, txtGram, l8, txtCup, lblOz, lblHint });

        var lblNote = new Label
        {
            Text = "模具换算按圆形底面积比 πr² 计算；杯换算按美制 1 杯 ≈ 240ml，\r\n1 盎司 ≈ 28.35 克。密度表为常用近似值，建议按配方微调。",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(18, 406),
            Size = new Size(600, 50)
        };

        Controls.AddRange(new Control[] { gb1, gb2, gb3, lblNote });
        MoldCalc();
    }

    private void MoldCalc()
    {
        double from = 6 + cboFrom.SelectedIndex;
        double to = 6 + cboTo.SelectedIndex;
        if (cboFrom.SelectedIndex == 5) from = 12;
        if (cboTo.SelectedIndex == 5) to = 12;
        double ratio = to * to / (from * from);
        double areaF = Math.PI * (from / 2) * (from / 2);
        double areaT = Math.PI * (to / 2) * (to / 2);
        double v = (double)numRef.Value * ratio;
        lblMold.Text = string.Format(CultureInfo.InvariantCulture,
            "用量 ×{0:0.00}　面积 {1:0} → {2:0} 平方寸　示例：{3:0} 克 → {4:0} 克",
            ratio, areaF, areaT, (double)numRef.Value, v);
    }

    private void TempCalc(bool fromF)
    {
        if (updatingTemp) return;
        updatingTemp = true;
        double v;
        if (fromF)
        {
            if (double.TryParse(txtF.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                txtC.Text = Math.Round((v - 32) * 5.0 / 9.0, 1).ToString(CultureInfo.InvariantCulture);
                lblHint.ForeColor = Color.Firebrick;
                lblHint.Text = "";
            }
        }
        else
        {
            if (double.TryParse(txtC.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                txtF.Text = Math.Round(v * 9.0 / 5.0 + 32, 1).ToString(CultureInfo.InvariantCulture);
            }
        }
        updatingTemp = false;
    }

    private void IngCalc(bool fromCup)
    {
        if (updatingIng) return;
        updatingIng = true;
        double density = double.Parse(Ingredients[cboIng.SelectedIndex][1], CultureInfo.InvariantCulture);
        double v;
        if (fromCup)
        {
            if (double.TryParse(txtCup.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0)
            {
                txtGram.Text = Math.Round(v * density, 1).ToString(CultureInfo.InvariantCulture);
                lblOz.Text = "≈ " + (v * density / 28.3495).ToString("0.00") + " 盎司";
                lblHint.Text = "";
            }
        }
        else
        {
            if (double.TryParse(txtGram.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0)
            {
                txtCup.Text = Math.Round(v / density, 2).ToString(CultureInfo.InvariantCulture);
                lblOz.Text = "≈ " + (v / 28.3495).ToString("0.00") + " 盎司";
                lblHint.Text = "";
            }
        }
        updatingIng = false;
    }
}
