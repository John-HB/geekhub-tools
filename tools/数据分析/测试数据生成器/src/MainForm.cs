using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

class MainForm : Form
{
    TextBox txtColName, txtChoices;
    ComboBox cboType;
    NumericUpDown numMin, numMax, numDigits, numSeqStart, numSeqStep, numRows;
    DateTimePicker dtpMin, dtpMax;
    ListView lvCols;
    TextBox txtPreview;
    ProgressBar pbar;
    Button btnCancel;
    Label lblStatus;
    List<GenColumn> cols = new List<GenColumn>();

    // 后台生成共享状态
    volatile bool cancelFlag;
    string csvFull;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "测试数据生成器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(960, 660);
        MinimumSize = new Size(860, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
        cboType.SelectedIndex = 0;
        ApplyTypeUI();
    }

    void BuildUI()
    {
        var gCol = new GroupBox { Text = "列配置", Location = new Point(12, 12), Size = new Size(310, 560) };
        Controls.Add(gCol);

        gCol.Controls.Add(new Label { Text = "列名：", Location = new Point(14, 26), AutoSize = true });
        txtColName = new TextBox { Location = new Point(70, 22), Width = 120, Text = "序号" };
        gCol.Controls.Add(txtColName);

        gCol.Controls.Add(new Label { Text = "类型：", Location = new Point(14, 56), AutoSize = true });
        cboType = new ComboBox { Location = new Point(70, 52), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
        cboType.Items.AddRange(new object[] { "随机整数", "随机小数", "递增序号", "随机日期", "随机选择", "随机中文姓名", "随机手机号(仅测试)" });
        cboType.SelectedIndexChanged += (s, e) => ApplyTypeUI();
        gCol.Controls.Add(cboType);

        // 参数区
        gCol.Controls.Add(new Label { Text = "最小值：", Location = new Point(14, 92), AutoSize = true });
        numMin = new NumericUpDown { Location = new Point(90, 88), Width = 90, Minimum = -1000000000, Maximum = 1000000000 };
        gCol.Controls.Add(numMin);
        gCol.Controls.Add(new Label { Text = "最大值：", Location = new Point(14, 124), AutoSize = true });
        numMax = new NumericUpDown { Location = new Point(90, 120), Width = 90, Value = 100, Maximum = 1000000000 };
        gCol.Controls.Add(numMax);

        gCol.Controls.Add(new Label { Text = "小数位数：", Location = new Point(14, 156), AutoSize = true });
        numDigits = new NumericUpDown { Location = new Point(90, 152), Width = 60, Maximum = 6, Value = 2 };
        gCol.Controls.Add(numDigits);

        gCol.Controls.Add(new Label { Text = "起始值：", Location = new Point(14, 188), AutoSize = true });
        numSeqStart = new NumericUpDown { Location = new Point(90, 184), Width = 90, Minimum = -1000000000, Maximum = 1000000000, DecimalPlaces = 3 };
        gCol.Controls.Add(numSeqStart);
        gCol.Controls.Add(new Label { Text = "步长：", Location = new Point(14, 220), AutoSize = true });
        numSeqStep = new NumericUpDown { Location = new Point(90, 216), Width = 90, Minimum = -1000000000, Maximum = 1000000000, DecimalPlaces = 3, Value = 1 };
        gCol.Controls.Add(numSeqStep);

        gCol.Controls.Add(new Label { Text = "日期起：", Location = new Point(14, 252), AutoSize = true });
        dtpMin = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(90, 248), Width = 110, Value = DateTime.Today.AddYears(-1) };
        gCol.Controls.Add(dtpMin);
        gCol.Controls.Add(new Label { Text = "日期止：", Location = new Point(14, 284), AutoSize = true });
        dtpMax = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(90, 280), Width = 110, Value = DateTime.Today };
        gCol.Controls.Add(dtpMax);

        gCol.Controls.Add(new Label { Text = "候选值(逗号分隔)：", Location = new Point(14, 316), AutoSize = true });
        txtChoices = new TextBox { Location = new Point(14, 336), Width = 276 };
        gCol.Controls.Add(txtChoices);

