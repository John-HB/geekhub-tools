using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace AppealMaterials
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
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "违章申诉材料清单", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal static class MaterialData
    {
        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]> {
            { "超速", new[] { "驾驶证（驾驶人身份及准驾车型）", "行驶证（车辆登记信息）", "违法通知单或短信截图", "限速标志、标线及路段照片", "现场行车记录仪视频", "车辆导航或行程记录", "书面情况说明与申诉理由", "测速设备公示/检定信息（如适用）", "证明误拍、套牌或紧急避险的材料" } },
            { "违停", new[] { "驾驶证", "行驶证", "违法照片或截图", "停车位置全景与近景照片", "禁停、限时停车或允许停车标志照片", "上下客/装卸货现场说明或视频", "车辆故障、事故或紧急就医证明", "缴费凭证或已驶离现场说明", "书面申诉书" } },
            { "信号灯（闯红灯等）", new[] { "驾驶证", "行驶证", "违法照片或截图", "车辆通过路口的完整视频", "信号灯相位、配时或故障证明", "路口标线与指示标志照片", "跟车、避让或紧急情况说明", "导航/行车记录时间校准说明", "书面申诉书" } },
            { "违反禁止标线", new[] { "驾驶证", "行驶证", "违法照片或截图", "标线磨损或被遮挡的照片", "路口全景及车辆轨迹视频", "现场施工或临时管制证明", "道路改造导致标线变化的说明", "书面申诉书" } },
            { "未按规定让行", new[] { "驾驶证", "行驶证", "违法照片或截图", "路口多角度现场照片", "行车记录仪完整视频", "交通标志标线照片", "对方车辆信息或证人信息", "书面情况说明" } },
            { "其他类型", new[] { "驾驶证", "行驶证", "违法通知单或截图", "现场照片或行车记录仪视频", "书面向交警说明事实与理由", "相关证明、票据或其他佐证材料", "申诉受理回执（提交后）" } }
        };
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly ComboBox types = new ComboBox();
        private readonly CheckedListBox checklist = new CheckedListBox();
        private readonly Label progress = new Label();
        private readonly Label error = new Label();
        private readonly string dataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "违章申诉材料清单", "checks.csv");
        private bool loading;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "违章申诉材料清单"; ClientSize = new Size(820, 640);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(680, 520);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "违章申诉材料清单", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "选择违法类型，按清单准备材料；勾选状态会自动保存在本机。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            var label = new Label { Text = "违章类型", Location = new Point(25, 92), AutoSize = true };
            types.Location = new Point(98, 86); types.Width = 220; types.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (var key in MaterialData.Table.Keys) types.Items.Add(key);
            types.SelectedIndex = 0; Controls.Add(label); Controls.Add(types);
            types.SelectedIndexChanged += (s, e) => SwitchType();
            var selectAll = MakeButton("全选", 650, 84, 95, 34); selectAll.Click += (s, e) => SetAll(true);
            var clear = MakeButton("清空勾选", 755, 84, 120, 34); clear.Click += Clear;

            checklist.Location = new Point(25, 140); checklist.Size = new Size(850, 360); checklist.Font = new Font(uiFont.FontFamily, 10F);
            checklist.CheckOnClick = true; checklist.IntegralHeight = false; checklist.ItemHeight = 32;
            checklist.SelectedIndexChanged += (s, e) => UpdateProgress();
            checklist.ItemCheck += (s, e) => BeginInvoke(new Action(() => { if (!loading) SaveState(); UpdateProgress(); }));
            Controls.Add(checklist);

            progress.Location = new Point(25, 512); progress.AutoSize = true; progress.Font = new Font(uiFont.FontFamily, 10F, FontStyle.Bold); Controls.Add(progress);
            var export = MakeButton("导出 TXT 清单", 25, 550, 150, 36); export.Click += Export;
            var copy = MakeButton("复制未备齐项", 190, 550, 150, 36); copy.Click += CopyMissing;
            var note = new Label { Text = "材料仅供参考，具体以当地交管部门要求为准。", AutoSize = true, Location = new Point(365, 561), ForeColor = Color.FromArgb(90, 95, 105) }; Controls.Add(note);
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(27, 608); Controls.Add(error);
            SwitchType();
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private void SwitchType()
        {
            if (types.SelectedItem == null) return;
            loading = true; checklist.Items.Clear();
            string type = types.SelectedItem.ToString();
            string[] items; if (!MaterialData.Table.TryGetValue(type, out items)) items = new string[0];
            foreach (var item in items) checklist.Items.Add(item, false);
            loading = false;
            LoadCheckedFor(type); UpdateProgress();
        }

        private Dictionary<string, List<int>> ReadAll()
        {
            var map = new Dictionary<string, List<int>>();
            try
            {
                if (!File.Exists(dataPath)) return map;
                foreach (var line in File.ReadAllLines(dataPath, Encoding.UTF8))
                {
                    if (line.Length == 0) continue;
                    int split = line.IndexOf('|'); if (split < 0) continue;
                    string key = line.Substring(0, split); var indexes = new List<int>();
                    foreach (var n in line.Substring(split + 1).Split(',')) { int v; if (int.TryParse(n, out v)) indexes.Add(v); }
                    map[key] = indexes;
                }
            }
            catch (Exception ex) { error.Text = "读取勾选状态失败：" + ex.Message; }
            return map;
        }

        private void LoadCheckedFor(string type)
        {
            var map = ReadAll(); List<int> indexes;
            if (!map.TryGetValue(type, out indexes)) return;
            loading = true;
            foreach (int index in indexes) if (index >= 0 && index < checklist.Items.Count) checklist.SetItemChecked(index, true);
            loading = false;
        }

        private void SaveState()
        {
            if (types.SelectedItem == null) return;
            try
            {
                var map = ReadAll(); var indexes = new List<int>();
                for (int i = 0; i < checklist.Items.Count; i++) if (checklist.GetItemChecked(i)) indexes.Add(i);
                map[types.SelectedItem.ToString()] = indexes;
                Directory.CreateDirectory(Path.GetDirectoryName(dataPath));
                var sb = new StringBuilder();
                foreach (var pair in map) sb.Append(pair.Key).Append('|').Append(string.Join(",", indexesFor(pair.Value))).Append("\r\n");
                File.WriteAllText(dataPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex) { error.Text = "保存勾选状态失败：" + ex.Message; }
        }

        private static IEnumerable<int> indexesFor(List<int> source) { return source; }

        private void UpdateProgress()
        {
            int total = checklist.Items.Count, done = checklist.CheckedItems.Count;
            progress.Text = string.Format("已准备 {0} / {1} 项" + (total > 0 && done == total ? "，材料已全部勾选。" : "。"), done, total);
        }

        private void SetAll(bool check)
        {
            loading = true; for (int i = 0; i < checklist.Items.Count; i++) checklist.SetItemChecked(i, check); loading = false;
            SaveState(); UpdateProgress();
        }

        private void Clear(object sender, EventArgs e)
        {
            if (checklist.CheckedItems.Count == 0) { error.Text = "当前没有已勾选的材料。"; return; }
            if (MessageBox.Show(this, "确定清空当前类型的全部勾选吗？", "清空确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            SetAll(false); error.Text = "";
        }

        private string BuildText(bool missingOnly)
        {
            var sb = new StringBuilder(); sb.AppendLine("违章申诉材料清单").AppendLine("类型：" + types.SelectedItem).AppendLine("导出时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm")).AppendLine();
            for (int i = 0; i < checklist.Items.Count; i++)
            {
                bool done = checklist.GetItemChecked(i); if (missingOnly && done) continue;
                sb.AppendLine((done ? "[已备] " : "[待备] ") + checklist.Items[i]);
            }
            return sb.ToString();
        }

        private void Export(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "违章申诉材料_" + types.SelectedItem + ".txt" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dlg.FileName, BuildText(false), new UTF8Encoding(true)); error.ForeColor = Color.DarkGreen; error.Text = "清单已导出：" + dlg.FileName; }
                catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "导出失败：" + ex.Message; }
            }
        }

        private void CopyMissing(object sender, EventArgs e)
        {
            string text = BuildText(true);
            if (checklist.CheckedItems.Count == checklist.Items.Count) { error.Text = "所有材料均已勾选，没有待备项。"; return; }
            try { Clipboard.SetText(text); error.ForeColor = Color.DarkGreen; error.Text = "已复制未备齐材料。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!loading) SaveState(); uiFont.Dispose(); base.OnFormClosing(e);
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
