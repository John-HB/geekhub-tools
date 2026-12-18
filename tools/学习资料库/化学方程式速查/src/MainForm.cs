using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GeekHubTools;

internal static class Data
{
    public static List<RefItem> Load()
    {
        string raw =
        "酸碱反应\t盐酸与氢氧化钠\tHCl+NaOH→NaCl+H₂O\t水溶液常温\t放热，生成氯化钠和水。\n" +
        "酸碱反应\t硫酸与氢氧化钾\tH₂SO₄+2KOH→K₂SO₄+2H₂O\t水溶液\t生成可溶性硫酸钾。\n" +
        "酸碱反应\t硝酸与氢氧化钙\t2HNO₃+Ca(OH)₂→Ca(NO₃)₂+2H₂O\t水溶液\t酸碱中和，生成硝酸钙。\n" +
        "酸碱反应\t碳酸钙与盐酸\tCaCO₃+2HCl→CaCl₂+H₂O+CO₂↑\t稀盐酸\t固体逐渐溶解并产生无色气泡。\n" +
        "酸碱反应\t碳酸氢钠与盐酸\tNaHCO₃+HCl→NaCl+H₂O+CO₂↑\t水溶液\t产生气泡。\n" +
        "酸碱反应\t氢氧化铜与硫酸\tCu(OH)₂+H₂SO₄→CuSO₄+2H₂O\t稀硫酸\t蓝色沉淀溶解，溶液变蓝。\n" +
        "酸碱反应\t氢氧化铁与盐酸\tFe(OH)₃+3HCl→FeCl₃+3H₂O\t稀盐酸\t红褐色沉淀溶解，溶液呈黄色。\n" +
        "酸碱反应\t二氧化硫与氢氧化钠\tSO₂+2NaOH→Na₂SO₃+H₂O\t足量碱\t酸性氧化物与碱反应。\n" +
        "酸碱反应\t二氧化硫与少量氢氧化钠\tSO₂+NaOH→NaHSO₃\tNaOH 不足\t生成亚硫酸氢钠。\n" +
        "酸碱反应\t二氧化碳与石灰水\tCO₂+Ca(OH)₂→CaCO₃↓+H₂O\t澄清石灰水\t先出现白色沉淀。\n" +
        "酸碱反应\t氧化铝与氢氧化钠\tAl₂O₃+2NaOH→2NaAlO₂+H₂O\t熔融或浓碱条件\t两性氧化物与强碱反应。\n" +
        "酸碱反应\t氢氧化铝与盐酸\tAl(OH)₃+3HCl→AlCl₃+3H₂O\t适量酸\t白色沉淀溶解。\n" +
        "酸碱反应\t氢氧化铝与氢氧化钠\tAl(OH)₃+NaOH→NaAlO₂+2H₂O\t强碱溶液\t体现氢氧化铝两性。\n" +
        "酸碱反应\t氨气与氯化氢\tNH₃+HCl→NH₄Cl\t气体接触\t产生大量白烟。\n" +
        "沉淀反应\t硝酸银与盐酸\tAgNO₃+HCl→AgCl↓+HNO₃\t稀溶液\t生成不溶于稀硝酸的白色沉淀。\n" +
        "沉淀反应\t氯化钡与硫酸\tBaCl₂+H₂SO₄→BaSO₄↓+2HCl\t稀溶液\t生成不溶于稀酸的白色沉淀。\n" +
        "沉淀反应\t氯化钡与硫酸钠\tBaCl₂+Na₂SO₄→BaSO₄↓+2NaCl\t水溶液\t白色沉淀生成。\n" +
        "沉淀反应\t硫酸铜与氢氧化钠\tCuSO₄+2NaOH→Cu(OH)₂↓+Na₂SO₄\t水溶液\t生成蓝色絮状沉淀。\n" +
        "沉淀反应\t氯化铁与氢氧化钠\tFeCl₃+3NaOH→Fe(OH)₃↓+3NaCl\t水溶液\t生成红褐色沉淀。\n" +
        "沉淀反应\t硫酸亚铁与氢氧化钠\tFeSO₄+2NaOH→Fe(OH)₂↓+Na₂SO₄\t隔绝空气\t白色沉淀迅速变灰绿、红褐。\n" +
        "沉淀反应\t氯化镁与氢氧化钠\tMgCl₂+2NaOH→Mg(OH)₂↓+2NaCl\t水溶液\t生成白色沉淀。\n" +
        "沉淀反应\t碳酸钠与氯化钙\tNa₂CO₃+CaCl₂→CaCO₃↓+2NaCl\t水溶液\t硬水软化相关反应。\n" +
        "沉淀反应\t硫酸铜与氯化钡\tCuSO₄+BaCl₂→BaSO₄↓+CuCl₂\t水溶液\t生成白色沉淀。\n" +
        "沉淀反应\t硝酸银与溴化钠\tAgNO₃+NaBr→AgBr↓+NaNO₃\t避光\t生成淡黄色溴化银沉淀。\n" +
        "沉淀反应\t硝酸银与碘化钾\tAgNO₃+KI→AgI↓+KNO₃\t避光\t生成黄色碘化银沉淀。\n" +
        "沉淀反应\t醋酸铅与硫化氢\tPb(CH₃COO)₂+H₂S→PbS↓+2CH₃COOH\t酸性条件\t黑色硫化铅沉淀。\n" +
        "沉淀反应\t氯化银与溴化钠\t2AgCl+2NaBr→2AgBr+2NaCl\t离子平衡转化\t沉淀转化与溶度积有关。\n" +
        "沉淀反应\t溴化银与碘化钾\t2AgBr+2KI→2AgI+2KBr\t离子平衡转化\t黄色 AgI 可替代淡黄色 AgBr。\n" +
        "氧化还原\t氢气还原氧化铜\tH₂+CuO→Cu+H₂O\t加热\t黑色固体变红，生成水珠。\n" +
        "氧化还原\t一氧化碳还原氧化铁\t3CO+Fe₂O₃→2Fe+3CO₂\t高温\t红棕色粉末变黑，炼铁原理。\n" +
        "氧化还原\t铝热反应\t2Al+Fe₂O₃→2Fe+Al₂O₃\t高温并引燃\t放出大量热，生成铁和氧化铝。\n" +
        "氧化还原\t镁与氧气\t2Mg+O₂→2MgO\t点燃\t发出耀眼白光，生成白色固体。\n" +
        "氧化还原\t钠与氧气\t4Na+O₂→2Na₂O\t常温\t钠表面变暗。\n" +
        "氧化还原\t铜与氧气\t2Cu+O₂→2CuO\t加热\t红色铜变黑色氧化铜。\n" +
        "氧化还原\t锌与稀盐酸\tZn+2HCl→ZnCl₂+H₂↑\t稀盐酸\t产生无色气泡。\n" +
        "氧化还原\t铁与稀硫酸\tFe+H₂SO₄→FeSO₄+H₂↑\t稀硫酸\t产生气泡，溶液变浅绿。\n" +
        "氧化还原\t铝与稀盐酸\t2Al+6HCl→2AlCl₃+3H₂↑\t稀盐酸\t产生气泡。\n" +
        "氧化还原\t铜与稀硝酸\t3Cu+8HNO₃(稀)→3Cu(NO₃)₂+2NO↑+4H₂O\t加热\t无色 NO 在空气中变红棕。\n" +
        "氧化还原\t碳与浓硝酸\tC+4HNO₃(浓)→CO₂↑+4NO₂↑+2H₂O\t加热\t生成红棕气体。\n" +
        "氧化还原\t高锰酸钾制氧\t2KMnO₄→K₂MnO₄+MnO₂+O₂↑\t加热\t固体部分变绿，产生氧气。\n" +
        "氧化还原\t氯酸钾制氧\t2KClO₃→2KCl+3O₂↑\tMnO₂ 催化、加热\t产生氧气。\n" +
        "氧化还原\t氯气与氢气\tH₂+Cl₂→2HCl\t光照或点燃\t苍白色火焰，生成有刺激性气体。\n" +
        "氧化反应\t硫燃烧\tS+O₂→SO₂\t点燃\t蓝紫色火焰，生成有刺激性气味气体。\n" +
        "氧化反应\t磷燃烧\t4P+5O₂→2P₂O₅\t点燃\t产生大量白烟。\n" +
        "氧化反应\t氢气燃烧\t2H₂+O₂→2H₂O\t点燃\t淡蓝色火焰。\n" +
        "氧化反应\t一氧化碳燃烧\t2CO+O₂→2CO₂↑\t点燃\t蓝色火焰。\n" +
        "氧化反应\t乙醇燃烧\tC₂H₅OH+3O₂→2CO₂+3H₂O\t点燃\t完全燃烧生成二氧化碳和水。\n" +
        "氧化反应\t甲烷燃烧\tCH₄+2O₂→CO₂+2H₂O\t点燃\t蓝色火焰。\n" +
        "氧化反应\t乙烯燃烧\tC₂H₄+3O₂→2CO₂+2H₂O\t点燃\t火焰明亮并伴黑烟。\n" +
        "氧化反应\t葡萄糖氧化\tC₆H₁₂O₆+6O₂→6CO₂+6H₂O\t缓慢氧化\t释放能量。\n" +
        "氧化反应\t铁生锈\t4Fe+3O₂+6H₂O→4Fe(OH)₃\t水和氧气共同作用\t铁锈主要成分通常写作水合氧化铁。\n" +
        "氧化反应\t铝的钝化\tAl 表面形成致密 Al₂O₃ 膜\t常温浓硫酸或浓硝酸\t不是生成可溶性硫酸铝或硝酸铝。\n" +
        "氧化反应\t二氧化硫氧化\t2SO₂+O₂→2SO₃\t催化剂、加热\t接触法制硫酸关键步骤。\n" +
        "氧化反应\t二氧化氮溶于水\t3NO₂+H₂O→2HNO₃+NO\t水溶液\t生成硝酸和无色 NO。\n" +
        "氧化反应\t一氧化氮氧化\t2NO+O₂→2NO₂\t常温\t无色气体变红棕色。\n" +
        "氧化反应\t浓硫酸与铜\tCu+2H₂SO₄(浓)→CuSO₄+SO₂↑+2H₂O\t加热\t生成红棕有毒气体。\n" +
        "有机反应\t乙烯与溴水\tCH₂=CH₂+Br₂→CH₂Br-CH₂Br\t常温\t溴水褪色，发生加成。\n" +
        "有机反应\t乙烯与氢气\tCH₂=CH₂+H₂→CH₃CH₃\tNi 催化、加热\t发生加成反应。\n" +
        "有机反应\t乙烯与水\tCH₂=CH₂+H₂O→CH₃CH₂OH\t催化剂、加热加压\t工业制乙醇。\n" +
        "有机反应\t乙烯聚合\tnCH₂=CH₂→[-CH₂-CH₂-]ₙ\t引发剂\t生成聚乙烯。\n" +
        "有机反应\t乙炔与溴水\tCH≡CH+2Br₂→CHBr₂-CHBr₂\t足量溴水\t溴水褪色。\n" +
        "有机反应\t乙醇与钠\t2C₂H₅OH+2Na→2C₂H₅ONa+H₂↑\t常温\t产生氢气。\n" +
        "有机反应\t乙醇氧化\t2CH₃CH₂OH+O₂→2CH₃CHO+2H₂O\tCu/Ag 催化、加热\t生成乙醛。\n" +
        "有机反应\t乙醇与氢溴酸\tCH₃CH₂OH+HBr→CH₃CH₂Br+H₂O\t加热\t生成溴乙烷。\n" +
        "有机反应\t乙酸与乙醇酯化\tCH₃COOH+C₂H₅OH⇌CH₃COOC₂H₅+H₂O\t浓硫酸、加热\t生成有香味的乙酸乙酯。\n" +
        "有机反应\t乙酸与碳酸钠\t2CH₃COOH+Na₂CO₃→2CH₃COONa+H₂O+CO₂↑\t水溶液\t产生气泡，证明乙酸酸性强于碳酸。\n" +
        "有机反应\t苯与液溴\tC₆H₆+Br₂→C₆H₅Br+HBr\tFeBr₃ 催化\t发生取代，不是加成。\n" +
        "有机反应\t苯与氢气\tC₆H₆+3H₂→C₆H₁₂\tNi 催化、加热\t生成环己烷。\n" +
        "有机反应\t甲苯硝化\tC₆H₅CH₃+3HNO₃→C₆H₂(NO₂)₃CH₃+3H₂O\t浓硫酸催化、加热\t生成三硝基甲苯。\n" +
        "有机反应\t皂化反应\t油脂+NaOH→甘油+高级脂肪酸钠\t碱性、加热\t生成肥皂和甘油。\n" +
        "其他反应\t电解水\t2H₂O→2H₂↑+O₂↑\t通电\t氢氧体积比约为2:1。\n" +
        "其他反应\t碳酸钙分解\tCaCO₃→CaO+CO₂↑\t高温\t生成生石灰和二氧化碳。\n" +
        "其他反应\t氧化钙与水\tCaO+H₂O→Ca(OH)₂\t常温\t放出大量热。\n" +
        "其他反应\t氢氧化钙与二氧化碳\tCa(OH)₂+CO₂→CaCO₃↓+H₂O\t水溶液\t澄清石灰水变浑浊。\n" +
        "其他反应\t氯化铵受热分解\tNH₄Cl→NH₃↑+HCl↑\t加热\t冷却后两种气体又可化合。\n" +
        "其他反应\t硫酸铜晶体受热\tCuSO₄·5H₂O→CuSO₄+5H₂O↑\t加热\t蓝色晶体变白色粉末。\n" +
        "其他反应\t钠与水\t2Na+2H₂O→2NaOH+H₂↑\t水\t剧烈反应并产生气泡。\n" +
        "其他反应\t硅与氢氧化钠\tSi+2NaOH+H₂O→Na₂SiO₃+2H₂↑\t热浓碱\t产生氢气。\n" +
        "其他反应\t二氧化硅与氢氟酸\tSiO₂+4HF→SiF₄↑+2H₂O\t氢氟酸\t玻璃被腐蚀。\n" +
        "其他反应\t二氧化硅与碳\tSiO₂+2C→Si+2CO↑\t高温\t粗硅制备。\n" +
        "其他反应\t氮气与氢气\tN₂+3H₂⇌2NH₃\t高温高压催化剂\t可逆反应，工业合成氨。\n" +
        "其他反应\t氯化氢溶于水\tHCl(g)→H⁺+Cl⁻\t水\t形成盐酸。\n" +
        "其他反应\t氨气溶于水\tNH₃+H₂O⇌NH₃·H₂O⇌NH₄⁺+OH⁻\t水\t氨水显碱性。\n" +
        "其他反应\t氯化铁水解\tFeCl₃+3H₂O⇌Fe(OH)₃+3HCl\t加热促进水解\t配制溶液时常加少量酸抑制水解。\n";
        List<RefItem> result = new List<RefItem>();
        foreach (string line in raw.Split('\n'))
        {
            string[] p = line.Split('\t');
            if (p.Length < 4) continue;
            result.Add(new RefItem(p[0], p[1], p[2], p[3]));
        }
        return result;
    }
}

internal sealed class MainForm : ReferenceForm
{
    public MainForm() : base("化学方程式速查", "化学方程式速查", "常见无机反应与有机反应方程式", Data.Load()) { try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { } UiSkin.Skin(this); }
}
