using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ExcelFormulaCheat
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

    public class FormulaItem
    {
        public string Cat;
        public string Name;
        public string Syntax;
        public string Desc;
        public string Example;
    }

    public class MainForm : Form
    {
        private readonly List<FormulaItem> _data = new List<FormulaItem>();
        private ComboBox cmbCat;
        private TextBox txtSearch;
        private ListBox lb;
        private Label lblName, lblDesc;
        private TextBox txtSyntax, txtExample;
        private Label lblStatus;

        private static readonly string[] Cats = { "数学与统计", "逻辑判断", "查找引用", "文本处理", "日期时间", "财务金融" };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "Excel公式速查";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterScreen;

            BuildData();

            var lblCat = new Label();
            lblCat.Text = "分类：";
            lblCat.SetBounds(14, 20, 46, 24);
            lblCat.Parent = this;
            cmbCat = new ComboBox();
            cmbCat.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCat.SetBounds(60, 16, 150, 26);
            cmbCat.Parent = this;
            cmbCat.Items.Add("全部分类");
            foreach (string c in Cats) cmbCat.Items.Add(c);
            cmbCat.SelectedIndex = 0;
            cmbCat.SelectedIndexChanged += (s, e) => RefreshList();

            var lblSearch = new Label();
            lblSearch.Text = "搜索：";
            lblSearch.SetBounds(230, 20, 46, 24);
            lblSearch.Parent = this;
            txtSearch = new TextBox();
            txtSearch.SetBounds(276, 16, 260, 26);
            txtSearch.Parent = this;
            txtSearch.TextChanged += (s, e) => RefreshList();

            lblStatus = new Label();
            lblStatus.SetBounds(560, 20, 300, 24);
            lblStatus.ForeColor = Color.DimGray;
            lblStatus.Parent = this;

            // 左侧列表
            lb = new ListBox();
            lb.SetBounds(14, 50, 250, 520);
            lb.Parent = this;
            lb.SelectedIndexChanged += OnSelect;
            lb.DoubleClick += (s, e) => CopyExample();

            // 右侧详情
            var lblNameTitle = new Label();
            lblNameTitle.Text = "公式：";
            lblNameTitle.SetBounds(278, 56, 50, 24);
            lblNameTitle.Parent = this;
            lblName = new Label();
            lblName.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            lblName.ForeColor = Color.FromArgb(0, 70, 130);
            lblName.SetBounds(328, 50, 300, 30);
            lblName.Parent = this;

            var lblSyntaxTitle = new Label();
            lblSyntaxTitle.Text = "语法：";
            lblSyntaxTitle.SetBounds(278, 92, 50, 24);
            lblSyntaxTitle.Parent = this;
            txtSyntax = new TextBox();
            txtSyntax.ReadOnly = true;
            txtSyntax.Font = new Font("Consolas", 9.5F);
            txtSyntax.BackColor = Color.FromArgb(245, 245, 245);
            txtSyntax.SetBounds(328, 86, 530, 28);
            txtSyntax.Parent = this;

            var lblDescTitle = new Label();
            lblDescTitle.Text = "说明：";
            lblDescTitle.SetBounds(278, 130, 50, 24);
            lblDescTitle.Parent = this;
            lblDesc = new Label();
            lblDesc.SetBounds(278, 154, 580, 60);
            lblDesc.ForeColor = Color.FromArgb(40, 40, 40);
            lblDesc.Parent = this;

            var lblExTitle = new Label();
            lblExTitle.Text = "示例（双击左侧列表可复制）：";
            lblExTitle.SetBounds(278, 216, 300, 24);
            lblExTitle.Parent = this;
            txtExample = new TextBox();
            txtExample.Multiline = true;
            txtExample.ReadOnly = true;
            txtExample.ScrollBars = ScrollBars.Both;
            txtExample.WordWrap = false;
            txtExample.Font = new Font("Consolas", 10F);
            txtExample.SetBounds(278, 240, 580, 280);
            txtExample.Parent = this;

            var btnCopy = new Button();
            btnCopy.Text = "复制示例";
            btnCopy.SetBounds(758, 528, 100, 32);
            btnCopy.Parent = this;
            btnCopy.Click += (s, e) => CopyExample();

            Load += (s, e) => RefreshList();
        }

        private void Add(string cat, string name, string syntax, string desc, string example)
        {
            _data.Add(new FormulaItem { Cat = cat, Name = name, Syntax = syntax, Desc = desc, Example = example });
        }

        private void BuildData()
        {
            // ---------- 数学与统计 ----------
            Add("数学与统计", "SUM", "SUM(number1,[number2],...)", "求和，最常用的函数。", "=SUM(A2:A10)");
            Add("数学与统计", "SUMIF", "SUMIF(range,criteria,[sum_range])", "单条件求和：对满足条件的对应单元格求和。", "=SUMIF(A:A,\"华东\",B:B)");
            Add("数学与统计", "SUMIFS", "SUMIFS(sum_range,criteria_range1,criteria1,...)", "多条件求和：注意求和区域在第一个参数。", "=SUMIFS(C:C,A:A,\"华东\",B:B,\">100\")");
            Add("数学与统计", "SUMPRODUCT", "SUMPRODUCT(array1,[array2],...)", "对应元素相乘再求和，常用于加权平均、多条件计数。", "=SUMPRODUCT(A2:A10,B2:B10)");
            Add("数学与统计", "AVERAGE", "AVERAGE(number1,...)", "算术平均值（忽略文本与空单元格）。", "=AVERAGE(B2:B10)");
            Add("数学与统计", "AVERAGEIF", "AVERAGEIF(range,criteria,[average_range])", "单条件求平均。", "=AVERAGEIF(A:A,\"华东\",B:B)");
            Add("数学与统计", "COUNT", "COUNT(value1,...)", "统计数字单元格个数。", "=COUNT(B2:B10)");
            Add("数学与统计", "COUNTA", "COUNTA(value1,...)", "统计非空单元格个数。", "=COUNTA(A2:A10)");
            Add("数学与统计", "COUNTIF", "COUNTIF(range,criteria)", "单条件计数，支持通配符与比较符。", "=COUNTIF(B:B,\">60\")");
            Add("数学与统计", "COUNTIFS", "COUNTIFS(range1,criteria1,...)", "多条件计数。", "=COUNTIFS(A:A,\"华东\",B:B,\">100\")");
            Add("数学与统计", "MAX / MIN", "MAX(number1,...) / MIN(number1,...)", "最大值 / 最小值。", "=MAX(B2:B10)");
            Add("数学与统计", "LARGE / SMALL", "LARGE(array,k) / SMALL(array,k)", "第 k 大 / 第 k 小的值。", "=LARGE(B2:B10,2)");
            Add("数学与统计", "MEDIAN", "MEDIAN(number1,...)", "中位数。", "=MEDIAN(B2:B10)");
            Add("数学与统计", "ROUND", "ROUND(number,num_digits)", "四舍五入（正数位为小数位，负数为整数位）。", "=ROUND(B2,2)");
            Add("数学与统计", "ROUNDUP", "ROUNDUP(number,num_digits)", "远离零向上舍入。", "=ROUNDUP(B2,0)");
            Add("数学与统计", "INT", "INT(number)", "向下取整。", "=INT(9.8) → 9");
            Add("数学与统计", "MOD", "MOD(number,divisor)", "取余，常用于判断奇偶、隔行取值。", "=MOD(A2,2)");
            Add("数学与统计", "RANDBETWEEN", "RANDBETWEEN(bottom,top)", "返回区间内的随机整数（每次重算会变）。", "=RANDBETWEEN(1,100)");

            // ---------- 逻辑判断 ----------
            Add("逻辑判断", "IF", "IF(logical_test,value_if_true,value_if_false)", "条件判断，返回两个值之一。", "=IF(B2>=60,\"及格\",\"不及格\")");
            Add("逻辑判断", "IF嵌套（多级）", "IF(条件1,值1,IF(条件2,值2,值3))", "多级判断，注意从高到低排列条件。", "=IF(B2>=90,\"优\",IF(B2>=80,\"良\",IF(B2>=60,\"及格\",\"不及格\")))");
            Add("逻辑判断", "AND", "AND(logical1,...)", "所有条件都为 TRUE 才返回 TRUE。", "=IF(AND(B2>=60,C2>=60),\"双科及格\",\"有不及格\")");
            Add("逻辑判断", "OR", "OR(logical1,...)", "任一条件为 TRUE 即返回 TRUE。", "=IF(OR(B2>90,C2>90),\"优秀\",\"一般\")");
            Add("逻辑判断", "NOT", "NOT(logical)", "逻辑取反。", "=NOT(B2>60)");
            Add("逻辑判断", "IFERROR", "IFERROR(value,value_if_error)", "捕获公式错误（#N/A 等）返回替代值。", "=IFERROR(VLOOKUP(A2,D:E,2,0),\"未找到\")");
            Add("逻辑判断", "IFS", "IFS(test1,value1,...)", "多条件分支（Office 2016+），替代多层 IF 嵌套。", "=IFS(B2>=90,\"优\",B2>=60,\"及格\",TRUE,\"不及格\")");
            Add("逻辑判断", "SWITCH", "SWITCH(expr,val1,result1,...,[default])", "把表达式与一组值逐一匹配（Office 2016+）。", "=SWITCH(A2,\"A\",\"优\",\"B\",\"良\",\"其他\")");

            // ---------- 查找引用 ----------
            Add("查找引用", "VLOOKUP", "VLOOKUP(lookup_value,table_array,col_index_num,[range_lookup])", "按列向右查找；第 4 参 FALSE 为精确匹配，TRUE 为近似（需升序）。", "=VLOOKUP(A2,$D$2:$F$100,3,FALSE)");
            Add("查找引用", "HLOOKUP", "HLOOKUP(lookup_value,table_array,row_index_num,[range_lookup])", "按行向下查找。", "=HLOOKUP(\"三月\",B1:M5,3,FALSE)");
            Add("查找引用", "XLOOKUP", "XLOOKUP(lookup_value,lookup_array,return_array,[if_not_found])", "新一代查找（Office 365/2021+）：任意方向、自带未找到默认值。", "=XLOOKUP(A2,D:D,F:F,\"未找到\")");
            Add("查找引用", "XMATCH", "XMATCH(lookup_value,lookup_array)", "返回目标位置序号（Office 365/2021+）。", "=XMATCH(A2,D:D)");
            Add("查找引用", "INDEX", "INDEX(array,row_num,[column_num])", "按行号/列号取区域中的值。", "=INDEX(B2:B10,3)");
            Add("查找引用", "MATCH", "MATCH(lookup_value,lookup_array,[match_type])", "返回查找值的位置；第 3 参 0 为精确匹配。", "=MATCH(\"华东\",A2:A100,0)");
            Add("查找引用", "INDEX+MATCH 组合", "INDEX(返回列,MATCH(查找值,查找列,0))", "经典组合：可左可右双向查找，比 VLOOKUP 更灵活。", "=INDEX(C:C,MATCH(A2,B:B,0))");
            Add("查找引用", "LOOKUP", "LOOKUP(lookup_value,lookup_vector,result_vector)", "向量查找（需升序），常用于区间匹配评级。", "=LOOKUP(B2,{0,60,80},{\"不及格\",\"及格\",\"优秀\"})");
            Add("查找引用", "OFFSET", "OFFSET(reference,rows,cols,[height],[width])", "以某单元格为基准偏移出动态区域。", "=SUM(OFFSET(B1,1,0,10,1))");
            Add("查找引用", "INDIRECT", "INDIRECT(ref_text)", "把文本字符串转换为引用。", "=INDIRECT(\"B\"&A2)");
            Add("查找引用", "ROW / COLUMN", "ROW([ref]) / COLUMN([ref])", "返回引用的行号 / 列号，常用于生成序号。", "=ROW(A5)");
            Add("查找引用", "TRANSPOSE", "TRANSPOSE(array)", "行列转置（旧版本需 Ctrl+Shift+Enter）。", "=TRANSPOSE(A1:C3)");

            // ---------- 文本处理 ----------
            Add("文本处理", "LEFT", "LEFT(text,[num_chars])", "从左侧取指定个数字符。", "=LEFT(A2,3)");
            Add("文本处理", "RIGHT", "RIGHT(text,[num_chars])", "从右侧取指定个数字符。", "=RIGHT(A2,4)");
            Add("文本处理", "MID", "MID(text,start_num,num_chars)", "从中间指定位置开始截取。", "=MID(A2,4,2)");
            Add("文本处理", "LEN", "LEN(text)", "返回字符个数（中文算 1 个）。", "=LEN(A2)");
            Add("文本处理", "LENB", "LENB(text)", "返回字节个数（中文算 2 个），可统计汉字数：LENB-LEN。", "=LENB(A2)-LEN(A2)");
            Add("文本处理", "CONCAT", "CONCAT(text1,...)", "连接文本（新函数，支持区域）。", "=CONCAT(A2,\"-\",B2)");
            Add("文本处理", "TEXTJOIN", "TEXTJOIN(delimiter,ignore_empty,text1,...)", "带分隔符连接，可忽略空单元格（2016+）。", "=TEXTJOIN(\",\",TRUE,A2:A10)");
            Add("文本处理", "TEXT", "TEXT(value,format_text)", "按格式把数值转为文本：千分位、百分比、日期等。", "=TEXT(A2,\"0.0%\") 或 =TEXT(B2,\"yyyy-mm-dd\")");
            Add("文本处理", "FIND", "FIND(find_text,within_text,[start_num])", "区分大小写查找位置（不支持通配符），常与 MID 配合截取。", "=FIND(\"-\",A2)");
            Add("文本处理", "SEARCH", "SEARCH(find_text,within_text,[start_num])", "不区分大小写查找位置，支持通配符 ? *。", "=SEARCH(\"华\",A2)");
            Add("文本处理", "SUBSTITUTE", "SUBSTITUTE(text,old_text,new_text,[instance_num])", "替换文本内容，常用于删除空格/换行。", "=SUBSTITUTE(A2,\" \",\"\")");
            Add("文本处理", "REPLACE", "REPLACE(old_text,start_num,num_chars,new_text)", "按位置替换字符。", "=REPLACE(A2,1,3,\"***\")");
            Add("文本处理", "TRIM", "TRIM(text)", "去除首尾空格并把中间连续空格压成一个。", "=TRIM(A2)");
            Add("文本处理", "UPPER / LOWER / PROPER", "UPPER(text) / LOWER(text) / PROPER(text)", "转大写 / 小写 / 首字母大写。", "=UPPER(A2)");
            Add("文本处理", "VALUE", "VALUE(text)", "把文本型数字转为数值。", "=VALUE(\"123\")");
            Add("文本处理", "EXACT", "EXACT(text1,text2)", "严格比较两个文本是否完全相同（区分大小写）。", "=EXACT(A2,B2)");
            Add("文本处理", "REPT", "REPT(text,number_times)", "重复文本，常用 ★ 做评分条。", "=REPT(\"★\",B2)");

            // ---------- 日期时间 ----------
            Add("日期时间", "TODAY", "TODAY()", "返回当前日期（会随系统时间刷新）。", "=TODAY()");
            Add("日期时间", "NOW", "NOW()", "返回当前日期和时间。", "=NOW()");
            Add("日期时间", "YEAR / MONTH / DAY", "YEAR(serial_number) 等", "从日期中提取年 / 月 / 日。", "=YEAR(A2)");
            Add("日期时间", "DATE", "DATE(year,month,day)", "用年月日构造日期，可配合加减使用。", "=DATE(2024,1,15)");
            Add("日期时间", "DATEDIF", "DATEDIF(start_date,end_date,unit)", "计算间隔：\"Y\"整年、\"M\"整月、\"D\"天数（隐藏函数）。", "=DATEDIF(A2,TODAY(),\"Y\")");
            Add("日期时间", "EDATE", "EDATE(start_date,months)", "推算 N 个月之前/之后的同一天。", "=EDATE(A2,3)");
            Add("日期时间", "EOMONTH", "EOMONTH(start_date,months)", "返回某月最后一天（0=本月，1=下月）。", "=EOMONTH(TODAY(),0)");
            Add("日期时间", "WEEKDAY", "WEEKDAY(serial_number,[return_type])", "返回星期几；第 2 参 2 表示周一=1~周日=7。", "=WEEKDAY(A2,2)");
            Add("日期时间", "WEEKNUM", "WEEKNUM(serial_number,[return_type])", "返回一年中的第几周。", "=WEEKNUM(A2)");
            Add("日期时间", "NETWORKDAYS", "NETWORKDAYS(start,end,[holidays])", "计算两个日期间的工作日天数。", "=NETWORKDAYS(A2,B2)");

            // ---------- 财务金融 ----------
            Add("财务金融", "PMT", "PMT(rate,nper,pv,[fv],[type])", "等额本息还款额；贷款时 rate 用月利率（年利率/12），nper 用月数。", "=PMT(4.9%/12,240,500000)");
            Add("财务金融", "FV", "FV(rate,nper,pmt,[pv],[type])", "终值：定投/存款到期总额，pmt 取负值。", "=FV(5%/12,120,-1000,0)");
            Add("财务金融", "PV", "PV(rate,nper,pmt,[fv],[type])", "现值：未来现金流折算到今天。", "=PV(5%/12,120,-1000)");
            Add("财务金融", "RATE", "RATE(nper,pmt,pv,[fv],[type],[guess])", "反推利率（返回每期利率，年利率需乘期数）。", "=RATE(24,-2000,40000)*12");
            Add("财务金融", "NPER", "NPER(rate,pmt,pv,[fv],[type])", "反推还清需要的期数。", "=NPER(4.9%/12,-3000,500000)");
            Add("财务金融", "NPV", "NPV(rate,value1,...)", "净现值：按贴现率折算一系列未来现金流。", "=NPV(8%,B2:B6)+B1");
            Add("财务金融", "IRR", "IRR(values,[guess])", "内部收益率（每期间隔需相同）。", "=IRR(B1:B6)");
            Add("财务金融", "SLN", "SLN(cost,salvage,life)", "直线法折旧：每期折旧额。", "=SLN(100000,5000,10)");
        }

        private List<FormulaItem> Filtered()
        {
            string kw = txtSearch.Text.Trim().ToLowerInvariant();
            string cat = cmbCat.SelectedIndex > 0 ? cmbCat.SelectedItem.ToString() : null;
            var result = new List<FormulaItem>();
            foreach (FormulaItem f in _data)
            {
                if (cat != null && f.Cat != cat) continue;
                if (kw.Length > 0)
                {
                    bool hit = f.Name.ToLowerInvariant().Contains(kw)
                            || f.Desc.ToLowerInvariant().Contains(kw)
                            || f.Syntax.ToLowerInvariant().Contains(kw)
                            || f.Example.ToLowerInvariant().Contains(kw);
                    if (!hit) continue;
                }
                result.Add(f);
            }
            return result;
        }

        private void RefreshList()
        {
            int oldIndex = lb.SelectedIndex;
            List<FormulaItem> list = Filtered();
            lb.BeginUpdate();
            lb.Items.Clear();
            foreach (FormulaItem f in list) lb.Items.Add(f);
            lb.EndUpdate();
            if (lb.Items.Count > 0)
                lb.SelectedIndex = oldIndex >= 0 && oldIndex < lb.Items.Count ? oldIndex : 0;
            lblStatus.Text = "内置 " + _data.Count + " 条公式，当前显示 " + list.Count + " 条";
        }

        private void OnSelect(object sender, EventArgs e)
        {
            FormulaItem f = lb.SelectedItem as FormulaItem;
            if (f == null) return;
            lblName.Text = f.Name + "（" + f.Cat + "）";
            txtSyntax.Text = f.Syntax;
            lblDesc.Text = f.Desc;
            txtExample.Text = f.Example;
        }

        private void CopyExample()
        {
            FormulaItem f = lb.SelectedItem as FormulaItem;
            if (f == null)
            {
                MessageBox.Show("请先在左侧列表选中一条公式", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Clipboard.SetText(f.Example);
                lblStatus.Text = "已复制示例：" + f.Example;
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
