using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace RentSharingCalc
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine + (ex == null ? "未知错误" : ex.Message),
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public class MainForm : Form
    {
        private TextBox txtTotalRent, txtPublicArea;
        private DataGridView dgvRooms, dgvResult;
        private Label lblSummary, lblErr;
        private bool _settingCoeff;

        // 朝向 → 默认系数（可手动修改）
        private static readonly Dictionary<string, double> DirCoeff = new Dictionary<string, double>
        {
            { "南", 1.2 }, { "东南", 1.15 }, { "东", 1.1 }, { "西南", 1.05 },
            { "东北", 0.95 }, { "西", 0.95 }, { "北", 0.9 }, { "西北", 0.9 }
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "合租租金分摊";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(760, 620);
            StartPosition = FormStartPosition.CenterScreen;

            var lblRent = new Label();
            lblRent.Text = "总租金(元/月)：";
            lblRent.SetBounds(14, 22, 110, 24);
            lblRent.Parent = this;
            txtTotalRent = new TextBox();
            txtTotalRent.SetBounds(124, 18, 130, 26);
            txtTotalRent.Parent = this;

            var lblPublic = new Label();
            lblPublic.Text = "公共面积(㎡)：";
            lblPublic.SetBounds(280, 22, 96, 24);
            lblPublic.Parent = this;
            txtPublicArea = new TextBox();
            txtPublicArea.SetBounds(376, 18, 90, 26);
            txtPublicArea.Text = "0";
            txtPublicArea.Parent = this;
            var lblPublicTip = new Label();
            lblPublicTip.Text = "如客厅等公摊，公共部分租金全屋均摊";
            lblPublicTip.ForeColor = Color.Gray;
            lblPublicTip.SetBounds(472, 22, 220, 24);
            lblPublicTip.Parent = this;

            var btnAdd = new Button();
            btnAdd.Text = "添加房间";
            btnAdd.SetBounds(14, 52, 90, 30);
            btnAdd.Parent = this;
            btnAdd.Click += OnAddRoom;

            var btnDel = new Button();
            btnDel.Text = "删除选中房间";
            btnDel.SetBounds(112, 52, 110, 30);
            btnDel.Parent = this;
            btnDel.Click += OnDelRoom;

            var btnCalc = new Button();
            btnCalc.Text = "计算分摊";
            btnCalc.BackColor = Color.FromArgb(215, 235, 215);
            btnCalc.SetBounds(646, 50, 100, 32);
            btnCalc.Parent = this;
            btnCalc.Click += OnCalc;

            // 房间表格
            dgvRooms = new DataGridView();
            dgvRooms.AllowUserToAddRows = false;
            dgvRooms.AllowUserToDeleteRows = false;
            dgvRooms.RowHeadersVisible = false;
            dgvRooms.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRooms.BackgroundColor = Color.White;
            dgvRooms.BorderStyle = BorderStyle.FixedSingle;
            dgvRooms.SetBounds(14, 92, 732, 180);
            dgvRooms.Parent = this;
            var colName = new DataGridViewTextBoxColumn();
            colName.HeaderText = "房间名称";
            colName.FillWeight = 30;
            dgvRooms.Columns.Add(colName);
            var colArea = new DataGridViewTextBoxColumn();
            colArea.HeaderText = "面积(㎡)";
            colArea.FillWeight = 20;
            dgvRooms.Columns.Add(colArea);
            var colDir = new DataGridViewComboBoxColumn();
            colDir.HeaderText = "朝向";
            colDir.FillWeight = 20;
            foreach (string k in DirCoeff.Keys) colDir.Items.Add(k);
            dgvRooms.Columns.Add(colDir);
            var colCoef = new DataGridViewTextBoxColumn();
            colCoef.HeaderText = "朝向系数(可改)";
            colCoef.FillWeight = 30;
            dgvRooms.Columns.Add(colCoef);
            dgvRooms.CellValueChanged += OnRoomCellChanged;
            dgvRooms.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgvRooms.IsCurrentCellDirty) dgvRooms.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            // 预置示例行
            AddRoomRow("主卧", "20", "南");
            AddRoomRow("次卧", "14", "北");

            // 结果表格
            dgvResult = new DataGridView();
            dgvResult.ReadOnly = true;
            dgvResult.AllowUserToAddRows = false;
            dgvResult.AllowUserToDeleteRows = false;
            dgvResult.RowHeadersVisible = false;
            dgvResult.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvResult.BackgroundColor = Color.White;
            dgvResult.BorderStyle = BorderStyle.FixedSingle;
            dgvResult.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvResult.SetBounds(14, 288, 732, 190);
            dgvResult.Parent = this;
            AddResCol(dgvResult, "房间");
            AddResCol(dgvResult, "加权面积(面积×系数)");
            AddResCol(dgvResult, "房间部分占比");
            AddResCol(dgvResult, "房间部分租金(元)");
            AddResCol(dgvResult, "公共部分均摊(元)");
            AddResCol(dgvResult, "应分摊租金(元/月)");

            lblSummary = new Label();
            lblSummary.SetBounds(14, 486, 732, 24);
            lblSummary.ForeColor = Color.FromArgb(0, 100, 0);
            lblSummary.Text = "";
            lblSummary.Parent = this;

            lblErr = new Label();
            lblErr.ForeColor = Color.Red;
            lblErr.SetBounds(14, 514, 732, 24);
            lblErr.Parent = this;

            var lblNote = new Label();
            lblNote.SetBounds(14, 544, 732, 64);
            lblNote.ForeColor = Color.DimGray;
            lblNote.Text = "分摊规则：房间部分按「面积×朝向系数」加权比例分摊；公共部分租金按人数均摊。\r\n默认系数：南 1.2 / 东南 1.15 / 东 1.1 / 西南 1.05 / 西 0.95 / 东北 0.95 / 北 0.9 / 西北 0.9，可在表格中直接修改。\r\n结果仅供参考，具体分摊请以室友协商为准。";
            lblNote.Parent = this;
        }

        private static void AddResCol(DataGridView dgv, string header)
        {
            var c = new DataGridViewTextBoxColumn();
            c.HeaderText = header;
            c.ReadOnly = true;
            dgv.Columns.Add(c);
        }

        private void AddRoomRow(string name, string area, string dir)
        {
            int idx = dgvRooms.Rows.Add();
            dgvRooms.Rows[idx].Cells[0].Value = name;
            dgvRooms.Rows[idx].Cells[1].Value = area;
            dgvRooms.Rows[idx].Cells[2].Value = dir;
            double coef;
            if (!DirCoeff.TryGetValue(dir, out coef)) coef = 1.0;
            _settingCoeff = true;
            dgvRooms.Rows[idx].Cells[3].Value = coef.ToString("0.##");
            _settingCoeff = false;
        }

        private void OnAddRoom(object sender, EventArgs e)
        {
            if (dgvRooms.Rows.Count >= 12)
            {
                lblErr.Text = "最多支持 12 个房间";
                return;
            }
            lblErr.Text = "";
            AddRoomRow("房间" + (dgvRooms.Rows.Count + 1), "15", "东");
        }

        private void OnDelRoom(object sender, EventArgs e)
        {
            if (dgvRooms.SelectedRows.Count == 0)
            {
                lblErr.Text = "请先在房间表格中选中要删除的行（点击行左侧可整行选中）";
                return;
            }
            lblErr.Text = "";
            foreach (DataGridViewRow r in dgvRooms.SelectedRows)
            {
                if (!r.IsNewRow) dgvRooms.Rows.Remove(r);
            }
        }

        private void OnRoomCellChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (e.ColumnIndex == 2 && !_settingCoeff) // 朝向变化 → 自动填默认系数（仍可手改）
            {
                string dir = dgvRooms.Rows[e.RowIndex].Cells[2].Value as string;
                double coef;
                if (dir != null && DirCoeff.TryGetValue(dir, out coef))
                {
                    _settingCoeff = true;
                    dgvRooms.Rows[e.RowIndex].Cells[3].Value = coef.ToString("0.##");
                    _settingCoeff = false;
                }
            }
        }

        private static bool TryNum(string s, out double v)
        {
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out v);
        }

        private void OnCalc(object sender, EventArgs e)
        {
            double total, publicArea;
            if (!TryNum(txtTotalRent.Text, out total) || total <= 0)
            {
                lblErr.Text = "总租金必须为大于 0 的数字";
                lblSummary.Text = "";
                dgvResult.Rows.Clear();
                return;
            }
            if (!TryNum(txtPublicArea.Text, out publicArea) || publicArea < 0)
            {
                lblErr.Text = "公共面积必须为不小于 0 的数字（无公摊填 0）";
                lblSummary.Text = "";
                dgvResult.Rows.Clear();
                return;
            }

            var names = new List<string>();
            var areas = new List<double>();
            var coefs = new List<double>();
            for (int i = 0; i < dgvRooms.Rows.Count; i++)
            {
                string name = (dgvRooms.Rows[i].Cells[0].Value as string ?? "").Trim();
                double area, coef;
                string areaStr = dgvRooms.Rows[i].Cells[1].Value as string;
                string coefStr = dgvRooms.Rows[i].Cells[3].Value as string;
                if (name.Length == 0) { ShowErrRow(i, "房间名称不能为空"); return; }
                if (!TryNum(areaStr, out area) || area <= 0) { ShowErrRow(i, "面积必须为大于 0 的数字"); return; }
                if (!TryNum(coefStr, out coef) || coef <= 0) { ShowErrRow(i, "朝向系数必须为大于 0 的数字"); return; }
                names.Add(name);
                areas.Add(area);
                coefs.Add(coef);
            }
            if (names.Count == 0)
            {
                lblErr.Text = "请至少添加一个房间";
                return;
            }
            lblErr.Text = "";

            double roomAreaSum = 0;
            for (int i = 0; i < names.Count; i++) roomAreaSum += areas[i];
            double totalArea = roomAreaSum + publicArea;
            if (totalArea <= 0)
            {
                lblErr.Text = "总面积为 0，无法分摊";
                return;
            }
            double roomRent = total * roomAreaSum / totalArea;    // 房间部分总租金
            double publicRent = total * publicArea / totalArea;   // 公共部分总租金

            double weightedSum = 0;
            var weighted = new double[names.Count];
            for (int i = 0; i < names.Count; i++)
            {
                weighted[i] = areas[i] * coefs[i];
                weightedSum += weighted[i];
            }
            if (weightedSum <= 0)
            {
                lblErr.Text = "加权面积为 0，无法分摊";
                return;
            }

            var rents = new double[names.Count];
            double sumRounded = 0;
            for (int i = 0; i < names.Count; i++)
            {
                rents[i] = Math.Round(roomRent * weighted[i] / weightedSum + publicRent / names.Count, 2, MidpointRounding.AwayFromZero);
                sumRounded += rents[i];
            }
            // 四舍五入的尾差补给最后一个房间，保证合计等于总租金
            double diff = Math.Round(total - sumRounded, 2, MidpointRounding.AwayFromZero);
            if (Math.Abs(diff) >= 0.01) rents[names.Count - 1] = Math.Round(rents[names.Count - 1] + diff, 2, MidpointRounding.AwayFromZero);

            dgvResult.Rows.Clear();
            for (int i = 0; i < names.Count; i++)
            {
                dgvResult.Rows.Add(
                    names[i],
                    weighted[i].ToString("0.##"),
                    (weighted[i] * 100.0 / weightedSum).ToString("0.0") + "%",
                    (roomRent * weighted[i] / weightedSum).ToString("N2"),
                    (publicRent / names.Count).ToString("N2"),
                    rents[i].ToString("N2"));
            }
            var sb = new StringBuilder();
            sb.Append("合计校验：");
            double check = 0;
            for (int i = 0; i < names.Count; i++) check += rents[i];
            sb.Append(string.Join(" + ", Array.ConvertAll(rents, x => x.ToString("N2"))));
            sb.Append(" = ").Append(check.ToString("N2")).Append(" 元，与总租金一致 ✓");
            lblSummary.Text = sb.ToString();
        }

        private void ShowErrRow(int idx, string msg)
        {
            lblErr.Text = "第 " + (idx + 1) + " 行：" + msg;
        }
    }
}
