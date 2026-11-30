using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace EncoderTool
{
    // 各编解码实现，统一 UTF-8；解码失败抛 FormatException，消息含出错位置
    static class Codecs
    {
        public static readonly UTF8Encoding Strict = new UTF8Encoding(false, true);

        public static byte[] Utf8(string s) { return Encoding.UTF8.GetBytes(s); }

        public static string FromUtf8Strict(byte[] bytes)
        {
            try { return Strict.GetString(bytes); }
            catch (DecoderFallbackException)
            {
                throw new FormatException("解码出的字节序列不是有效的 UTF-8 文本（可能编码了二进制数据或其他编码）");
            }
        }

        public static string UrlEncode(string s)
        {
            byte[] b = Utf8(s);
            var sb = new StringBuilder(b.Length * 3);
            foreach (byte x in b)
            {
                if ((x >= 'A' && x <= 'Z') || (x >= 'a' && x <= 'z') || (x >= '0' && x <= '9') ||
                    x == '-' || x == '_' || x == '.' || x == '~')
                    sb.Append((char)x);
                else
                    sb.Append('%').Append(x.ToString("X2"));
            }
            return sb.ToString();
        }

        public static byte[] UrlDecodeBytes(string s)
        {
            var list = new List<byte>(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '+')
                {
                    list.Add(0x20);
                }
                else if (c == '%')
                {
                    if (i + 2 >= s.Length)
                        throw new FormatException(string.Format("位置 {0}：'%' 后缺少两位十六进制数字", i + 1));
                    int hi = HexVal(s[i + 1]);
                    int lo = HexVal(s[i + 2]);
                    if (hi < 0)
                        throw new FormatException(string.Format("位置 {0}：'%' 后不是十六进制字符 '{1}'", i + 2, s[i + 1]));
                    if (lo < 0)
                        throw new FormatException(string.Format("位置 {0}：'%' 后不是十六进制字符 '{1}'", i + 3, s[i + 2]));
                    list.Add((byte)(hi * 16 + lo));
                    i += 2;
                }
                else if (c < 0x80)
                {
                    list.Add((byte)c);
                }
                else
                {
                    // 非 ASCII 输入按 UTF-8 展开
                    foreach (byte bb in Encoding.UTF8.GetBytes(c.ToString())) list.Add(bb);
                }
            }
            return list.ToArray();
        }

        public static string UnicodeEscape(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (c > 127) sb.Append("\\u").Append(((int)c).ToString("X4"));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string UnicodeRestore(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length && (s[i + 1] == 'u' || s[i + 1] == 'U'))
                {
                    if (i + 5 >= s.Length)
                        throw new FormatException(string.Format("位置 {0}：\\u 后不足 4 位十六进制数字", i + 1));
                    int v = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int d = HexVal(s[i + 2 + k]);
                        if (d < 0)
                            throw new FormatException(string.Format("位置 {0}：\\u 后出现非法十六进制字符 '{1}'", i + 3 + k, s[i + 2 + k]));
                        v = v * 16 + d;
                    }
                    sb.Append((char)v);
                    i += 5;
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        public static string HexEncode(string s)
        {
            byte[] b = Utf8(s);
            var sb = new StringBuilder(b.Length * 3);
            for (int i = 0; i < b.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(b[i].ToString("X2"));
            }
            return sb.ToString();
        }

        public static byte[] HexDecode(string s)
        {
            var compact = new StringBuilder(s.Length);
            foreach (char c in s)
                if (!char.IsWhiteSpace(c)) compact.Append(c);
            string t = compact.ToString();
            if (t.Length == 0) return new byte[0];
            if (t.Length % 2 != 0)
                throw new FormatException("HEX 串长度为奇数，无法按字节还原");
            var b = new byte[t.Length / 2];
            for (int i = 0; i < b.Length; i++)
            {
                int hi = HexVal(t[i * 2]);
                int lo = HexVal(t[i * 2 + 1]);
                if (hi < 0) throw new FormatException(string.Format("位置 {0}：非法十六进制字符 '{1}'", i * 2 + 1, t[i * 2]));
                if (lo < 0) throw new FormatException(string.Format("位置 {0}：非法十六进制字符 '{1}'", i * 2 + 2, t[i * 2 + 1]));
                b[i] = (byte)(hi * 16 + lo);
            }
            return b;
        }

        public static string HtmlEncode(string s)
        {
            var sb = new StringBuilder(s.Length * 2);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&#39;"); break;
                    default:
                        if (c > 127) sb.Append("&#x").Append(((int)c).ToString("X4")).Append(';');
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        // 返回解码结果；未知命名实体原样保留并计数
        public static string HtmlDecode(string s, out int unknownEntities)
        {
            var sb = new StringBuilder(s.Length);
            int unknown = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c != '&') { sb.Append(c); continue; }
                int semi = s.IndexOf(';', i + 1);
                // 实体名/码点过长视为普通文本，避免把后面很远处的分号误认为结束
                if (semi < 0 || semi - i > 13) { sb.Append('&'); unknown++; continue; }
                string body = s.Substring(i + 1, semi - i - 1);
                if (body.Length == 0) { sb.Append('&'); unknown++; continue; }
                if (body[0] == 'x' || body[0] == 'X')
                {
                    string hex = body.Substring(1);
                    long v;
                    if (hex.Length == 0 || !long.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ||
                        v < 0 || v > 0x10FFFF)
                        throw new FormatException(string.Format("位置 {0}：字符引用 &{1}; 不是有效的 Unicode 码点", i + 1, body));
                    AppendCodePoint(sb, v);
                    i = semi;
                }
                else if (IsDigits(body))
                {
                    long v;
                    if (!long.TryParse(body, out v) || v < 0 || v > 0x10FFFF)
                        throw new FormatException(string.Format("位置 {0}：字符引用 &{1}; 不是有效的 Unicode 码点", i + 1, body));
                    AppendCodePoint(sb, v);
                    i = semi;
                }
                else
                {
                    char mapped;
                    if (NamedEntities.TryGetValue(body, out mapped)) { sb.Append(mapped); i = semi; }
                    else { sb.Append('&'); unknown++; }
                }
            }
            unknownEntities = unknown;
            return sb.ToString();
        }

        // 大于 0xFFFF 的码点需拆成 UTF-16 代理对
        static void AppendCodePoint(StringBuilder sb, long v)
        {
            if (v > 0xFFFF)
            {
                v -= 0x10000;
                sb.Append((char)(0xD800 + (v >> 10)));
                sb.Append((char)(0xDC00 + (v & 0x3FF)));
            }
            else
            {
                sb.Append((char)v);
            }
        }

        static bool IsDigits(string s)
        {
            foreach (char c in s)
                if (c < '0' || c > '9') return false;
            return true;
        }

        static int HexVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        static readonly Dictionary<string, char> NamedEntities = new Dictionary<string, char>
        {
            { "amp", '&' }, { "lt", '<' }, { "gt", '>' }, { "quot", '"' }, { "apos", '\'' },
            { "nbsp", ' ' }, { "copy", '\u00A9' }, { "reg", '\u00AE' }, { "trade", '\u2122' },
            { "hellip", '\u2026' }, { "mdash", '\u2014' }, { "ndash", '\u2013' },
            { "laquo", '\u00AB' }, { "raquo", '\u00BB' }, { "times", '\u00D7' }, { "divide", '\u00F7' },
            { "plusmn", '\u00B1' }, { "deg", '\u00B0' }, { "middot", '\u00B7' }, { "yen", '\u00A5' },
            { "sect", '\u00A7' }, { "para", '\u00B6' }, { "bull", '\u2022' }, { "dagger", '\u2020' },
            { "permil", '\u2030' }, { "euro", '\u20AC' }, { "pound", '\u00A3' }, { "cent", '\u00A2' }
        };
    }
}
