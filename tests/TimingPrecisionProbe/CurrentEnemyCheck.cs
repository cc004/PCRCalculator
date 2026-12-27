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
        Check(DatabaseCacheContract.CurrentSchemaVersion > 17, "old and experimental enemy indexes must miss");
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
            CheckIndex(Path.Combine(folder.FullName, "enemies.db"));
            CheckCacheIsolation(folder.FullName);
        }
        finally { folder.Delete(true); }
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
