using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace PlateOrigin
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
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "车牌归属地查询", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class Region
    {
        public  string Code { get; set; }
        public  string Province { get; set; }
        public  string Capital { get; set; }
        public  string Note { get; set; }
        public string Alias;
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly TextBox input = new TextBox();
        private readonly TextBox result = new TextBox();
        private readonly Label error = new Label();
        private readonly DataGridView table = new DataGridView();
        private readonly List<Region> regions = Parse();
        private readonly Label stats = new Label();

        private const string TableData = @"京|北京市|北京|直辖市|京A等
沪|上海市|上海|直辖市|
津|天津市|天津|直辖市|
渝|重庆市|重庆|直辖市|
冀|河北省|石家庄|车牌汉字为“冀”|冀A等
晋|山西省|太原|车牌汉字为“晋”|晋A等
蒙|内蒙古自治区|呼和浩特|车牌汉字为“蒙”|蒙A等
辽|辽宁省|沈阳|车牌汉字为“辽”|辽A等
吉|吉林省|长春|车牌汉字为“吉”|吉A等
黑|黑龙江省|哈尔滨|车牌汉字为“黑”|黑A等
苏|江苏省|南京|车牌汉字为“苏”|苏A等
浙|浙江省|杭州|车牌汉字为“浙”|浙A等
皖|安徽省|合肥|车牌汉字为“皖”|皖A等
闽|福建省|福州|车牌汉字为“闽”|闽A等
赣|江西省|南昌|车牌汉字为“赣”|赣A等
鲁|山东省|济南|车牌汉字为“鲁”|鲁A等
豫|河南省|郑州|车牌汉字为“豫”|豫A等
鄂|湖北省|武汉|车牌汉字为“鄂”|鄂A等
湘|湖南省|长沙|车牌汉字为“湘”|湘A等
粤|广东省|广州|车牌汉字为“粤”|粤A等
桂|广西壮族自治区|南宁|车牌汉字为“桂”|桂A等
琼|海南省|海口|车牌汉字为“琼”|琼A等
川|四川省|成都|也常称“蜀”，号牌汉字为川|川A等
贵|贵州省|贵阳|也常称“黔”，号牌汉字为贵|贵A等
云|云南省|昆明|也常称“滇”，号牌汉字为云|云A等
藏|西藏自治区|拉萨|车牌汉字为“藏”|藏A等
陕|陕西省|西安|也常称“秦”，号牌汉字为陕|陕A等
甘|甘肃省|兰州|也常称“陇”，号牌汉字为甘|甘A等
青|青海省|西宁|车牌汉字为“青”|青A等
宁|宁夏回族自治区|银川|车牌汉字为“宁”|宁A等
新|新疆维吾尔自治区|乌鲁木齐|车牌汉字为“新”|新A等
台|台湾省|台北|大陆公安交管核发台湾居民来往大陆通行证车辆使用台牌|台A等
港|香港特别行政区|香港|粤Z牌用于港澳入出境车辆，港牌为当地规则|粤Z
澳|澳门特别行政区|澳门|粤Z牌用于港澳入出境车辆，澳牌为当地规则|粤Z";

        private static readonly string[][] Special = {
            new[] { "使", "使馆汽车", "“使”字开头通常表示外国驻华使馆汽车；后接机构代码，具体使馆归属需结合号码判断。" },
            new[] { "粤Z", "港澳入出境汽车", "“粤Z”用于经批准入出内地行驶的港澳车辆，并非普通粤牌。" },
            new[] { "警", "警用汽车", "公安、法院、检察等警用车辆使用警用号牌，不表示普通省份发牌地。" },
            new[] { "军", "军队车辆", "军队车辆号牌由军队管理，编码体系与普通民用号牌不同。" },
            new[] { "学", "教练汽车", "“学”表示教练车，首位省份简称仍可识别所属省级区域。" },
            new[] { "挂", "挂车", "“挂”表示挂车号牌，需结合牵引车主号段判断管理归属。" },
            new[] { "新能源", "新能源号牌", "小型新能源汽车专用号段通常以 D/F 开头，大型新能源通常也以 D/F 开头；专用标志、位数和颜色与普通蓝牌不同。" },
            new[] { "新能源D/F", "车型与动力类型", "纯电动与插电式混合动力在号牌字符规则上可能分别使用 D、F；字母组合以当地公布规则为准。" }
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "车牌归属地查询"; ClientSize = new Size(960, 690);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(800, 560);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "车牌归属地查询", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "输入完整车牌或省份简称，查询省级归属；特殊号牌另行说明。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            var l = new Label { Text = "车牌/简称", Location = new Point(25, 95), AutoSize = true }; input.Location = new Point(105, 89); input.Width = 250; input.Font = new Font(uiFont.FontFamily, 12F); Controls.Add(l); Controls.Add(input);
            var query = MakeButton("查询归属", 375, 86, 120, 38); query.Click += Query;
            var copy = MakeButton("复制结果", 510, 86, 120, 38); copy.Click += CopyResult;
            input.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; Query(s, e); } };

            result.Multiline = true; result.ReadOnly = true; result.Location = new Point(25, 145); result.Size = new Size(910, 140); result.Font = new Font(uiFont.FontFamily, 10F);
            result.Text = "示例：京A12345 → 北京市；粤B·D12345 → 广东省，并提示新能源号牌。"; Controls.Add(result);

            var regionGroup = new GroupBox { Text = "省份简称表（点击行可填入输入框）", Location = new Point(25, 300), Size = new Size(560, 325), Font = uiFont };
            table.Location = new Point(12, 27); table.Size = new Size(535, 286); table.Font = uiFont;
            table.AutoGenerateColumns = false; table.ReadOnly = true; table.AllowUserToAddRows = false; table.SelectionMode = DataGridViewSelectionMode.FullRowSelect; table.RowHeadersVisible = false;
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "简称", DataPropertyName = "Code", Width = 65 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "省级区域", DataPropertyName = "Province", Width = 165 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "省会/主要城市", DataPropertyName = "Capital", Width = 130 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "说明", DataPropertyName = "Note", Width = 155 });
            LayoutSafety.FillLastColumn(table);
            table.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) { input.Text = table.Rows[e.RowIndex].Cells[0].Value.ToString(); Query(s, e); } };
            regionGroup.Controls.Add(table); Controls.Add(regionGroup);
            table.DataSource = regions;

            var specialGroup = new GroupBox { Text = "特殊号牌说明", Location = new Point(605, 300), Size = new Size(330, 325), Font = uiFont };
            var specialText = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Location = new Point(14, 27), Size = new Size(300, 284), Font = uiFont };
            specialText.Text = string.Join("\r\n\r\n", Special.Select(x => "【" + x[0] + "】" + x[1] + "\r\n" + x[2]));
            specialGroup.Controls.Add(specialText); Controls.Add(specialGroup);
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(27, 645); Controls.Add(error);
            stats.AutoSize = true; stats.Location = new Point(655, 645); stats.ForeColor = Color.Gray; Controls.Add(stats);
            stats.Text = "内置 " + regions.Count + " 个省级区域简称";
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private static List<Region> Parse()
        {
            var list = new List<Region>();
            foreach (var line in TableData.Split('\n'))
            {
                var p = line.Split('|'); if (p.Length < 4) continue;
                list.Add(new Region { Code = p[0], Province = p[1], Capital = p[2], Note = p[3], Alias = p.Length > 4 ? p[4] : "" });
            }
            return list;
        }

        private void Query(object sender, EventArgs e)
        {
            string plate = input.Text.Trim().ToUpperInvariant().Replace(" ", "").Replace("·", "").Replace("•", "").Replace("-", "");
            if (plate.Length == 0) { error.Text = "请输入车牌或省份简称，例如京A12345、粤B、川。"; input.BackColor = Color.MistyRose; return; }
            input.BackColor = Color.White; error.Text = "";
            var sb = new StringBuilder();
            if (plate.StartsWith("粤Z", StringComparison.Ordinal))
            {
                sb.AppendLine("识别结果：粤Z 港澳入出境汽车");
                sb.AppendLine("说明：用于经批准入出内地行驶的港澳车辆，不能按普通粤牌理解。");
            }
            else
            {
                char first = plate[0];
                string specialName = first == '使' ? "使馆汽车" : first == '警' ? "警用汽车" : first == '军' ? "军队车辆" : first == '学' ? "教练汽车" : first == '挂' ? "挂车" : "";
                if (specialName.Length > 0)
                {
                    var rule = Special.FirstOrDefault(x => x[0] == first.ToString());
                    result.Text = "输入：" + input.Text.Trim() + "\r\n识别结果：" + specialName + "\r\n说明：" + (rule == null ? "特殊号牌。" : rule[2]);
                    return;
                }
                string code = plate.Substring(0, Math.Min(2, plate.Length));
                var region = regions.FirstOrDefault(r => r.Code == code) ?? regions.FirstOrDefault(r => plate.StartsWith(r.Code, StringComparison.Ordinal));
                if (region == null)
                {
                    error.Text = "未能识别号牌前缀，请输入有效的省份简称或完整车牌。";
                    result.Text = "未识别结果。"; return;
                }
                sb.AppendLine("输入：" + input.Text.Trim());
                sb.AppendLine("识别简称：" + region.Code);
                sb.AppendLine("归属省级区域：" + region.Province);
                sb.AppendLine("省会/主要城市：" + region.Capital);
                if (!string.IsNullOrEmpty(region.Note)) sb.AppendLine("说明：" + region.Note);
                if (Regex.IsMatch(plate.Substring(Math.Min(1, plate.Length)), "[DF]")) sb.AppendLine("新能源提示：号段中出现 D/F，可能为新能源专用号段；请结合完整号牌判断。");
                if (plate.StartsWith("使", StringComparison.Ordinal)) sb.AppendLine("特殊提示：使馆汽车，具体使馆需结合后续号码确认。");
                else if (plate.StartsWith("警", StringComparison.Ordinal)) sb.AppendLine("特殊提示：警用车辆号牌。");
                else if (plate.StartsWith("军", StringComparison.Ordinal)) sb.AppendLine("特殊提示：军队车辆号牌。");
                else if (plate.StartsWith("学", StringComparison.Ordinal)) sb.AppendLine("特殊提示：教练车辆号牌。");
                else if (plate.StartsWith("挂", StringComparison.Ordinal)) sb.AppendLine("特殊提示：挂车号牌。");
                sb.AppendLine("提示：省级简称可确定大致归属；具体发牌机关需结合后续字母与当地号段规则。");
            }
            result.Text = sb.ToString();
        }

        private void CopyResult(object sender, EventArgs e)
        {
            if (result.Text.Length == 0 || result.Text.StartsWith("未识别")) { error.Text = "当前没有可复制的查询结果。"; return; }
            try { Clipboard.SetText(result.Text); error.ForeColor = Color.DarkGreen; error.Text = "查询结果已复制。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
