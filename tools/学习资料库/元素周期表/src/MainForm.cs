using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class Element
{
    public int Number; public string Symbol; public string Name; public string Weight;
    public string Category; public int Period; public int Group;
    public Element(string[] p)
    {
        Number = int.Parse(p[0]); Symbol = p[1]; Name = p[2]; Weight = p[3];
        Category = p[4]; Period = int.Parse(p[5]); Group = int.Parse(p[6]);
    }
}

internal sealed class MainForm : Form
{
    private readonly List<Element> elements = new List<Element>();
    private readonly Dictionary<int, Button> buttons = new Dictionary<int, Button>();
    private readonly TextBox search; private readonly ComboBox category; private readonly TextBox detail; private readonly Label status;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "元素周期表"; Width = 1240; Height = 760; StartPosition = FormStartPosition.CenterScreen;
        Font = Theme.UiFont; MinimumSize = new Size(1080, 650);
        string raw = "1|H|氢|1.008|非金属|1|1\n2|He|氦|4.0026|稀有气体|1|18\n3|Li|锂|6.94|碱金属|2|1\n4|Be|铍|9.0122|碱土金属|2|2\n5|B|硼|10.81|类金属|2|13\n6|C|碳|12.011|非金属|2|14\n7|N|氮|14.007|非金属|2|15\n8|O|氧|15.999|非金属|2|16\n9|F|氟|18.998|卤素|2|17\n10|Ne|氖|20.180|稀有气体|2|18\n11|Na|钠|22.990|碱金属|3|1\n12|Mg|镁|24.305|碱土金属|3|2\n13|Al|铝|26.982|后过渡金属|3|13\n14|Si|硅|28.085|类金属|3|14\n15|P|磷|30.974|非金属|3|15\n16|S|硫|32.06|非金属|3|16\n17|Cl|氯|35.45|卤素|3|17\n18|Ar|氩|39.948|稀有气体|3|18\n19|K|钾|39.098|碱金属|4|1\n20|Ca|钙|40.078|碱土金属|4|2\n21|Sc|钪|44.956|过渡金属|4|3\n22|Ti|钛|47.867|过渡金属|4|4\n23|V|钒|50.942|过渡金属|4|5\n24|Cr|铬|51.996|过渡金属|4|6\n25|Mn|锰|54.938|过渡金属|4|7\n26|Fe|铁|55.845|过渡金属|4|8\n27|Co|钴|58.933|过渡金属|4|9\n28|Ni|镍|58.693|过渡金属|4|10\n29|Cu|铜|63.546|过渡金属|4|11\n30|Zn|锌|65.38|过渡金属|4|12\n31|Ga|镓|69.723|后过渡金属|4|13\n32|Ge|锗|72.630|类金属|4|14\n33|As|砷|74.922|类金属|4|15\n34|Se|硒|78.971|非金属|4|16\n35|Br|溴|79.904|卤素|4|17\n36|Kr|氪|83.798|稀有气体|4|18\n37|Rb|铷|85.468|碱金属|5|1\n38|Sr|锶|87.62|碱土金属|5|2\n39|Y|钇|88.906|过渡金属|5|3\n40|Zr|锆|91.224|过渡金属|5|4\n41|Nb|铌|92.906|过渡金属|5|5\n42|Mo|钼|95.95|过渡金属|5|6\n43|Tc|锝|98|过渡金属|5|7\n44|Ru|钌|101.07|过渡金属|5|8\n45|Rh|铑|102.91|过渡金属|5|9\n46|Pd|钯|106.42|过渡金属|5|10\n47|Ag|银|107.87|过渡金属|5|11\n48|Cd|镉|112.41|过渡金属|5|12\n49|In|铟|114.82|后过渡金属|5|13\n50|Sn|锡|118.71|后过渡金属|5|14\n51|Sb|锑|121.76|类金属|5|15\n52|Te|碲|127.60|类金属|5|16\n53|I|碘|126.90|卤素|5|17\n54|Xe|氙|131.29|稀有气体|5|18\n55|Cs|铯|132.91|碱金属|6|1\n56|Ba|钡|137.33|碱土金属|6|2\n57|La|镧|138.91|镧系元素|6|3\n58|Ce|铈|140.12|镧系元素|6|0\n59|Pr|镨|140.91|镧系元素|6|0\n60|Nd|钕|144.24|镧系元素|6|0\n61|Pm|钷|145|镧系元素|6|0\n62|Sm|钐|150.36|镧系元素|6|0\n63|Eu|铕|151.96|镧系元素|6|0\n64|Gd|钆|157.25|镧系元素|6|0\n65|Tb|铽|158.93|镧系元素|6|0\n66|Dy|镝|162.50|镧系元素|6|0\n67|Ho|钬|164.93|镧系元素|6|0\n68|Er|铒|167.26|镧系元素|6|0\n69|Tm|铥|168.93|镧系元素|6|0\n70|Yb|镱|173.05|镧系元素|6|0\n71|Lu|镥|174.97|镧系元素|6|0\n72|Hf|铪|178.49|过渡金属|6|4\n73|Ta|钽|180.95|过渡金属|6|5\n74|W|钨|183.84|过渡金属|6|6\n75|Re|铼|186.21|过渡金属|6|7\n76|Os|锇|190.23|过渡金属|6|8\n77|Ir|铱|192.22|过渡金属|6|9\n78|Pt|铂|195.08|过渡金属|6|10\n79|Au|金|196.97|过渡金属|6|11\n80|Hg|汞|200.59|过渡金属|6|12\n81|Tl|铊|204.38|后过渡金属|6|13\n82|Pb|铅|207.2|后过渡金属|6|14\n83|Bi|铋|208.98|后过渡金属|6|15\n84|Po|钋|209|类金属|6|16\n85|At|砹|210|卤素|6|17\n86|Rn|氡|222|稀有气体|6|18\n87|Fr|钫|223|碱金属|7|1\n88|Ra|镭|226|碱土金属|7|2\n89|Ac|锕|227|锕系元素|7|3\n90|Th|钍|232.04|锕系元素|7|0\n91|Pa|镤|231.04|锕系元素|7|0\n92|U|铀|238.03|锕系元素|7|0\n93|Np|镎|237|锕系元素|7|0\n94|Pu|钚|244|锕系元素|7|0\n95|Am|镅|243|锕系元素|7|0\n96|Cm|锔|247|锕系元素|7|0\n97|Bk|锫|247|锕系元素|7|0\n98|Cf|锎|251|锕系元素|7|0\n99|Es|锿|252|锕系元素|7|0\n100|Fm|镄|257|锕系元素|7|0\n101|Md|钔|258|锕系元素|7|0\n102|No|锘|259|锕系元素|7|0\n103|Lr|铹|266|锕系元素|7|0\n104|Rf|𬬻|267|过渡金属|7|4\n105|Db|𨧀|268|过渡金属|7|5\n106|Sg|𨭎|269|过渡金属|7|6\n107|Bh|𨨏|270|过渡金属|7|7\n108|Hs|𨭆|269|过渡金属|7|8\n109|Mt|䥑|278|过渡金属|7|9\n110|Ds|𫟼|281|过渡金属|7|10\n111|Rg|𬬭|282|过渡金属|7|11\n112|Cn|鎶|285|过渡金属|7|12\n113|Nh|鉨|286|后过渡金属|7|13\n114|Fl|𫓧|289|后过渡金属|7|14\n115|Mc|镆|290|后过渡金属|7|15\n116|Lv|鉝|293|后过渡金属|7|16\n117|Ts|鿬|294|卤素|7|17\n118|Og|鿫|294|稀有气体|7|18";
        foreach (string line in raw.Split('\n')) elements.Add(new Element(line.Split('|')));
        Label title = new Label(); title.Text = "118 种元素 · 点击元素查看详情；支持序号、符号、中文名和类别搜索";
        title.Dock = DockStyle.Top; title.Height = 34; title.Padding = new Padding(10, 8, 10, 0);
        Controls.Add(title);
 Panel top = new Panel(); top.Dock = DockStyle.Top; top.Height = 48; top.Padding = new Padding(8, 6, 8, 6);
        search = Theme.Input(false); search.Location = new Point(8, 9); search.Width = 300;
        search.TextChanged += delegate { Filter(); }; top.Controls.Add(search);
        category = new ComboBox(); category.Location = new Point(320, 7); category.Width = 170; category.DropDownStyle = ComboBoxStyle.DropDownList;
        List<string> cats = new List<string>(); cats.Add("全部类别");
        foreach (Element e in elements) if (!cats.Contains(e.Category)) cats.Add(e.Category);
        category.DataSource = cats; category.SelectedIndexChanged += delegate { Filter(); }; top.Controls.Add(category);
        status = Theme.Label(""); status.Location = new Point(505, 10); status.Width = 400; top.Controls.Add(status);
        Controls.Add(top);
        SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill; SplitterSafety.Set(split, 900); split.Panel1MinSize = 720; split.Panel2MinSize = 250;
        TableLayoutPanel grid = new TableLayoutPanel(); grid.Dock = DockStyle.Fill; grid.AutoScroll = true;
        grid.ColumnCount = 19; grid.RowCount = 10; grid.Padding = new Padding(8); grid.BackColor = Color.FromArgb(248, 250, 252);
        for (int c = 0; c < 19; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, c == 0 ? 28 : 45));
        for (int r = 0; r < 10; r++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        for (int g = 1; g <= 18; g++) { Label l = new Label(); l.Text = g.ToString(); l.TextAlign = ContentAlignment.MiddleCenter; grid.Controls.Add(l, g, 0); }
        int fIndex = 0;
        foreach (Element e in elements)
        {
            Button b = new Button(); b.Text = e.Number + "\n" + e.Symbol; b.Dock = DockStyle.Fill;
            b.Margin = new Padding(1); b.FlatStyle = FlatStyle.Flat; b.BackColor = ColorFor(e.Category);
            b.UseVisualStyleBackColor = false; b.Click += delegate { SelectElement(e); };
            b.Tag = e; buttons[e.Number] = b; grid.Controls.Add(b);
            if (e.Group == 0) { grid.SetRow(b, e.Period + 2); grid.SetColumn(b, 4 + (fIndex % 15)); fIndex++; }
            else { grid.SetRow(b, e.Period); grid.SetColumn(b, e.Group); }
        }
        Label lan = new Label(); lan.Text = "镧系"; grid.Controls.Add(lan, 0, 8);
        Label act = new Label(); act.Text = "锕系"; grid.Controls.Add(act, 0, 9);
        split.Panel1.Controls.Add(grid);
 Panel right = new Panel(); right.Dock = DockStyle.Fill; right.Padding = new Padding(10);
        detail = Theme.Input(true); detail.Dock = DockStyle.Fill; detail.ReadOnly = true; detail.BackColor = Color.White;
        right.Controls.Add(detail);
        Button copy = Theme.Button("复制元素详情", delegate { if (detail.Tag != null) Theme.Copy(detail.Text, this); });
        copy.Dock = DockStyle.Bottom; copy.Height = 34; right.Controls.Add(copy);
        split.Panel2.Controls.Add(right); Controls.Add(split);
title.BringToFront(); // 修正停靠顺序
top.BringToFront(); // 修正停靠顺序
split.BringToFront(); // 修正停靠顺序
        split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        if (elements.Count > 0) SelectElement(elements[25]);
    }
    private static Color ColorFor(string category)
    {
        if (category == "碱金属") return Color.FromArgb(254, 226, 226);
        if (category == "碱土金属") return Color.FromArgb(255, 237, 213);
        if (category == "过渡金属") return Color.FromArgb(219, 234, 254);
        if (category == "后过渡金属") return Color.FromArgb(224, 231, 255);
        if (category == "类金属") return Color.FromArgb(254, 249, 195);
        if (category == "非金属") return Color.FromArgb(220, 252, 231);
        if (category == "卤素") return Color.FromArgb(207, 250, 254);
        if (category == "稀有气体") return Color.FromArgb(243, 232, 255);
        if (category == "镧系元素") return Color.FromArgb(252, 231, 243);
        return Color.FromArgb(255, 228, 230);
    }
    private void Filter()
    {
        string key = search.Text.Trim().ToLowerInvariant(); string cat = category.SelectedItem as string; int count = 0;
        foreach (Element e in elements)
        {
            bool visible = (cat == "全部类别" || e.Category == cat) &&
                (key.Length == 0 || (e.Number + " " + e.Symbol + " " + e.Name + " " + e.Category).ToLowerInvariant().Contains(key));
            buttons[e.Number].Visible = visible; if (visible) count++;
        }
        status.Text = "显示 " + count + " / 118 种元素";
        if (count == 0) status.ForeColor = Theme.ErrorColor; else status.ForeColor = SystemColors.ControlText;
    }
    private void SelectElement(Element e)
    {
        detail.Tag = e;
        detail.Text = "【" + e.Category + "】\r\n\r\n" +
            "序号：" + e.Number + "\r\n元素符号：" + e.Symbol + "\r\n中文名称：" + e.Name +
            "\r\n相对原子质量（约）：" + e.Weight + "\r\n周期：" + e.Period +
            (e.Group > 0 ? "\r\n族：" + e.Group + " 族" : "\r\n所属系列：" + e.Category) +
            "\r\n\r\n说明：原子量为常用近似值；无稳定同位素的元素采用最具代表性或约定核素的质量数。";
    }
}
