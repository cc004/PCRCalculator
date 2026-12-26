using System.Reflection;
using Elements;
using Elements.Battle;
using OfficeOpenXml;
using PCRCaculator.Guild;
using Rng = UnityEngine.Random;
using Rule = PCRCaculator.Guild.GuildRandomSpecialData;

internal static class RandomSheetCheck
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;

    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    internal static void Run(AttackAction action)
    {
        var prior = BattleManager.OnCallRandom;
        var state = Rng.state;
        int counter = BattleManager.randomCounter;
        var game = MyGameCtrl.Instance;
        var main = PCRCaculator.MainManager.Instance;
        try
        {
            var settings = new GuildRandomData();
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData { isGuildBattle = true, randomData = settings } };
            PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
            CheckSheet(action, settings);
        }
        finally
        {
            MyGameCtrl.Instance = game;
            PCRCaculator.MainManager.Instance = main;
            Rng.state = state;
            BattleManager.randomCounter = counter;
            BattleManager.OnCallRandom = prior;
        }
    }

    private static ExcelPackage RoundTrip(List<RandomData> rows)
    {
        using var package = new ExcelPackage();
        typeof(ExcelHelper.ExcelHelper).GetMethod("WriteRandomSheet", Hidden)!.Invoke(null, new object[] { package, rows });
        return new ExcelPackage(new MemoryStream(package.GetAsByteArray()));
    }

    internal static void CheckSettlement(List<RandomData> rows)
    {
        using var saved = RoundTrip(rows);
        var sheet = saved.Workbook.Worksheets["随机判定"];
        Check(sheet.Cells[6, 21].Text == "全局设置" && sheet.Cells[7, 21].Text == "按帧指定" &&
            sheet.Cells[7, 22].GetValue<int>() == 417 && sheet.Cells[7, 23].GetValue<int>() == 1, "settlement provenance");
        using var filtered = RoundTrip(new() { rows[0], rows[4] });
        var missing = filtered.Workbook.Worksheets["随机判定"];
        Check(missing.Cells[4, 17].Value is true && missing.Cells[4, 21].Value == null &&
            missing.Cells[4, 22].Value == null && missing.Cells[4, 23].Value == null, "missing pre-roll is not inferred");
    }

    internal static void CheckCriticalRows(List<RandomData> rows)
    {
        using var saved = RoundTrip(rows);
        var sheet = saved.Workbook.Worksheets["随机判定"];
        Check(sheet.Cells[2, 10].Text == "状态" && !sheet.Cells[3, 10].Merge && sheet.Column(10).Width >= 50 &&
            Enumerable.Range(11, 5).All(c => sheet.Column(c).Hidden) && !sheet.Column(16).Hidden &&
            sheet.Cells[2, 16].Text == "seed" && sheet.Cells[2, 22].Text == "暴击规则匹配帧" &&
            sheet.Cells[2, 23].Text == "暴击规则序号", "unmerged status and stable column positions");
        Check(sheet.Cells[3, 21].Text == "自然判定" && sheet.Cells[3, 23].Value == null, "natural source");
        foreach (int line in new[] { 4, 5 })
            Check(sheet.Cells[line, 2].GetValue<int>() == 400 && sheet.Cells[line, 18].GetValue<int>() == 2 &&
                sheet.Cells[line, 21].Text == "按帧指定" && sheet.Cells[line, 22].GetValue<int>() == 417 &&
                sheet.Cells[line, 23].GetValue<int>() == 2, "draw frame, decision frame and last winning rule");
        Check(sheet.Cells[4, 17].Value is true && sheet.Cells[5, 17].Value is false, "effective critical outcomes");
        Check(sheet.Cells[6, 21].Text == "指定判定" && sheet.Cells[6, 23].GetValue<int>() == 1, "first rule");
    }

    private static void CheckSheet(AttackAction action, GuildRandomData settings)
    {
        var rows = new List<RandomData>();
        BattleManager.OnCallRandom = rows.Add;
        var publish = typeof(BattleManager).GetMethod("RecordCritical", Hidden)!
            .CreateDelegate<Action<RandomData, bool, int>>();
        publish(new RandomData { type = 0, randomResult = 830, targetResult = .519, currentSeed = 8128 }, true, 1);
        publish(new RandomData { type = 1, randomResult = 0, targetResult = 1 }, false, 2);
        rows.Add(new RandomData { type = 0, randomResult = 0, targetResult = 0 });
        rows.Add(new RandomData { type = RandomData.RandomShake, randomResult = 177 });
        // Produce real accuracy and DOT events. The raw dodge sample loses
        // against 100% dodge, and the DOT sample passes a 200% threshold.
        var actor = new UnitCtrl { MainSkillIdList = new() { 1040012 } };
        var part = new Target();
        var skill = new Skill { SkillId = 1040012 };
        var rule = new Rule { sourceNum = Rule.UnitType.ALLPLAYER, targetNum = Rule.UnitType.ALLPLAYER,
            sourceSkillNum = Rule.skillNameType.SKILL1, sourceSkillType = Rule.skillType.ATK,
            resuleType = Rule.ResultType.FORCE_ACC };
        settings.randomSpecialDatas = new() { rule };
        var judge = typeof(AttackActionBase).GetMethod("judgeMiss", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Rng.InitState(8128);
        var miss = (bool)judge.Invoke(action, new object[] { part, actor, 0, null, skill, 0f, null,
            AttackActionBase.eAttackType.PHYSICAL })!;
        rule.sourceSkillType = Rule.skillType.SLIP_DAMAGE;
        rule.resuleType = Rule.ResultType.FORCE_MISS;
        var dot = typeof(SlipDamageAction).GetMethod("RollHit", Hidden)!
            .CreateDelegate<Func<GuildRandomData, UnitCtrl, UnitCtrl, Skill, int, int, int, float, bool, bool>>();
        Check(!miss && !dot(settings, actor, part.Owner, skill, 237, 104001205, 1, 2f, false),
            "effective decisions are opposite to raw thresholds");
        rows.Add(new RandomData { type = 15, randomResult = 0, targetResult = 2 });
        using var saved = RoundTrip(rows);
        var sheet = saved.Workbook.Worksheets["随机判定"];
        Check(sheet.Cells[3, 10].Text.Contains("沿用预掷") && sheet.Cells[3, 17].GetValue<bool>() &&
            sheet.Cells[3, 16].GetValue<int>() == 8128 && sheet.Cells[3, 19].GetValue<int>() == 830,
            "settlement logs the selected critical even if the raw draw fails");
        Check(sheet.Cells[4, 10].Text.Contains("未暴击") && sheet.Cells[4, 17].Value is false &&
            sheet.Cells[4, 18].GetValue<int>() == 2, "forced normal pre-roll");
        Check(sheet.Cells[5, 17].Value == null && sheet.Cells[5, 10].Text.Contains("未记录"), "legacy records");
        Check(sheet.Cells[5, 21].Value == null && sheet.Cells[5, 22].Value == null && sheet.Cells[5, 23].Value == null,
            "no invented provenance for older rows");
        Check(sheet.Cells[6, 10].Text.Contains("震屏") && sheet.Cells[6, 19].GetValue<int>() == 177, "shake row");
        Check(sheet.Cells[7, 20].Value is true && sheet.Cells[7, 10].Text.EndsWith("命中") &&
            sheet.Cells[7, 19].GetValue<int>() == 46, "effective accuracy and original sample");
        Check(sheet.Cells[8, 20].Value is false && sheet.Cells[8, 10].Text.EndsWith("MISS") &&
            sheet.Cells[8, 19].GetValue<int>() == 336 && sheet.Cells[8, 21].Text == "指定判定",
            "forced DOT miss and original sample");
        Check(sheet.Cells[9, 20].Value == null && sheet.Cells[9, 10].Text.Contains("未记录"), "legacy DOT");
    }
}