        var btnAdd = new Button { Text = "添加列", Location = new Point(14, 380), Width = 100 };
        btnAdd.Click += (s, e) => AddCol();
        gCol.Controls.Add(btnAdd);
        var btnRemove = new Button { Text = "移除选中", Location = new Point(122, 380), Width = 100 };
        btnRemove.Click += (s, e) =>
        {
            if (lvCols.SelectedItems.Count > 0)
            {
                cols.RemoveAt(lvCols.SelectedItems[0].Index);
                lvCols.Items.RemoveAt(lvCols.SelectedItems[0].Index);
            }
        };
        gCol.Controls.Add(btnRemove);
        var btnClear = new Button { Text = "清空列", Location = new Point(230, 380), Width = 60 };
        btnClear.Click += (s, e) => { cols.Clear(); lvCols.Items.Clear(); };
        gCol.Controls.Add(btnClear);

        lvCols = new ListView { Location = new Point(14, 416), Size = new Size(282, 134), View = View.Details, FullRowSelect = true, GridLines = true };
        lvCols.Columns.Add("列名", 90);
        lvCols.Columns.Add("类型", 96);
        lvCols.Columns.Add("参数", 92);
        gCol.Controls.Add(lvCols);

        // 右侧
        var gGen = new GroupBox { Text = "生成", Location = new Point(330, 12), Size = new Size(610, 628) };
        Controls.Add(gGen);

        gGen.Controls.Add(new Label { Text = "行数（1-100000）：", Location = new Point(14, 30), AutoSize = true });
        numRows = new NumericUpDown { Location = new Point(130, 26), Width = 100, Minimum = 1, Maximum = 100000, Value = 100 };
        gGen.Controls.Add(numRows);

        var btnGen = new Button { Text = "生成数据", Location = new Point(250, 24), Width = 100 };
        btnGen.Click += (s, e) => Generate();
        gGen.Controls.Add(btnGen);

        btnCancel = new Button { Text = "取消", Location = new Point(360, 24), Width = 70, Enabled = false };
        btnCancel.Click += (s, e) => cancelFlag = true;
        gGen.Controls.Add(btnCancel);

        var btnExport = new Button { Text = "导出 CSV", Location = new Point(460, 24), Width = 100 };
        btnExport.Click += (s, e) => ExportCsv();
        gGen.Controls.Add(btnExport);

        gGen.Controls.Add(new Label { Text = "预览（前 200 行）：", Location = new Point(14, 62), AutoSize = true });
        txtPreview = new TextBox { Location = new Point(14, 84), Size = new Size(582, 460), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        gGen.Controls.Add(txtPreview);

        pbar = new ProgressBar { Location = new Point(14, 554), Size = new Size(582, 18) };
        gGen.Controls.Add(pbar);
        lblStatus = new Label { Location = new Point(14, 580), Size = new Size(582, 40), AutoSize = false };
        gGen.Controls.Add(lblStatus);
    }

    void ApplyTypeUI()
    {
        if (cboType.SelectedIndex < 0) return;
        ColType t = (ColType)cboType.SelectedIndex;
        bool isInt = t == ColType.Int;
        bool isDbl = t == ColType.Double;
        bool isSeq = t == ColType.Sequence;
        bool isDate = t == ColType.Date;
        bool isChoice = t == ColType.Choice;

        numMin.Visible = numMax.Visible = isInt || isDbl;
        numDigits.Visible = isDbl;
        numSeqStart.Visible = numSeqStep.Visible = isSeq;
        dtpMin.Visible = dtpMax.Visible = isDate;
        txtChoices.Visible = isChoice;
        // 标签跟随控件显隐：直接按类型重绘文本即可，保持简单
        if (txtColName.Text == "序号" || txtColName.Text.Length == 0)
            txtColName.Text = new[] { "数值", "数值", "序号", "日期", "选项", "姓名", "手机号" }[(int)t];
    }

    void AddCol()
    {
        try
        {
            ColType t = (ColType)cboType.SelectedIndex;
            var c = new GenColumn { Type = t, Name = txtColName.Text.Trim() };
            if (c.Name.Length == 0) c.Name = c.TypeText();
            c.Min = (int)numMin.Value; c.Max = (int)numMax.Value;
            if (c.Max < c.Min) { int tmp = c.Max; c.Max = c.Min; c.Min = tmp; }
            c.DMin = (double)numMin.Value; c.DMax = (double)numMax.Value;
            c.Digits = (int)numDigits.Value;
            c.SeqStart = (double)numSeqStart.Value; c.SeqStep = (double)numSeqStep.Value;
            c.DateMin = dtpMin.Value.Date; c.DateMax = dtpMax.Value.Date;
            if (c.DateMax < c.DateMin) c.DateMax = c.DateMin;
            if (t == ColType.Choice)
            {
                var list = new List<string>();
                foreach (var p in txtChoices.Text.Split(new[] { ',', '，', '/', '、' }, StringSplitOptions.RemoveEmptyEntries))
                    list.Add(p.Trim());
                if (list.Count == 0) { MessageBox.Show("随机选择类型需要填候选值。", "提示"); return; }
                c.Choices = list.ToArray();
            }
            cols.Add(c);
            var it = new ListViewItem(c.Name);
            it.SubItems.Add(c.TypeText());
            it.SubItems.Add(c.ParamText());
            lvCols.Items.Add(it);
            txtColName.Text = "";
        }
        catch (Exception ex) { MessageBox.Show("添加列失败：" + ex.Message, "错误"); }
    }

