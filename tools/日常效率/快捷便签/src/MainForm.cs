using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace QuickNotes
{
    public class MainForm : Form
    {
        private readonly ListView _lv = new ListView();
        private readonly Button _btnNew = new Button();
        private readonly Button _btnOpen = new Button();
        private readonly Button _btnDelete = new Button();
        private readonly Label _lblCount = new Label();
        // 已打开的便签窗口：路径 -> 窗口
        private readonly Dictionary<string, NoteWindow> _windows =
            new Dictionary<string, NoteWindow>(StringComparer.OrdinalIgnoreCase);
        private readonly string _dataDir;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            _dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "QuickNotes");
            try { Directory.CreateDirectory(_dataDir); } catch { }

            SetupUi();
        }

        private void SetupUi()
        {
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "快捷便签";
            ClientSize = new Size(424, 356);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            _lv.Location = new Point(12, 12);
            _lv.Size = new Size(400, 290);
            _lv.View = View.Details;
            _lv.FullRowSelect = true;
            _lv.MultiSelect = false;
            _lv.HideSelection = false;
            _lv.Columns.Add("标题", 232);
            _lv.Columns.Add("更新时间", 152);
            _lv.DoubleClick += (s, e) => OpenSelected();

            _btnNew.Location = new Point(12, 312);
            _btnNew.Size = new Size(92, 30);
            _btnNew.Text = "新建便签";
            _btnNew.Click += (s, e) => CreateNote();

            _btnOpen.Location = new Point(112, 312);
            _btnOpen.Size = new Size(72, 30);
            _btnOpen.Text = "打开";
            _btnOpen.Click += (s, e) => OpenSelected();

            _btnDelete.Location = new Point(192, 312);
            _btnDelete.Size = new Size(72, 30);
            _btnDelete.Text = "删除";
            _btnDelete.Click += (s, e) => DeleteSelected();

            _lblCount.Location = new Point(280, 320);
            _lblCount.Size = new Size(132, 18);
            _lblCount.TextAlign = ContentAlignment.MiddleRight;
            _lblCount.ForeColor = Color.DimGray;

            Controls.AddRange(new Control[] { _lv, _btnNew, _btnOpen, _btnDelete, _lblCount });
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RefreshList();
            RestoreAllNotes(); // 启动时恢复所有便签并显示
        }

        // ----- 便签管理 -----
        private void RestoreAllNotes()
        {
            try
            {
                int i = 0;
                foreach (string path in ListNoteFiles())
                {
                    OpenNote(path, CascadePoint(i++));
                }
            }
            catch { } // 扫描失败不阻塞主界面
        }

        private static Point CascadePoint(int index)
        {
            int step = index % 10;
            return new Point(160 + step * 28, 120 + step * 28);
        }

        private List<string> ListNoteFiles()
        {
            var result = new List<string>();
            try
            {
                result.AddRange(Directory.GetFiles(_dataDir, "note_*.txt"));
                result.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch { }
            return result;
        }

        private void RefreshList()
        {
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (string path in ListNoteFiles())
            {
                NoteData d = NoteWindow.ParseFile(path);
                var item = new ListViewItem(string.IsNullOrEmpty(d.Title) ? "便签" : d.Title) { Tag = path };
                item.SubItems.Add(d.UpdateTime.ToString("yyyy-MM-dd HH:mm"));
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();
            _lblCount.Text = "共 " + _lv.Items.Count + " 张便签";
        }

        private void CreateNote()
        {
            string id = DateTime.Now.ToString("yyyyMMddHHmmssfff");
            string path = Path.Combine(_dataDir, "note_" + id + ".txt");
            var data = new NoteData { Title = "便签" + (_lv.Items.Count + 1) };
            var win = new NoteWindow(path, data, CascadePoint(_lv.Items.Count));
            WireNoteEvents(win);
            win.Save();
            win.Show();
            win.BringToFront();
            RefreshList();
        }

        private void OpenSelected()
        {
            if (_lv.SelectedItems.Count == 0) return;
            string path = (string)_lv.SelectedItems[0].Tag;
            OpenNote(path, CascadePoint(0));
        }

        private void OpenNote(string path, Point location)
        {
            if (File.Exists(path))
            {
                NoteWindow existing;
                if (_windows.TryGetValue(path, out existing) && !existing.IsDisposed)
                {
                    existing.Activate();
                    return;
                }
                var win = new NoteWindow(path, NoteWindow.ParseFile(path), location);
                WireNoteEvents(win);
                _windows[path] = win;
                win.Show();
            }
        }

        private void WireNoteEvents(NoteWindow win)
        {
            win.NoteChanged += RefreshList;
            win.NoteClosed += w =>
            {
                _windows.Remove(w.FilePath);
                RefreshList();
            };
        }

        private void DeleteSelected()
        {
            if (_lv.SelectedItems.Count == 0) return;
            string path = (string)_lv.SelectedItems[0].Tag;
            string title = _lv.SelectedItems[0].Text;
            if (MessageBox.Show("确定删除便签「" + title + "」吗？删除后无法恢复。",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            NoteWindow win;
            if (_windows.TryGetValue(path, out win) && !win.IsDisposed)
                win.DeleteWithoutSave(); // 关窗且不写回，避免把文件复活
            try { File.Delete(path); } catch { }
            _windows.Remove(path);
            RefreshList();
        }
    }
}
