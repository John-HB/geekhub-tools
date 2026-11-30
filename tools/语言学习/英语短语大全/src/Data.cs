using System;
using System.Collections.Generic;
using System.IO;

namespace LanguageLookup
{
    public static class Data
    {
        public static readonly ToolConfig Config = new ToolConfig
        {
            Title = "英语短语大全",
            FolderName = "英语短语大全",
            Hint = "输入英文短语、中文含义或使用场景",
            CategoryLabel = "使用场景",
            ColumnTitles = new string[] { "短语", "中文含义", "使用场景" },
            ColumnWidths = new int[] { 190, 300, 150 },
            FieldLabels = new string[] { "中文含义", "英文例句", "使用场景" },
            ShowCategoryTabs = false,
            CategoryTabs = new string[0],
            PrimaryFilterLabel = "场景",
            SecondaryFilterLabel = ""
        };

        public static Entry[] Load()
        {
            const string raw = @"a piece of cake|非常容易的事|The final exam was a piece of cake.|学习工作
all of a sudden|突然|All of a sudden, the lights went out.|日常交流
as a matter of fact|事实上；其实|As a matter of fact, I have never been there.|日常交流
as far as I know|据我所知|As far as I know, the meeting is at nine.|日常交流
as soon as possible|尽快|Please reply as soon as possible.|学习工作
at first sight|乍一看；一见钟情|They fell in love at first sight.|日常交流
at the same time|同时|Do not talk and eat at the same time.|日常交流
back and forth|来回地|The pendulum swung back and forth.|学习工作
be good at|擅长|She is good at solving problems.|学习工作
be interested in|对……感兴趣|He is interested in Chinese history.|学习工作
be proud of|为……感到骄傲|We are proud of your progress.|日常交流
be used to|习惯于|I am used to getting up early.|学习工作
break the ice|打破僵局|A funny story helped break the ice.|社交沟通
bring up|提出；养育|She brought up an important question.|学习工作
by accident|偶然|I found the old photo by accident.|日常交流
by the way|顺便说一下|By the way, have you seen my keys?|日常交流
call off|取消|They called off the picnic because of rain.|旅行出行
care for|照顾；关心|She cared for her sick grandmother.|日常生活
catch up with|赶上|Walk faster so you can catch up with us.|学习工作
check in|办理登机或入住手续|We need to check in before noon.|旅行出行
check out|结账离开；查看|Please check out of the hotel by eleven.|旅行出行
come across|偶然遇到|I came across an interesting article.|学习工作
come up with|想出；提出|Can you come up with a better idea?|学习工作
compare with|与……比较|Compare your answer with the model answer.|学习工作
congratulate on|祝贺|I congratulated him on passing the exam.|社交沟通
deal with|处理；应对|This book deals with environmental problems.|学习工作
depend on|依靠；取决于|The result depends on your effort.|学习工作
die out|灭绝；逐渐消失|Some species may die out if we do not protect them.|社会自然
do one's best|尽某人最大努力|I will do my best to finish it today.|学习工作
draw a conclusion|得出结论|We cannot draw a conclusion without enough evidence.|学习工作
drop by|顺便拜访|Please drop by my office when you are free.|社交沟通
end up|最终成为；以……告终|We ended up staying at home.|日常交流
enjoy oneself|玩得开心|The children enjoyed themselves at the park.|日常生活
even if|即使|Even if it rains, we will go.|日常交流
ever since|从那时起|He has lived here ever since childhood.|日常交流
fall asleep|入睡|It took me a long time to fall asleep.|健康生活
fall behind|落后|Do not fall behind in your studies.|学习工作
far from|远离；远非|The town is far from the city.|旅行出行
figure out|弄明白；想出|I cannot figure out why the computer stopped.|学习工作
fill in|填写|Please fill in this form with your name.|学习工作
find out|查明；发现|We need to find out the truth.|日常交流
first of all|首先|First of all, let me introduce myself.|学习工作
for example|例如|Many people exercise, for example, by jogging.|学习工作
for instance|例如|Take this book, for instance.|学习工作
for the first time|第一次|She visited Beijing for the first time last year.|旅行出行
get along with|与……相处|I get along well with my classmates.|社交沟通
get away|离开；逃离|The thief tried to get away.|日常生活
get in touch with|与……取得联系|Please get in touch with me by email.|社交沟通
get on|上车；进展|How did you get on with your project?|日常交流
get rid of|摆脱；除去|We should get rid of bad habits.|健康生活
get to|到达；开始|What time did you get to school?|日常交流
give away|赠送；泄露|He gave away all his old books.|日常生活
give up|放弃|Do not give up easily.|学习工作
go ahead|前进；请便|Go ahead and open the box.|日常交流
go on|继续|Please go on with your story.|日常交流
go out|外出；（灯）熄灭|The lights went out at midnight.|日常生活
grow up|长大；成长|She grew up in a small village.|日常生活
hand in|上交|Please hand in your homework tomorrow.|学习工作
hang out|闲逛；聚会|We often hang out after school.|社交沟通
have a cold|感冒|I caught a cold and stayed in bed.|健康生活
have a good time|玩得开心|We had a good time at the party.|日常生活
have fun|玩得高兴|Have fun at the weekend!|日常交流
hear from|收到……的来信|I heard from an old friend yesterday.|社交沟通
help out|帮助解决困难|Can you help me out with this bag?|日常交流
hold on|等一下；坚持|Hold on a moment while I get my coat.|日常交流
in a hurry|匆忙地|She left in a hurry.|日常交流
in addition|另外|In addition, we need more time.|学习工作
in advance|提前|Please book the tickets in advance.|旅行出行
in charge of|负责|Who is in charge of this project?|学习工作
in common|共同点|The two brothers have little in common.|社交沟通
in danger|处于危险中|The wounded bird was in danger.|社会自然
in fact|实际上|In fact, the task is quite simple.|日常交流
in front of|在……前面|There is a garden in front of the house.|日常生活
in general|通常；大体上|In general, people prefer fair treatment.|学习工作
in order to|为了|We got up early in order to catch the train.|学习工作
in other words|换句话说|In other words, practice makes perfect.|学习工作
in public|公开地；在公众场合|She was nervous about speaking in public.|社交沟通
in surprise|惊讶地|He looked at me in surprise.|日常交流
in the end|最后；终于|In the end, we found the lost dog.|日常交流
in the future|在将来|I hope to travel more in the future.|日常生活
instead of|代替；而不是|Drink water instead of soda.|健康生活
keep an eye on|留意；照看|Please keep an eye on my luggage.|旅行出行
keep in touch|保持联系|Let us keep in touch after graduation.|社交沟通
keep on|继续|Keep on trying and you will improve.|学习工作
knock at|敲|Someone knocked at the door.|日常生活
laugh at|嘲笑|It is not polite to laugh at others.|社交沟通
lay the table|摆好餐具|Please help me lay the table for dinner.|日常生活
lead to|导致；通向|Hard work can lead to success.|学习工作
learn from|向……学习|We can learn from our mistakes.|学习工作
leave behind|留下；遗留|Do not leave your umbrella behind.|日常生活
look after|照顾|Can you look after my cat this weekend?|日常生活
look at|看|Look at the blackboard, please.|学习工作
look for|寻找|I am looking for my glasses.|日常生活
look forward to|期待|I look forward to hearing from you.|社交沟通
look into|调查|The police are looking into the case.|社会新闻
look like|看起来像|That cloud looks like a horse.|日常生活
look up|查阅；抬头看|You can look up the word in a dictionary.|学习工作
lose heart|丧失信心|Do not lose heart after one failure.|学习工作
make a difference|有影响；起作用|Small actions can make a big difference.|社会自然
make a living|谋生|She makes a living by selling flowers.|日常生活
make friends with|与……交朋友|He made friends with his new neighbors.|社交沟通
make progress|取得进步|You have made great progress this term.|学习工作
make sure|确保|Make sure the door is locked.|日常生活
make up one's mind|下定决心|She made up her mind to study abroad.|学习工作
meet with|遇到；会见|We met with some difficulties on the way.|日常交流
mix up|混淆|I often mix up the two names.|学习工作
no matter what|无论什么|No matter what happens, stay calm.|日常交流
no longer|不再|He no longer lives here.|日常交流
not only...but also|不仅……而且……|She speaks not only English but also French.|学习工作
on average|平均|On average, the journey takes forty minutes.|学习工作
on behalf of|代表|She accepted the prize on behalf of the team.|社交沟通
on business|出差|My father is away on business.|学习工作
on purpose|故意|He broke the window on purpose.|日常交流
on sale|出售；打折|These shoes are on sale today.|日常生活
on the other hand|另一方面|It is cheap; on the other hand, it is slow.|学习工作
on time|准时|Please arrive at the station on time.|旅行出行
once again|再一次|Let me explain it once again.|学习工作
once in a while|偶尔|We eat out once in a while.|日常生活
out of order|出故障；次序颠倒|The lift is out of order.|日常生活
over and over again|反复地|He read the text over and over again.|学习工作
pass away|去世|My grandfather passed away peacefully.|家庭生活
pay attention to|注意|Please pay attention to the road signs.|旅行出行
pay for|支付|How much did you pay for the bike?|日常生活
pick up|捡起；接人；学会|I picked up a few German phrases in Berlin.|旅行出行
play a part in|在……中起作用|Diet plays an important part in health.|健康生活
point out|指出|The teacher pointed out my mistake.|学习工作
put off|推迟|They put off the match because of the weather.|日常生活
put on|穿上；上演|Put on your coat before you go out.|日常生活
put up|搭建；张贴|They put up a tent by the lake.|户外活动
rather than|而不是|I would walk rather than take a bus.|日常交流
refer to|提到；参考|The word here refers to a kind of bird.|学习工作
rely on|依赖|Farmers rely on the weather.|社会自然
result in|导致|Careless driving may result in an accident.|安全生活
ring up|打电话|I will ring you up this evening.|日常交流
run out of|用完；耗尽|We have run out of milk.|日常生活
see off|为……送行|We went to the station to see him off.|旅行出行
set off|出发；引发|We set off at dawn for the mountain.|旅行出行
set up|建立；设立|They set up a small library in the village.|社会公益
show up|出现；露面|He did not show up for the meeting.|学习工作
shut down|关闭；停机|The factory was shut down last year.|社会新闻
sit down|坐下|Please sit down and make yourself at home.|日常交流
slow down|慢下来|The driver slowed down near the school.|交通安全
so far|到目前为止|So far, everything has gone well.|日常交流
sooner or later|迟早|You will succeed sooner or later.|学习工作
speak of|谈到|The report speaks of a growing problem.|学习工作
stand for|代表；象征|The dove stands for peace.|社会文化
stay up|熬夜|Do not stay up too late before an exam.|健康生活
stick to|坚持|Stick to your plan and keep practicing.|学习工作
stop doing sth|停止做某事|It stopped raining in the afternoon.|日常交流
such as|例如|I like outdoor activities, such as hiking and cycling.|日常生活
take away|拿走；带走|Take away your rubbish, please.|日常生活
take care of|照顾；处理|Please take care of these plants while I am away.|日常生活
take off|起飞；脱下|The plane took off on time.|旅行出行
take part in|参加|More students took part in the sports meeting.|学习工作
take place|发生|The story took place in a small town.|社会文化
think about|考虑|Think about the plan before you decide.|学习工作
think of|想起；认为|What do you think of the film?|日常交流
throw away|扔掉|Do not throw away useful things.|环保生活
try on|试穿|May I try on this jacket?|日常生活
turn down|调小；拒绝|Please turn down the music.|日常生活
turn into|变成|The water turned into ice.|社会自然
turn off|关掉|Remember to turn off the lights.|环保生活
turn on|打开|Can you turn on the radio?|日常生活
up to date|最新的|We need up-to-date information.|学习工作
used to do|过去常常做|I used to walk to school when I was young.|日常交流
wait for|等待|We are waiting for the bus.|旅行出行
wake up|醒来|I woke up early this morning.|日常生活
warn about|警告；提醒|The guide warned us about the steep path.|户外活动
watch out|小心|Watch out for the wet floor.|安全生活
work out|锻炼；解决|I work out three times a week.|健康生活
worry about|担心|Do not worry about the test too much.|健康生活
write down|写下|Write down the new words in your notebook.|学习工作
a few|一些；几个|I have a few questions to ask.|学习工作
a lot of|许多|There are a lot of books in the library.|学习工作
a number of|若干；许多|A number of students volunteered to help.|学习工作
above all|最重要的是|Above all, keep yourself safe.|安全生活
according to|根据|According to the map, the village is nearby.|旅行出行
add to|增加|The new bridge adds to the beauty of the city.|社会文化
agree with|同意；赞同|I agree with you on this point.|社交沟通
aim at|旨在；瞄准|The course aims at improving spoken English.|学习工作";
            var result = new List<Entry>();
            foreach (string line in raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = line.Split('|');
                if (p.Length < 4) throw new InvalidDataException("英语短语数据格式错误：" + line);
                result.Add(new Entry(p[0].Trim(), p[3].Trim(), p[1].Trim(), p[2].Trim(), p[3].Trim()));
            }
            return result.ToArray();
        }
    }
}
