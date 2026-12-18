using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HotkeyCheat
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

    public class ShortcutItem
    {
        public string Keys;
        public string Desc;
    }

    public class ShortcutTab
    {
        public ListView Lv;
        public TextBox Search;
        public Label Status;
        public List<ShortcutItem> Data;
        public string Title;
    }

    public class MainForm : Form
    {
        private readonly List<ShortcutTab> _tabs = new List<ShortcutTab>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "快捷键速查";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen;

            var tc = new TabControl();
            tc.Dock = DockStyle.Fill;
            tc.Parent = this;

            AddTab(tc, "Windows 系统", BuildWindows());
            AddTab(tc, "Excel", BuildExcel());
            AddTab(tc, "浏览器", BuildBrowser());
            AddTab(tc, "VSCode", BuildVscode());
        }

        private void AddTab(TabControl tc, string title, List<ShortcutItem> data)
        {
            var page = new TabPage(title);
            page.Padding = new Padding(8);
            tc.TabPages.Add(page);

            var lblSearch = new Label();
            lblSearch.Text = "搜索：";
            lblSearch.SetBounds(4, 10, 46, 24);
            lblSearch.Parent = page;

            var search = new TextBox();
            search.SetBounds(50, 6, 300, 26);
            search.Parent = page;

            var status = new Label();
            status.SetBounds(360, 10, 380, 24);
            status.ForeColor = Color.DimGray;
            status.Parent = page;

            var lv = new ListView();
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.GridLines = true;
            lv.SetBounds(4, 36, 736, 480);
            lv.Parent = page;
            lv.Columns.Add("组合键", 230);
            lv.Columns.Add("作用", 480);
            lv.DoubleClick += (s, e) => CopySelected();

            var tab = new ShortcutTab { Lv = lv, Search = search, Status = status, Data = data, Title = title };
            search.TextChanged += (s, e) => RefreshTab(tab);
            lv.SelectedIndexChanged += (s, e) =>
            {
                if (lv.SelectedItems.Count > 0)
                    status.Text = "选中：" + ((ShortcutItem)lv.SelectedItems[0].Tag).Keys;
            };

            _tabs.Add(tab);
            RefreshTab(tab);
        }

        private void RefreshTab(ShortcutTab tab)
        {
            string kw = tab.Search.Text.Trim().ToLowerInvariant();
            tab.Lv.BeginUpdate();
            tab.Lv.Items.Clear();
            int shown = 0;
            foreach (ShortcutItem it in tab.Data)
            {
                if (kw.Length > 0 &&
                    !it.Keys.ToLowerInvariant().Contains(kw) &&
                    !it.Desc.ToLowerInvariant().Contains(kw))
                    continue;
                var item = new ListViewItem(it.Keys);
                item.SubItems.Add(it.Desc);
                item.Tag = it;
                tab.Lv.Items.Add(item);
                shown++;
            }
            tab.Lv.EndUpdate();
            tab.Status.Text = string.Format("{0}：共 {1} 条，显示 {2} 条（双击复制组合键）", tab.Title, tab.Data.Count, shown);
        }

        private void CopySelected()
        {
            var tc = (TabControl)Controls[0];
            ShortcutTab tab = null;
            foreach (ShortcutTab t in _tabs)
                if (tc.SelectedTab.Controls.Contains(t.Lv)) { tab = t; break; }
            if (tab == null || tab.Lv.SelectedItems.Count == 0)
            {
                MessageBox.Show("请先选中一条快捷键", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ShortcutItem it = (ShortcutItem)tab.Lv.SelectedItems[0].Tag;
            try
            {
                Clipboard.SetText(it.Keys);
                tab.Status.Text = "已复制：" + it.Keys;
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static ShortcutItem S(string keys, string desc)
        {
            return new ShortcutItem { Keys = keys, Desc = desc };
        }

        private static List<ShortcutItem> BuildWindows()
        {
            var l = new List<ShortcutItem>();
            l.Add(S("Win + D", "显示桌面 / 还原窗口"));
            l.Add(S("Win + E", "打开文件资源管理器"));
            l.Add(S("Win + L", "锁定电脑"));
            l.Add(S("Win + R", "打开“运行”对话框"));
            l.Add(S("Win + I", "打开 Windows 设置"));
            l.Add(S("Win + S", "打开搜索"));
            l.Add(S("Win + Tab", "任务视图（多桌面/时间线）"));
            l.Add(S("Win + V", "剪贴板历史"));
            l.Add(S("Win + X", "快捷菜单（设备管理器/电源等）"));
            l.Add(S("Win + A", "打开操作中心"));
            l.Add(S("Win + N", "打开通知中心"));
            l.Add(S("Win + P", "投影/多屏切换"));
            l.Add(S("Win + ← / →", "窗口贴靠左/右半屏"));
            l.Add(S("Win + ↑ / ↓", "最大化 / 还原或最小化窗口"));
            l.Add(S("Alt + Tab", "在打开的窗口间切换"));
            l.Add(S("Alt + F4", "关闭当前窗口（桌面时弹出关机框）"));
            l.Add(S("Ctrl + Alt + Del", "安全选项界面（锁屏/任务管理器）"));
            l.Add(S("Ctrl + Shift + Esc", "直接打开任务管理器"));
            l.Add(S("Ctrl + C / V / X", "复制 / 粘贴 / 剪切"));
            l.Add(S("Ctrl + Z / Y", "撤销 / 恢复"));
            l.Add(S("Ctrl + A", "全选"));
            l.Add(S("F2", "重命名选中项"));
            l.Add(S("F5", "刷新"));
            l.Add(S("Shift + Delete", "永久删除（不进回收站）"));
            l.Add(S("Win + Shift + S", "区域截图（截图工具）"));
            l.Add(S("Win + PrtScn", "全屏截图并保存到“图片”文件夹"));
            return l;
        }

        private static List<ShortcutItem> BuildExcel()
        {
            var l = new List<ShortcutItem>();
            l.Add(S("Ctrl + C / V / X", "复制 / 粘贴 / 剪切单元格"));
            l.Add(S("Ctrl + Z / Y", "撤销 / 恢复"));
            l.Add(S("Ctrl + S", "保存"));
            l.Add(S("Ctrl + F / H", "查找 / 替换"));
            l.Add(S("Ctrl + G", "定位（可定位空值/可见单元格）"));
            l.Add(S("Ctrl + Home / End", "跳到表头 / 数据区末尾"));
            l.Add(S("Ctrl + 方向键", "跳到连续数据的边缘"));
            l.Add(S("Ctrl + Shift + 方向键", "从当前单元格选取到数据边缘"));
            l.Add(S("Ctrl + Shift + L", "开启/关闭筛选"));
            l.Add(S("Ctrl + T", "把区域转为智能表格"));
            l.Add(S("Alt + =", "自动求和"));
            l.Add(S("Ctrl + 1", "打开“设置单元格格式”"));
            l.Add(S("Ctrl + ;", "插入当前日期"));
            l.Add(S("Ctrl + Shift + ;", "插入当前时间"));
            l.Add(S("F2", "编辑当前单元格"));
            l.Add(S("F4", "编辑公式时循环锁定引用 $A$1→A$1→$A1→A1"));
            l.Add(S("Ctrl + Enter", "批量向选区填充当前输入"));
            l.Add(S("Alt + Enter", "单元格内换行"));
            l.Add(S("Ctrl + D / R", "向下填充 / 向右填充"));
            l.Add(S("Ctrl + 空格", "选中整列"));
            l.Add(S("Shift + 空格", "选中整行"));
            l.Add(S("Ctrl + 9", "隐藏行"));
            l.Add(S("Ctrl + Shift + 9", "取消隐藏行"));
            l.Add(S("Ctrl + PageUp/PageDown", "切换工作表"));
            l.Add(S("Shift + F11", "新建工作表"));
            l.Add(S("F12", "另存为"));
            return l;
        }

        private static List<ShortcutItem> BuildBrowser()
        {
            var l = new List<ShortcutItem>();
            l.Add(S("Ctrl + T", "新建标签页"));
            l.Add(S("Ctrl + W", "关闭当前标签页"));
            l.Add(S("Ctrl + Shift + T", "恢复刚关闭的标签页"));
            l.Add(S("Ctrl + Tab", "切换到下一个标签页"));
            l.Add(S("Ctrl + Shift + Tab", "切换到上一个标签页"));
            l.Add(S("Ctrl + 1~9", "跳转到第 N 个标签页"));
            l.Add(S("Ctrl + L 或 Alt + D", "聚焦地址栏"));
            l.Add(S("Ctrl + F", "在页面内查找"));
            l.Add(S("Ctrl + D", "收藏本页"));
            l.Add(S("Ctrl + Shift + B", "显示/隐藏书签栏"));
            l.Add(S("Ctrl + H", "打开历史记录"));
            l.Add(S("Ctrl + J", "打开下载内容"));
            l.Add(S("Ctrl + P", "打印当前页面"));
            l.Add(S("Ctrl + S", "保存网页"));
            l.Add(S("F5 或 Ctrl + R", "刷新页面"));
            l.Add(S("Ctrl + F5", "强制刷新（忽略缓存）"));
            l.Add(S("Ctrl + Shift + N", "打开无痕/隐私窗口"));
            l.Add(S("Ctrl + Shift + Delete", "清除浏览数据"));
            l.Add(S("Alt + ← / →", "后退 / 前进"));
            l.Add(S("Ctrl + 点击链接", "在新标签页打开链接"));
            l.Add(S("Shift + 点击链接", "在新窗口打开链接"));
            l.Add(S("F11", "全屏切换"));
            l.Add(S("Ctrl + 加号/减号/0", "放大 / 缩小 / 重置页面缩放"));
            l.Add(S("Home / End", "跳到页面顶部 / 底部"));
            l.Add(S("Esc", "停止加载 / 关闭弹层"));
            return l;
        }

        private static List<ShortcutItem> BuildVscode()
        {
            var l = new List<ShortcutItem>();
            l.Add(S("Ctrl + P", "快速打开文件"));
            l.Add(S("Ctrl + Shift + P", "命令面板"));
            l.Add(S("Ctrl + B", "开关侧边栏"));
            l.Add(S("Ctrl + `", "开关集成终端"));
            l.Add(S("Ctrl + /", "行注释 / 取消注释"));
            l.Add(S("Shift + Alt + A", "块注释"));
            l.Add(S("Shift + Alt + F", "格式化整个文档"));
            l.Add(S("Ctrl + D", "选中下一个相同单词（多光标）"));
            l.Add(S("Ctrl + Shift + L", "选中所有相同单词"));
            l.Add(S("Alt + ↑ / ↓", "上移 / 下移当前行"));
            l.Add(S("Shift + Alt + ↑ / ↓", "向上 / 向下复制行"));
            l.Add(S("Ctrl + Shift + K", "删除整行"));
            l.Add(S("Ctrl + G", "跳转到指定行"));
            l.Add(S("Ctrl + Shift + O", "跳转到符号"));
            l.Add(S("F12", "跳转到定义"));
            l.Add(S("Alt + F12", "速览定义（Peek）"));
            l.Add(S("Ctrl + Shift + F", "全局搜索"));
            l.Add(S("Ctrl + Shift + E", "聚焦资源管理器"));
            l.Add(S("Ctrl + Shift + G", "源代码管理（Git）"));
            l.Add(S("Ctrl + Shift + X", "扩展商店"));
            l.Add(S("F5 / Shift + F5", "启动调试 / 停止调试"));
            l.Add(S("F9", "切换断点"));
            l.Add(S("Ctrl + Home / End", "跳到文件开头 / 结尾"));
            l.Add(S("Ctrl + W", "关闭当前编辑器"));
            l.Add(S("Ctrl + K 然后 Ctrl + S", "打开键盘快捷方式设置"));
            return l;
        }
    }
}
