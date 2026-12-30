using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Elements;
using Newtonsoft.Json;
using PCRCaculator;
using UnitData = PCRCaculator.UnitData;
using UnitSkillData = PCRCaculator.UnitSkillData;

internal static class ConversionCheck
{
    private static List<int> Pattern(UnitParameter parameter, int id)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var actor = new UnitCtrl();
        var opening = new Dictionary<int, List<int>>();
        var loop = new Dictionary<int, List<int>>();
        typeof(UnitCtrl).GetProperty("attackPatternDictionary", hidden)!.SetValue(actor, opening);
        typeof(UnitCtrl).GetProperty("attackPatternLoopDictionary", hidden)!.SetValue(actor, loop);
        typeof(UnitCtrl).GetProperty("castTimeDictionary", hidden)!.SetValue(actor, new Dictionary<int, float>());
        var set = typeof(UnitCtrl).GetMethod("SetSkill", hidden)!;
        var data = parameter.SkillData;
        foreach (var ids in new[] { data.MainSkillIds, data.MainSkillEvolutionIds, data.MainSkillRevolutionIdList })
        {
            foreach (int skill in ids.Where(x => x != 0))
                MainManager.Instance.SkillDataDic[skill] = new PCRCaculator.SkillData { skillid = skill };
            set.Invoke(actor, new object[] { ids, parameter.UniqueData.MainSkill, eSpineCharacterAnimeId.SKILL, false, parameter });
        }
        actor.CreateAttackPattern(data, id);
        if (!opening[id].SequenceEqual(loop[id]))
            throw new InvalidOperationException("converted opening and repeating actions differ");
        return loop[id];
    }

    private static void CheckAutomaticTraining(MainManager main, UnitRarityData stats)
    {
        var settings = new PlayerSetting { playerLevel = 364, playerProcess = 100, maxUniqueEqLv = 370 };
        typeof(MainManager).GetField("playerSetting", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(main, settings);
        main.databaseCache.uniqueEqLevelLimit = 370;
        for (int i = 0; i < 6; i++)
            stats.raritydatas.Add(new double[17]);
        main.UniqueEquipmentDataDic[stats.unitId] = new PCRCaculator.SQL.unique_equip_enhance_rate[]
            { new() { equipment_id = 130571, baseData = new() } };
        main.ConnectRankChartDic[15] = new() { bonus_level = 6 };
        var ranks = ConnectRankTempData.Instance;
        var unit = new UnitData(stats.unitId, 100, 6, 7) { connectRankLimit = 15 };
        void Expect(int level, bool special, int mode = 2)
        {
            unit.SetMax(mode, ex_equip_full: false);
            if (unit.level != level || unit.skillLevel.Any(v => v != level) || unit.uniqueEqPlus != special ||
                stats.GetSkillList(unit)[1] != (special ? 1703022 : 1703012))
                throw new InvalidOperationException($"automatic training got level {unit.level}, specialization {unit.uniqueEqPlus}");
        }
        try
        {
            ranks.ClearCache();
            Expect(374, false);
            unit.uniqueEqPlus = true;
            if (TempData.CreateUnitParameter(unit).UniqueData.MainSkill[0].SkillId != 1703022)
                throw new InvalidOperationException("manual specialization must remain available");
            main.ConnectRankBonusList.Add(new() { bonus_level = 1, bonus_type = 3, value_1 = 2 });
            main.ConnectRankBonusList.Add(new() { bonus_level = 6, bonus_type = 3, value_1 = 1 });
            main.ConnectRankBonusList.Add(new() { bonus_level = 6, bonus_type = 4, value_1 = 1 });
            ranks.ClearCache();
            Expect(377, false);
            main.UniqueEquipmentDataDic[stats.unitId][0].baseData.specialization = new();
            settings.maxUniqueEqLv = 369;
            Expect(377, false);
            settings.maxUniqueEqLv = 370;
            Expect(377, true);
            Expect(364, true, 0);
            settings.enableGuildLevelBonus = true;
            Expect(377, true, 0);
            main.ConnectRankChartDic[15].bonus_level = 5;
            Expect(376, false);
        }
        finally { ranks.ClearCache(); }
    }

    public static void Run()
    {
        var previous = MainManager.Instance;
        var previousGame = MyGameCtrl.Instance;
        try
        {
            var main = MainManager.Instance = new MainManager();
            main.IsGuildBattle = false;
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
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
                    skill_2 = 1703003, skill_1_rev = 1703022, skill_2_ev = 1703013, EXskill = 1703501, EXskill_ev = 1703511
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
                    parameter.UniqueData.MainSkill[rarity == 6 ? 0 : 2].SkillId != expected[1] ||
                    parameter.UniqueData.MainSkill[1].SkillId != expected[2] ||
                    parameter.SkillData.MainSkillIds[1] != expected[2] ||
                    parameter.UniqueData.ExSkill.Single().SkillId != expected[3])
                    throw new InvalidOperationException($"Djeeta skill table for rarity {rarity}");
            }

            var pattern = new UnitAttackPattern { pattern_id = 10570101, loop_start = 3, loop_end = 4 };
            pattern.atk_patterns[0] = pattern.atk_patterns[2] = 1001;
            pattern.atk_patterns[1] = pattern.atk_patterns[3] = 1002;
            main.AllUnitAttackPatternDic.Add(pattern.pattern_id, pattern);
            unit.rarity = 6;
            unit.skillLevel = new[] { 91, 83, 72, 61 };
            foreach (var (first, specialized, second, firstId, secondId) in new[]
                     {
                         (-1, false, -1, 1703012, 1703003), (0, false, -1, 1703012, 1703003),
                         (1, false, -1, 1703012, 1703003), (1, true, -1, 1703022, 1703003),
                         (1, true, 0, 1703022, 1703013), (-1, false, -1, 1703012, 1703003)
                     })
            {
                unit.uniqueEqLv = first;
                unit.uniqueEqPlus = specialized;
                unit.uniqueEq2Lv = second;
                var parameter = TempData.CreateUnitParameter(unit);
                var data = parameter.UniqueData;
                if (!Pattern(parameter, pattern.pattern_id).SequenceEqual(new[] { firstId, secondId }))
                    throw new InvalidOperationException($"conversion attack pattern {first}/{specialized}/{second}");
                var slots = data.UnionBurst.Concat(data.MainSkill).Concat(data.ExSkill).ToArray();
                if (!slots.Select(s => s.SkillId).SequenceEqual(new[] { 1703011, firstId, secondId, 1703511 }) ||
                    !slots.Select(s => s.SkillId).SequenceEqual(stats.GetSkillList(unit)) ||
                    !slots.Select(s => s.SkillLevel).SequenceEqual(unit.skillLevel) ||
                    !slots.Select(s => s.SlotNumber).SequenceEqual(new[] { 0, 0, 1, 0 }))
                    throw new InvalidOperationException("conversion must change slot IDs without moving levels");
            }

            CheckAutomaticTraining(main, stats);

            var manifest = PCRApi.CN.Content.FromLine("a/prefab,checksum,poolkey,tutorial1,12,", "AssetBundles/Android");
            var legacy = PCRApi.CN.Content.FromLine("a/prefab,checksum,tutorial1,12,", "AssetBundles/Android");
            if (manifest.path != "poolkey" || manifest.md5 != "checksum" || legacy.path != legacy.md5)
                throw new InvalidOperationException("CN bundle path and checksum");
            var manager = new PCRApi.CN.AssetManager();
            manifest.RegisterTo(manager);
            PCRApi.CN.Content.FromLine("a/prefab,poolkey,tutorial1,12,", "AssetBundles/Android").RegisterTo(manager);
            if (manager.registries[manifest.url].md5 != "checksum")
                throw new InvalidOperationException("Short CN manifest overwrote the full checksum");
            if (DatabaseCacheContract.CurrentSchemaVersion <= 26)
                throw new InvalidOperationException("Rebuild caches without Djeeta's original skills and actions");
        }
        finally
        {
            MyGameCtrl.Instance = previousGame;
            MainManager.Instance = previous;
        }
    }
}
