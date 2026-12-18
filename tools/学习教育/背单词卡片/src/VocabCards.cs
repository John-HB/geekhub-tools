using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace VocabCards
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class Card { public string Word; public string Meaning; }

    internal class MainForm : Form
    {
        readonly string _dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "背单词卡片");
        List<Card> _pool = new List<Card>();   // 待学习队列
        List<Card> _unknown = new List<Card>(); // 本轮答错，待复习
        List<Card> _library = new List<Card>();
        Card _current;
        bool _shuffle = true;
        Label _lblTitle, _lblWord, _lblMeaning, _lblStat;
        Button _btnShow, _btnYes, _btnNo, _btnImport, _btnSkip;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "背单词卡片";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 420);
            try { Directory.CreateDirectory(_dir); } catch { }

            _lblTitle = new Label { Text = "背单词卡片", Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold) };
            _lblWord = new Label { Text = "点击「导入词库」或使用示例词库开始", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 22F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 80, 160) };
            _lblMeaning = new Label { Text = "", Dock = DockStyle.Top, Height = 90, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 11F), ForeColor = Color.FromArgb(90, 90, 90) };
            _lblStat = new Label { Text = "", Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray };

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(6, 6, 0, 0) };
            _btnImport = new Button { Text = "导入词库(txt)", Width = 110 };
            var btnSample = new Button { Text = "示例词库", Width = 80 };
            var btnShuffle = new Button { Text = "乱序:开", Width = 80 };
            var btnRestart = new Button { Text = "重新开始", Width = 80 };
            top.Controls.AddRange(new Control[] { _btnImport, btnSample, btnShuffle, btnRestart });

            var mid = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.LeftToRight };
            _btnShow = new Button { Text = "显示释义", Width = 130, Height = 32 };
            _btnYes = new Button { Text = "认识 ✓", Width = 100, Height = 32, BackColor = Color.FromArgb(215, 240, 215), Enabled = false };
            _btnNo = new Button { Text = "不认识 ✗", Width = 100, Height = 32, BackColor = Color.FromArgb(250, 220, 220), Enabled = false };
            _btnSkip = new Button { Text = "跳过", Width = 70, Height = 32, Enabled = false };
            mid.Controls.AddRange(new Control[] { _btnShow, _btnYes, _btnNo, _btnSkip });
            mid.Padding = new Padding(30, 6, 0, 0);

            Controls.Add(_lblWord);
            Controls.Add(_lblMeaning);
            Controls.Add(_lblStat);
            Controls.Add(mid);
            Controls.Add(top);
            Controls.Add(_lblTitle);

            _btnImport.Click += (s, e) => ImportTxt();
            btnSample.Click += (s, e) => { _library = BuiltinSample(); SaveProgress(); StartRound(); };
            btnShuffle.Click += (s, e) => { _shuffle = !_shuffle; btnShuffle.Text = _shuffle ? "乱序:开" : "乱序:关"; StartRound(); };
            btnRestart.Click += (s, e) => { _unknown.Clear(); StartRound(); };
            _btnShow.Click += (s, e) => ShowMeaning();
            _btnYes.Click += (s, e) => Answer(true);
            _btnNo.Click += (s, e) => Answer(false);
            _btnSkip.Click += (s, e) => { _unknown.Add(_current); NextCard(); };

            LoadProgress();
            if (_library.Count > 0) StartRound();
        }

        void ImportTxt()
        {
            using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt|全部|*.*", Title = "导入词库（每行：单词<Tab>释义）" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var cards = ParseLines(File.ReadAllLines(dlg.FileName, DetectEncoding(dlg.FileName)));
                    if (cards.Count == 0) { MessageBox.Show("未解析到有效词条，请确认每行为「单词<Tab>释义」。", "提示"); return; }
                    _library = cards;
                    SaveProgress();
                    StartRound();
                }
                catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "错误"); }
            }
        }

        static Encoding DetectEncoding(string path)
        {
            var bytes = new byte[3];
            using (var fs = File.OpenRead(path)) fs.Read(bytes, 0, 3);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return new UTF8Encoding(false);
            try
            {
                var strict = new UTF8Encoding(false, true);
                var all = File.ReadAllBytes(path);
                strict.GetString(all);
                return new UTF8Encoding(false);
            }
            catch { return Encoding.GetEncoding("GB18030"); }
        }

        static List<Card> ParseLines(string[] lines)
        {
            var list = new List<Card>();
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split('\t');
                if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[0])) continue;
                list.Add(new Card { Word = parts[0].Trim(), Meaning = string.Join(" ", parts.Skip(1)).Trim() });
            }
            return list;
        }

        void StartRound()
        {
            _unknown.Clear();
            _pool = new List<Card>(_library);
            if (_shuffle) Shuffle(_pool);
            NextCard();
        }

        static void Shuffle<T>(List<T> list)
        {
            var rnd = new Random();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                var t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        void NextCard()
        {
            if (_pool.Count == 0 && _unknown.Count == 0)
            {
                _lblWord.Text = "本轮完成！🎉";
                _lblMeaning.Text = "";
                _lblStat.Text = "";
                SetButtons(false);
                return;
            }
            if (_pool.Count == 0)
            {
                _pool = new List<Card>(_unknown);
                _unknown.Clear();
                if (_shuffle) Shuffle(_pool);
            }
            _current = _pool[0];
            _pool.RemoveAt(0);
            _lblWord.Text = _current.Word;
            _lblMeaning.Text = "";
            _btnShow.Enabled = true;
            _btnYes.Enabled = _btnNo.Enabled = _btnSkip.Enabled = false;
            int total = _library.Count;
            int remaining = _pool.Count + _unknown.Count + 1;
            _lblStat.Text = string.Format("剩余 {0}/{1}   本轮待复习 {2}", remaining, total, _unknown.Count);
        }

        void ShowMeaning()
        {
            _lblMeaning.Text = _current != null ? _current.Meaning : "";
            _btnShow.Enabled = false;
            _btnYes.Enabled = _btnNo.Enabled = _btnSkip.Enabled = true;
        }

        void Answer(bool known)
        {
            if (!known) _unknown.Add(_current);
            NextCard();
        }

        void SetButtons(bool on) { _btnShow.Enabled = on; _btnYes.Enabled = _btnNo.Enabled = _btnSkip.Enabled = on; }

        void SaveProgress()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var c in _library) sb.Append(c.Word.Replace('\t', ' ')).Append('\t').Append(c.Meaning.Replace('\t', ' ')).Append('\n');
                File.WriteAllText(Path.Combine(_dir, "library.txt"), sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        void LoadProgress()
        {
            try
            {
                var path = Path.Combine(_dir, "library.txt");
                if (File.Exists(path))
                {
                    var cards = ParseLines(File.ReadAllLines(path, new UTF8Encoding(false)));
                    if (cards.Count > 0) _library = cards;
                }
            }
            catch { }
        }

        static List<Card> BuiltinSample()
        {
            string raw =
"abandon\t放弃，抛弃\nachieve\t达到，实现\nancient\t古代的，古老的\nannounce\t宣布，声明\nanxiety\t焦虑，担忧\napparent\t显然的，表面上的\nappreciate\t感激，欣赏\napproach\t方法，接近\nappropriate\t适当的\nartificial\t人工的，人造的\nassume\t假定，承担\navailable\t可获得的\nbargain\t便宜货，讨价还价\nbenefit\t利益，好处\ncampaign\t运动，活动\ncandidate\t候选人\ncapacity\t容量，能力\nchallenge\t挑战\ncircumstance\t环境，情况\ncommit\t承诺，犯（罪）\ncommunity\t社区，团体\ncompete\t竞争\ncomprehensive\t全面的\nconcentrate\t集中，专心\nconflict\t冲突\nconsequence\t后果\nconsist\t由……组成\ncontribute\t贡献\ncultivate\t培养，耕种\ndecade\t十年\ndecline\t下降，拒绝\ndeliver\t递送，发表\ndemand\t要求，需求\ndespite\t尽管\neconomy\t经济\neliminate\t消除，淘汰\nembrace\t拥抱，接受\nestablish\t建立，确立\nevaluate\t评估，评价\neventually\t最终\nexpand\t扩张，膨胀\nfacility\t设施，设备\nflexible\t灵活的\nfurthermore\t此外\nfundamental\t基本的，根本的\nguarantee\t保证，担保\nidentical\t完全相同的\nimply\t暗示，意味着\nindicate\t表明，指出\ninfluence\t影响\ninitially\t最初\ninvest\t投资\nmaintain\t维持，保养\nnegotiate\t谈判，协商\nobtain\t获得，得到\npotential\t潜在的，潜力\npurchase\t购买\nrelevant\t相关的\nsignificant\t重要的，显著的\nsubstantial\t大量的，实质的\n";
            return ParseLines(raw.Replace("\n", Environment.NewLine).Split(new[] { Environment.NewLine }, StringSplitOptions.None));
        }
    }
}
