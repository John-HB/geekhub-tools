using System;
using System.Diagnostics;
using System.Drawing;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SysInfoPanel
{
    public class MainForm : Form
    {
        // .NET Framework 4.8 没有 Environment.TickCount64，用同义的 Win32 API
        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private Label _lblOs, _lblDisplayVersion, _lblMachine, _lblUser, _lblUptime, _lblCpu, _lblCores, _lblMem;
        private ListView _lvDisks;
        private ProgressBar _pbCpu, _pbMem;
        private Label _lblCpuPct, _lblMemPct;
        private Timer _timer;
        private PerformanceCounter _cpuCounter;
        private Button _btnRefresh;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "系统信息面板";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(780, 640);
            Size = new Size(860, 700);

            BuildUi();

            _timer = new Timer { Interval = 2000 };
            _timer.Tick += Timer_Tick;

            InitCpuCounter();
            Load += MainForm_Load;
            FormClosing += (s, e) => { _timer.Stop(); DisposeCounter(); };
        }

        private void BuildUi()
        {
            // 系统信息分组
            var gbSys = new GroupBox
            {
                Text = "系统信息",
                Left = 12, Top = 12,
                Width = ClientSize.Width - 24, Height = 226,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 6, 10, 6),
                ColumnCount = 2,
                RowCount = 8
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 8; i++) table.RowStyles.Add(new RowStyle(SizeType.Percent, 12.5f));
            _lblOs = AddRow(table, "操作系统");
            _lblDisplayVersion = AddRow(table, "版本显示号");
            _lblMachine = AddRow(table, "计算机名");
            _lblUser = AddRow(table, "当前用户");
            _lblUptime = AddRow(table, "开机时长");
            _lblCpu = AddRow(table, "处理器");
            _lblCores = AddRow(table, "核心 / 线程");
            _lblMem = AddRow(table, "物理内存");
            gbSys.Controls.Add(table);

            // 磁盘列表分组
            var gbDisk = new GroupBox
            {
                Text = "磁盘列表",
                Left = 12, Top = 244,
                Width = ClientSize.Width - 24,
                Height = ClientSize.Height - 244 - 132,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            _lvDisks = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false
            };
            _lvDisks.Columns.Add("盘符", 70);
            _lvDisks.Columns.Add("类型", 110);
            _lvDisks.Columns.Add("文件系统", 90);
            _lvDisks.Columns.Add("总容量", 120);
            _lvDisks.Columns.Add("剩余容量", 120);
            _lvDisks.Columns.Add("卷标", 140);
            gbDisk.Controls.Add(_lvDisks);

            // 性能监控分组
            var gbPerf = new GroupBox
            {
                Text = "性能监控（每 2 秒刷新）",
                Left = 12, Top = ClientSize.Height - 118,
                Width = ClientSize.Width - 24, Height = 104,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            var lblCpuTitle = new Label { Text = "CPU 占用率：", AutoSize = true, Left = 14, Top = 32 };
            _pbCpu = new ProgressBar { Left = 110, Top = 29, Width = gbPerf.Width - 260, Height = 20, Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
            _lblCpuPct = new Label { Text = "--", AutoSize = true, Left = gbPerf.Width - 140, Top = 32, Width = 120, Anchor = AnchorStyles.Right | AnchorStyles.Top };

            var lblMemTitle = new Label { Text = "内存占用率：", AutoSize = true, Left = 14, Top = 66 };
            _pbMem = new ProgressBar { Left = 110, Top = 63, Width = gbPerf.Width - 260, Height = 20, Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
            _lblMemPct = new Label { Text = "--", AutoSize = true, Left = gbPerf.Width - 140, Top = 66, Width = 130, Anchor = AnchorStyles.Right | AnchorStyles.Top };

            gbPerf.Controls.AddRange(new Control[] { lblCpuTitle, _pbCpu, _lblCpuPct, lblMemTitle, _pbMem, _lblMemPct });

            _btnRefresh = new Button
            {
                Text = "刷新系统信息",
                Left = 12, Top = 244,
                Width = 110, Height = 0
            };
            // 刷新按钮放在磁盘分组标题栏右侧
            _btnRefresh.Location = new Point(ClientSize.Width - 132, 30);
            _btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRefresh.Height = 28;
            _btnRefresh.Click += (s, e) => { LoadStaticInfoAsync(); LoadDisksAsync(); };

            Controls.Add(gbSys);
            Controls.Add(gbDisk);
            Controls.Add(gbPerf);
            Controls.Add(_btnRefresh);
            _btnRefresh.BringToFront();
        }

        private static Label AddRow(TableLayoutPanel table, string title)
        {
            var t = new Label { Text = title, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(2, 8, 2, 2) };
            var v = new Label { Text = "读取中…", AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(2, 8, 2, 2), Dock = DockStyle.Fill };
            table.Controls.Add(t);
            table.Controls.Add(v);
            return v;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            LoadStaticInfoAsync();
            LoadDisksAsync();
            _timer.Start();
        }

        // ---------- 静态信息（后台线程读取，避免 WMI 卡 UI） ----------
        private void LoadStaticInfoAsync()
        {
            SetInfo("读取中…");
            Task.Run(() =>
            {
                string os = "未知", display = "未知", cpu = "未知", cores = "未知", mem = "未知";
                try
                {
                    string product = ReadRegValue("ProductName");
                    display = ReadRegValue("DisplayVersion");
                    var ver = Environment.OSVersion.Version;
                    os = (string.IsNullOrEmpty(product) ? Environment.OSVersion.VersionString : product)
                        + "（内部版本 " + ver.Major + "." + ver.Minor + "." + ver.Build + "）";
                    if (string.IsNullOrEmpty(display)) display = "未知";
                }
                catch { os = Environment.OSVersion.VersionString; }

                try
                {
                    using (var searcher = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor"))
                    {
                        foreach (ManagementObject mo in searcher.Get())
                        {
                            cpu = Convert.ToString(mo["Name"] ?? "未知").Trim();
                            cores = Convert.ToString(mo["NumberOfCores"] ?? "?") + " 核 / "
                                  + Convert.ToString(mo["NumberOfLogicalProcessors"] ?? "?") + " 线程";
                            break;
                        }
                    }
                }
                catch { cpu = "读取失败（WMI 不可用）"; cores = "--"; }

                var ms = GetMemStatus();
                if (ms.ullTotalPhys > 0)
                    mem = FormatBytes(ms.ullTotalPhys) + "（可用 " + FormatBytes(ms.ullAvailPhys) + "）";
                else
                    mem = "读取失败";

                string osF = os, dispF = display, cpuF = cpu, coresF = cores, memF = mem;
                SafeInvoke(() =>
                {
                    _lblOs.Text = osF;
                    _lblDisplayVersion.Text = dispF;
                    _lblMachine.Text = Environment.MachineName;
                    _lblUser.Text = Environment.UserDomainName + "\\" + Environment.UserName;
                    _lblUptime.Text = FormatUptime(GetTickCount64());
                    _lblCpu.Text = cpuF;
                    _lblCores.Text = coresF;
                    _lblMem.Text = memF;
                });
            });
        }

        private void SetInfo(string text)
        {
            SafeInvoke(() => { _lblOs.Text = text; });
        }

        private void LoadDisksAsync()
        {
            Task.Run(() =>
            {
                var rows = new ListViewItem[0];
                string error = null;
                try
                {
                    var list = new System.Collections.Generic.List<ListViewItem>();
                    using (var searcher = new ManagementObjectSearcher("SELECT DeviceID, DriveType, FileSystem, Size, FreeSpace, VolumeName FROM Win32_LogicalDisk"))
                    {
                        foreach (ManagementObject mo in searcher.Get())
                        {
                            string drive = Convert.ToString(mo["DeviceID"] ?? "?");
                            string type = DriveTypeName(Convert.ToInt32(mo["DriveType"]));
                            string fs = Convert.ToString(mo["FileSystem"]);
                            object sizeObj = mo["Size"], freeObj = mo["FreeSpace"];
                            string size = sizeObj == null || (ulong)sizeObj == 0 ? "--" : FormatBytes((ulong)sizeObj);
                            string free = freeObj == null ? "--" : FormatBytes((ulong)freeObj);
                            string vol = Convert.ToString(mo["VolumeName"]);
                            list.Add(new ListViewItem(new[] { drive, type, string.IsNullOrEmpty(fs) ? "-" : fs, size, free, string.IsNullOrEmpty(vol) ? "-" : vol }));
                        }
                    }
                    rows = list.ToArray();
                }
                catch (Exception ex) { error = ex.Message; }

                var r = rows; var err = error;
                SafeInvoke(() =>
                {
                    _lvDisks.Items.Clear();
                    if (err != null) _lvDisks.Items.Add(new ListViewItem(new[] { "读取失败：" + err, "", "", "", "", "" }));
                    else if (r.Length == 0) _lvDisks.Items.Add(new ListViewItem(new[] { "未发现磁盘", "", "", "", "", "" }));
                    else _lvDisks.Items.AddRange(r);
                });
            });
        }

        private static string ReadRegValue(string name)
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        var v = key.GetValue(name);
                        if (v != null) return v.ToString();
                    }
                }
            }
            catch { }
            return "";
        }

        private static string DriveTypeName(int t)
        {
            switch (t)
            {
                case 2: return "可移动磁盘";
                case 3: return "本地磁盘";
                case 4: return "网络驱动器";
                case 5: return "光驱";
                case 6: return "RAM 盘";
                default: return "未知 (" + t + ")";
            }
        }

        // ---------- 每 2 秒刷新 ----------
        private void Timer_Tick(object sender, EventArgs e)
        {
            SafeInvoke(() =>
            {
                _lblUptime.Text = FormatUptime(GetTickCount64());

                double cpu = -1;
                try { if (_cpuCounter != null) cpu = _cpuCounter.NextValue(); } catch { }
                if (cpu >= 0)
                {
                    _pbCpu.Value = Math.Min(100, Math.Max(0, (int)Math.Round(cpu)));
                    _lblCpuPct.Text = cpu.ToString("F0") + "%";
                }
                else _lblCpuPct.Text = "不可用";

                var ms = GetMemStatus();
                int memPct = (int)ms.dwMemoryLoad;
                _pbMem.Value = Math.Min(100, Math.Max(0, memPct));
                _lblMemPct.Text = memPct + "%（已用 " + FormatBytes(ms.ullTotalPhys - ms.ullAvailPhys) + "）";
                _lblMem.Text = "总 " + FormatBytes(ms.ullTotalPhys) + "（可用 " + FormatBytes(ms.ullAvailPhys) + "）";
            });
        }

        private void InitCpuCounter()
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                _cpuCounter.NextValue(); // 第一次返回 0，先预热
            }
            catch { _cpuCounter = null; }
        }

        private void DisposeCounter()
        {
            try { if (_cpuCounter != null) _cpuCounter.Dispose(); } catch { }
        }

        // ---------- 工具方法 ----------
        private MEMORYSTATUSEX GetMemStatus()
        {
            var st = new MEMORYSTATUSEX();
            st.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            try { GlobalMemoryStatusEx(ref st); } catch { }
            return st;
        }

        private void SafeInvoke(Action action)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private static string FormatUptime(ulong ms)
        {
            var ts = TimeSpan.FromMilliseconds(ms);
            return string.Format("{0} 天 {1:D2} 小时 {2:D2} 分 {3:D2} 秒", (int)ts.TotalDays, ts.Hours, ts.Minutes, ts.Seconds);
        }

        private static string FormatBytes(ulong bytes)
        {
            double b = bytes;
            if (b < 1024) return bytes + " B";
            if (b < 1024 * 1024) return (b / 1024).ToString("F1") + " KB";
            if (b < 1024L * 1024 * 1024) return (b / (1024 * 1024)).ToString("F2") + " MB";
            if (b < 1024L * 1024 * 1024 * 1024) return (b / (1024L * 1024 * 1024)).ToString("F2") + " GB";
            return (b / (1024L * 1024 * 1024 * 1024)).ToString("F2") + " TB";
        }
    }
}