    void Generate()
    {
        if (cols.Count == 0) { MessageBox.Show("请先在左侧添加至少一列。", "提示"); return; }
        int n = (int)numRows.Value;
        try
        {
            // 列定义快照，避免后台任务读 UI
            var snapshot = cols.ToArray();
            cancelFlag = false;
            SetBusy(true);
            pbar.Value = 0;

            Action<List<string[]>, string> done = (rowsPreview, status) =>
            {
                var sb = new StringBuilder();
                var header = new string[snapshot.Length];
                for (int i = 0; i < snapshot.Length; i++) header[i] = snapshot[i].Name;
                sb.AppendLine(Util.Row(header));
                for (int i = 0; i < rowsPreview.Count && i < 200; i++)
                    sb.AppendLine(Util.Row(rowsPreview[i]));
                txtPreview.Text = sb.ToString();
                lblStatus.Text = status;
                SetBusy(false);
            };

            if (n <= 10000)
            {
                // 小数据量同步生成，不卡顿
                var rnd = new Random();
                var all = new List<string[]>(n);
                for (int r = 0; r < n; r++)
                {
                    var row = new string[snapshot.Length];
                    for (int c = 0; c < snapshot.Length; c++) row[c] = snapshot[c].Sample(rnd, r);
                    all.Add(row);
                }
                csvFull = BuildCsv(snapshot, all);
                done(all, "生成完成：" + n + " 行 × " + snapshot.Length + " 列。点「导出 CSV」保存全部数据。");
            }
            else
            {
                // 大数据量后台生成 + 进度 + 可取消
                var all = new List<string[]>(n);
                int progressRows = 0;
                Task.Run(() =>
                {
                    try
                    {
                        var rnd = new Random();
                        for (int r = 0; r < n; r++)
                        {
                            if (cancelFlag) break;
                            var row = new string[snapshot.Length];
                            for (int c = 0; c < snapshot.Length; c++) row[c] = snapshot[c].Sample(rnd, r);
                            all.Add(row);
                            progressRows++;
                            if (progressRows % 5000 == 0)
                                TryInvoke(() => { pbar.Value = Math.Min(100, progressRows * 100 / n); lblStatus.Text = "已生成 " + progressRows + " / " + n + " 行…"; });
                        }
                        csvFull = BuildCsv(snapshot, all);
                        TryInvoke(() => done(all, cancelFlag
                            ? "已取消，实际生成 " + all.Count + " 行。"
                            : "生成完成：" + all.Count + " 行 × " + snapshot.Length + " 列。"));
                    }
                    catch (Exception ex)
                    {
                        TryInvoke(() => { SetBusy(false); MessageBox.Show("生成失败：" + ex.Message, "错误"); });
                    }
                });
            }
        }
        catch (Exception ex)
        {
            SetBusy(false);
            MessageBox.Show("生成失败：" + ex.Message, "错误");
        }
    }

    string BuildCsv(GenColumn[] snapshot, List<string[]> all)
    {
        var sb = new StringBuilder();
        var header = new string[snapshot.Length];
        for (int i = 0; i < snapshot.Length; i++) header[i] = snapshot[i].Name;
        sb.AppendLine(Util.Row(header));
        foreach (var row in all) sb.AppendLine(Util.Row(row));
        return sb.ToString();
    }

    void TryInvoke(Action a)
    {
        try
        {
            if (IsHandleCreated && !IsDisposed) Invoke(a);
        }
        catch (ObjectDisposedException) { }
    }

    void SetBusy(bool busy)
    {
        btnCancel.Enabled = busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }

    void ExportCsv()
    {
        if (string.IsNullOrEmpty(csvFull)) { MessageBox.Show("请先生成数据。", "提示"); return; }
        using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "测试数据_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                Util.WriteText(dlg.FileName, csvFull);
                MessageBox.Show("已导出：" + dlg.FileName, "完成");
            }
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
        }
    }
}
