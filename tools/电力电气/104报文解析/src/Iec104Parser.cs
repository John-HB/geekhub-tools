using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Iec104Parser
{
    // 解析结果的一条字段
    public class Field { public string Name, Value, Note; public Field(string n, string v, string note) { Name = n; Value = v; Note = note; } }

    // 一帧的解析结果
    public class ParsedFrame
    {
        public int Index;
        public string RawHex;
        public string FrameType;      // I / S / U
        public string Summary;
        public List<Field> Fields = new List<Field>();
        public string Error;
    }

    public static class Parser
    {
        // 从文本提取所有 68 开头的 APDU（支持空格/逗号/换行/中文符号分隔的 hex）
        public static List<ParsedFrame> ParseText(string text)
        {
            var result = new List<ParsedFrame>();
            if (string.IsNullOrEmpty(text)) return result;
            byte[] all = HexExtract(text);
            int i = 0, idx = 0;
            while (i < all.Length)
            {
                if (all[i] != 0x68) { i++; continue; }
                if (i + 1 >= all.Length) break;
                int len = all[i + 1];
                if (len > 253 || i + 2 + len > all.Length) { i++; continue; }  // 长度不合法，跳过
                byte[] apdu = new byte[2 + len];
                Array.Copy(all, i, apdu, 0, apdu.Length);
                result.Add(ParseApdu(apdu, ++idx));
                i += apdu.Length;
            }
            return result;
        }

        // 把任意文本里的十六进制字节抠出来（忽略非hex字符）
        private static byte[] HexExtract(string text)
        {
            var list = new List<byte>();
            var sb = new StringBuilder();
            foreach (char c in text)
            {
                if (Uri.IsHexDigit(c)) sb.Append(c);
                else Flush(sb, list);
            }
            Flush(sb, list);
            return list.ToArray();
        }
        private static void Flush(StringBuilder sb, List<byte> list)
        {
            if (sb.Length == 0) return;
            // 奇数个hex字符：丢弃最后一个（避免把多个报文粘连时错位）
            int n = sb.Length / 2;
            for (int i = 0; i < n; i++)
                list.Add(byte.Parse(sb.ToString(i * 2, 2), NumberStyles.HexNumber));
            sb.Clear();
        }

        public static ParsedFrame ParseApdu(byte[] a, int index)
        {
            var f = new ParsedFrame { Index = index };
            var sb = new StringBuilder();
            foreach (var b in a) sb.Append(b.ToString("X2")).Append(' ');
            f.RawHex = sb.ToString().TrimEnd();
            try
            {
                if (a.Length < 6) throw new Exception("APDU 太短（至少要 6 字节）");
                if (a[0] != 0x68) throw new Exception("启动字符不是 68");
                f.Fields.Add(new Field("启动字符", "68H", "APDU 起始"));
                f.Fields.Add(new Field("APDU 长度", a[1].ToString(), "控制域4字节 + ASDU长度"));

                byte c1 = a[2], c2 = a[3], c3 = a[4], c4 = a[5];
                if ((c1 & 0x01) == 0)
                {
                    f.FrameType = "I";
                    int ns = (c1 << 8 | c2) >> 1;
                    int nr = (c3 << 8 | c4) >> 1;
                    f.Summary = string.Format("I帧  N(S)={0}  N(R)={1}", ns, nr);
                    f.Fields.Add(new Field("帧类型", "I 格式（信息传输）", "携带 ASDU"));
                    f.Fields.Add(new Field("控制域", string.Format("{0:X2} {1:X2} {2:X2} {3:X2}", c1, c2, c3, c4), ""));
                    f.Fields.Add(new Field("发送序号 N(S)", ns.ToString(), "本帧序号"));
                    f.Fields.Add(new Field("接收序号 N(R)", nr.ToString(), "期望收到的下一帧"));
                    if (a.Length > 6) ParseAsdu(a, f);
                }
                else if ((c1 & 0x03) == 0x01)
                {
                    f.FrameType = "S";
                    int nr = (c3 << 8 | c4) >> 1;
                    f.Summary = string.Format("S帧  N(R)={0}", nr);
                    f.Fields.Add(new Field("帧类型", "S 格式（监视确认）", "不带 ASDU"));
                    f.Fields.Add(new Field("控制域", string.Format("{0:X2} {1:X2} {2:X2} {3:X2}", c1, c2, c3, c4), "固定 01 00"));
                    f.Fields.Add(new Field("接收序号 N(R)", nr.ToString(), "确认已收到的 I 帧"));
                }
                else if ((c1 & 0x03) == 0x03)
                {
                    f.FrameType = "U";
                    string u = UName(c1);
                    f.Summary = "U帧  " + u;
                    f.Fields.Add(new Field("帧类型", "U 格式（无编号控制）", "链路控制"));
                    f.Fields.Add(new Field("控制域", string.Format("{0:X2} {1:X2} {2:X2} {3:X2}", c1, c2, c3, c4), ""));
                    f.Fields.Add(new Field("控制功能", u, ""));
                }
                else throw new Exception("无法识别的控制域");
            }
            catch (Exception ex) { f.Error = ex.Message; }
            return f;
        }

        private static string UName(byte c1)
        {
            switch (c1)
            {
                case 0x07: return "STARTDT act 启动数据传输-激活";
                case 0x0B: return "STARTDT con 启动数据传输-确认";
                case 0x13: return "STOPDT act 停止数据传输-激活";
                case 0x1B: return "STOPDT con 停止数据传输-确认";
                case 0x43: return "TESTFR act 测试帧-激活";
                case 0x83: return "TESTFR con 测试帧-确认";
                default: return "未知 U 功能（" + c1.ToString("X2") + "）";
            }
        }

        private static void ParseAsdu(byte[] a, ParsedFrame f)
        {
            int p = 6;
            int typeId = a[p++];
            int vsq = a[p++];
            int sq = (vsq >> 7) & 1;
            int count = vsq & 0x7F;
            string typeName = TypeName(typeId);
            f.Fields.Add(new Field("类型标识 TypeID", string.Format("{0} ({1})", typeId, typeName), TypeDesc(typeId)));
            f.Fields.Add(new Field("可变结构限定词 VSQ", string.Format("0x{0:X2}", vsq), string.Format("{0}个对象，地址{1}", count, sq == 1 ? "连续" : "非连续")));
            if (p + 1 >= a.Length) throw new Exception("ASDU 缺少传送原因");
            int cot = a[p] | (a[p + 1] << 8); p += 2;
            f.Fields.Add(new Field("传送原因 COT", cot.ToString(), CotName(cot & 0x3F)));
            if (p + 1 >= a.Length) throw new Exception("ASDU 缺少公共地址");
            int coa = a[p] | (a[p + 1] << 8); p += 2;
            f.Fields.Add(new Field("公共地址 COA", coa.ToString(), "站地址"));

            f.Summary += string.Format("  |  TypeID={0} {1}  COT={2}  对象={3}", typeId, typeName, cot, count);

            // 逐个信息对象（这里只解析第一个，避免复杂类型长度推算出错；多对象时给出数量提示）
            if (count > 0 && p < a.Length)
            {
                int ioa = a[p] | (a[p + 1] << 8) | (a[p + 2] << 16); p += 3;
                f.Fields.Add(new Field("信息对象地址 IOA", string.Format("0x{0:X6}", ioa), "第一个对象"));
                ParseElement(a, p, typeId, f);
            }
            if (count > 1) f.Fields.Add(new Field("说明", "本 ASDU 含 " + count + " 个对象", "此处仅展示第一个"));
        }

        // 按类型解析信息元素（值 + 品质 + 时标）
        private static void ParseElement(byte[] a, int p, int typeId, ParsedFrame f)
        {
            int remain = a.Length - p;
            if (remain <= 0) return;
            // 带时标的类型：末尾 7 字节 CP56Time2a
            bool timed = IsTimed(typeId);
            int timeStart = timed ? a.Length - 7 : -1;

            switch (typeId)
            {
                case 1: case 3:  // 单点/双点遥信
                case 30: case 31:
                    {
                        int v = a[p] & 0xFF;
                        f.Fields.Add(new Field("状态值", typeId == 1 || typeId == 30 ? (v == 1 ? "合(1)" : "分(0)") : ((v & 0x03) == 1 ? "合(1)" : ((v & 0x03) == 2 ? "分(2)" : "非法/中间态")), "0x" + v.ToString("X2")));
                        p++;
                        if (p < a.Length && !(timed && p >= timeStart)) f.Fields.Add(new Field("品质描述 QDS", "0x" + a[p].ToString("X2"), Qds(a[p])));
                        break;
                    }
                case 9: case 11: case 13:  // 归一化/标度化/浮点遥测
                case 35: case 36: case 37:
                    {
                        if (p + 2 > a.Length) break;
                        string val;
                        if (typeId == 9 || typeId == 35)
                        {
                            short n = (short)(a[p] | (a[p + 1] << 8));
                            val = n.ToString() + " (归一化 NVA)";
                        }
                        else if (typeId == 11 || typeId == 36)
                        {
                            short s = (short)(a[p] | (a[p + 1] << 8));
                            val = s.ToString() + " (标度化 SVA)";
                        }
                        else
                        {
                            float fl = BitConverter.ToSingle(new byte[] { a[p], a[p + 1], a[p + 2], a[p + 3] }, 0);
                            val = fl.ToString("F4") + " (短浮点)";
                        }
                        f.Fields.Add(new Field("测量值", val, ""));
                        p += (typeId == 13 || typeId == 37) ? 4 : 2;
                        if (p < a.Length && !(timed && p >= timeStart)) f.Fields.Add(new Field("品质描述 QDS", "0x" + a[p].ToString("X2"), Qds(a[p])));
                        break;
                    }
                case 15: case 38:  // 累计量
                    if (p + 4 <= a.Length)
                    {
                        uint cnt = (uint)(a[p] | (a[p + 1] << 8) | (a[p + 2] << 16) | (a[p + 3] << 24));
                        f.Fields.Add(new Field("累计量", cnt.ToString(), "计数器读数"));
                    }
                    break;
                case 45: case 46:  // 单点/双点命令
                    if (p < a.Length)
                    {
                        int sco = a[p];
                        string sel = (sco & 0x80) != 0 ? "选择" : "执行";
                        string act = (sco & 0x03) == 1 ? "合" : ((sco & 0x03) == 2 ? "分" : "未知");
                        f.Fields.Add(new Field("命令限定词 SCO/DCO", "0x" + sco.ToString("X2"), sel + " - " + act));
                    }
                    break;
                case 100:  // 总召唤
                    if (p < a.Length) f.Fields.Add(new Field("召唤限定词 QOI", a[p].ToString(), a[p] == 0 ? "各组召唤" : "组号 " + a[p]));
                    break;
                case 103:  // 时钟同步
                    break;
                default:
                    f.Fields.Add(new Field("信息元素", "原始 " + remain + " 字节", "该类型未做专用解析"));
                    break;
            }
            if (timed && timeStart >= 0 && timeStart + 7 <= a.Length)
            {
                byte[] tb = new byte[7];
                Array.Copy(a, timeStart, tb, 0, 7);
                f.Fields.Add(new Field("时标 CP56Time2a", Hex(tb), FormatTime(tb)));
            }
        }

        private static bool IsTimed(int t)
        {
            return (t >= 30 && t <= 41) || (t >= 58 && t <= 62) || t == 104 || t == 107;
        }
        private static string Hex(byte[] b) { var s = new StringBuilder(); foreach (var x in b) s.Append(x.ToString("X2")).Append(' '); return s.ToString().TrimEnd(); }

        private static string FormatTime(byte[] t)
        {
            int ms = t[0] | (t[1] << 8);
            if (ms > 59999) return "毫秒越界";
            int min = t[2] & 0x3F, hour = t[3] & 0x1F, day = t[4] & 0x1F, month = t[5] & 0x0F, year = t[6] & 0x7F;
            return string.Format("20{0:D2}-{1:D2}-{2:D2} {3:D2}:{4:D2}:{5:D2}.{6:D3}", year, month, day, hour, min, ms / 1000, ms % 1000);
        }

        private static string Qds(byte b)
        {
            var l = new List<string>();
            if ((b & 0x80) != 0) l.Add("IV无效");
            if ((b & 0x10) != 0) l.Add("NT不刷新");
            if ((b & 0x08) != 0) l.Add("SB取代");
            if ((b & 0x04) != 0) l.Add("BL闭锁");
            if ((b & 0x02) != 0) l.Add("EX超范围");
            if ((b & 0x01) != 0) l.Add("OV溢出");
            return l.Count == 0 ? "品质正常" : string.Join(" ", l.ToArray());
        }

        private static string TypeName(int id)
        {
            switch (id)
            {
                case 1: return "M_SP_NA_1"; case 2: return "M_SP_TA_1"; case 3: return "M_DP_NA_1"; case 4: return "M_DP_TA_1";
                case 9: return "M_ME_NA_1"; case 11: return "M_ME_NB_1"; case 13: return "M_ME_NC_1"; case 15: return "M_IT_NA_1";
                case 21: return "M_ME_ND_1";
                case 30: return "M_SP_TB_1"; case 31: return "M_DP_TB_1"; case 35: return "M_ME_TD_1"; case 36: return "M_ME_TE_1"; case 37: return "M_ME_TF_1"; case 38: return "M_IT_TB_1";
                case 45: return "C_SC_NA_1"; case 46: return "C_DC_NA_1"; case 48: return "C_SE_NC_1"; case 50: return "C_SE_NC_1";
                case 70: return "M_EI_NA_1"; case 100: return "C_IC_NA_1"; case 101: return "C_CI_NA_1"; case 103: return "C_CS_NA_1"; case 104: return "C_TS_NA_1"; case 105: return "C_RP_NA_1";
                default: return "未知/扩展类型";
            }
        }
        private static string TypeDesc(int id)
        {
            if (id == 1 || id == 30) return "单点遥信" + (id == 30 ? "（带时标SOE）" : "");
            if (id == 3 || id == 31) return "双点遥信" + (id == 31 ? "（带时标）" : "");
            if (id == 9 || id == 11 || id == 13 || id == 35 || id == 36 || id == 37) return "遥测" + (id == 13 || id == 37 ? "（短浮点）" : "");
            if (id == 15 || id == 38) return "累计量/遥脉";
            if (id == 45 || id == 46) return "遥控命令";
            if (id == 100) return "总召唤命令";
            if (id == 103) return "时钟同步命令";
            if (id == 70) return "初始化结束";
            return "";
        }
        private static string CotName(int c)
        {
            switch (c)
            {
                case 1: return "周期/循环"; case 2: return "背景扫描"; case 3: return "突发/自发"; case 4: return "初始化";
                case 5: return "请求/被请求"; case 6: return "激活"; case 7: return "激活确认"; case 8: return "停止激活";
                case 9: return "停止激活确认"; case 10: return "激活终止"; case 20: return "响应站召唤";
                default: return c >= 21 && c <= 36 ? "响应分组召唤" : (c >= 37 && c <= 40 ? "响应累计量召唤" : "其他");
            }
        }
    }
}
