using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace GunCodeTool
{
    public class GunCode
    {
        public string Name = "";
        public string Code = "";
        public string Note = "";
        public string Tags = "";
        public string Category = "突击步枪";
        public string Tier = "";
    }

    public class MainForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 0x2;

        private static readonly Color C_BG = Color.FromArgb(234, 243, 252);
        private static readonly Color C_PANEL = Color.FromArgb(255, 255, 255);
        private static readonly Color C_PANEL2 = Color.FromArgb(223, 236, 248);
        private static readonly Color C_CYAN = Color.FromArgb(50, 110, 185);
        private static readonly Color C_ORANGE = Color.FromArgb(210, 120, 50);
        private static readonly Color C_GREEN = Color.FromArgb(30, 130, 90);
        private static readonly Color C_RED = Color.FromArgb(200, 60, 70);
        private static readonly Color C_TEXT = Color.FromArgb(40, 55, 75);
        private static readonly Color C_DIM = Color.FromArgb(120, 140, 165);
        private static readonly Color C_GRID = Color.FromArgb(216, 232, 246);

        private Font fTitle, fBig, fLabel, fSmall, fMono, fTag;
        private Timer uiTimer;
        private NotifyIcon tray;
        private List<GunCode> codes = new List<GunCode>();
        private List<string> categories = new List<string> { "突击步枪", "冲锋枪", "狙击枪", "霰弹枪", "轻机枪", "手枪", "其他" };
        private string activeCat = "突击步枪";
        private int selCode = -1, hoverCat = -1, hoverCode = -1, hoverBtn = -1;
        private string search = "";
        private bool typing = false;
        private long tickCount = 0;

        private List<Rectangle> catRects = new List<Rectangle>();
        private List<Rectangle> codeRects = new List<Rectangle>();
        private List<Rectangle> btnRects = new List<Rectangle>();
        private Rectangle rcSearch, rcAdd, rcManual, rcImport, rcExport;
        private List<Rectangle> tierRects = new List<Rectangle>();
        private string tierFilter = "";
        private static readonly string[] Tiers = { "35W以下", "40W", "45W", "50W", "55W", "60W", "65W", "70W", "70W以上" };
        private List<int> filtered = new List<int>();

        private string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "三角洲改枪码");
        private string DataFile => Path.Combine(DataDir, "codes.json");

        public MainForm()
        {
            Text = "三角洲改枪码";
            ClientSize = new Size(1000, 660);
            MinimumSize = new Size(860, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = C_BG;
            KeyPreview = true; KeyDown += MainForm_KeyDown;
            MouseDown += MainForm_MouseDown; MouseMove += MainForm_MouseMove; MouseDoubleClick += MainForm_MouseDblClick;

            fTitle = new Font("Consolas", 15F, FontStyle.Bold);
            fBig = new Font("Consolas", 22F, FontStyle.Bold);
            fLabel = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            fSmall = new Font("Microsoft YaHei UI", 9F);
            fMono = new Font("Consolas", 11F);
            fTag = new Font("Consolas", 9F);

            uiTimer = new Timer { Interval = 60 };
            uiTimer.Tick += (s, e) => { tickCount++; Invalidate(); };
            uiTimer.Start();

            tray = new NotifyIcon { Icon = SystemIcons.Application, Text = "三角洲改枪码", Visible = true };
            tray.DoubleClick += (s, e) => { Show(); Activate(); };
            var menu = new ContextMenuStrip();
            menu.BackColor = C_PANEL; menu.ForeColor = C_TEXT;
            menu.Items.Add("显示 / 隐藏", null, (s, e) => { Visible = !Visible; if (Visible) Activate(); });
            menu.Items.Add("退出", null, (s, e) => { tray.Visible = false; Application.Exit(); });
            tray.ContextMenuStrip = menu;

            LoadData();
            FilterList();
        
        UiSkin.Skin(this);
}

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawTacticalBackground(g);
            DrawHeader(g);
            DrawCategories(g);
            DrawCodeList(g);
            DrawFooter(g);
        }

        // ===== 战术背景（纯代码绘制） =====
        private void DrawTacticalBackground(Graphics g)
        {
            g.Clear(C_BG);
            // 极淡的点阵纹理（不抢眼）
            using (var br = new SolidBrush(Color.FromArgb(219, 233, 245)))
                for (int x = 12; x < Width; x += 24)
                    for (int y = 12; y < Height; y += 24)
                        g.FillRectangle(br, x, y, 2, 2);
            // 顶部一条细蓝线
            using (var p = new Pen(Color.FromArgb(204, 222, 240), 1)) g.DrawLine(p, 0, 56, Width, 56);
        }

        private void DrawCorner(Graphics g, int x, int y, int dx, int dy)
        {
            using (var p = new Pen(C_CYAN, 2))
            {
                g.DrawLine(p, x, y, x + 24 * dx, y);
                g.DrawLine(p, x, y, x, y + 24 * dy);
            }
        }

        private void DrawHeader(Graphics g)
        {
            using (var br = new SolidBrush(Color.FromArgb(243, 249, 255))) g.FillRectangle(br, 0, 0, Width, 56);
            using (var p = new Pen(Color.FromArgb(204, 222, 240), 1)) g.DrawLine(p, 0, 55, Width, 55);
            g.DrawString("改枪码库  /  GUNCODE", fTitle, new SolidBrush(C_TEXT), 22, 16);
            g.DrawString("三角洲行动 · 配装管理", fSmall, new SolidBrush(C_DIM), 300, 21);
            // 右上角关闭
            g.DrawString("✕", fLabel, new SolidBrush(C_DIM), Width - 32, 16);
            g.DrawString("—", fLabel, new SolidBrush(C_DIM), Width - 62, 16);
        }

        private void DrawCategories(Graphics g)
        {
            int px = 20, py = 70, pw = 190, ph = Height - 140;
            using (var br = new SolidBrush(Color.FromArgb(255, 255, 255))) g.FillRectangle(br, px, py, pw, ph);
            using (var p = new Pen(Color.FromArgb(220, 228, 238), 1)) g.DrawRectangle(p, px, py, pw, ph);
            g.DrawString("// 武器分类", fTag, new SolidBrush(C_CYAN), px + 12, py + 10);

            catRects.Clear();
            int y = py + 32;
            foreach (var cat in categories)
            {
                var r = new Rectangle(px + 8, y, pw - 16, 38);
                catRects.Add(r);
                bool sel = cat == activeCat, hov = categories.IndexOf(cat) == hoverCat;
                int cnt = codes.Count(c => c.Category == cat);
                if (sel) { using (var b = new SolidBrush(Color.FromArgb(235, 244, 252))) g.FillRectangle(b, r); using (var p = new Pen(C_CYAN, 1)) g.DrawRectangle(p, r); }
                else if (hov) { using (var b = new SolidBrush(Color.FromArgb(245, 248, 252))) g.FillRectangle(b, r); }
                using (var b = new SolidBrush(sel ? C_CYAN : C_DIM)) g.FillRectangle(b, r.X, r.Y + 8, 3, 22);
                g.DrawString(cat, fLabel, new SolidBrush(sel ? C_CYAN : C_TEXT), r.X + 14, r.Y + 8);
                g.DrawString(cnt.ToString("00"), fTag, new SolidBrush(sel ? C_CYAN : C_DIM), r.Right - 34, r.Y + 11);
                y += 42;
            }
            // 新建分类按钮
            var nc = new Rectangle(px + 8, y + 6, pw - 16, 32);
            btnRects.Add(nc);
            using (var p = new Pen(C_DIM, 1)) g.DrawRectangle(p, nc);
            g.DrawString("+ 新建分类", fSmall, new SolidBrush(C_DIM), nc.X + 14, nc.Y + 8);
        }

        private void DrawCodeList(Graphics g)
        {
            int px = 224, py = 70, pw = Width - 244, ph = Height - 140;
            using (var br = new SolidBrush(Color.FromArgb(255, 255, 255))) g.FillRectangle(br, px, py, pw, ph);
            using (var p = new Pen(Color.FromArgb(220, 228, 238), 1)) g.DrawRectangle(p, px, py, pw, ph);

            // 搜索框
            rcSearch = new Rectangle(px + 14, py + 12, pw - 28, 32);
            using (var b = new SolidBrush(C_PANEL2)) g.FillRectangle(b, rcSearch);
            using (var pen = new Pen(typing ? C_CYAN : Color.FromArgb(205, 215, 228), 1)) g.DrawRectangle(pen, rcSearch);
            g.DrawString("⌕  " + (string.IsNullOrEmpty(search) ? "搜索名称 / 枪码 / 备注 / 标签…" : search), fSmall,
                new SolidBrush(string.IsNullOrEmpty(search) ? C_DIM : C_TEXT), rcSearch.X + 10, rcSearch.Y + 8);

            // 顶部按钮
            rcAdd = new Rectangle(px + 14, py + 50, 130, 30);
            rcManual = new Rectangle(px + 152, py + 50, 84, 30);
            rcImport = new Rectangle(px + 244, py + 50, 84, 30);
            rcExport = new Rectangle(px + 336, py + 50, 84, 30);
            DrawSmallBtn(g, rcAdd, "智能粘贴添加", C_CYAN);
            DrawSmallBtn(g, rcManual, "手动新增", C_DIM);
            DrawSmallBtn(g, rcImport, "导入", C_DIM);
            DrawSmallBtn(g, rcExport, "导出", C_DIM);

            // 价值档位筛选行
            tierRects.Clear();
            var chipLabels = new List<string> { "全部" };
            chipLabels.AddRange(Tiers);
            chipLabels.Add("未标价");
            int cx = px + 14, cy = py + 88;
            foreach (var lab in chipLabels)
            {
                float tw = g.MeasureString(lab, fSmall).Width + 14;
                var cr = new Rectangle(cx, cy, (int)tw, 24);
                tierRects.Add(cr);
                bool on = tierFilter == (lab == "全部" ? "" : lab);
                using (var b = new SolidBrush(on ? Color.FromArgb(214, 230, 246) : C_PANEL2)) g.FillRectangle(b, cr);
                using (var pen = new Pen(on ? C_CYAN : Color.FromArgb(205, 215, 228), 1)) g.DrawRectangle(pen, cr);
                g.DrawString(lab, fSmall, new SolidBrush(on ? C_CYAN : C_DIM), cr.X + 7, cr.Y + 4);
                cx += cr.Width + 6;
            }

            // 卡片列表
            codeRects.Clear();
            int y = py + 122;
            foreach (var idx in filtered)
            {
                var c = codes[idx];
                var r = new Rectangle(px + 14, y, pw - 28, 78);
                codeRects.Add(r);
                bool sel = idx == selCode, hov = idx == hoverCode;
                if (sel) { using (var b = new SolidBrush(Color.FromArgb(232, 242, 252))) g.FillRectangle(b, r); using (var pen = new Pen(C_CYAN, 1.5f)) g.DrawRectangle(pen, r); }
                else if (hov) { using (var b = new SolidBrush(Color.FromArgb(242, 247, 253))) g.FillRectangle(b, r); }
                else { using (var b = new SolidBrush(Color.FromArgb(250, 252, 254))) g.FillRectangle(b, r); }
                using (var b = new SolidBrush(sel ? C_CYAN : Color.FromArgb(210, 220, 232))) g.FillRectangle(b, r.X, r.Y, 3, r.Height);

                g.DrawString(c.Name, fLabel, new SolidBrush(sel ? C_CYAN : C_TEXT), r.X + 16, r.Y + 8);
                // 截断显示枪码
                string shown = c.Code.Length > 46 ? c.Code.Substring(0, 46) + "…" : c.Code;
                g.DrawString(shown, fMono, new SolidBrush(C_GREEN), r.X + 16, r.Y + 32);
                if (!string.IsNullOrEmpty(c.Note)) g.DrawString(c.Note, fSmall, new SolidBrush(C_DIM), r.X + 16, r.Y + 54);
                // 价值档位
                if (!string.IsNullOrEmpty(c.Tier))
                    g.DrawString("[" + c.Tier + "]", fSmall, new SolidBrush(C_ORANGE), r.Right - 140, r.Y + 30);
                // 复制按钮
                var copyBtn = new Rectangle(r.Right - 72, r.Y + 26, 58, 26);
                using (var b = new SolidBrush(Color.FromArgb(232, 242, 252))) g.FillRectangle(b, copyBtn);
                using (var pen = new Pen(C_CYAN, 1)) g.DrawRectangle(pen, copyBtn);
                g.DrawString("复制", fSmall, new SolidBrush(C_CYAN), copyBtn.X + 17, copyBtn.Y + 5);
                y += 84;
            }
            if (filtered.Count == 0)
            {
                g.DrawString("// 暂无改枪码 · 点「智能粘贴添加」或按 F1，直接粘贴识别", fSmall, new SolidBrush(C_DIM), px + 30, py + 110);
            }
        }

        private void DrawSmallBtn(Graphics g, Rectangle r, string text, Color color)
        {
            using (var b = new SolidBrush(C_PANEL2)) g.FillRectangle(b, r);
            using (var p = new Pen(color, 1)) g.DrawRectangle(p, r);
            g.DrawString(text, fSmall, new SolidBrush(color), r.X + 12, r.Y + 7);
        }

        private void DrawFooter(Graphics g)
        {
            g.DrawString($"TOTAL {codes.Count} CODES  ·  DB: %LOCALAPPDATA%\\GeekHubTools\\三角洲改枪码", fTag, new SolidBrush(C_DIM), 24, Height - 30);
            g.DrawString("F1 粘贴添加   F2 复制选中   Del 删除选中   双击编辑", fTag, new SolidBrush(C_DIM), Width - 400, Height - 30);
        }

        private void DrawGlow(Graphics g, string text, Font font, Color color, float x, float y, int spread)
        {
            for (int i = spread; i >= 1; i -= 2)
                using (var br = new SolidBrush(Color.FromArgb(16, color.R, color.G, color.B)))
                    g.DrawString(text, font, br, x - i / 2, y - i / 2);
            using (var br = new SolidBrush(color)) g.DrawString(text, font, br, x, y);
        }

        // ===== 交互 =====
        private void MainForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.Y < 56)
            {
                if (e.X > Width - 40) { tray.Visible = false; Application.Exit(); return; }
                if (e.X > Width - 70) { WindowState = FormWindowState.Minimized; return; }
                ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero); return;
            }
            // 分类
            for (int i = 0; i < catRects.Count; i++)
                if (catRects[i].Contains(e.Location)) { activeCat = categories[i]; selCode = -1; FilterList(); return; }
            // 新建分类（btnRects 最后一个）
            if (btnRects.Count > 0 && btnRects[btnRects.Count - 1].Contains(e.Location)) { NewCategory(); return; }
            // 搜索
            if (rcSearch.Contains(e.Location)) { typing = true; return; }
            typing = false;
            // 档位筛选
            for (int i = 0; i < tierRects.Count; i++)
                if (tierRects[i].Contains(e.Location))
                {
                    tierFilter = i == 0 ? "" : (i <= Tiers.Length ? Tiers[i - 1] : "未标价");
                    selCode = -1; FilterList(); Invalidate(); return;
                }
            // 顶部按钮
            if (rcAdd.Contains(e.Location)) { SmartPasteAdd(); return; }
            if (rcManual.Contains(e.Location)) { AddCode(); return; }
            if (rcImport.Contains(e.Location)) { ImportData(); return; }
            if (rcExport.Contains(e.Location)) { ExportData(); return; }
            // 卡片 & 复制
            for (int i = 0; i < codeRects.Count && i < filtered.Count; i++)
            {
                var r = codeRects[i];
                var copyBtn = new Rectangle(r.Right - 72, r.Y + 26, 58, 26);
                if (copyBtn.Contains(e.Location)) { CopyCode(codes[filtered[i]]); return; }
                if (r.Contains(e.Location)) { selCode = filtered[i]; return; }
            }
        }

        private void MainForm_MouseDblClick(object sender, MouseEventArgs e)
        {
            for (int i = 0; i < codeRects.Count && i < filtered.Count; i++)
                if (codeRects[i].Contains(e.Location)) { selCode = filtered[i]; EditCode(); return; }
        }

        private void MainForm_MouseMove(object sender, MouseEventArgs e)
        {
            int hc = -1, ho = -1;
            for (int i = 0; i < catRects.Count; i++) if (catRects[i].Contains(e.Location)) hc = i;
            for (int i = 0; i < codeRects.Count; i++) if (codeRects[i].Contains(e.Location)) ho = filtered[i];
            if (hc != hoverCat || ho != hoverCode) { hoverCat = hc; hoverCode = ho; Invalidate(); }
            Cursor = (hc >= 0 || ho >= 0 || rcAdd.Contains(e.Location) || rcManual.Contains(e.Location) || rcSearch.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (typing)
            {
                if (e.KeyCode == Keys.Back && search.Length > 0) { search = search.Substring(0, search.Length - 1); FilterList(); }
                else if (e.KeyCode == Keys.Escape) { typing = false; search = ""; FilterList(); }
                else if (!string.IsNullOrEmpty(e.KeyData.ToString()) && e.KeyData.ToString().Length == 1)
                { search += e.KeyData.ToString(); FilterList(); }
                e.Handled = true; return;
            }
            if (e.KeyCode == Keys.F1) SmartPasteAdd();
            else if (e.KeyCode == Keys.F2 && selCode >= 0) CopyCode(codes[selCode]);
            else if (e.KeyCode == Keys.Delete && selCode >= 0) DeleteCode();
            else return;
            e.Handled = true;
        }

        private void FilterList()
        {
            filtered.Clear();
            for (int i = 0; i < codes.Count; i++)
            {
                var c = codes[i];
                if (c.Category != activeCat) continue;
                if (tierFilter == "未标价") { if (!string.IsNullOrEmpty(c.Tier)) continue; }
                else if (tierFilter.Length > 0 && c.Tier != tierFilter) continue;
                if (!string.IsNullOrEmpty(search))
                {
                    var hay = (c.Name + c.Code + c.Note + c.Tags).ToLower();
                    if (!hay.Contains(search.ToLower())) continue;
                }
                filtered.Add(i);
            }
        }

        // ===== 智能粘贴添加 =====
        private static readonly Tuple<string, string>[] CatKeywords = {
            // 顺序敏感：具体的（m700/s12k）先于宽泛的（m7/s）匹配
            Tuple.Create("狙击枪", "sv-98|sv98|m700|r93|awm|awp|m82|dsr|m24"),
            Tuple.Create("霰弹枪", "m1014|s12k|mp155|spas|m870|saiga"),
            Tuple.Create("轻机枪", "m249|pkm|qjy|qjb|rpd|rpk"),
            Tuple.Create("精确射手", "sr-25|sr25|psg1|ps g1|mk14|mini14|g3|s7"),
            Tuple.Create("手枪", "g17|g18|m9|357|m45|p226|usp|deagle"),
            Tuple.Create("冲锋枪", "smg|uzi|mp5|mp7|p90|sr-3m|sr3m|vector|pp-19|pp19|bizon"),
            Tuple.Create("突击步枪", "m4a1|an94|ak|m4|m7|carv|k416|akm|ak12|ak-12|aug|m16|as val|asval|scar|aks|famas|hk416"),
        };

        private string GuessCategory(string weapon)
        {
            if (string.IsNullOrEmpty(weapon)) return activeCat;
            string w = weapon.ToLower();
            // 首选：武器名自带类别后缀（如「M4A1突击步枪」「AN94突击步枪」），最可靠
            if (w.Contains("突击步枪")) return "突击步枪";
            if (w.Contains("冲锋枪")) return "冲锋枪";
            if (w.Contains("狙击枪") || w.Contains("狙")) return "狙击枪";
            if (w.Contains("霰弹枪")) return "霰弹枪";
            if (w.Contains("轻机枪") || w.Contains("机枪")) return "轻机枪";
            if (w.Contains("精确射手") || w.Contains("射手步枪") || w.Contains("射手")) return "精确射手";
            if (w.Contains("步枪")) return "突击步枪";
            if (w.Contains("手枪")) return "手枪";
            // 次选：型号关键词表
            foreach (var kv in CatKeywords)
                foreach (var kw in kv.Item2.Split('|'))
                    if (w.Contains(kw)) return kv.Item1;
            return "其他";
        }

        private bool LooksLikeCode(string s)
        {
            return !string.IsNullOrEmpty(s) && s.Length >= 4 && s.All(char.IsLetterOrDigit);
        }

        private GunCode ParseLine(string line, string customName, bool single)
        {
            var segs = line.Split(new[] { '-', '—', '－', '|', '｜', '/' }, StringSplitOptions.RemoveEmptyEntries)
                           .Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            string weapon = null, mode = null, code = null;
            if (segs.Count >= 3)
            {
                code = segs[segs.Count - 1];
                // 模式段：优先找含「烽火/全面/战场/夜战」的中间段
                int modeIdx = -1;
                for (int i = 1; i < segs.Count - 1; i++)
                    if (segs[i].Contains("烽火") || segs[i].Contains("全面") || segs[i].Contains("战场") || segs[i].Contains("夜战")) { modeIdx = i; break; }
                if (modeIdx > 0)
                {
                    // 武器名 = 模式段之前的所有段重新拼回（保留武器名自带横杠，如 AK-12）
                    weapon = string.Join("-", segs.Take(modeIdx));
                    mode = segs[modeIdx];
                }
                else
                {
                    weapon = segs[0];
                    mode = segs[1];
                }
            }
            else if (segs.Count == 2)
            {
                if (LooksLikeCode(segs[1])) { weapon = segs[0]; code = segs[1]; }
                else if (LooksLikeCode(segs[0])) { weapon = segs[1]; code = segs[0]; }
                else { weapon = segs[0]; code = segs[1]; }
            }
            else if (segs.Count == 1)
            {
                if (LooksLikeCode(segs[0])) code = segs[0];
                else return null;
            }
            if (code == null || code.Length < 4) return null;

            string name;
            if (customName.Length > 0 && single) name = customName;
            else
            {
                name = (weapon ?? "");
                if (!string.IsNullOrEmpty(mode)) name = name.Length > 0 ? name + "-" + mode : mode;
                if (string.IsNullOrEmpty(name)) name = "改枪码 " + DateTime.Now.ToString("MMdd-HHmm");
            }
            return new GunCode
            {
                Category = GuessCategory(weapon),
                Name = name,
                Code = code,
                Note = "",
                Tags = mode ?? ""
            };
        }

        private void SmartPasteAdd()
        {
            using (var d = new Form())
            {
                d.Text = "粘贴添加改枪码";
                d.FormBorderStyle = FormBorderStyle.FixedDialog;
                d.StartPosition = FormStartPosition.CenterParent;
                d.Size = new Size(640, 440);
                d.BackColor = C_PANEL; d.ForeColor = C_TEXT;
                d.MinimizeBox = false; d.MaximizeBox = false;
                var tip = new Label { Text = "按 Ctrl+V 粘贴（支持多行批量）· 格式：武器名-模式-枪码，如 M4A1突击步枪-烽火地带-6M5C66C0378HGEGT48RNB", Left = 16, Top = 14, AutoSize = true, ForeColor = C_DIM };
                var tb = new TextBox { Left = 16, Top = 38, Width = 590, Height = 170, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = C_BG, ForeColor = C_TEXT, Font = new Font("Consolas", 10F) };
                var lblTier = new Label { Text = "价值档位（可选，批量时全部条目使用此档位）：", Left = 16, Top = 214, AutoSize = true, ForeColor = C_DIM };
                var cbTier = new ComboBox { Left = 16, Top = 236, Width = 200, BackColor = C_BG, ForeColor = C_TEXT, DropDownStyle = ComboBoxStyle.DropDownList };
                cbTier.Items.Add("未标价");
                foreach (var t in Tiers) cbTier.Items.Add(t);
                cbTier.SelectedIndex = 0;
                var lbl = new Label { Text = "名称（可留空 · 不填则自动按「武器-模式」生成，单条粘贴时可自定义）：", Left = 16, Top = 270, AutoSize = true, ForeColor = C_DIM };
                var tbName = new TextBox { Left = 16, Top = 292, Width = 590, BackColor = C_BG, ForeColor = C_TEXT };
                var ok = new Button { Text = "智能识别并添加", DialogResult = DialogResult.OK, Left = 356, Top = 340, Width = 140, Height = 32 };
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 506, Top = 340, Width = 80, Height = 32 };
                d.Controls.AddRange(new Control[] { tip, tb, lblTier, cbTier, lbl, tbName, ok, cancel });
                d.AcceptButton = ok; d.CancelButton = cancel;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string tier = cbTier.SelectedItem != null && cbTier.SelectedItem.ToString() == "未标价" ? "" : (cbTier.SelectedItem != null ? cbTier.SelectedItem.ToString() : "");

                var lines = tb.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                int added = 0, dup = 0, bad = 0;
                string firstCat = null;
                foreach (var raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    GunCode c = ParseLine(line, tbName.Text.Trim(), lines.Length == 1);
                    if (c == null) { bad++; continue; }
                    // 关键：Code 保存完整原始串（含武器名/模式/码），复制后可直接进游戏导入
                    c.Code = line;
                    c.Tier = tier;
                    if (codes.Any(x => x.Code.Equals(c.Code, StringComparison.OrdinalIgnoreCase))) { dup++; continue; }
                    if (!categories.Contains(c.Category)) categories.Add(c.Category);
                    codes.Add(c); added++;
                    if (firstCat == null) firstCat = c.Category;
                }
                if (added > 0)
                {
                    if (firstCat != null) activeCat = firstCat;
                    selCode = -1;
                    SaveData(); FilterList(); Invalidate();
                }
                MessageBox.Show(this,
                    added > 0
                        ? "已添加 " + added + " 条（自动分类）" + (dup > 0 ? " · 跳过重复 " + dup + " 条" : "") + (bad > 0 ? " · 无法识别 " + bad + " 条" : "")
                        : "没有添加任何条目" + (dup > 0 ? "（全部与已有枪码重复）" : bad > 0 ? "（无法识别，格式应为：武器名-模式-枪码）" : ""),
                    added > 0 ? "成功" : "提示",
                    MessageBoxButtons.OK, added > 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
        }

        // ===== 数据操作 =====
        private void NewCategory()
        {
            string s = Prompt("新建分类", "分类名称：");
            if (string.IsNullOrEmpty(s)) return;
            if (!categories.Contains(s)) categories.Add(s);
            activeCat = s; SaveData(); FilterList();
        }

        private void AddCode()
        {
            var c = new GunCode { Category = activeCat };
            if (!EditDialog(c, false)) return;
            codes.Add(c); selCode = codes.Count - 1; SaveData(); FilterList();
        }

        private void EditCode()
        {
            if (selCode < 0 || selCode >= codes.Count) return;
            if (!EditDialog(codes[selCode], true)) return;
            SaveData(); FilterList();
        }

        private bool EditDialog(GunCode c, bool editing)
        {
            using (var d = new Form())
            {
                d.Text = editing ? "编辑改枪码" : "新增改枪码";
                d.FormBorderStyle = FormBorderStyle.FixedDialog;
                d.StartPosition = FormStartPosition.CenterParent;
                d.Size = new Size(560, 460);
                d.BackColor = C_PANEL; d.ForeColor = C_TEXT;
                d.MinimizeBox = false; d.MaximizeBox = false;
                int x = 110;
                var tbName = new TextBox { Text = c.Name, Left = x, Top = 18, Width = 410, BackColor = C_BG, ForeColor = C_TEXT };
                var cbCat = new ComboBox { Left = x, Top = 52, Width = 200, BackColor = C_BG, ForeColor = C_TEXT, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var cat in categories) cbCat.Items.Add(cat);
                cbCat.SelectedItem = c.Category;
                var tbCode = new TextBox { Text = c.Code, Left = x, Top = 86, Width = 410, Height = 110, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = C_BG, ForeColor = C_GREEN, Font = new Font("Consolas", 10F) };
                var tbNote = new TextBox { Text = c.Note, Left = x, Top = 210, Width = 410, Height = 56, Multiline = true, BackColor = C_BG, ForeColor = C_TEXT };
                var tbTags = new TextBox { Text = c.Tags, Left = x, Top = 280, Width = 410, BackColor = C_BG, ForeColor = C_TEXT };
                var cbTier = new ComboBox { Left = x, Top = 314, Width = 200, BackColor = C_BG, ForeColor = C_TEXT, DropDownStyle = ComboBoxStyle.DropDownList };
                cbTier.Items.Add("未标价");
                foreach (var t in Tiers) cbTier.Items.Add(t);
                cbTier.SelectedItem = string.IsNullOrEmpty(c.Tier) ? "未标价" : c.Tier;
                if (cbTier.SelectedItem == null) cbTier.SelectedIndex = 0;
                d.Controls.Add(new Label { Text = "名称：", Left = 20, Top = 21, AutoSize = true });
                d.Controls.Add(new Label { Text = "分类：", Left = 20, Top = 55, AutoSize = true });
                d.Controls.Add(new Label { Text = "改枪码：", Left = 20, Top = 89, AutoSize = true });
                d.Controls.Add(new Label { Text = "备注：", Left = 20, Top = 213, AutoSize = true });
                d.Controls.Add(new Label { Text = "标签：", Left = 20, Top = 283, AutoSize = true });
                d.Controls.Add(new Label { Text = "价值档位：", Left = 20, Top = 317, AutoSize = true });
                d.Controls.Add(tbName); d.Controls.Add(cbCat); d.Controls.Add(tbCode); d.Controls.Add(tbNote); d.Controls.Add(tbTags); d.Controls.Add(cbTier);
                var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Left = 180, Top = 356, Width = 90 };
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 290, Top = 356, Width = 90 };
                d.Controls.Add(ok); d.Controls.Add(cancel);
                d.AcceptButton = ok; d.CancelButton = cancel;
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                c.Name = tbName.Text.Trim();
                c.Category = cbCat.SelectedItem != null ? cbCat.SelectedItem.ToString() : activeCat;
                c.Code = tbCode.Text.Trim();
                c.Note = tbNote.Text.Trim();
                c.Tags = tbTags.Text.Trim();
                c.Tier = cbTier.SelectedItem != null && cbTier.SelectedItem.ToString() != "未标价" ? cbTier.SelectedItem.ToString() : "";
                if (string.IsNullOrEmpty(c.Name)) return false;
                if (!categories.Contains(c.Category)) { categories.Add(c.Category); activeCat = c.Category; }
                return true;
            }
        }

        private void DeleteCode()
        {
            if (selCode < 0 || selCode >= codes.Count) return;
            if (MessageBox.Show("删除「" + codes[selCode].Name + "」？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            codes.RemoveAt(selCode); selCode = -1; SaveData(); FilterList();
        }

        private void CopyCode(GunCode c)
        {
            if (c == null) return;
            try { Clipboard.SetText(c.Code); tray.ShowBalloonTip(2000, "已复制", c.Name + " 的改枪码已复制到剪贴板", ToolTipIcon.Info); }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ImportData()
        {
            using (var ofd = new OpenFileDialog { Filter = "JSON 文件|*.json", Title = "导入改枪码" })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var json = File.ReadAllText(ofd.FileName);
                    var obj = new JavaScriptSerializer().Deserialize<Dictionary<string, List<Dictionary<string, string>>>>(json) ?? new Dictionary<string, List<Dictionary<string, string>>>();
                    int n = 0;
                    foreach (var kv in obj)
                    {
                        string cat = kv.Key;
                        if (!categories.Contains(cat)) categories.Add(cat);
                        foreach (var item in kv.Value)
                        {
                            codes.Add(new GunCode {
                                Category = cat,
                                Name = item.ContainsKey("name") ? item["name"] : "未命名",
                                Code = item.ContainsKey("code") ? item["code"] : "",
                                Note = item.ContainsKey("note") ? item["note"] : "",
                                Tags = item.ContainsKey("tags") ? item["tags"] : "",
                                Tier = item.ContainsKey("tier") ? item["tier"] : ""
                            });
                            n++;
                        }
                    }
                    SaveData(); FilterList();
                    MessageBox.Show($"导入完成，共 {n} 条改枪码", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void ExportData()
        {
            using (var sfd = new SaveFileDialog { Filter = "JSON 文件|*.json", FileName = "三角洲改枪码.json", Title = "导出改枪码" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var exportObj = new Dictionary<string, List<Dictionary<string, string>>>();
                    foreach (var cat in categories)
                    {
                        var list = codes.Where(c => c.Category == cat).ToList();
                        if (list.Count == 0) continue;
                        exportObj[cat] = list.Select(c => new Dictionary<string, string> {
                            { "name", c.Name }, { "code", c.Code }, { "note", c.Note }, { "tags", c.Tags }, { "tier", c.Tier }
                        }).ToList();
                    }
                    var json = new JavaScriptSerializer().Serialize(exportObj);
                    File.WriteAllText(sfd.FileName, json, System.Text.Encoding.UTF8);
                    MessageBox.Show("导出完成", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private string Prompt(string title, string label)
        {
            using (var d = new Form())
            {
                d.Text = title; d.FormBorderStyle = FormBorderStyle.FixedDialog;
                d.StartPosition = FormStartPosition.CenterParent; d.Size = new Size(340, 130);
                d.BackColor = C_PANEL; d.ForeColor = C_TEXT;
                var tb = new TextBox { Left = 16, Top = 42, Width = 290, BackColor = C_BG, ForeColor = C_TEXT };
                d.Controls.Add(new Label { Text = label, Left = 16, Top = 16, AutoSize = true });
                d.Controls.Add(tb);
                var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Left = 140, Top = 78, Width = 80 };
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 230, Top = 78, Width = 80 };
                d.Controls.Add(ok); d.Controls.Add(cancel);
                d.AcceptButton = ok; d.CancelButton = cancel;
                return d.ShowDialog(this) == DialogResult.OK ? tb.Text.Trim() : "";
            }
        }

        private void SaveData()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                var saveObj = new Dictionary<string, object> { { "categories", categories }, { "codes", codes } };
                var json = new JavaScriptSerializer().Serialize(saveObj);
                File.WriteAllText(DataFile, json, System.Text.Encoding.UTF8);
            }
            catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void LoadData()
        {
            try
            {
                if (!File.Exists(DataFile)) return;
                var json = File.ReadAllText(DataFile);
                var ser = new JavaScriptSerializer();
                var obj = ser.Deserialize<Dictionary<string, object>>(json);
                if (obj.ContainsKey("categories"))
                {
                    categories = ser.Deserialize<List<string>>(ser.Serialize(obj["categories"]));
                    if (categories == null || categories.Count == 0) categories = new List<string> { "其他" };
                }
                if (obj.ContainsKey("codes"))
                    codes = ser.Deserialize<List<GunCode>>(ser.Serialize(obj["codes"])) ?? new List<GunCode>();
                foreach (var c in codes) if (c.Tier == null) c.Tier = "";
                if (!categories.Contains(activeCat)) activeCat = categories[0];
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); tray.ShowBalloonTip(2000, "改枪码库", "已最小化到托盘", ToolTipIcon.Info); }
            base.OnFormClosing(e);
        }
    }
}
