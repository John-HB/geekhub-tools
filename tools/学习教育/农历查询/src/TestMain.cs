using System;
using System.Text;

namespace LunarQuery
{
    // 控制台锚点自检（不随 GUI 发布）
    static class TestMain
    {
        static void Check(DateTime solar, string expect)
        {
            var ld = LunarCore.FromSolarSimple(solar);
            string got = ld.Full;
            bool ok = got == expect;
            if (!ok) Console.WriteLine("FAIL  " + solar.ToString("yyyy-MM-dd") + "  期望=" + expect + "  实际=" + got);
            else Console.WriteLine("PASS  " + solar.ToString("yyyy-MM-dd") + "  " + got);
        }

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Check(new DateTime(2024, 2, 10), "甲辰年（龙）正月初一");
            Check(new DateTime(2025, 1, 29), "乙巳年（蛇）正月初一");
            Check(new DateTime(2000, 1, 1), "己卯年（兔）冬月廿五");
            Check(new DateTime(1949, 10, 1), "己丑年（牛）八月初十");
            Console.WriteLine("----");
            var back = LunarCore.ToSolar(2024, 1, false, 1);
            Console.WriteLine("反查 甲辰年正月初一 => " + back.ToString("yyyy-MM-dd") + (back == new DateTime(2024, 2, 10) ? " PASS" : " FAIL"));
            var leap = LunarCore.ToSolar(2023, 2, true, 1);
            var lv = LunarCore.FromSolarSimple(leap);
            Console.WriteLine("反查 癸卯年闰二月初一 => " + leap.ToString("yyyy-MM-dd") + " 校验=" + lv.Full);
            var f1 = LunarCore.Festival(new DateTime(2024, 2, 10));
            Console.WriteLine("2024-02-10 节日 = " + (f1 ?? "无"));
            var f2 = LunarCore.Festival(new DateTime(2024, 9, 17));
            Console.WriteLine("2024-09-17 节日 = " + (f2 ?? "无") + " （期望：中秋节）");
            Console.WriteLine("DONE");
            return 0;
        }
    }
}
