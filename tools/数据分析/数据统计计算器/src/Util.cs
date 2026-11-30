using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// 通用小工具：数字解析 / CSV 读取 / 描述性统计
static class Util
{
    public static bool TryD(string s, out double v)
    {
        v = 0;
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = s.Trim();
        bool ok = double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        return ok && !double.IsNaN(v) && !double.IsInfinity(v);
    }

    // UTF-8(含 BOM) / GBK 自动判断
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

    // RFC4180 解析（支持引号内逗号与换行）
    public static List<string[]> ParseCsv(string text)
    {
        var rows = new List<string[]>();
        var field = new StringBuilder();
        var row = new List<string>();
        bool inQuote = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuote)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuote = false;
                }
                else field.Append(c);
            }
            else
            {
                if (c == '"') inQuote = true;
                else if (c == ',') { row.Add(field.ToString()); field.Length = 0; }
                else if (c == '\r') { }
                else if (c == '\n') { row.Add(field.ToString()); field.Length = 0; rows.Add(row.ToArray()); row.Clear(); }
                else field.Append(c);
            }
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row.ToArray()); }
        return rows;
    }

    // 中位数（已排序数组）
    public static double Median(double[] sorted)
    {
        int n = sorted.Length;
        if (n == 0) return 0;
        if (n % 2 == 1) return sorted[n / 2];
        return (sorted[n / 2 - 1] + sorted[n / 2]) / 2.0;
    }

    // 四分位数（排除中位数的互斥法）
    public static void Quartiles(double[] sorted, out double q1, out double q3)
    {
        int n = sorted.Length;
        if (n == 1) { q1 = q3 = sorted[0]; return; }
        if (n == 2) { q1 = sorted[0]; q3 = sorted[1]; return; }
        bool odd = n % 2 == 1;
        int mid = n / 2;
        int lowerLen = odd ? mid : mid;      // 奇数时排除中位数
        int upperStart = odd ? mid + 1 : mid;
        var lower = new double[lowerLen];
        var upper = new double[n - upperStart];
        Array.Copy(sorted, 0, lower, 0, lowerLen);
        Array.Copy(sorted, upperStart, upper, 0, upper.Length);
        q1 = Median(lower);
        q3 = Median(upper);
    }

    public static string Fmt(double v) { return v.ToString("G6", CultureInfo.InvariantCulture); }
}
