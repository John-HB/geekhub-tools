using System;
using System.Collections.Generic;
using System.IO;

namespace LanguageLookup
{
    public static class Data
    {
        public static readonly ToolConfig Config = new ToolConfig
        {
            Title = "英语音标速查",
            FolderName = "英语音标速查",
            Hint = "输入音标、发音要点或例词",
            CategoryLabel = "类别",
            ColumnTitles = new string[] { "IPA 音标", "发音要点", "类别" },
            ColumnWidths = new int[] { 120, 390, 110 },
            FieldLabels = new string[] { "发音要点", "例词与读音", "记忆提示" },
            ShowCategoryTabs = true,
            CategoryTabs = new string[] { "全部", "元音", "辅音" },
            PrimaryFilterLabel = "",
            SecondaryFilterLabel = ""
        };

        public static Entry[] Load()
        {
            const string raw = @"iː|元音|长元音。嘴角向两侧展开，舌位高而前，发音较长。|see /siː/；tea /tiː/；machine /məˈʃiːn/|像微笑时发出的长音
ɪ|元音|短元音。口形比 iː 略松，舌位稍低，短促有力。|sit /sɪt/；ship /ʃɪp/；big /bɪɡ/|不要读成汉语的“衣”
e|元音|短元音。舌尖抵下齿，舌位前部稍高，嘴角自然。|bed /bed/；pen /pen/；ten /ten/|比普通话“诶”更紧
æ|元音|短元音。双唇向两侧展开，下巴下降，口形较大。|cat /kæt/；map /mæp/；bad /bæd/|介于“哎”和“爱”之间
ɑː|元音|长元音。口腔打开，舌身后缩，舌位低。|car /kɑː/；father /ˈfɑːðə/；start /stɑːt/|像看医生时说“啊”
ɒ|元音|短元音。英式发音中口形圆，舌位低而后。|hot /hɒt/；dog /dɒɡ/；box /bɒks/|美式常更接近 ɑ
ɔː|元音|长元音。双唇收圆并向前突出，舌位后部抬起。|law /lɔː/；door /dɔː/；thought /θɔːt/|保持圆唇并拖长
ʊ|元音|短元音。双唇略圆，舌位后部较高，发音短。|book /bʊk/；put /pʊt/；good /ɡʊd/|比 uː 更短、更松
uː|元音|长元音。双唇收圆，舌位后部高，发音较长。|food /fuːd/；blue /bluː/；two /tuː/|像圆唇发长“乌”
ʌ|元音|短元音。口形自然张开，舌位居中，短促。|cup /kʌp/；bus /bʌs/；love /lʌv/|不要卷舌，也不要读成“啊”
ɜː|元音|长元音。舌位居中，双唇自然，英式常带卷舌色彩。|bird /bɜːd/；work /wɜːk/；her /hɜː/|美式常写作 ɝ
ə|元音|弱读中央元音。口舌放松，最常用于非重读音节。|about /əˈbaʊt/；teacher /ˈtiːtʃə/；sofa /ˈsəʊfə/|最自然、最放松的轻音
eɪ|元音|双元音。从 e 滑向 ɪ，前一个成分较重。|day /deɪ/；name /neɪ/；cake /keɪk/|像从“诶”滑向“衣”
aɪ|元音|双元音。从 a 滑向 ɪ，口形由大变小。|my /maɪ/；time /taɪm/；bike /baɪk/|像“爱”的自然滑动
ɔɪ|元音|双元音。从 ɔ 滑向 ɪ，保持圆唇后逐渐展唇。|boy /bɔɪ/；noise /nɔɪz/；enjoy /ɪnˈdʒɔɪ/|先圆唇再展唇
əʊ|元音|双元音。英式从 ə 滑向 ʊ，美式常更接近 oʊ。|go /ɡəʊ/；home /həʊm/；show /ʃəʊ/|由自然口形滑向圆唇
aʊ|元音|双元音。从 a 滑向 ʊ，口形由大变小并收圆。|now /naʊ/；house /haʊs/；mouth /maʊθ/|像“傲”自然收圆
ɪə|元音|双元音。从 ɪ 滑向 ə，整体较轻。|ear /ɪə/；here /hɪə/；beer /bɪə/|英式常见，美式多带卷舌
eə|元音|双元音。从 e 滑向 ə，前一个成分清楚。|hair /heə/；care /keə/；chair /tʃeə/|英式常见，美式多带卷舌
ʊə|元音|双元音。从 ʊ 滑向 ə，圆唇逐渐放松。|tour /tʊə/；poor /pʊə/；sure /ʃʊə/|现代英式也常简化为 ɔː
p|辅音|双唇闭合，气流突然冲开，不振动声带。|pen /pen/；paper /ˈpeɪpə/；stop /stɒp/|清辅音，声带不振动
b|辅音|双唇闭合，气流冲开时声带振动。|book /bʊk/；bag /bæɡ/；job /dʒɒb/|浊辅音，可摸到喉部振动
t|辅音|舌尖抵住上齿龈，气流冲开，不振动声带。|tea /tiː/；table /ˈteɪbl/；cat /kæt/|清辅音，送气较明显
d|辅音|舌尖抵住上齿龈，气流冲开时声带振动。|dog /dɒɡ/；door /dɔː/；red /red/|浊辅音，不要读成汉语“得”
k|辅音|舌后部抬起抵住软腭，气流冲开，不振动声带。|cat /kæt/；key /kiː/；book /bʊk/|清辅音，送气较强
ɡ|辅音|舌后部抬起抵住软腭，气流冲开时声带振动。|go /ɡəʊ/；good /ɡʊd/；big /bɪɡ/|浊辅音，不要带太多尾音
f|辅音|上齿轻触下唇，气流从唇齿间摩擦通过，不振动声带。|fish /fɪʃ/；five /faɪv/；off /ɒf/|像轻声吹气
v|辅音|上齿轻触下唇，气流摩擦通过，同时振动声带。|very /ˈveri/；five /faɪv/；love /lʌv/|与 f 口形相同，但声带振动
θ|辅音|舌尖轻放在上下齿之间，气流从舌齿间通过，不振动声带。|think /θɪŋk/；three /θriː/；bath /bɑːθ/|不要读成 s
ð|辅音|舌尖轻放在上下齿之间，气流通过，同时振动声带。|this /ðɪs/；mother /ˈmʌðə/；they /ðeɪ/|与 θ 口形相似，但声带振动
s|辅音|舌尖靠近上齿龈，气流从窄缝摩擦通过，不振动声带。|sun /sʌn/；see /siː/；bus /bʌs/|清辅音，像蛇的嘶声
z|辅音|舌尖靠近上齿龈，气流摩擦通过，同时振动声带。|zoo /zuː/；zero /ˈzɪərəʊ/；is /ɪz/|与 s 口形相同，但声带振动
ʃ|辅音|舌面靠近上齿龈后部，双唇稍圆，气流摩擦，不振动声带。|ship /ʃɪp/；fish /fɪʃ/；English /ˈɪŋɡlɪʃ/|像“嘘”但不要拖太长
ʒ|辅音|舌位与 ʃ 相近，气流摩擦时声带振动。|measure /ˈmeʒə/；vision /ˈvɪʒn/；usually /ˈjuːʒuəli/|法语常见，英语中较少
h|辅音|气流从口腔和喉部之间通过，不振动声带，口形随后接元音。|house /haʊs/；he /hiː/；behind /bɪˈhaɪnd/|像轻轻哈气
tʃ|辅音|先阻塞后摩擦，双唇略圆，不振动声带。|chair /tʃeə/；China /ˈtʃaɪnə/；watch /wɒtʃ/|像“吃”但不要声带振动
dʒ|辅音|先阻塞后摩擦，双唇略圆，同时振动声带。|job /dʒɒb/；orange /ˈɒrɪndʒ/；bridge /brɪdʒ/|像“知”的起始，但声带振动
m|辅音|双唇闭合，气流从鼻腔通过，声带振动。|man /mæn/；mother /ˈmʌðə/；summer /ˈsʌmə/|闭唇哼鸣
n|辅音|舌尖抵住上齿龈，气流从鼻腔通过，声带振动。|no /nəʊ/；nine /naɪn/；sun /sʌn/|舌尖抵上齿龈
ŋ|辅音|舌后部抬起抵住软腭，气流从鼻腔通过，声带振动。|sing /sɪŋ/；English /ˈɪŋɡlɪʃ/；thank /θæŋk/|类似后鼻音“ng”
r|辅音|舌尖靠近上齿龈但不接触，舌身略收，声带振动。|red /red/；right /raɪt/；very /ˈveri/|美式常带明显卷舌
l|辅音|舌尖抵住上齿龈，气流从舌两侧通过，声带振动。|like /laɪk/；hello /həˈləʊ/；milk /mɪlk/|词首清晰，词尾可稍暗
j|辅音|舌前部靠近硬腭，气流快速通过，声带振动。|yes /jes/；you /juː/；yellow /ˈjeləʊ/|像很短的“衣”
w|辅音|双唇收圆，舌后部抬起，随后迅速滑向元音，声带振动。|we /wiː/；water /ˈwɔːtə/；window /ˈwɪndəʊ/|圆唇后立即放开
tr|辅音|传统教学音标。由 t 快速接 r，不振动声带。|tree /triː/；train /treɪn/；country /ˈkʌntri/|不要拆成两个明显音节
dr|辅音|传统教学音标。由 d 快速接 r，声带振动。|dream /driːm/；driver /ˈdraɪvə/；children /ˈtʃɪldrən/|与 tr 成对，注意清浊
ts|辅音|传统教学音标。由 t 接 s，不振动声带。|cats /kæts/；hats /hæts/；let us /ˈlet əs/ 的连读中可见|常见于名词复数或动词三单尾音
dz|辅音|传统教学音标。由 d 接 z，声带振动。|beds /bedz/；hands /hændz/；goods /ɡʊdz/|常见于浊音后的复数尾音";
            var result = new List<Entry>();
            foreach (string line in raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = line.Split('|');
                if (p.Length < 5) throw new InvalidDataException("音标数据格式错误：" + line);
                result.Add(new Entry(p[0].Trim(), p[1].Trim(), p[2].Trim(), p[3].Trim(), p[4].Trim()));
            }
            return result.ToArray();
        }
    }
}
