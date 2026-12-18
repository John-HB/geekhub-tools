using System;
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
    NumericUpDown age, height, weight;
    ComboBox sex, activity, goal;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "每日热量与三大营养素分配";
        Font = Kit.UiFont;
        ClientSize = new Size(850, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("性别", 20, 22, 40, 23));
        sex = Kit.ComboBox(new string[] { "男", "女" }, 62, 19, 80); Controls.Add(sex);
        Controls.Add(Kit.Label("年龄", 154, 22, 40, 23));
        age = Kit.Number(30m, 10, 100, 0, 196, 19, 60); Controls.Add(age);
        Controls.Add(Kit.Label("身高 cm", 268, 22, 60, 23));
        height = Kit.Number(172m, 100, 230, 0, 330, 19, 70); Controls.Add(height);
        Controls.Add(Kit.Label("体重 kg", 412, 22, 60, 23));
        weight = Kit.Number(68m, 25, 250, 1, 474, 19, 70); Controls.Add(weight);
        Controls.Add(Kit.Label("活动量", 556, 22, 50, 23));
        activity = Kit.ComboBox(new string[] { "久坐", "轻度", "中度", "高强度" }, 608, 19, 100); Controls.Add(activity);
        Controls.Add(Kit.Label("目标", 20, 60, 40, 23));
        goal = Kit.ComboBox(new string[] { "维持体重", "减脂 -20%", "增肌 +10%" }, 62, 57, 130);
        goal.SelectedIndexChanged += (s, e) => Calc(null, null);
        Controls.Add(goal);
        err = Kit.ErrorLabel(206, 60, 620); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 20, 88, 110, Calc));
        res = Kit.Label("", 20, 128, 810, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 170, 810, true);
        detail.Height = 470;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double w = (double)weight.Value, h = (double)height.Value, a = (double)age.Value;
        bool male = sex.SelectedIndex == 0;
        double bmr = 10 * w + 6.25 * h - 5 * a + (male ? 5 : -161);
        double[] f = new double[] { 1.2, 1.375, 1.55, 1.725 };
        double tdee = bmr * f[activity.SelectedIndex];
        double target = goal.SelectedIndex == 1 ? tdee * 0.8 : (goal.SelectedIndex == 2 ? tdee * 1.1 : tdee);
        double bmi = w / Math.Pow(h / 100.0, 2);
        double protein = w * (goal.SelectedIndex == 2 ? 2.0 : (goal.SelectedIndex == 1 ? 1.8 : 1.4));
        double fatCal = target * 0.27;
        double fat = fatCal / 9;
        double carb = (target - protein * 4 - fatCal) / 4;
        if (carb < 50) carb = 50;
        res.Text = "TDEE " + tdee.ToString("0") + " kcal｜目标 " + target.ToString("0") + " kcal｜蛋白 " + protein.ToString("0") + " g / 脂肪 " +
            fat.ToString("0") + " g / 碳水 " + carb.ToString("0") + " g";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、基础代谢与总消耗");
        sb.AppendLine("  基础代谢 BMR（Mifflin-St Jeor）= 10×" + w.ToString("0.0") + " + 6.25×" + h.ToString("0") + " − 5×" + a.ToString("0") + " " +
            (male ? "+5" : "−161") + " = " + bmr.ToString("0") + " kcal");
        sb.AppendLine("  活动系数 " + f[activity.SelectedIndex].ToString("0.000") + "（" + activity.SelectedItem + "），TDEE ≈ " + tdee.ToString("0") + " kcal");
        sb.AppendLine("  目标热量 " + target.ToString("0") + " kcal（" + goal.SelectedItem + "）");
        sb.AppendLine();
        sb.AppendLine("二、三大营养素分配");
        sb.AppendLine("  蛋白质 " + protein.ToString("0") + " g（" + (protein * 4).ToString("0") + " kcal，" + (protein * 4 / target * 100).ToString("0") + "%）—— 按 " +
            (goal.SelectedIndex == 2 ? "2.0" : (goal.SelectedIndex == 1 ? "1.8" : "1.4")) + " g/kg 体重");
        sb.AppendLine("  脂肪 " + fat.ToString("0") + " g（" + fatCal.ToString("0") + " kcal，" + (27) + "%）—— 不低于总热量 20%，优先坚果、鱼油、橄榄油");
        sb.AppendLine("  碳水 " + carb.ToString("0") + " g（" + (carb * 4).ToString("0") + " kcal，" + (carb * 4 / target * 100).ToString("0") + "%）—— 训练日可上调，休息日下调");
        sb.AppendLine();
        sb.AppendLine("三、身体指标");
        sb.AppendLine("  BMI " + bmi.ToString("0.0") + "：" + (bmi < 18.5 ? "偏瘦，建议增加优质碳水与力量训练" : bmi < 24 ? "正常范围" : bmi < 28 ? "超重，建议控制精制糖与总热量" : "肥胖，建议在医生指导下减重"));
        sb.AppendLine("  理想体重区间约 " + (18.5 * Math.Pow(h / 100.0, 2)).ToString("0.0") + "–" + (23.9 * Math.Pow(h / 100.0, 2)).ToString("0.0") + " kg");
        sb.AppendLine();
        sb.AppendLine("四、一日分配示例（" + target.ToString("0") + " kcal）");
        sb.AppendLine("  早餐 25%：" + (target * 0.25).ToString("0") + " kcal —— 蛋白质 " + (protein * 0.3).ToString("0") + " g（鸡蛋 2 个 + 牛奶 250 ml）");
        sb.AppendLine("  午餐 35%：" + (target * 0.35).ToString("0") + " kcal —— 蛋白质 " + (protein * 0.35).ToString("0") + " g（瘦肉 150 g + 米饭 150 g + 蔬菜）");
        sb.AppendLine("  晚餐 30%：" + (target * 0.30).ToString("0") + " kcal —— 蛋白质 " + (protein * 0.3).ToString("0") + " g（鱼/豆制品 + 杂粮 + 蔬菜）");
        sb.AppendLine("  加餐 10%：" + (target * 0.10).ToString("0") + " kcal —— 酸奶/水果/坚果一小把");
        sb.AppendLine();
        sb.AppendLine("五、提醒");
        sb.AppendLine("  · 减脂每日缺口 300–500 kcal 即可，低于 BMR 长期执行会掉肌肉与代谢；");
        sb.AppendLine("  · 每周称重 1–2 次同条件对比，周降 0.5–1% 体重为宜；");
        sb.AppendLine("  · 有肾脏疾病、糖尿病、孕期请遵医嘱，本结果仅作参考。");
        detail.Text = sb.ToString();
    }
}
