using System;
using System.Globalization;

namespace SciCalc
{
    internal class CalcException : Exception
    {
        public CalcException(string msg) : base(msg) { }
    }

    // 递归下降求值器：支持 + - * / % ^ 括号、sin/cos/tan/sqrt/ln/log/abs、pi/e
    internal static class Evaluator
    {
        public static string Eval(string expr, bool degreeMode)
        {
            var p = new Parser(expr, degreeMode);
            double v = p.ParseExpr();
            p.Skip();
            if (p.Pos < expr.Length) throw new CalcException("位置 " + (p.Pos + 1) + "：多余字符 \"" + expr[p.Pos] + "\"");
            if (double.IsNaN(v)) return "结果未定义 (NaN)";
            if (double.IsPositiveInfinity(v)) return "结果为无穷大 (+∞)";
            if (double.IsNegativeInfinity(v)) return "结果为负无穷大 (-∞)";
            return v.ToString("G10", CultureInfo.InvariantCulture);
        }
    }

    internal class Parser
    {
        readonly string _s;
        readonly bool _deg;
        public int Pos { get; private set; }

        public Parser(string s, bool deg) { _s = s; _deg = deg; Pos = 0; }

        public void Skip() { while (Pos < _s.Length && _s[Pos] == ' ') Pos++; }

        public double ParseExpr()
        {
            double v = ParseTerm();
            while (true)
            {
                Skip();
                if (Pos >= _s.Length) break;
                char c = _s[Pos];
                if (c != '+' && c != '-') break;
                Pos++;
                double r = ParseTerm();
                v = c == '+' ? v + r : v - r;
            }
            return v;
        }

        double ParseTerm()
        {
            double v = ParsePow();
            while (true)
            {
                Skip();
                if (Pos >= _s.Length) break;
                char c = _s[Pos];
                if (c != '*' && c != '/' && c != '%') break;
                Pos++;
                double r = ParsePow();
                if (c == '*') v = v * r;
                else if (c == '/') v = v / r;
                else v = v % r;
            }
            return v;
        }

        double ParsePow()
        {
            double v = ParseUnary();
            Skip();
            if (Pos < _s.Length && _s[Pos] == '^')
            {
                Pos++;
                double r = ParsePow();
                v = Math.Pow(v, r);
            }
            return v;
        }

        double ParseUnary()
        {
            Skip();
            if (Pos < _s.Length && _s[Pos] == '-') { Pos++; return -ParseUnary(); }
            if (Pos < _s.Length && _s[Pos] == '+') { Pos++; return ParseUnary(); }
            return ParseAtom();
        }

        double ParseAtom()
        {
            Skip();
            if (Pos >= _s.Length) throw new CalcException("表达式不完整");
            if (_s[Pos] == '(')
            {
                Pos++;
                double v = ParseExpr();
                Skip();
                if (Pos >= _s.Length || _s[Pos] != ')') throw new CalcException("缺少右括号");
                Pos++;
                return v;
            }
            int start = Pos;
            while (Pos < _s.Length && (char.IsLetter(_s[Pos]) || _s[Pos] == '_')) Pos++;
            if (Pos > start)
            {
                string name = _s.Substring(start, Pos - start).ToLowerInvariant();
                if (name == "pi") return Math.PI;
                if (name == "e") return Math.E;
                double arg;
                Skip();
                if (Pos < _s.Length && _s[Pos] == '(')
                {
                    Pos++;
                    arg = ParseExpr();
                    Skip();
                    if (Pos >= _s.Length || _s[Pos] != ')') throw new CalcException("缺少右括号");
                    Pos++;
                }
                else
                    arg = ParseUnary();
                switch (name)
                {
                    case "sin": return Math.Sin(Conv(arg));
                    case "cos": return Math.Cos(Conv(arg));
                    case "tan": return Math.Tan(Conv(arg));
                    case "sqrt": return Math.Sqrt(arg);
                    case "ln": return Math.Log(arg);
                    case "log": return Math.Log10(arg);
                    case "abs": return Math.Abs(arg);
                    default: throw new CalcException("未知函数：" + name);
                }
            }
            start = Pos;
            while (Pos < _s.Length && (char.IsDigit(_s[Pos]) || _s[Pos] == '.')) Pos++;
            if (Pos == start) throw new CalcException("位置 " + (Pos + 1) + "：无法识别的字符 \"" + _s[Pos] + "\"");
            double num;
            if (!double.TryParse(_s.Substring(start, Pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out num))
                throw new CalcException("位置 " + (start + 1) + "：数字格式错误");
            return num;
        }

        double Conv(double x) { return _deg ? x * Math.PI / 180.0 : x; }
    }
}
