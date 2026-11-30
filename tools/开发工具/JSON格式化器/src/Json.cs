using System;
using System.Collections.Generic;
using System.Text;

namespace JsonFormatterTool
{
    // JSON 值模型（手写解析器专用）
    public abstract class JsonValue { }

    public sealed class JsonObject : JsonValue
    {
        // 用 List 保存键值对，保持文档中的原始键顺序
        public readonly List<KeyValuePair<string, JsonValue>> Items = new List<KeyValuePair<string, JsonValue>>();
    }

    public sealed class JsonArray : JsonValue
    {
        public readonly List<JsonValue> Items = new List<JsonValue>();
    }

    public sealed class JsonString : JsonValue { public string Value; }

    // 数字保留原始文本，序列化时原样输出，避免 double 往返丢精度
    public sealed class JsonNumber : JsonValue { public string Raw; }

    public sealed class JsonBool : JsonValue { public bool Value; }

    public sealed class JsonNull : JsonValue { }

    public class JsonParseException : Exception
    {
        public readonly int Line;
        public readonly int Column;
        public JsonParseException(string message, int line, int column)
            : base(string.Format("第 {0} 行第 {1} 列：{2}", line, column, message))
        {
            Line = line;
            Column = column;
        }
    }

    public static class Json
    {
        public static JsonValue Parse(string text) { return new Parser(text).ParseRoot(); }

        public static string Stringify(JsonValue root, int indent)
        {
            var sb = new StringBuilder();
            WriteValue(root, sb, indent, 0);
            return sb.ToString();
        }

        static void WriteValue(JsonValue v, StringBuilder sb, int indent, int depth)
        {
            if (v is JsonNull) { sb.Append("null"); return; }
            if (v is JsonBool) { sb.Append(((JsonBool)v).Value ? "true" : "false"); return; }
            if (v is JsonNumber) { sb.Append(((JsonNumber)v).Raw); return; }
            if (v is JsonString) { WriteString(((JsonString)v).Value, sb); return; }
            if (v is JsonArray) { WriteArray((JsonArray)v, sb, indent, depth); return; }
            WriteObject((JsonObject)v, sb, indent, depth);
        }

        static void WriteObject(JsonObject o, StringBuilder sb, int indent, int depth)
        {
            if (o.Items.Count == 0) { sb.Append("{}"); return; }
            bool pretty = indent > 0;
            string pad = pretty ? new string(' ', indent * (depth + 1)) : "";
            string closePad = pretty ? new string(' ', indent * depth) : "";
            sb.Append('{');
            if (pretty) sb.Append('\n');
            for (int i = 0; i < o.Items.Count; i++)
            {
                sb.Append(pad);
                WriteString(o.Items[i].Key, sb);
                sb.Append(pretty ? ": " : ":");
                WriteValue(o.Items[i].Value, sb, indent, depth + 1);
                if (i < o.Items.Count - 1) sb.Append(',');
                if (pretty) sb.Append('\n');
            }
            sb.Append(closePad).Append('}');
        }

        static void WriteArray(JsonArray a, StringBuilder sb, int indent, int depth)
        {
            if (a.Items.Count == 0) { sb.Append("[]"); return; }
            bool pretty = indent > 0;
            string pad = pretty ? new string(' ', indent * (depth + 1)) : "";
            string closePad = pretty ? new string(' ', indent * depth) : "";
            sb.Append('[');
            if (pretty) sb.Append('\n');
            for (int i = 0; i < a.Items.Count; i++)
            {
                sb.Append(pad);
                WriteValue(a.Items[i], sb, indent, depth + 1);
                if (i < a.Items.Count - 1) sb.Append(',');
                if (pretty) sb.Append('\n');
            }
            sb.Append(closePad).Append(']');
        }

