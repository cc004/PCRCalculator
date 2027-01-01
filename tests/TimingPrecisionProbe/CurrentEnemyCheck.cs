using System.Reflection;
using System.Runtime.CompilerServices;
using Elements;
using PCRApi.CN;
using PCRCaculator;
using PCRCaculator.Guild;
using PCRCaculator.SQL;
using SQLite4Unity3d;

internal static class CurrentEnemyCheck
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private sealed class Source : IDataBaseManager
    {
        public string DataVer => "enemy-probe";
        public byte[] ResolveDatabase() => throw new NotSupportedException();
    }

    private static void Check(bool valid, string label)
    {
        if (!valid) throw new InvalidOperationException(label);
    }

    internal static void Run()
    {
        Check(DatabaseCacheContract.CurrentSchemaVersion > 21, "reject pre-growth battle-mode caches");
        var source = new UnitCtrl();
        source.DummyPartsData = new BasePartsData { Owner = source };
        var part = new PartsData { Owner = source, Index = 2 };
        source.BossPartsList.Add(part);
        source.BossPartsListForBattle = new() { part };
        var attack = (AttackAction)RuntimeHelpers.GetUninitializedObject(typeof(AttackAction));
        var field = typeof(AttackActionBase).GetField("parts", Hidden)!;
        attack.ExecActionOnStart(new Skill { SkillId = 1 }, source, null);
        Check(field.GetValue(attack) == null, "an unbound normal attack must not use the body");
        attack.ExecActionOnStart(new Skill { SkillId = 123, ParameterTarget = 2 }, source, null);
        Check(field.GetValue(attack) == part, "numbered part is preserved");

        var zero = new PartsData { Owner = source, Index = 0 };
        source.BossPartsListForBattle.Add(zero);
        source.BossPartsListForBattle.Add(new PartsData { Owner = source, Index = 0 });
        attack.ExecActionOnStart(new Skill { SkillId = 1 }, source, null);
        Check(field.GetValue(attack) == zero, "first matching part wins even for index zero");
        attack.ExecActionOnStart(new Skill { SkillId = 123, ParameterTarget = 7 }, source, null);
        Check(field.GetValue(attack) == null, "another missing index must not reuse the previous part");
        attack.ExecActionOnStart(new Skill { SkillId = 1 }, source, null);
        attack.ExecActionOnStart(new Skill { SkillId = 1 }, new UnitCtrl(), null);
        Check(field.GetValue(attack) == null, "ordinary attackers never retain a boss part");

        var folder = Directory.CreateTempSubdirectory();
        try
        {
            CheckRelicSource();
            CheckDimensionFaultEffects();
            CheckIndex(Path.Combine(folder.FullName, "enemies.db"));
            CheckAbyssPeriods(Path.Combine(folder.FullName, "abyss.db"));
            CheckCacheIsolation(folder.FullName);
        }
        finally { folder.Delete(true); }
    }

    private static void CheckRelicSource()
    {
        var previous = MainManager.Instance;
        try
        {
            var main = MainManager.Instance = new MainManager();
            const int relicEnemy = 770999901;
            main.LabyrinthEnemyParameterDic[relicEnemy] = new EnemyData { enemy_id = relicEnemy };
            main.LabyrinthDifficultyEnemyDataDic[1] = new() { difficulty = 1 };
            var append = typeof(MyGameCtrl).GetMethod("AppendExtraEffectEnemies", BindingFlags.Static | BindingFlags.NonPublic)!
                .CreateDelegate<Action<TempData>>();
            int[] relicTypes = { 1, 1, 0, 0, 2, 2, 2, 0, 2 };
            for (int id = 58; id <= 68; id++)
            {
                int expected = id is >= 59 and <= 67 ? relicTypes[id - 59] : 0;
                Check((int)BattleDefine.ConvertBattleCategoryToRelicContentType((eBattleCategory)id) == expected,
                    $"relic content category {id}");
                var stage = new TempData
                {
                    guildEnemy = new(), IsLabyrinthBattle = expected == 1, LabyrinthDifficulty = 1,
                    LabyrinthExtraEffectContentType = id
                };
                if (expected == 0)
                    stage.LabyrinthRelicBattleSkillGroups = new[] { new[] { new LabyrinthRelicBattleSkillSpec(1, 2, 3, 4, new float[] { 0 }) } };
                append(stage);
                Check(stage.extra_effect_cnt == (expected == 0 ? 0 : 1) &&
                    stage.LabyrinthRelicSkillEnemyId == (expected == 0 ? 0 : relicEnemy) &&
                    (expected == 0 ? stage.guildEnemy.Count == 0 : stage.guildEnemy.Single().enemy_id == relicEnemy),
                    $"load relic source by category, independent of the current skill list ({id})");
            }
        }
        finally { MainManager.Instance = previous; }
    }

    private static void CheckDimensionFaultEffects()
    {
        var previous = MainManager.Instance;
        try
        {
            var main = new MainManager();
            MainManager.Instance = main;
            const int firstWave = 74007401;
            const int explicitWave = 74007404;
            const int firstBoss = 550107141;
            const int explicitBoss = 550107441;
            const int partner = 550107442;
            const int firstEffect = 740074011;
            const int explicitEffect = 740074041;
            const int unrelatedWave = 502000401;

            void AddWave(int wave, params int[] enemies) =>
                main.DimensionFaultWaveGroupDataDic.Add(wave, new WaveGroupDataBase
                {
                    id = wave, wave_group_id = wave, enemy_ids = enemies.ToList()
                });

            void AddEffect(int id, eBattleCategory category, int target, int enemy, int secondaryTarget = 0) =>
                main.ExtraEffectDataDic.Add(id, new extra_effect_data
                {
                    extra_effect_id = id, content_type = (int)category, target_value_1 = target,
                    target_value_2 = secondaryTarget, enemy_id_1 = enemy, exec_timing_1 = 1
                });

            TempData Battle(int wave, params int[] enemies) => new TempData
            {
                waveGroupId = wave,
                guildEnemy = enemies.Select(id => new EnemyData { enemy_id = id }).ToList()
            };

            AddWave(firstWave, firstBoss);
            AddWave(explicitWave, explicitBoss);
            AddEffect(firstWave, eBattleCategory.DIMENSION_FAULT, 123, 1);
            AddEffect(firstEffect + 1, eBattleCategory.DIMENSION_FAULT, firstWave, 2, secondaryTarget: 1);
            AddEffect(firstEffect, eBattleCategory.DIMENSION_FAULT, firstWave, 550107146);
            AddEffect(explicitEffect, eBattleCategory.DIMENSION_FAULT, explicitWave, 550107446);
            AddEffect(unrelatedWave, eBattleCategory.DUNGEON, 321, 3);

            var inferred = Battle(0, firstBoss);
            inferred.isGuildBattle = true;
            var getRatio = typeof(MainManager).GetMethod("GetDodgeTPRecoveryRatio", Hidden)!
                .CreateDelegate<Func<TempData, float>>(main);
            main.databaseCache.dodgeTpRecovery = new() { [125] = .125f, [401] = .4f, [107] = .1f, [104] = .25f };
            var clan = Battle(0, 401812405);
            clan.isGuildBattle = true;
            Check(getRatio(inferred) == .125f && getRatio(clan) == .1f && getRatio(new TempData()) == .4f,
                "dodge recovery uses this battle's system, not the previous battle");
            inferred.guildEnemy.Add(new EnemyData { enemy_id = 550107146 });
            inferred.extra_effect_cnt = 1;
            Check(getRatio(inferred) == .125f, "appended environment units do not change the system");
            inferred.guildEnemy.RemoveAt(1);
            inferred.extra_effect_cnt = 0;
            var slot = MyGameCtrl.BuildExtraEffectEnemySlots(inferred).Single();
            Check(slot.EnemyId == 550107146 && slot.ExecTiming == 1 && slot.SourceId == firstEffect &&
                  inferred.waveGroupId == 0, "missing TDF wave uses exact target and preserves the request");
            Check(MyGameCtrl.BuildExtraEffectEnemySlots(Battle(explicitWave, explicitBoss)).Single().EnemyId == 550107446,
                "a known TDF wave selects its opening environment enemy");
            Check(MyGameCtrl.GetExtraEffectEnemyData(Battle(unrelatedWave, firstBoss))?.extra_effect_id == unrelatedWave,
                "a nonzero other wave keeps its existing category and effect");
            Check(MyGameCtrl.GetExtraEffectEnemyData(Battle(0, firstBoss + 1)) == null,
                "a nearby enemy ID without an exact master entry does not imply a wave");

            AddWave(explicitWave + 100, explicitBoss, partner);
            AddEffect(explicitEffect + 1000, eBattleCategory.DIMENSION_FAULT, explicitWave + 100, 4);
            Check(MyGameCtrl.GetExtraEffectEnemyData(Battle(0, explicitBoss, partner))?.enemy_id_1 == 4,
                "the full formation may differ from a single-enemy wave sharing its leader");
            Check(MyGameCtrl.GetExtraEffectEnemyData(Battle(0, partner, explicitBoss)) == null &&
                  MyGameCtrl.GetExtraEffectEnemyData(Battle(0, firstBoss, partner)) == null,
                "a reordered or partial formation cannot supply a missing wave");

            AddWave(firstWave + 100, firstBoss);
            AddEffect(firstBoss, eBattleCategory.DUNGEON, firstBoss, 5);
            Check(getRatio(inferred) == .125f && MyGameCtrl.GetExtraEffectEnemyData(inferred) == null,
                "ambiguous TDF waves keep their mode without borrowing dungeon effects");
            var dungeon = Battle(unrelatedWave, firstBoss);
            dungeon.isGuildBattle = true;
            Check(getRatio(dungeon) == .25f, "explicit unrelated wave keeps dungeon recovery");
            Check(MyGameCtrl.GetExtraEffectEnemyData(Battle(0, firstBoss)) == null,
                "two master waves matching an omitted wave are ambiguous even if only one has an effect");
            Check(MyGameCtrl.GetExtraEffectEnemyData(Battle(firstWave, firstBoss))?.extra_effect_id == firstEffect,
                "an explicit master wave resolves an ambiguous formation");

            main.ExtraEffectDataDic.Remove(firstBoss);
            main.DimensionFaultWaveGroupDataDic.Clear();
            Check(MyGameCtrl.GetExtraEffectEnemyData(Battle(0, firstBoss)) == null &&
                  MyGameCtrl.GetExtraEffectEnemyData(Battle(firstWave, firstBoss)) == null,
                "a source without the optional wave table leaves TDF effects unselected");
        }
        finally { MainManager.Instance = previous; }
    }

    private static void CheckCacheIsolation(string folder)
    {
        string previous = ABExTool.persistentDataPath;
        try
        {
            ABExTool.persistentDataPath = folder;
            var main = new MainManager { Version = new MainManager.VersionData
            {
                CharacterVersionJP = 101, BossVersionJP = 102, BossVersionCN = 103,
                useQA = false, useJP = true, newAB = false
            } };
            typeof(MainManager.VersionData).GetMethod("RememberProdVersion", Hidden)!.Invoke(main.Version, null);
            var version = Newtonsoft.Json.JsonConvert.DeserializeObject<MainManager.VersionData>(
                Newtonsoft.Json.JsonConvert.SerializeObject(main.Version))!;
            long LastProd() => (long)typeof(MainManager.VersionData).GetProperty("LastSuccessfulProd", Hidden)!.GetValue(version)!;
            Check(LastProd() == 103, "keep the last confirmed production version across restarts");
            version.BossVersionJP++;
            Check(LastProd() == 0, "never fall back across boss data versions");
            version.BossVersionJP--;
            version.useJP = false;
            Check(LastProd() == 0, "never fall back across regions");
            version.useJP = true;
            var resolved = (MainManager.VersionData)typeof(MainManager.VersionData)
                .GetMethod("ForOfflineServer", Hidden)!.Invoke(version, null)!;
            Check(!resolved.useLatestProd && version.useLatestProd && resolved.BossVersionCN == 103,
                "only the companion uses a pinned copy of the resolved version");

            const string key = "101_102_103_False_True_False.json";
            string legacy = Path.Combine(folder, "cache_" + key);
            string other = Path.Combine(folder, $"cache_v{DatabaseCacheContract.CurrentSchemaVersion - 1}_{key}");
            File.WriteAllText(legacy, "legacy");
            File.WriteAllText(other, "other");
            var load = typeof(MainManager).GetMethod("LoadFromCache", Hidden)!;
            void Load() => load.Invoke(main, new object[] { "probe", "probe" });

            Load();
            Check(File.Exists(legacy) && File.Exists(other) && !Directory.EnumerateFiles(folder, "*.invalid-*").Any(),
                "a schema miss must not quarantine another program's cache");
            var path = (string)typeof(MainManager).GetMethod("cachePath", Hidden)!.Invoke(main, null)!;
            Check(path == Path.Combine(folder, $"cache_v{DatabaseCacheContract.CurrentSchemaVersion}_{key}"),
                "the active cache must include the schema and full data key");
            Check(DatabaseCacheContract.TryWriteAtomically(path, "{}", out var error), error);
            Load();
            Check(!File.Exists(path) && File.ReadAllText(Directory.GetFiles(folder, "*.invalid-*").Single()) == "{}",
                "an incomplete cache in the active namespace must still be quarantined");
            Check(File.ReadAllText(legacy) == "legacy" && File.ReadAllText(other) == "other",
                "foreign caches must survive validation and publication unchanged");
        }
        finally { ABExTool.persistentDataPath = previous; }
    }

    private static void CheckAbyssPeriods(string path)
    {
        using (var cn = new SQLiteConnection(path))
        {
            cn.Execute("CREATE TABLE abyss_schedule (abyss_id INTEGER)");
            cn.Execute("CREATE TABLE abyss_quest_data (abyss_id INTEGER, difficulty INTEGER, wave_group_id INTEGER)");
            cn.Execute("CREATE TABLE abyss_boss_data (abyss_id INTEGER, boss_id INTEGER, difficulty INTEGER, wave_group_id INTEGER)");
            cn.Execute("CREATE TABLE abyss_boss_display_data (boss_id INTEGER, position INTEGER)");
            cn.Execute("INSERT INTO abyss_schedule VALUES (92425), (92409)");
            cn.Execute("INSERT INTO abyss_quest_data VALUES (92409,1,924030100), (92425,1,924030100)");
            cn.Execute("INSERT INTO abyss_boss_data VALUES (92425,72,2,600), (92425,70,1,500), (92425,71,1,550)");
            cn.Execute("INSERT INTO abyss_boss_display_data VALUES (70,1), (71,2), (72,2)");
        }
        var db = SQLData.OpenDB(new Source());
        typeof(SQLiteTool).GetField("path", Hidden)!.SetValue(db, path);
        try
        {
            var load = typeof(SQLData).GetMethod("GetAbyssPeriods", Hidden)!.CreateDelegate<Func<List<AbyssPeriod>>>(db);
            var periods = load();
            Check(periods.Select(p => p.AbyssId).SequenceEqual(new[] { 92409, 92425 }),
                "shared waves must not collapse or reorder schedules");
            Check(periods.All(p => p.GetWaveGroupId(0, 1) == 924030100), "reused quest wave");
            Check(periods[1].GetWaveGroupId(2, 1) == 550 && periods[1].GetWaveGroupId(2, 2) == 600,
                "resolve the actual boss wave by display position and difficulty");
            Check(periods[0].GetWaveGroupId(2, 1) == null, "no boss from another schedule");
        }
        finally { db.CloseDB(); }
    }

    private static void CheckIndex(string path)
    {
        var db = SQLData.OpenDB(new Source());
        typeof(SQLiteTool).GetField("path", Hidden)!.SetValue(db, path);
        void Set(string name, object value) => typeof(SQLData).GetField(name, Hidden)!.SetValue(db, value);
        using (var cn = new SQLiteConnection(path))
        {
            cn.Execute("CREATE TABLE enemy_parameter(enemy_id INTEGER, unit_id INTEGER, hp INTEGER, main_skill_lv_1 INTEGER)");
            cn.Execute("INSERT INTO enemy_parameter VALUES(401812413,300404,500,2)," +
                       "(100000001,202100,175,10),(100000002,202100,500,10),(100000003,202100,800,8)");
            cn.Execute("CREATE TABLE skill_action(action_type INTEGER, action_detail_2 INTEGER)");
            cn.Execute("INSERT INTO skill_action VALUES(15,100000001),(15,100000001),(1,100000002),(15,401812413)");
        }

        var units = new[] { 300404, 202100 };
        Set("dic1", units.ToDictionary(id => id,
            id => new unit_enemy_data { unit_id = id, prefab_id = id }));
        Set("unitSkillDataDic", units.ToDictionary(id => id,
            id => new unit_skill_data { unit_id = id, main_skill_1 = id * 10 + 2 }));
        Set("unitAttackPatternDic", units.ToDictionary(id => id, id => new List<unit_attack_pattern> {
            new unit_attack_pattern { pattern_id = id * 100 + 1, unit_id = id, atk_pattern_1 = 1,
                loop_start = 1, loop_end = 1 } }));
        var load = typeof(SQLData).GetMethod("GetEnemyDataDic", Hidden)!
            .CreateDelegate<Func<Dictionary<int, EnemyData>>>(db);
        try
        {
            var selectable = load();
            Check(selectable.Count == 1 && selectable.ContainsKey(401812413),
                "summon-only enemies must stay out of the boss selector");
            Check(db.SummonEnemyParameters.Count == 1 &&
                  db.SummonEnemyParameters[100000001].unit_id == 202100 &&
                  db.SummonEnemyParameters[100000001].baseData.RealHp == 175,
                "only explicit out-of-range summon references should be included");
            using (var cn = new SQLiteConnection(path))
                cn.Execute("DELETE FROM skill_action WHERE action_type = 15");
            load();
            Check(db.SummonEnemyParameters.Count == 0, "removed references do not survive a rebuild");
        }
        finally { db.CloseDB(); }
    }
}
