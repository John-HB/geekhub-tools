using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MolWeight
{
    // 原子量表（~50 常用元素，IUPAC 常规值）
    public static class ElementTable
    {
        public static readonly Dictionary<string, double> Mass = new Dictionary<string, double>
        {
            {"H",1.008},{"He",4.003},{"Li",6.94},{"Be",9.012},{"B",10.81},
            {"C",12.011},{"N",14.007},{"O",15.999},{"F",18.998},{"Ne",20.180},
            {"Na",22.990},{"Mg",24.305},{"Al",26.982},{"Si",28.085},{"P",30.974},
            {"S",32.06},{"Cl",35.45},{"Ar",39.948},{"K",39.098},{"Ca",40.078},
            {"Sc",44.956},{"Ti",47.867},{"V",50.942},{"Cr",51.996},{"Mn",54.938},
            {"Fe",55.845},{"Co",58.933},{"Ni",58.693},{"Cu",63.546},{"Zn",65.38},
            {"Ga",69.723},{"Ge",72.63},{"As",74.922},{"Se",78.971},{"Br",79.904},
            {"Kr",83.798},{"Rb",85.468},{"Sr",87.62},{"Y",88.906},{"Zr",91.224},
            {"Nb",92.906},{"Mo",95.95},{"Ru",101.07},{"Rh",102.91},{"Pd",106.42},
            {"Ag",107.87},{"Cd",112.41},{"In",114.82},{"Sn",118.71},{"Sb",121.76},
            {"Te",127.60},{"I",126.90},{"Xe",131.29},{"Cs",132.91},{"Ba",137.33},
            {"La",138.91},{"Hf",178.49},{"Ta",180.95},{"W",183.84},{"Pt",195.08},
            {"Au",196.97},{"Hg",200.59},{"Tl",204.38},{"Pb",207.2},{"Bi",208.98},
            {"U",238.03}
        };
    }

    public class MainForm : Form
    {
        TextBox txtFormula;
        Button btnCalc;
        Label lblErr, lblResult;
        DataGridView grid;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "分子量计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(620, 620);
            MinimumSize = new Size(540, 520);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            var pnInput = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
            pnInput.Controls.Add(new Label { Text = "化学式：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            txtFormula = new TextBox { Width = 300 };
            txtFormula.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Calc(); } };
            pnInput.Controls.Add(txtFormula);
            btnCalc = new Button { Text = "计算分子量", Width = 110 };
            btnCalc.Click += (s, e) => Calc();
            pnInput.Controls.Add(btnCalc);
            root.Controls.Add(pnInput);

            var pnEx = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
            pnEx.Controls.Add(new Label { Text = "示例：", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(3, 4, 3, 0) });
            foreach (var ex in new[] { "H2SO4", "Ca(OH)2", "CuSO4·5H2O", "Al2(SO4)3" })
            {
                var lb = new LinkLabel { Text = ex, AutoSize = true, Margin = new Padding(4, 4, 4, 0), LinkColor = Color.RoyalBlue };
                lb.Click += (s, e) => { txtFormula.Text = ex; Calc(); };
                pnEx.Controls.Add(lb);
            }
            root.Controls.Add(pnEx);

            lblErr = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr);

            lblResult = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 4),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold)
            };
            root.Controls.Add(lblResult);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 4, 0, 0)
            };
            grid.Columns.Add("c0", "元素");
            grid.Columns.Add("c1", "原子个数");
            grid.Columns.Add("c2", "原子量 (g/mol)");
            grid.Columns.Add("c3", "小计 (g/mol)");
            grid.Columns[0].FillWeight = 20;
            grid.Columns[1].FillWeight = 22;
            grid.Columns[2].FillWeight = 28;
            grid.Columns[3].FillWeight = 30;
            root.Controls.Add(grid);

            var lblNote = new Label
            {
                Text = "支持括号（可嵌套）与点号水合物（如 CuSO4·5H2O，点号也可用 . 或 *）。原子量取 IUPAC 常规值，计算结果仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
            };
            root.Controls.Add(lblNote);
        }

        void Calc()
        {
            string f = txtFormula.Text.Trim();
            if (f.Length == 0)
            {
                ShowErr("请输入化学式，如 H2SO4"); return;
            }

            var counts = new Dictionary<string, double>();
            try
            {
                ParseFormula(f, counts);
            }
            catch (FormatException ex)
            {
                ShowErr(ex.Message);
                return;
            }

            if (counts.Count == 0)
            {
                ShowErr("未解析出任何元素，请检查化学式"); return;
            }

            double total = 0;
            grid.Rows.Clear();
            foreach (var kv in counts)
            {
                double m = ElementTable.Mass[kv.Key];
                double sub = m * kv.Value;
                total += sub;
                grid.Rows.Add(kv.Key, kv.Value % 1 == 0 ? kv.Value.ToString("0") : kv.Value.ToString("0.##"),
                    m.ToString("0.###"), sub.ToString("0.###"));
            }
            lblResult.Text = string.Format("分子量 M ≈ {0:0.###} g/mol", total);
            lblErr.Visible = false;
        }

        void ShowErr(string msg)
        {
            lblErr.Text = msg;
            lblErr.Visible = true;
            lblResult.Text = "";
            grid.Rows.Clear();
        }

        // 解析化学式：支持水合物点号（· . *）与括号嵌套
        void ParseFormula(string f, Dictionary<string, double> counts)
        {
            // 按点号拆分水合物各部分
            var parts = f.Split(new[] { '·', '∙', '.', '*' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                string p = part.Trim();
                if (p.Length == 0) throw new FormatException("水合物点号旁存在空片段：" + f);

                // 开头的整数系数（如 5H2O）
                int lead = 0, i = 0;
                while (i < p.Length && char.IsDigit(p[i])) i++;
                if (i > 0)
                {
                    if (!int.TryParse(p.Substring(0, i), out lead) || lead <= 0)
                        throw new FormatException("无效的前导系数：\"" + p.Substring(0, i) + "\"");
                }
                if (i >= p.Length)
                    throw new FormatException("片段 \"" + p + "\" 只有系数没有元素");

                var local = new Dictionary<string, double>();
                ParseSegment(p, i, local);
                foreach (var kv in local)
                {
                    double add = kv.Value * (lead == 0 ? 1 : lead);
                    if (counts.ContainsKey(kv.Key)) counts[kv.Key] += add;
                    else counts[kv.Key] = add;
                }
            }
        }

        // 解析一段化学式（从 from 开始），支持括号嵌套；pos 为解析到的位置索引
        void ParseSegment(string s, int from, Dictionary<string, double> outCount)
        {
            int pos = from;
            var stack = new Stack<Dictionary<string, double>>();
            var cur = new Dictionary<string, double>();

            while (pos < s.Length)
            {
                char c = s[pos];
                if (c == '(')
                {
                    stack.Push(cur);
                    cur = new Dictionary<string, double>();
                    pos++;
                }
                else if (c == ')')
                {
                    if (stack.Count == 0)
                        throw new FormatException("位置 " + (pos + 1) + "：括号不匹配（多余的右括号）");
                    pos++;
                    // 读取括号后的系数
                    int start = pos;
                    while (pos < s.Length && char.IsDigit(s[pos])) pos++;
                    double mult = 1;
                    if (pos > start && !double.TryParse(s.Substring(start, pos - start), out mult))
                        throw new FormatException("位置 " + (start + 1) + "：括号后系数无效");
                    var inner = cur;
                    cur = stack.Pop();
                    foreach (var kv in inner)
                    {
                        double add = kv.Value * (mult <= 0 ? 1 : mult);
                        if (cur.ContainsKey(kv.Key)) cur[kv.Key] += add;
                        else cur[kv.Key] = add;
                    }
                }
                else if (char.IsUpper(c))
                {
                    // 元素符号：大写 + 若干小写
                    int start = pos;
                    pos++;
                    while (pos < s.Length && char.IsLower(s[pos])) pos++;
                    string sym = s.Substring(start, pos - start);
                    if (!ElementTable.Mass.ContainsKey(sym))
                        throw new FormatException("位置 " + (start + 1) + "：未收录元素 \"" + sym + "\"");
                    // 元素后系数
                    int ns = pos;
                    while (pos < s.Length && char.IsDigit(s[pos])) pos++;
                    double n = 1;
                    if (pos > ns && !double.TryParse(s.Substring(ns, pos - ns), out n))
                        throw new FormatException("位置 " + (ns + 1) + "：元素 \"" + sym + "\" 后的系数无效");
                    if (pos > ns && double.Parse(s.Substring(ns, pos - ns)) <= 0)
                        throw new FormatException("位置 " + (ns + 1) + "：系数必须大于 0");
                    if (cur.ContainsKey(sym)) cur[sym] += n;
                    else cur[sym] = n;
                }
                else if (char.IsDigit(c))
                {
                    throw new FormatException("位置 " + (pos + 1) + "：数字 \"" + c + "\" 出现在元素符号之前");
                }
                else
                {
                    throw new FormatException("位置 " + (pos + 1) + "：非法字符 \"" + c + "\"");
                }
            }

            if (stack.Count > 0)
                throw new FormatException("括号不匹配：还有 " + stack.Count + " 个左括号未闭合");

            foreach (var kv in cur)
            {
                if (outCount.ContainsKey(kv.Key)) outCount[kv.Key] += kv.Value;
                else outCount[kv.Key] = kv.Value;
            }
        }
    }
}
