using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace SubnetCalculator
{
    public class MainForm : Form
    {
        private TextBox _txtIp;
        private TextBox _txtMask;
        private Label _lblError;
        private TableLayoutPanel _grid;
        private TextBox _txtBinary;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "子网计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(720, 620);
            MinimumSize = new Size(620, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BuildLayout();
        }

        private void BuildLayout()
        {
            var top = new GroupBox { Text = "输入", Dock = DockStyle.Top, Height = 92, Padding = new Padding(8) };
            var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, WrapContents = false };
            row1.Controls.Add(new Label { Text = "IP 地址 (IPv4):", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtIp = new TextBox { Width = 200, Text = "192.168.1.100" };
            _txtIp.TextChanged += (s, e) => Recalc();
            row1.Controls.Add(_txtIp);
            row1.Controls.Add(new Label { Text = "子网掩码 / CIDR:", AutoSize = true, Margin = new Padding(16, 8, 2, 0) });
            _txtMask = new TextBox { Width = 200, Text = "255.255.255.0" };
            _txtMask.TextChanged += (s, e) => Recalc();
            row1.Controls.Add(_txtMask);

            _lblError = new Label
            {
                Dock = DockStyle.Top, Height = 24, ForeColor = Color.Red,
                Text = "", Padding = new Padding(8, 4, 0, 0)
            };
            top.Controls.Add(_lblError);
            top.Controls.Add(row1);
            _lblError.BringToFront();

            // 输出网格
            _grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = false,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
                Padding = new Padding(4)
            };
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _txtBinary = new TextBox
            {
                Multiline = true, ReadOnly = true, Font = new Font("Consolas", 9F),
                Dock = DockStyle.Fill, BackColor = Color.White, WordWrap = false,
                ScrollBars = ScrollBars.Vertical
            };
            var binGroup = new GroupBox { Text = "二进制表示", Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(8) };
            binGroup.Controls.Add(_txtBinary);

            var main = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            main.Controls.Add(_grid);
            main.Controls.Add(binGroup);
            _grid.BringToFront();

            Controls.Add(main);
            Controls.Add(top);
            top.BringToFront();
        }

        private void AddRow(int idx, string key, string value)
        {
            var k = new Label { Text = key, AutoSize = true, Padding = new Padding(6, 6, 0, 0), BackColor = Color.WhiteSmoke };
            var v = new Label { Text = value, AutoSize = false, AutoEllipsis = true, Padding = new Padding(6, 6, 0, 0), Dock = DockStyle.Fill, BackColor = Color.White };
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            _grid.Controls.Add(k, 0, idx);
            _grid.Controls.Add(v, 1, idx);
        }

        private void Recalc()
        {
            _lblError.Text = "";
            uint ip, mask;
            string err;
            if (!TryParseIp(_txtIp.Text.Trim(), out ip, out err))
            {
                ShowError("IP 地址格式错误：" + err);
                return;
            }
            if (!TryParseMask(_txtMask.Text.Trim(), out mask, out err))
            {
                ShowError("子网掩码错误：" + err);
                return;
            }

            int prefix = CountBits(mask);
            uint network = ip & mask;
            uint broadcast = network | (~mask);

            var sb = new StringBuilder();
            AddRow(0, "IP 类别", ClassOf(ip));
            AddRow(1, "IP 属性", IpAttrs(ip));
            AddRow(2, "CIDR 前缀", "/" + prefix);
            AddRow(3, "网络地址", ToIp(network));
            AddRow(4, "广播地址", ToIp(broadcast));
            AddRow(5, "子网掩码", ToIp(mask));
            AddRow(6, "反掩码 (Wildcard)", ToIp(~mask));

            if (prefix == 31)
                AddRow(7, "可用主机数", "2（/31 点对点链路，RFC 3021，两个地址均可用作主机地址）");
            else if (prefix == 32)
                AddRow(7, "可用主机数", "1（/32 单主机路由，仅表示该地址自身）");
            else
            {
                long usable = (1L << (32 - prefix)) - 2;
                AddRow(7, "可用主机数", usable.ToString());
            }

            if (prefix >= 31)
                AddRow(8, "可用主机范围",
                    prefix == 31 ? ToIp(network) + " 与 " + ToIp(broadcast) : ToIp(network));
            else
                AddRow(8, "可用主机范围", ToIp(network + 1) + "  ~  " + ToIp(broadcast - 1));

            AddRow(9, "网络规模", "地址总数 " + (prefix >= 31 ? (1L << (32 - prefix)) : ((1L << (32 - prefix)))) + " 个");

            _txtBinary.Text =
                "IP    : " + ToBinary(ip) + "\r\n" +
                "掩码  : " + ToBinary(mask) + "\r\n" +
                "网络  : " + ToBinary(network) + "\r\n" +
                "广播  : " + ToBinary(broadcast);

            _lblError.Text = "";
        }

        private void ShowError(string msg)
        {
            _lblError.Text = msg;
            _grid.Controls.Clear();
            _grid.RowStyles.Clear();
            _grid.RowCount = 0;
            _txtBinary.Text = "";
        }

        private static bool TryParseIp(string s, out uint ip, out string err)
        {
            ip = 0;
            err = "";
            var parts = s.Split('.');
            if (parts.Length != 4) { err = "应为 4 段点分十进制，如 192.168.1.1"; return false; }
            uint v = 0;
            foreach (var p in parts)
            {
                int n;
                if (!int.TryParse(p, out n) || n < 0 || n > 255 || (p.Length > 1 && p[0] == '0'))
                {
                    err = "每段为 0-255 的整数（不含前导零）";
                    return false;
                }
                v = (v << 8) | (uint)n;
            }
            ip = v;
            return true;
        }

        private static bool TryParseMask(string s, out uint mask, out string err)
        {
            mask = 0;
            err = "";
            // CIDR 形式 /24 或 24
            if (s.StartsWith("/"))
            {
                int bits;
                if (!int.TryParse(s.Substring(1), out bits) || bits < 0 || bits > 32)
                {
                    err = "CIDR 应为 /0 ~ /32";
                    return false;
                }
                mask = bits == 0 ? 0 : uint.MaxValue << (32 - bits);
                return true;
            }
            uint ip;
            if (!TryParseIp(s, out ip, out err)) return false;
            // 校验掩码连续性：必须是 1...10...0
            uint inv = ~ip;
            bool seenOne = false;
            for (int i = 31; i >= 0; i--)
            {
                bool bit = (ip >> i & 1) == 1;
                if (bit) seenOne = true;
                else if (seenOne) { err = "掩码不连续（如 255.0.255.0 不合法），1 必须全部在左侧"; return false; }
            }
            mask = ip;
            return true;
        }

        private static int CountBits(uint v)
        {
            int c = 0;
            while (v != 0) { c += (int)(v & 1); v >>= 1; }
            return c;
        }

        private static string ToIp(uint v)
        {
            return ((v >> 24) & 255) + "." + ((v >> 16) & 255) + "." + ((v >> 8) & 255) + "." + (v & 255);
        }

        private static string ToBinary(uint v)
        {
            var sb = new StringBuilder();
            for (int i = 3; i >= 0; i--)
            {
                sb.Append(Convert.ToString((int)((v >> (i * 8)) & 255), 2).PadLeft(8, '0'));
                if (i > 0) sb.Append('.');
            }
            return sb.ToString();
        }

        private static string ClassOf(uint ip)
        {
            int a = (int)(ip >> 24);
            if (a < 128) return "A 类";
            if (a < 192) return "B 类";
            if (a < 224) return "C 类";
            if (a < 240) return "D 类（组播）";
            return "E 类（保留）";
        }

        private static string IpAttrs(uint ip)
        {
            var sb = new StringBuilder();
            int a = (int)(ip >> 24), b = (int)((ip >> 16) & 255);
            if (a == 10 || (a == 172 && b >= 16 && b <= 31) || (a == 192 && b == 168))
                sb.Append("私网 (RFC1918) ");
            else if (a == 127) sb.Append("回环 ");
            else if (a == 169 && b == 254) sb.Append("链路本地 (APIPA) ");
            else sb.Append("公网 ");
            if (a == 0) sb.Append("0.0.0.0/8 未指定 ");
            if (a == 100 && b >= 64 && b <= 127) sb.Append("CGNAT (100.64/10) ");
            if ((ip >> 24) >= 224 && (ip >> 24) < 240) sb.Append("不可作主机地址 ");
            return sb.ToString().Trim();
        }
    }
}
