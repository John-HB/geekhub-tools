using System;
using System.Globalization;
using System.IO;
using System.Text;

// 通用小工具：数字解析 / 数据目录 / CSV 读写（RFC4180）
static class Util
{
    public static string DataDir()
    {
        string d = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "商品定价计算器");
        Directory.CreateDirectory(d);
        return d;
    }

    // 宽松数字解析：去掉货币符号与千分位逗号
    public static bool TryD(string s, out double v)
    {
        v = 0;
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = s.Replace("¥", "").Replace("￥", "").Replace(",", "").Trim();
        bool ok = double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        return ok && !double.IsNaN(v) && !double.IsInfinity(v);
    }

    public static string Esc(string s)
    {
        if (s == null) s = "";
        bool need = s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0;
        if (!need) return s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    public static string Row(params string[] cells)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < cells.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(Esc(cells[i]));
        }
        return sb.ToString();
    }

    // UTF-8(含 BOM) / GBK 自动判断读取
    public static string ReadTextSmart(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch { return Encoding.GetEncoding(936).GetString(bytes); }
    }

    public static void WriteText(string path, string content)
    {
        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, content, new UTF8Encoding(true)); // 带 BOM，Excel 打开不乱码
    }
}
