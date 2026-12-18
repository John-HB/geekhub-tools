using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) =>
            MessageBox.Show("发生错误：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("发生未处理异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    TextBox txtJson, txtOut, txtName;
    Label lblErr;
    Button btnGen, btnCopy;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "JSON转TS类型";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(820, 660);
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "粘贴 JSON：", Left = 12, Top = 10, Width = 100, AutoSize = true };
        var lName = new Label { Text = "接口名：", Left = 560, Top = 12, Width = 60, AutoSize = true };
        txtName = new TextBox { Left = 622, Top = 8, Width = 160, Text = "RootObject" };
        txtJson = new TextBox { Left = 12, Top = 32, Width = 784, Height = 240, Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, AcceptsReturn = true, Font = new Font("Consolas", 10F) };

        lblErr = new Label { Left = 12, Top = 276, Width = 560, ForeColor = Color.Red };
        btnGen = new Button { Text = "生成 TypeScript", Left = 12, Top = 298, Width = 130, Height = 30 };
        btnCopy = new Button { Text = "复制结果", Left = 150, Top = 298, Width = 100, Height = 30 };

        txtOut = new TextBox { Left = 12, Top = 336, Width = 784, Height = 300, Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, ReadOnly = true, BackColor = Color.White, Font = new Font("Consolas", 10F) };

        btnGen.Click += (s, e) => Generate();
        btnCopy.Click += (s, e) => { if (txtOut.Text.Length > 0) try { Clipboard.SetText(txtOut.Text); } catch { } };

        Controls.AddRange(new Control[] { l1, lName, txtName, txtJson, lblErr, btnGen, btnCopy, txtOut });
        txtJson.Text = "{\r\n  \"id\": 1,\r\n  \"name\": \"张三\",\r\n  \"active\": true,\r\n  \"score\": null,\r\n  \"tags\": [\"a\", \"b\"],\r\n  \"address\": { \"city\": \"北京\", \"zip\": \"100000\" }\r\n}";
    }

    // 手写极简 JSON 解析：对象/数组/字符串/数字/true/false/null
    abstract class JNode { }
    class JObj : JNode { public List<KeyValuePair<string, JNode>> Items = new List<KeyValuePair<string, JNode>>(); }
    class JArr : JNode { public List<JNode> Items = new List<JNode>(); }
    class JStr : JNode { public string Value; }
    class JNum : JNode { public string Value; }
    class JBool : JNode { public bool Value; }
    class JNull : JNode { }

    int pos;
    string src;

    JNode ParseJson()
    {
        SkipWs();
        return ParseValue();
    }

    JNode ParseValue()
    {
        if (pos >= src.Length) throw new Exception("JSON 意外结束");
        char c = src[pos];
        if (c == '{') return ParseObj();
        if (c == '[') return ParseArr();
        if (c == '"') return ParseStr();
        if (c == 't' || c == 'f') return ParseBool();
        if (c == 'n') return ParseNull();
        return ParseNum();
    }

    void SkipWs() { while (pos < src.Length && char.IsWhiteSpace(src[pos])) pos++; }

    JObj ParseObj()
    {
        var o = new JObj();
        pos++; // {
        SkipWs();
        if (pos < src.Length && src[pos] == '}') { pos++; return o; }
        while (true)
        {
            SkipWs();
            if (pos >= src.Length || src[pos] != '"') throw new Exception("对象键必须是字符串");
            var k = (JStr)ParseStr();
            SkipWs();
            if (pos >= src.Length || src[pos] != ':') throw new Exception("缺少冒号");
            pos++;
            var v = ParseValue();
            o.Items.Add(new KeyValuePair<string, JNode>(k.Value, v));
            SkipWs();
            if (pos >= src.Length) throw new Exception("对象未闭合");
            if (src[pos] == ',') { pos++; continue; }
            if (src[pos] == '}') { pos++; break; }
            throw new Exception("对象内出现非法字符：" + src[pos]);
        }
        return o;
    }

    JArr ParseArr()
    {
        var a = new JArr();
        pos++; // [
        SkipWs();
        if (pos < src.Length && src[pos] == ']') { pos++; return a; }
        while (true)
        {
            a.Items.Add(ParseValue());
            SkipWs();
            if (pos >= src.Length) throw new Exception("数组未闭合");
            if (src[pos] == ',') { pos++; continue; }
            if (src[pos] == ']') { pos++; break; }
            throw new Exception("数组内出现非法字符：" + src[pos]);
        }
        return a;
    }

    JStr ParseStr()
    {
        var sb = new StringBuilder();
        pos++; // "
        while (pos < src.Length)
        {
            char c = src[pos++];
            if (c == '"') return new JStr { Value = sb.ToString() };
            if (c == '\\')
            {
                if (pos >= src.Length) break;
                char e = src[pos++];
                if (e == 'n') sb.Append('\n');
                else if (e == 't') sb.Append('\t');
                else if (e == 'r') sb.Append('\r');
                else if (e == 'u')
                {
                    string hex = src.Substring(pos, 4); pos += 4;
                    sb.Append((char)Convert.ToInt32(hex, 16));
                }
                else sb.Append(e);
            }
            else sb.Append(c);
        }
        throw new Exception("字符串未闭合");
    }

    JNode ParseBool()
    {
        if (src.Substring(pos).StartsWith("true")) { pos += 4; return new JBool { Value = true }; }
        if (src.Substring(pos).StartsWith("false")) { pos += 5; return new JBool { Value = false }; }
        throw new Exception("非法字面量");
    }

    JNode ParseNull()
    {
        if (src.Substring(pos).StartsWith("null")) { pos += 4; return new JNull(); }
        throw new Exception("非法字面量");
    }

    JNode ParseNum()
    {
        int start = pos;
        while (pos < src.Length && "-+.eE0123456789".IndexOf(src[pos]) >= 0) pos++;
        if (pos == start) throw new Exception("非法数字");
        return new JNum { Value = src.Substring(start, pos - start) };
    }

    // ---- TS 生成 ----
    int interfaceCount;
    StringBuilder tsOut;

    void TsType(JNode node, string name, string indent, HashSet<JObj> visited)
    {
        if (node is JObj)
        {
            var o = (JObj)node;
            tsOut.Append(indent).Append("interface ").Append(name).AppendLine(" {");
            foreach (var kv in o.Items)
            {
                string fname = FieldName(kv.Key);
                // null -> 可选 + null 联合类型；确定子类型名
                string sub = null;
                JNode val = kv.Value;
                bool nullable = val is JNull;
                if (val is JObj) sub = SubName(kv.Key, o);
                else if (val is JArr && ((JArr)val).Items.Count > 0 && ((JArr)val).Items[0] is JObj)
                    sub = SubName(kv.Key, o);

                string vt;
                if (val is JStr) vt = "string";
                else if (val is JNum) vt = NumberType(((JNum)val).Value);
                else if (val is JBool) vt = "boolean";
                else if (val is JNull) vt = "null";
                else if (val is JArr)
                {
                    var arr = (JArr)val;
                    var elemTypes = new List<string>();
                    foreach (var el in arr.Items)
                    {
                        if (el is JObj) { elemTypes.Add(sub); break; }
                        else if (el is JStr) elemTypes.Add("string");
                        else if (el is JNum) elemTypes.Add(NumberType(((JNum)el).Value));
                        else if (el is JBool) elemTypes.Add("boolean");
                        else if (el is JNull) elemTypes.Add("null");
                    }
                    if (elemTypes.Count == 0) vt = "unknown[]";
                    else if (elemTypes.Count == 1) vt = elemTypes[0] + "[]";
                    else vt = "(" + string.Join(" | ", Dedup(elemTypes)) + ")[]";
                }
                else vt = "unknown";

                tsOut.Append(indent).Append("  ").Append(fname).Append(nullable ? "?:" : ":").Append(" ").Append(vt);
                if (nullable) tsOut.Append(" | null");
                tsOut.AppendLine(";");
            }
            tsOut.Append(indent).AppendLine("}");
            // 嵌套接口递归输出
            foreach (var kv in o.Items)
            {
                if (kv.Value is JObj && visited.Add((JObj)kv.Value))
                {
                    tsOut.AppendLine();
                    TsType((JObj)kv.Value, SubName(kv.Key, o), indent, visited);
                }
                else if (kv.Value is JArr && ((JArr)kv.Value).Items.Count > 0 && ((JArr)kv.Value).Items[0] is JObj)
                {
                    var inner = (JObj)((JArr)kv.Value).Items[0];
                    if (visited.Add(inner))
                    {
                        tsOut.AppendLine();
                        TsType(inner, SubName(kv.Key, o), indent, visited);
                    }
                }
            }
        }
    }

    List<string> Dedup(List<string> l)
    {
        var seen = new HashSet<string>(); var r = new List<string>();
        foreach (var s in l) if (seen.Add(s)) r.Add(s);
        return r;
    }

    string NumberType(string v)
    {
        long l;
        if (long.TryParse(v, out l)) return "number";
        return "number";
    }

    string SubName(string key, JObj parent)
    {
        string baseName = Pascal(key);
        if (baseName.Length == 0) baseName = "Item";
        // 若数组元素接口名与键名区分
        return baseName;
    }

    string Pascal(string s)
    {
        if (s.Length == 0) return "";
        var sb = new StringBuilder();
        bool upper = true;
        foreach (char c in s)
        {
            if (char.IsLetterOrDigit(c) || c == '_')
            {
                sb.Append(upper ? char.ToUpperInvariant(c) : c);
                upper = false;
            }
            else upper = true;
        }
        return sb.ToString();
    }

    // 字段名非法（非字母数字下划线/数字开头）时自动加引号
    string FieldName(string key)
    {
        bool ok = key.Length > 0;
        if (ok && (char.IsDigit(key[0]))) ok = false;
        foreach (char c in key)
            if (!(char.IsLetterOrDigit(c) || c == '_' || c == '$')) { ok = false; break; }
        return ok ? key : "\"" + key.Replace("\"", "\\\"") + "\"";
    }

    void Generate()
    {
        lblErr.Text = "";
        src = txtJson.Text.Trim();
        if (src.Length == 0) { lblErr.Text = "请粘贴 JSON 内容"; return; }
        try
        {
            pos = 0;
            interfaceCount = 0;
            var root = ParseJson();
            SkipWs();
            if (pos != src.Length) throw new Exception("JSON 末尾存在多余内容");
            tsOut = new StringBuilder();
            string rootName = txtName.Text.Trim();
            if (rootName.Length == 0) rootName = "RootObject";
            var visited = new HashSet<JObj>();
            if (root is JObj)
            {
                TsType((JObj)root, rootName, "", visited);
            }
            else if (root is JArr)
            {
                var arr = (JArr)root;
                tsOut.AppendLine("// 根节点为数组");
                if (arr.Items.Count > 0 && arr.Items[0] is JObj)
                    TsType((JObj)arr.Items[0], "ArrayItem", "", visited);
                else tsOut.AppendLine("type ArrayItemType = string | number | boolean;");
            }
            else
            {
                tsOut.AppendLine("// 根节点为标量");
            }
            txtOut.Text = tsOut.ToString();
        }
        catch (Exception ex)
        {
            lblErr.Text = "JSON 解析失败：" + ex.Message;
            txtOut.Text = "";
        }
    }
}
