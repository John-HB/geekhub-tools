using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PostalCodes
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }
        private static void ShowError(Exception ex)
        {
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "邮编查询", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class Postal
    {
        public  string Province { get; set; }
        public  string City { get; set; }
        public  string District { get; set; }
        public  string Code { get; set; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly TextBox search = new TextBox();
        private readonly DataGridView table = new DataGridView();
        private readonly Label count = new Label();
        private readonly Label error = new Label();
        private readonly List<Postal> data = Parse();

        private const string Sample = @"北京市|北京市|东城区|100010
北京市|北京市|西城区|100032
北京市|北京市|朝阳区|100020
北京市|北京市|海淀区|100080
北京市|北京市|丰台区|100071
天津市|天津市|和平区|300041
天津市|天津市|河西区|300202
河北省|石家庄市|长安区|050011
河北省|石家庄市|桥西区|050051
河北省|唐山市|路北区|063000
河北省|保定市|莲池区|071000
山西省|太原市|小店区|030032
山西省|太原市|迎泽区|030001
内蒙古|呼和浩特市|新城区|010050
辽宁省|沈阳市|和平区|110001
辽宁省|沈阳市|沈河区|110013
辽宁省|大连市|中山区|116001
吉林省|长春市|南关区|130041
吉林省|长春市|朝阳区|130012
黑龙江省|哈尔滨市|道里区|150010
黑龙江省|哈尔滨市|南岗区|150001
上海市|上海市|黄浦区|200001
上海市|上海市|徐汇区|200030
上海市|上海市|浦东新区|200120
江苏省|南京市|玄武区|210018
江苏省|南京市|鼓楼区|210009
江苏省|无锡市|梁溪区|214001
江苏省|苏州市|姑苏区|215000
浙江省|杭州市|上城区|310002
浙江省|杭州市|西湖区|310012
浙江省|宁波市|海曙区|315000
安徽省|合肥市|庐阳区|230001
安徽省|合肥市|蜀山区|230031
福建省|福州市|鼓楼区|350001
福建省|福州市|台江区|350004
福建省|厦门市|思明区|361001
江西省|南昌市|东湖区|330008
江西省|南昌市|西湖区|330003
山东省|济南市|历下区|250013
山东省|济南市|市中区|250001
山东省|青岛市|市南区|266001
河南省|郑州市|金水区|450003
河南省|郑州市|二七区|450052
湖北省|武汉市|江岸区|430014
湖北省|武汉市|武昌区|430061
湖南省|长沙市|芙蓉区|410008
湖南省|长沙市|岳麓区|410006
广东省|广州市|越秀区|510030
广东省|广州市|天河区|510630
广东省|深圳市|福田区|518000
广东省|深圳市|南山区|518051
广西|南宁市|青秀区|530021
广西|南宁市|兴宁区|530012
海南省|海口市|龙华区|570105
重庆市|重庆市|渝中区|400010
重庆市|重庆市|江北区|400020
四川省|成都市|锦江区|610011
四川省|成都市|武侯区|610041
贵州省|贵阳市|南明区|550002
云南省|昆明市|五华区|650032
西藏|拉萨市|城关区|850000
陕西省|西安市|碑林区|710003
陕西省|西安市|雁塔区|710061
甘肃省|兰州市|城关区|730030
青海省|西宁市|城中区|810000
宁夏|银川市|兴庆区|750001
新疆|乌鲁木齐市|天山区|830002
香港|香港|中西区|999077
澳门|澳门|大堂区|999078";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "邮编查询"; ClientSize = new Size(900, 650);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(760, 520);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "邮编查询", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "内置主要城市示例数据，也可导入完整 CSV 数据后离线搜索。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            search.Location = new Point(25, 88); search.Width = 390; search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; Controls.Add(search);
            var import = MakeButton("导入 CSV", 440, 85, 115, 34); import.Click += Import;
            var template = MakeButton("导出模板", 570, 85, 115, 34); template.Click += ExportTemplate;
            var copy = MakeButton("复制选中", 700, 85, 110, 34); copy.Click += CopySelected;
            search.TextChanged += (s, e) => Filter();

            table.Location = new Point(25, 140); table.Size = new Size(850, 440); table.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            table.AutoGenerateColumns = false; table.ReadOnly = true; table.AllowUserToAddRows = false; table.Font = uiFont;
            table.SelectionMode = DataGridViewSelectionMode.FullRowSelect; table.RowHeadersVisible = false;
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "省份", DataPropertyName = "Province", Width = 120 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "城市", DataPropertyName = "City", Width = 200 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "区县", DataPropertyName = "District", Width = 220 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "邮政编码", DataPropertyName = "Code", Width = 180 });
            LayoutSafety.FillLastColumn(table);
            Controls.Add(table);
            count.Dock = DockStyle.Bottom; count.Height = 28; count.Padding = new Padding(25, 4, 0, 0); Controls.Add(count);
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(27, 604); Controls.Add(error);
            Filter();
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private static List<Postal> Parse()
        {
            var list = new List<Postal>();
            foreach (var line in Sample.Split('\n'))
            {
                var p = line.Trim().Split('|'); if (p.Length < 4) continue;
                list.Add(new Postal { Province = p[0], City = p[1], District = p[2], Code = p[3] });
            }
            return list;
        }

        private void Filter()
        {
            string key = search.Text.Trim();
            var rows = data.Where(p => key.Length == 0 || p.Province.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 || p.City.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 || p.District.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 || p.Code.Contains(key)).ToList();
            table.DataSource = rows; count.Text = string.Format("当前显示 {0} 条邮编示例记录", rows.Count);
        }

        private void Import(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog { Filter = "CSV 文件|*.csv|所有文件|*.*" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var imported = new List<Postal>(); int lineNo = 0, skipped = 0;
                    foreach (var line in File.ReadAllLines(dlg.FileName, Encoding.UTF8))
                    {
                        lineNo++; if (line.Trim().Length == 0) continue;
                        var p = ParseCsv(line);
                        if (lineNo == 1 && p.Length >= 4 && (p[0].Contains("省份") || p[1].Contains("城市") || p[3].Contains("邮编"))) continue;
                        if (p.Length < 4 || p[0].Trim().Length == 0 || p[1].Trim().Length == 0 || !System.Text.RegularExpressions.Regex.IsMatch(p[3].Trim(), @"^\d{6}$")) { skipped++; continue; }
                        imported.Add(new Postal { Province = p[0].Trim(), City = p[1].Trim(), District = p[2].Trim(), Code = p[3].Trim() });
                    }
                    if (imported.Count == 0) { error.Text = "未导入有效记录，请检查 CSV 是否为“省份,城市,区县,邮编”且邮编为6位数字。"; return; }
                    if (MessageBox.Show(this, "将导入 " + imported.Count + " 条记录，替换当前列表" + (skipped > 0 ? "，跳过 " + skipped + " 条无效记录" : "") + "。继续吗？", "导入确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    data.Clear(); data.AddRange(imported); search.Clear(); Filter();
                    error.ForeColor = Color.DarkGreen; error.Text = "已导入 " + imported.Count + " 条记录；数据仅保留在本次窗口。";
                }
                catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "导入失败：" + ex.Message; }
            }
        }

        private void ExportTemplate(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "邮编数据模板.csv" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder(); sb.AppendLine("省份,城市,区县,邮编");
                    foreach (var p in data) sb.Append(Escape(p.Province)).Append(',').Append(Escape(p.City)).Append(',').Append(Escape(p.District)).Append(',').Append(p.Code).Append("\r\n");
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); error.ForeColor = Color.DarkGreen; error.Text = "CSV 模板已导出。";
                }
                catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "导出失败：" + ex.Message; }
            }
        }

        private static string Escape(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
        private static string[] ParseCsv(string line)
        {
            var result = new List<string>(); var sb = new StringBuilder(); bool quote = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"') { if (quote && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else quote = !quote; }
                else if (c == ',' && !quote) { result.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            result.Add(sb.ToString()); return result.ToArray();
        }

        private void CopySelected(object sender, EventArgs e)
        {
            var rows = table.SelectedRows.Cast<DataGridViewRow>().Select(r => r.DataBoundItem as Postal).Where(x => x != null).ToList();
            if (rows.Count == 0) { error.Text = "请先选中一条邮编记录。"; return; }
            try { Clipboard.SetText(string.Join("\r\n", rows.Select(p => p.Province + " " + p.City + " " + p.District + "：" + p.Code))); error.ForeColor = Color.DarkGreen; error.Text = "已复制选中的邮编。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
