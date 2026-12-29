using System;
using System.Linq;
using Elements;
using Newtonsoft.Json;
using PCRCaculator;
using UnitData = PCRCaculator.UnitData;
using UnitSkillData = PCRCaculator.UnitSkillData;

internal static class ConversionCheck
{
    public static void Run()
    {
        var previous = MainManager.Instance;
        try
        {
            var main = MainManager.Instance = new MainManager();
            var stats = new UnitRarityData { unitId = 105701, rankData = new UnitRankData() };
            main.UnitRarityDic.Add(stats.unitId, stats);
            // The CN row replaces both skills on top of a JP character cache.
            var cn = new UnitRarityData
            {
                detailData = new UnitDetailData(), rankData = new UnitRankData(),
                skillData = new UnitSkillData
                {
                    UB = 1057001, UB_ev = 1703011, skill_1 = 1057002, skill_1_ev = 1057012,
                    skill_2 = 1057003, EXskill = 1057501, EXskill_ev = 1057511
                },
                conversionSkillData = new UnitSkillData
                {
                    UB = 1057001, UB_ev = 1703011, skill_1 = 1057002, skill_1_ev = 1703012,
                    skill_2 = 1703003, EXskill = 1703501, EXskill_ev = 1703511
                }
            };
            stats.OverrideWith(JsonConvert.DeserializeObject<UnitRarityData>(JsonConvert.SerializeObject(cn)));
            var unit = new UnitData(stats.unitId, 100, 5, 7) { uniqueEqLv = 1, uniqueEq2Lv = -1 };
            foreach (int rarity in new[] { 5, 6, 3, 6, 5 })
            {
                unit.rarity = rarity;
                var expected = rarity == 6
                    ? new[] { 1703011, 1703012, 1703003, 1703511 }
                    : new[] { 1057001, 1057012, 1057003, rarity == 5 ? 1057511 : 1057501 };
                var parameter = TempData.CreateUnitParameter(unit);
                if (!stats.GetSkillList(unit).SequenceEqual(expected) ||
                    parameter.UniqueData.MainSkill[2].SkillId != expected[1] ||
                    parameter.UniqueData.MainSkill[1].SkillId != expected[2] ||
                    parameter.SkillData.MainSkillIds[1] != expected[2] ||
                    parameter.UniqueData.ExSkill.Single().SkillId != expected[3])
                    throw new InvalidOperationException($"Djeeta skill table for rarity {rarity}");
            }

            if (DatabaseCacheContract.CurrentSchemaVersion <= 25)
                throw new InvalidOperationException("Rebuild caches containing only the converted skill data");
        }
        finally { MainManager.Instance = previous; }
    }
}
