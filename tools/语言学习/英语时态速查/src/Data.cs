using System.Collections.Generic;

namespace TenseGuide
{
    internal static class TenseData
    {
        public const string ToolName = "英语时态速查";

        public static List<TenseItem> Items()
        {
            return new List<TenseItem>
            {
                T("现在时", "一般现在时", "动词原形；第三人称单数用动词 -s/-es；be 动词用 am/is/are；疑问/否定借助 do/does。", "always, usually, often, every day, on Sundays；客观真理与习惯", "She walks to work every day. The earth moves around the sun."),
                T("过去时", "一般过去时", "动词过去式；be 动词用 was/were；疑问/否定借助 did + 动词原形。", "yesterday, last night/week/year, in 2020, ago；过去某时", "They visited their grandparents last weekend."),
                T("将来时", "一般将来时", "will/shall + 动词原形；be going to + 动词原形；be to do；be about to do。", "tomorrow, next week/month/year, in the future；soon", "I will call you tomorrow. We are going to visit Shanghai next week."),
                T("过去将来时", "一般过去将来时", "would/should + 动词原形；was/were going to + 动词原形；was/were to do。", "从过去某时看：the next day, the following week, soon", "He said that he would come back the next day. We were going to leave."),
                T("现在时", "现在进行时", "am/is/are + doing（现在分词）。", "now, at the moment, at present；look!, listen!；当前阶段", "They are discussing the plan now. We are staying with my aunt this week."),
                T("过去时", "过去进行时", "was/were + doing（现在分词）。", "at that time/moment, at eight yesterday, at this time last year；过去某刻", "I was reading a novel at nine last night."),
                T("将来时", "将来进行时", "will/shall be + doing。", "this time tomorrow, at eight tomorrow evening；将来某时正在", "This time tomorrow, we will be flying over the Pacific."),
                T("过去将来时", "过去将来进行时", "would/should be + doing。", "从过去看：at that time the next day；the following morning", "He said that at ten the next morning he would be attending a meeting."),
                T("现在时", "现在完成时", "have/has + 过去分词。", "already, just, yet, ever, never, so far, up to now, since, for；对现在的影响或持续", "She has finished her homework. I have lived here for five years."),
                T("过去时", "过去完成时", "had + 过去分词。", "by, by the end of, before, when, as soon as + 过去时间；过去的过去", "By the time we arrived, the film had already started."),
                T("将来时", "将来完成时", "will/shall have + 过去分词。", "by, by the end of, by the time + 将来时间；到将来某时已完成", "By next Friday, we will have completed the project."),
                T("过去将来时", "过去将来完成时", "would/should have + 过去分词。", "by the time/date + 从过去看的将来时间；到过去将来某时已完成", "He told us that by the end of July he would have graduated."),
                T("现在时", "现在完成进行时", "have/has been + doing。", "for, since, all day/morning/week；how long；持续到现在且可能继续", "It has been raining all morning. I have been learning English for three years."),
                T("过去时", "过去完成进行时", "had been + doing。", "for, since, before, by + 过去时间；持续到过去某时", "He had been working for two hours before he took a break."),
                T("将来时", "将来完成进行时", "will/shall have been + doing。", "by + 将来时间，后常接 for + 时间段；持续到将来某时", "By next month, I will have been working here for ten years."),
                T("过去将来时", "过去将来完成进行时", "would/should have been + doing。", "by the time + 从过去看的将来时间，后接 for + 时间段", "He said that by June he would have been teaching there for twenty years.")
            };
        }

        private static TenseItem T(string group, string name, string structure, string markers, string example)
        {
            return new TenseItem { Group = group, Name = name, Structure = structure, Markers = markers, Example = example };
        }
    }
}