        // 中文等非 ASCII 字符按原文输出，不做 \uXXXX 转义；仅转义引号、反斜杠和控制字符
        static void WriteString(string s, StringBuilder sb)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        sealed class Parser
        {
            readonly string s;
            int pos;
            int line = 1;
            int col = 1;

            public Parser(string text) { s = text ?? ""; }

            char Cur { get { return pos < s.Length ? s[pos] : '\0'; } }

            void Advance()
            {
                if (s[pos] == '\n') { line++; col = 1; }
                else col++;
                pos++;
            }

            void SkipWs()
            {
                while (pos < s.Length && (s[pos] == ' ' || s[pos] == '\t' || s[pos] == '\r' || s[pos] == '\n')) Advance();
            }

            public JsonValue ParseRoot()
            {
                SkipWs();
                if (pos >= s.Length) throw new JsonParseException("内容为空，期望一个 JSON 值", line, col);
                JsonValue v = ParseValue();
                SkipWs();
                if (pos < s.Length)
                    throw new JsonParseException("JSON 文档结束后仍有多余内容（顶层只允许一个值）", line, col);
                return v;
            }

            JsonValue ParseValue()
            {
                SkipWs();
                if (pos >= s.Length) throw new JsonParseException("期望一个值，但已到达文本末尾", line, col);
                char c = s[pos];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return new JsonString { Value = ParseString() };
                if (c == 't') { ParseLiteral("true"); return new JsonBool { Value = true }; }
                if (c == 'f') { ParseLiteral("false"); return new JsonBool { Value = false }; }
                if (c == 'n') { ParseLiteral("null"); return new JsonNull(); }
                if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                throw new JsonParseException(string.Format("无法识别的字符 '{0}'，期望对象、数组、字符串、数字、true、false 或 null", c), line, col);
            }

            void ParseLiteral(string lit)
            {
                int startLine = line, startCol = col;
                for (int i = 0; i < lit.Length; i++)
                {
                    if (pos >= s.Length || s[pos] != lit[i])
                        throw new JsonParseException(string.Format("无效字面量，期望 \"{0}\"", lit), startLine, startCol);
                    Advance();
                }
            }

            JsonValue ParseNumber()
            {
                int start = pos;
                if (Cur == '-') Advance();
                if (Cur == '0')
                {
                    Advance();
                    if (Cur >= '0' && Cur <= '9')
                        throw new JsonParseException("数字前导 0 之后不能再跟数字", line, col);
                }
                else if (Cur >= '1' && Cur <= '9')
                {
                    while (Cur >= '0' && Cur <= '9') Advance();
                }
                else
                {
                    throw new JsonParseException("无效数字：缺少整数部分", line, col);
                }
                if (Cur == '.')
                {
                    Advance();
                    if (!(Cur >= '0' && Cur <= '9')) throw new JsonParseException("小数点后缺少数字", line, col);
                    while (Cur >= '0' && Cur <= '9') Advance();
                }
                if (Cur == 'e' || Cur == 'E')
                {
                    Advance();
                    if (Cur == '+' || Cur == '-') Advance();
                    if (!(Cur >= '0' && Cur <= '9')) throw new JsonParseException("指数符号后缺少数字", line, col);
                    while (Cur >= '0' && Cur <= '9') Advance();
                }
                return new JsonNumber { Raw = s.Substring(start, pos - start) };
            }

            string ParseString()
            {
                Advance(); // 跳过开头的引号
                var sb = new StringBuilder();
                while (true)
                {
                    if (pos >= s.Length) throw new JsonParseException("字符串未闭合（缺少结束引号 \"）", line, col);
                    char c = s[pos];
                    if (c == '"') { Advance(); return sb.ToString(); }
                    if (c == '\\')
                    {
                        int escLine = line, escCol = col;
                        Advance();
                        if (pos >= s.Length) throw new JsonParseException("转义序列不完整", escLine, escCol);
                        char e = s[pos];
                        switch (e)
                        {
                            case '"': sb.Append('"'); Advance(); break;
                            case '\\': sb.Append('\\'); Advance(); break;
                            case '/': sb.Append('/'); Advance(); break;
                            case 'b': sb.Append('\b'); Advance(); break;
                            case 'f': sb.Append('\f'); Advance(); break;
                            case 'n': sb.Append('\n'); Advance(); break;
                            case 'r': sb.Append('\r'); Advance(); break;
                            case 't': sb.Append('\t'); Advance(); break;
                            case 'u':
                                Advance();
                                sb.Append((char)ReadHex4());
                                break;
                            default:
                                throw new JsonParseException(string.Format("无效的转义字符 '\\{0}'，合法的有 \" \\ / b f n r t u", e), escLine, escCol);
                        }
                    }
                    else if (c < 0x20)
                    {
                        throw new JsonParseException("字符串中包含未转义的控制字符", line, col);
                    }
                    else
                    {
                        sb.Append(c);
                        Advance();
                    }
                }
            }

            int ReadHex4()
            {
                int v = 0;
                for (int i = 0; i < 4; i++)
                {
                    int d = HexVal(Cur);
                    if (d < 0) throw new JsonParseException("\\u 之后需要 4 位十六进制数字", line, col);
                    v = v * 16 + d;
                    Advance();
                }
                return v;
            }

            static int HexVal(char c)
            {
                if (c >= '0' && c <= '9') return c - '0';
                if (c >= 'a' && c <= 'f') return c - 'a' + 10;
                if (c >= 'A' && c <= 'F') return c - 'A' + 10;
                return -1;
            }

            JsonValue ParseObject()
            {
                var obj = new JsonObject();
                Advance(); // {
                SkipWs();
                if (Cur == '}') { Advance(); return obj; }
                while (true)
                {
                    SkipWs();
                    if (pos >= s.Length) throw new JsonParseException("对象未闭合，期望 \"}\"", line, col);
                    if (s[pos] != '"') throw new JsonParseException("对象的键必须是字符串（期望 \"）", line, col);
                    string key = ParseString();
                    SkipWs();
                    if (Cur != ':') throw new JsonParseException("期望冒号 ':'", line, col);
                    Advance();
                    JsonValue v = ParseValue();
                    obj.Items.Add(new KeyValuePair<string, JsonValue>(key, v));
                    SkipWs();
                    if (pos >= s.Length) throw new JsonParseException("对象未闭合，期望 \"}\"", line, col);
                    if (Cur == ',') { Advance(); continue; }
                    if (Cur == '}') { Advance(); return obj; }
                    throw new JsonParseException("期望逗号 ',' 或右花括号 '}'", line, col);
                }
            }

            JsonValue ParseArray()
            {
                var arr = new JsonArray();
                Advance(); // [
                SkipWs();
                if (Cur == ']') { Advance(); return arr; }
                while (true)
                {
                    arr.Items.Add(ParseValue());
                    SkipWs();
                    if (pos >= s.Length) throw new JsonParseException("数组未闭合，期望 \"]\"", line, col);
                    if (Cur == ',') { Advance(); continue; }
                    if (Cur == ']') { Advance(); return arr; }
                    throw new JsonParseException("期望逗号 ',' 或右方括号 ']'", line, col);
                }
            }
        }
    }
}
