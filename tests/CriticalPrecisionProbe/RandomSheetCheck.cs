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
        var helper = typeof(ExcelHelper.ExcelHelper);
        using var package = new ExcelPackage();
        helper.GetMethod("WriteRandomSheet", Hidden)!.Invoke(null, new object[] { package, rows });
        using var saved = new ExcelPackage(new MemoryStream(package.GetAsByteArray()));
        var sheet = saved.Workbook.Worksheets["随机判定"];
        Check(sheet.Cells[3, 10].Text.Contains("沿用预掷") && sheet.Cells[3, 17].GetValue<bool>() &&
            sheet.Cells[3, 16].GetValue<int>() == 8128 && sheet.Cells[3, 19].GetValue<int>() == 830,
            "settlement logs the selected critical even if the raw draw fails");
        Check(sheet.Cells[4, 10].Text.Contains("未暴击") && sheet.Cells[4, 17].Value is false &&
            sheet.Cells[4, 18].GetValue<int>() == 2, "forced normal pre-roll");
        Check(sheet.Cells[5, 17].Value == null && sheet.Cells[5, 10].Text.Contains("未记录"), "legacy records");
        Check(sheet.Cells[6, 10].Text.Contains("震屏") && sheet.Cells[6, 19].GetValue<int>() == 177, "shake row");
        Check(sheet.Cells[7, 20].Value is true && sheet.Cells[7, 10].Text.EndsWith("命中") &&
            sheet.Cells[7, 19].GetValue<int>() == 46, "effective accuracy and original sample");
        Check(sheet.Cells[8, 20].Value is false && sheet.Cells[8, 10].Text.EndsWith("MISS") &&
            sheet.Cells[8, 19].GetValue<int>() == 336 && sheet.Cells[8, 21].Text == "指定判定",
            "forced DOT miss and original sample");
        Check(sheet.Cells[9, 20].Value == null && sheet.Cells[9, 10].Text.Contains("未记录"), "legacy DOT");
    }
}
