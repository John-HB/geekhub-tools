using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StartupManager
{
    public class MainForm : Form
    {
        private const string RegBase = @"Software\Microsoft\Windows\CurrentVersion";
        private const string DisabledRun = "Run_DisabledByGeekHub";
        private const string DisabledRunOnce = "RunOnce_DisabledByGeekHub";
        private const string DisabledFolder = "_disabled";

        private ListView _lv;
        private Button _btnDisable, _btnEnable, _btnDelete, _btnRefresh;
        private Label _lblHint;
        private readonly bool _isAdmin;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "启动项管理";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(880, 560);
            Size = new Size(940, 620);

            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                    _isAdmin = new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { _isAdmin = false; }

            BuildUi();
            Reload();
        }

        // ---------- 数据模型 ----------
        private class StartupItem
        {
            public string Name;
            public string Command;
            public string Location;      // 显示用位置文本
            public bool IsReg;           // true=注册表项 false=启动文件夹 .lnk
            public string RegLeaf;       // Run / RunOnce / Run_DisabledByGeekHub / ...
            public string ValueName;
            public string LinkPath;
            public bool Enabled;
            public bool NeedsAdmin;
            public override string ToString() { return Name; }
        }

        private void BuildUi()
        {
            var top = new Panel { Left = 0, Top = 0, Width = ClientSize.Width, Height = 40, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _btnDisable = new Button { Text = "禁用选中项", Left = 12, Top = 6, Width = 100, Height = 28 };
            _btnEnable = new Button { Text = "启用选中项", Left = 118, Top = 6, Width = 100, Height = 28 };
            _btnDelete = new Button { Text = "删除选中项", Left = 224, Top = 6, Width = 100, Height = 28 };
            _btnRefresh = new Button { Text = "刷新", Left = 340, Top = 6, Width = 70, Height = 28 };
            _btnDisable.Click += (s, e) => DisableSelected();
            _btnEnable.Click += (s, e) => EnableSelected();
            _btnDelete.Click += (s, e) => DeleteSelected();
            _btnRefresh.Click += (s, e) => Reload();
            top.Controls.AddRange(new Control[] { _btnDisable, _btnEnable, _btnDelete, _btnRefresh });

            _lv = new ListView
            {
                Left = 0, Top = 40,
                Width = ClientSize.Width,
                Height = ClientSize.Height - 40 - 52,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                View = View.Details, FullRowSelect = true, MultiSelect = false,
                GridLines = true
            };
            _lv.Columns.Add("名称", 180);
            _lv.Columns.Add("命令", 330);
            _lv.Columns.Add("位置", 250);
            _lv.Columns.Add("状态", 80);
            _lv.SelectedIndexChanged += (s, e) => UpdateButtonStates();
            _lv.DoubleClick += (s, e) => { /* 保留双击无操作 */ };

            _lblHint = new Label
            {
                Text = "",
                Left = 12, Top = ClientSize.Height - 44,
                Width = ClientSize.Width - 24, Height = 34,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.Firebrick,
                AutoEllipsis = true
            };

            Controls.Add(top);
            Controls.Add(_lv);
            Controls.Add(_lblHint);
        }

        // ---------- 枚举 ----------
        private void Reload()
        {
            _lv.Items.Clear();
            var items = new List<StartupItem>();

            items.AddRange(LoadRegItems(Registry.LocalMachine, "HKLM", true));
            items.AddRange(LoadRegItems(Registry.CurrentUser, "HKCU", false));

            LoadFolderItems(Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                "当前用户启动文件夹", false, items);
            LoadFolderItems(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
                "公共启动文件夹", true, items);

            foreach (var it in items)
            {
                var row = new ListViewItem(it.Name) { Tag = it };
                row.SubItems.Add(it.Command);
                row.SubItems.Add(it.Location);
                row.SubItems.Add(it.Enabled ? "已启用" : "已禁用");
                if (!it.Enabled) row.ForeColor = Color.Gray;
                _lv.Items.Add(row);
            }
            UpdateButtonStates();
        }

        private IEnumerable<StartupItem> LoadRegItems(RegistryKey hive, string hiveName, bool needsAdmin)
        {
            var result = new List<StartupItem>();
            foreach (bool isOnce in new[] { false, true })
            {
                string leaf = isOnce ? "RunOnce" : "Run";
                string disabledLeaf = isOnce ? DisabledRunOnce : DisabledRun;

                CollectRegValues(hive, hiveName, leaf, needsAdmin, true, result);
                CollectRegValues(hive, hiveName, disabledLeaf, needsAdmin, false, result);
            }
            return result;
        }

        private void CollectRegValues(RegistryKey hive, string hiveName, string leaf, bool needsAdmin, bool enabled, List<StartupItem> result)
        {
            try
            {
                using (var key = hive.OpenSubKey(RegBase + "\\" + leaf, false))
                {
                    if (key == null) return;
                    foreach (var name in key.GetValueNames())
                    {
                        if (name.Length == 0) continue; // 跳过默认值
                        string val = "";
                        try { val = Convert.ToString(key.GetValue(name)) ?? ""; }
                        catch { }
                        result.Add(new StartupItem
                        {
                            Name = name,
                            Command = string.IsNullOrEmpty(val) ? "（空值）" : val,
                            Location = "注册表 " + hiveName + "\\" + RegBase + "\\" + leaf,
                            IsReg = true,
                            RegLeaf = leaf,
                            ValueName = name,
                            Enabled = enabled,
                            NeedsAdmin = needsAdmin
                        });
                    }
                }
            }
            catch { /* 无权限或键不存在：优雅跳过 */ }
        }

        private void LoadFolderItems(string folder, string locationText, bool needsAdmin, List<StartupItem> result)
        {
            try
            {
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    foreach (var f in Directory.GetFiles(folder, "*.lnk"))
                        result.Add(new StartupItem
                        {
                            Name = Path.GetFileNameWithoutExtension(f),
                            Command = f,
                            Location = locationText,
                            IsReg = false,
                            LinkPath = f,
                            Enabled = true,
                            NeedsAdmin = needsAdmin
                        });
                    string disabledDir = Path.Combine(folder, DisabledFolder);
                    if (Directory.Exists(disabledDir))
                        foreach (var f in Directory.GetFiles(disabledDir, "*.lnk"))
                            result.Add(new StartupItem
                            {
                                Name = Path.GetFileNameWithoutExtension(f),
                                Command = f,
                                Location = locationText + "\\" + DisabledFolder,
                                IsReg = false,
                                LinkPath = f,
                                Enabled = false,
                                NeedsAdmin = needsAdmin
                            });
                }
            }
            catch { /* 文件夹不可访问：跳过 */ }
        }

        // ---------- 选中状态与按钮可用性 ----------
        private StartupItem Selected()
        {
            if (_lv.SelectedItems.Count == 0) return null;
            return _lv.SelectedItems[0].Tag as StartupItem;
        }

        private void UpdateButtonStates()
        {
            var it = Selected();
            bool has = it != null;
            bool writable = has && (!it.NeedsAdmin || _isAdmin);
            _btnDisable.Enabled = has && writable && it.Enabled;
            _btnEnable.Enabled = has && writable && !it.Enabled;
            _btnDelete.Enabled = has && writable;

            if (has && !writable)
                _lblHint.Text = "选中项位于 HKLM 注册表或公共启动文件夹，需要以管理员身份运行本工具才能修改。";
            else if (has && it.NeedsAdmin && _isAdmin)
                _lblHint.Text = "当前以管理员身份运行，可以修改系统级启动项。";
            else
                _lblHint.Text = "";
        }

        // ---------- 禁用 / 启用 ----------
        private void DisableSelected() { ToggleSelected(true); }
        private void EnableSelected() { ToggleSelected(false); }

        private void ToggleSelected(bool toDisabled)
        {
            var it = Selected();
            if (it == null) return;
            if (it.NeedsAdmin && !_isAdmin)
            {
                MessageBox.Show("该项需要管理员权限才能修改，请以管理员身份重新运行本工具。",
                    "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                if (it.IsReg) RegToggle(it, toDisabled);
                else FolderToggle(it, toDisabled);
                Reload();
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("写入被拒绝（权限不足）。" + (it.NeedsAdmin ? "HKLM 相关项需要管理员权限。" : ""),
                    "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("操作失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RegToggle(StartupItem it, bool toDisabled)
        {
            RegistryKey hive = it.Location.Contains("HKLM") ? Registry.LocalMachine : Registry.CurrentUser;
            string srcLeaf = it.RegLeaf;
            string dstLeaf = it.RegLeaf.Contains("RunOnce") ? DisabledRunOnce : DisabledRun;
            if (!toDisabled) { var t = srcLeaf; srcLeaf = dstLeaf; dstLeaf = t; }

            using (var baseKey = hive.OpenSubKey(RegBase, true))
            {
                if (baseKey == null) throw new UnauthorizedAccessException("无法打开注册表键 " + RegBase);

                object raw; RegistryValueKind kind;
                using (var src = baseKey.OpenSubKey(srcLeaf, false))
                {
                    if (src == null) throw new InvalidOperationException("源键不存在：" + srcLeaf);
                    // 用 DoNotExpandEnvironmentNames 保留 REG_EXPAND_SZ 原文
                    raw = src.GetValue(it.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    kind = src.GetValueKind(it.ValueName);
                    if (raw == null) throw new InvalidOperationException("值已不存在，请刷新列表");
                }
                using (var dst = baseKey.CreateSubKey(dstLeaf))
                {
                    dst.SetValue(it.ValueName, raw, kind);
                }
                using (var srcDel = baseKey.OpenSubKey(srcLeaf, true))
                {
                    if (srcDel != null) srcDel.DeleteValue(it.ValueName, false);
                }
            }
            it.RegLeaf = dstLeaf;
            it.Enabled = !toDisabled;
        }

        private void FolderToggle(StartupItem it, bool toDisabled)
        {
            string dir = Path.GetDirectoryName(it.LinkPath);
            string fileName = Path.GetFileName(it.LinkPath);
            // 判断当前文件是位于启动文件夹还是其 _disabled 子目录
            string startupDir, disabledDir;
            if (string.Equals(Path.GetFileName(dir), DisabledFolder, StringComparison.OrdinalIgnoreCase))
            {
                startupDir = Path.GetDirectoryName(dir);
                disabledDir = dir;
            }
            else
            {
                startupDir = dir;
                disabledDir = Path.Combine(dir, DisabledFolder);
            }
            string target = toDisabled ? Path.Combine(disabledDir, fileName)
                                       : Path.Combine(startupDir, fileName);
            if (toDisabled && !Directory.Exists(disabledDir)) Directory.CreateDirectory(disabledDir);
            File.Move(it.LinkPath, target);
            it.LinkPath = target;
            it.Enabled = !toDisabled;
        }

        // ---------- 删除 ----------
        private void DeleteSelected()
        {
            var it = Selected();
            if (it == null) return;
            if (it.NeedsAdmin && !_isAdmin)
            {
                MessageBox.Show("该项需要管理员权限才能删除，请以管理员身份重新运行本工具。",
                    "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var confirm = MessageBox.Show(
                "确定永久删除以下启动项吗？\n\n名称：" + it.Name + "\n命令：" + it.Command +
                (it.IsReg ? "\n\n将从注册表中删除该值。" : "\n\n启动文件将被直接删除（不进回收站）。"),
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes) return;

            try
            {
                if (it.IsReg)
                {
                    RegistryKey hive = it.Location.Contains("HKLM") ? Registry.LocalMachine : Registry.CurrentUser;
                    using (var key = hive.OpenSubKey(RegBase + "\\" + it.RegLeaf, true))
                    {
                        if (key == null) throw new InvalidOperationException("注册表键不存在，请刷新列表");
                        key.DeleteValue(it.ValueName, false);
                    }
                }
                else
                {
                    File.Delete(it.LinkPath);
                }
                Reload();
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("删除被拒绝（权限不足）。", "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("删除失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
