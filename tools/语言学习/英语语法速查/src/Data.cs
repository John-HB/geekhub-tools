using System.Collections.Generic;

namespace GrammarGuide
{
    internal static class RuleData
    {
        public const string ToolName = "英语语法速查";

        public static List<GrammarRule> Items()
        {
            List<GrammarRule> list = new List<GrammarRule>();
            AddRange(list, "时态",
                R("一般现在时", "动词原形；主语为第三人称单数时动词加 -s/-es。表示习惯、客观事实、普遍真理。常配 always、usually、every day。", "She walks to school every day. Water boils at 100°C under standard pressure."),
                R("一般过去时", "一般动词用过去式；be 动词用 was/were。表示过去某一时间发生的动作或状态。常配 yesterday、last week、in 2020。", "They visited the museum last Sunday."),
                R("一般将来时", "will/shall + 动词原形，或 be going to + 动词原形。will 多表预测、临时决定；be going to 多表计划或明显迹象。", "I will call you tonight. Look at the dark clouds; it is going to rain."),
                R("过去将来时", "would/should + 动词原形，或 was/were going to + 动词原形。表示从过去某一时间看将要发生的动作。", "He said that he would come back the next day."),
                R("现在进行时", "am/is/are + doing。表示此刻正在发生或当前阶段持续进行的动作；come、go、leave 等可用于表示按计划即将发生。", "They are discussing the plan now. We are leaving for Beijing tomorrow."),
                R("过去进行时", "was/were + doing。表示过去某时刻正在进行的动作，常作为另一过去动作的背景。", "While I was reading, the phone rang."),
                R("现在完成时", "have/has + 过去分词。强调过去动作对现在的影响或持续到现在；常与 already、just、yet、so far 连用。", "She has finished her homework. I have lived here for ten years."),
                R("过去完成时", "had + 过去分词。表示在过去某一时间或动作之前已经完成，即“过去的过去”。", "By the time we arrived, the film had started."),
                R("现在完成进行时", "have/has + been + doing。表示从过去某时开始并持续到现在、可能仍继续的动作，强调持续时间和过程。", "It has been raining all morning."),
                R("将来完成时", "will/shall have + 过去分词；或 be to have + 过去分词。表示到将来某一时间之前将要完成。", "By next Friday, we will have completed the project."));

            AddRange(list, "语态",
                R("被动语态", "be + 过去分词；时态变化体现在 be 上。动作承受者作主语，动作执行者可由 by 引出。", "The bridge was built in 1998. The problem is being discussed."),
                R("get 型被动", "get + 过去分词，强调状态变化或结果；get angry、get hurt 等也可视为系动词结构。", "He got hurt in the accident. The window got broken."),
                R("使役结构 have/get sth done", "have/get + 宾语 + 过去分词，表示“让某事由别人做”或“遭遇某事”。", "I had my hair cut yesterday. She got her wallet stolen."));

            AddRange(list, "非谓语动词",
                R("动词不定式", "to + 动词原形；疑问词后 to 可接动词原形。可作主语、宾语、定语、状语和宾补；注意 plan to do、want sb to do。", "To learn a language takes practice. He decided to leave."),
                R("动名词", "动词 -ing 形式起名词作用，可作主语、宾语和表语。enjoy、avoid、finish、mind 等后接动名词。", "Swimming is good exercise. She enjoys reading novels."),
                R("现在分词", "动词 -ing 形式起形容词或副词作用，可表主动或进行；其短语作状语时需注意逻辑主语。", "The running boy is my brother. Walking along the road, I met an old friend."),
                R("过去分词", "规则动词加 -ed，不规则动词需记忆。可表被动或完成，作定语、状语、宾补等。", "The broken window needs repair. Given more time, I could do better."),
                R("独立主格结构", "名词/代词 + 非谓语动词（或形容词、副词、介词短语），在句中作状语，有自己的逻辑主语。", "Weather permitting, we will go camping. He came in, his face covered with snow."),
                R("with 复合结构", "with + 宾语 + 宾补（doing、done、to do、形容词、副词或介词短语），可作状语或定语。", "With the work finished, we went home. He slept with the light on."),
                R("感官/使役动词宾补", "see、hear、watch、notice、feel、let、make、have 等后用不带 to 的不定式表全过程；被动语态中要还原 to。", "I saw him cross the street. He was made to apologize."));

            AddRange(list, "从句",
                R("主语从句", "that、whether、what、who、when、why、how 等引导从句作主语。that 只起连接作用，不充当成分。", "What he said surprised us. That he passed the exam is true."),
                R("宾语从句", "及物动词、介词或某些形容词后可接 that、wh-、whether/if 从句；从句通常使用陈述语序。", "I know that he is honest. She asked me where I lived."),
                R("表语从句", "be 动词后接 that、whether、as if、what 等从句，说明主语的身份、内容或状态。", "The problem is that we lack money. It looks as if it will rain."),
                R("同位语从句", "that 从句作 fact、news、idea、hope、evidence 等名词的同位语，说明其具体内容；区别于定语从句。", "The news that our team won excited everyone."),
                R("定语从句关系代词", "who 指人，which 指物，that 指人或物，whose 表所属。关系词在从句中作主语、宾语或定语。", "The man who called you is my uncle. This is the book that I bought."),
                R("定语从句关系副词", "where、when、why 分别在从句中作地点、时间和原因状语，常可替换为“介词 + which”。", "This is the house where I was born. I remember the day when we met."),
                R("限制性与非限制性定语从句", "限制性从句限定所指对象，不加逗号；非限制性从句补充信息，加逗号且不用 that。", "Students who study hard will improve. My brother, who lives in Shanghai, is a doctor."),
                R("时间状语从句", "when、while、as、before、after、since、until、as soon as 等引导。主将从现：主句将来时，从句用现在时表将来。", "I will call you when I arrive. While she was cooking, I was cleaning."),
                R("原因状语从句", "because 语气最强，直接回答 why；since 表已知原因；as 表明显原因；for 是并列连词，补充说明理由。", "He stayed home because he was ill. As it was late, we took a taxi."),
                R("条件状语从句", "if、unless、provided/providing that、as long as 等引导。if 从句不用 will 表将来，通常用一般现在时。", "If it rains tomorrow, we will stay indoors. You may go unless it rains."));

            AddRange(list, "虚拟语气",
                R("与现在事实相反的虚拟", "if 从句用一般过去时（be 常用 were）；主句用 would/should/could/might + 动词原形。", "If I were you, I would accept the offer."),
                R("与过去事实相反的虚拟", "if 从句用 had + 过去分词；主句用 would/should/could/might have + 过去分词。", "If you had studied harder, you would have passed the test."),
                R("与将来事实可能相反的虚拟", "if 从句用一般过去时、should + 动词原形或 were to + 动词原形；主句用 would + 动词原形。", "If it should rain tomorrow, we would postpone the match."),
                R("wish / if only 后的虚拟", "对现在虚拟用一般过去时；对过去虚拟用 had done；对将来愿望用 would/could + 动词原形。", "I wish I knew the answer. If only I had listened to your advice."),
                R("建议、要求、命令类虚拟", "suggest、insist、demand、order、require、advise 等表示建议要求时，宾语从句用 should + 动词原形，should 可省略；be 动词用原形。", "He suggested that we (should) start early. It is required that all members be present."));

            AddRange(list, "倒装",
                R("否定词前置引起倒装", "never、seldom、hardly、not until、no sooner...than、not only 等置于句首时，部分倒装，即把助动词、be 或情态动词提到主语前。", "Never have I seen such a beautiful view. No sooner had he left than it began to rain."),
                R("only + 状语前置", "only 修饰状语从句或副词并置于句首时，主句部分倒装。", "Only when I got home did I realize my mistake."),
                R("so / neither / nor 引导的倒装", "so + 助动词/be/情态动词 + 主语，表示“也一样”；neither/nor + 相应词 + 主语，表示“也不”。", "She likes music, and so do I. He cannot swim, neither can his sister."),
                R("虚拟条件省略 if", "if 条件句中有 were、had 或 should 时，可省略 if 并把 were、had、should 提到主语前。", "Were I you, I would not go. Had I known earlier, I would have helped."));

            AddRange(list, "主谓一致",
                R("语法一致原则", "主语为单数，谓语用单数；主语为复数，谓语用复数。介词短语插在主语和谓语之间时不改变主语的单复数。", "The list of names is on the desk. The students are ready."),
                R("意义一致原则", "集体名词 family、team、class、police 等可据语境视为整体或成员；news、physics 等形式复数但常接单数动词。", "My family is large. My family are watching TV now. The news is surprising."),
                R("就近原则", "either...or、neither...nor、not only...but also 连接两个主语时，谓语通常与最近的主语一致。", "Either you or he is responsible. Not only the students but also the teacher was late."),
                R("each 等词作主语", "each、every、no 以及 every/each/no + 单数名词 + and + 同类单数名词作主语时，谓语用单数。", "Every boy and every girl has a book. Each of us has a duty."),
                R("the number of 与 a number of", "the number of + 复数名词作主语，中心词是 number，谓语用单数；a number of + 复数名词，中心词是名词，谓语用复数。", "The number of students is increasing. A number of students are absent today."));

            AddRange(list, "比较与倍数",
                R("比较级与最高级", "两者比较用“比较级 + than”；三者及以上比较用“the + 最高级 + 范围”。much、even、far 可修饰比较级。", "This book is more interesting than that one. It is the tallest building in the city."),
                R("as...as 结构", "肯定用 as + 原级 + as；否定用 not as/so + 原级 + as，表示“不如……”。", "He is as tall as his father. This task is not so difficult as it seems."),
                R("the + 比较级..., the + 比较级...", "表示“越……，就越……”，两个分句中形容词/副词比较级分别置于主语前后。", "The harder you work, the greater progress you will make."),
                R("倍数表达", "常用“倍数 + as...as”或“倍数 + the + 名词 + of”；比较级表倍数时用“倍数 + 比较级 + than”。", "This room is twice as large as that one. This bridge is three times longer than the old one."));

            AddRange(list, "情态动词",
                R("must 与 have to", "must 多表说话人认为必须或强烈推断；have to 多表客观需要。mustn't 表示“禁止”，don't have to 表示“不必”。", "You mustn't smoke here. You don't have to get up early tomorrow."),
                R("should 与 ought to", "都表建议、义务或合理预期；ought to 语气稍正式。should have done 表示本该做但未做。", "You should see a doctor. You ought to have warned me earlier."),
                R("may/might 与 can/could", "may/might 常表许可或可能；can 常表能力或客观可能；could 可表过去能力、委婉请求或推测。", "May I come in? She might be at home. Could you help me?"));

            AddRange(list, "强调与省略",
                R("It is/was...that 强调句", "强调主语、宾语或状语时用 It is/was + 被强调部分 + that/who + 其他成分；强调人可用 who/whom。", "It was Tom who broke the window. It was in 2010 that we met."),
                R("do/does/did 强调谓语", "在肯定句中，用 do/does/did + 动词原形强调动作确实发生，通常译为“确实、真的”。", "I do like this song. She did finish the work on time."),
                R("状语从句的省略", "当主从句主语一致且从句含 be 动词时，可省略主语和 be；常见 while、when、if、although、unless 等引导。", "While (I was) walking home, I met a friend. If (you are) asked, answer politely."));

            AddRange(list, "连接与介词",
                R("because、since、as、for", "because 直接说明原因；since 表已知或显而易见的原因；as 语气较弱；for 为并列连词，用于补充理由。", "Because it was raining, we stayed home. Since you are busy, I will go alone."),
                R("although、though、while", "都可表“虽然、尽管”，不能与 but 在同一句中直接连用；though 还可用于句末表“不过”。", "Although he is old, he is energetic. It is hard work; I enjoy it, though."),
                R("unless 与 if...not", "unless 表示“除非”，相当于 if...not，但语气更强。主句为将来时，unless 从句通常用一般现在时。", "You will fail unless you work hard. Don't leave unless I tell you to."),
                R("despite 与 in spite of", "都是介词短语，后接名词、代词或动名词，不接完整句子；表让步时可用 although。", "Despite the rain, they continued. In spite of being tired, she kept working."));

            AddRange(list, "基本句型",
                R("there be 句型", "there be 表示“某处有某物”，be 与最近的主语保持数的一致；时态和疑问/否定变化体现在 be 上。", "There is a book on the desk. There are two windows in the room."),
                R("it 作形式主语", "不定式、动名词或 that 从句作较长主语时，可用 it 作形式主语，把真正主语后移。常用 It is + adj./n. + to do/that...。", "It is important to learn English. It is a pity that you cannot come."));
            return list;
        }

        private static GrammarRule R(string title, string explanation, string example)
        {
            return new GrammarRule { Title = title, Explanation = explanation, Example = example };
        }

        private static void AddRange(List<GrammarRule> list, string group, params GrammarRule[] rules)
        {
            foreach (GrammarRule r in rules) { r.Group = group; list.Add(r); }
        }
    }
}
