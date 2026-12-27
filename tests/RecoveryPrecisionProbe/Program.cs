using PCRCaculator.SQL;
using PCRCaculator;
using PCRApi.CN;
using SQLite4Unity3d;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

void CheckInvertedHeal()
{
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    var oldGame = MyGameCtrl.Instance;
    var oldMain = MainManager.Instance;
    try
    {
        MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
        MainManager.Instance = new MainManager();
        typeof(MainManager).GetField("playerSetting", hidden)!.SetValue(MainManager.Instance, new PlayerSetting());
        var unit = new UnitCtrl();
        new UnityEngine.GameObject().AddComponent(unit);
        unit.Awake();
        var battle = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { unit });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
        typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 10000L);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);
        unit.DummyPartsData = new BasePartsData { Owner = unit };
        var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", hidden)!.GetValue(unit)!;
        flags[(int)UnitCtrl.eAbnormalState.INHIBIT_HEAL] = true;
        void Hit(double rate, bool disabled, long expected)
        {
            flags[(int)UnitCtrl.eAbnormalState.DISABLE_HEAL] = disabled;
            unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.INHIBIT_HEAL,
                new() { MainValue = rate, Source = unit });
            long before = unit.Hp;
            int calls = 0;
            unit.SetRecovery(100, 20, UnitCtrl.eInhibitHealType.MAGIC, unit, action: _ => calls++);
            Check(before - unit.Hp == expected && calls == (expected == 0 ? 0 : 1),
                $"inverted heal {rate:R}, disabled {disabled}: HP {before - unit.Hp}, callbacks {calls}");
        }
        Hit(0, true, 0);
        Hit(1e-17, true, 0);
        Hit(.5, true, 1);
        Hit(.001, true, 1);
        Hit(.5, false, 60);
    }
    finally
    {
        MainManager.Instance = oldMain;
        MyGameCtrl.Instance = oldGame;
    }
}
CheckInvertedHeal();

var scale = typeof(BattleUtil).GetMethod("ScaleRecovery", BindingFlags.NonPublic | BindingFlags.Static)!;
object[] values = { (LongWithEx)1000, (LongWithEx)200, .8d, .25d };
scale.Invoke(null, values);
Check((long)(LongWithEx)values[0] == 600 && (long)(LongWithEx)values[1] == 120, "source reduction once");

object[] high = { (LongWithEx)5_000_000_000L, (LongWithEx)1, 1d, 0d };
scale.Invoke(null, high);
Check((long)(LongWithEx)high[0] == 5_000_000_000L, "wide recovery");
RecoveryAttenuation[] tiers =
{
    new() { limit_value = -1, correction_value = .25 },
    new() { limit_value = 100, correction_value = 1 },
    new() { limit_value = 200, correction_value = .5 }
};
Check((double)BattleUtil.ApplyRecoveryAttenuation(tiers, 80, 160) == 80, "cross two recovery bands");
Check((double)BattleUtil.ApplyRecoveryAttenuation(tiers, 200, 40) == 10, "overflow band");
Check((double)BattleUtil.ApplyRecoveryAttenuation(tiers, 60, .000001) == .000001, "no intermediate truncation");
Check((double)BattleUtil.ApplyRecoveryAttenuation(Array.Empty<RecoveryAttenuation>(), 80, 160) == 160, "optional table");
var skill = new Skill();
var a = new UnitCtrl();
var b = new UnitCtrl();
var gain = typeof(Skill).GetMethod("PreviousTp", BindingFlags.NonPublic | BindingFlags.Instance)!
    .CreateDelegate<Func<UnitCtrl, DoubleWithEx, DoubleWithEx>>(skill);
var drain = typeof(Skill).GetMethod("PreviousDrain", BindingFlags.NonPublic | BindingFlags.Instance)!
    .CreateDelegate<Func<LongWithEx, LongWithEx>>(skill);
Check((double)gain(a, 80) == 0 && (double)gain(b, 30) == 0 && (double)gain(a, 160) == 80, "per-target gain");
Check((long)drain(50) == 0 && (long)drain(60) == 50, "ordinary drain");
skill.ReadySkill();
Check((double)gain(a, 1) == 0 && (long)drain(3) == 0, "new cast");
// Model an already scheduled hit that still refers to this Skill after ReadySkill.
var lateGain = gain;
var lateDrain = drain;
skill.ReadySkill();
Check((double)gain(a, 80) == 0 && (long)drain(90) == 0, "reset before late hit");
Check((double)BattleUtil.ApplyRecoveryAttenuation(tiers, lateGain(a, 40), 40) == 30, "late hit TP tier");
Check((double)BattleUtil.ApplyRecoveryAttenuation(tiers, (DoubleWithEx)lateDrain(40), 40) == 25, "late hit drain tier");
Check((double)gain(a, 1) == 120 && (double)gain(b, 1) == 0 && (long)drain(1) == 130, "hit-time counters");

skill.UseAccumulatedDamage = false;
Check((double)gain(a, 1) == 0 && (long)drain(3) == 0, "disabled accumulation");

Check(DatabaseCacheContract.CurrentSchemaVersion > 15, "reject caches containing defaulted rates");
var folder = Directory.CreateTempSubdirectory();
try
{
    var path = Path.Combine(folder.FullName, "tiers.db");
    var db = SQLData.OpenDB(new TestSource());
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    typeof(SQLiteTool).GetField("path", hidden)!.SetValue(db, path);
    var load = typeof(SQLData).GetMethod("LoadRecoveryAttenuation", hidden)!.CreateDelegate<Action>(db);
    void ReadRules(params string[] commands)
    {
        using (var conn = new SQLiteConnection(path))
            foreach (string command in commands) conn.Execute(command);
        try { load(); }
        finally { db.CloseDB(); }
    }

    ReadRules();
    Check(db.TpRecoveryAttenuation.Length == 0 && db.LifeStealAttenuation.Length == 0, "missing tables");
    ReadRules("CREATE TABLE tp_recovery_at(limit_value INTEGER)",
        "INSERT INTO tp_recovery_at VALUES(-1)",
        "CREATE TABLE hp_drain_at(correction_value REAL, limit_value INTEGER)",
        "INSERT INTO hp_drain_at VALUES(1,100),(0,-1)");
    Check(db.TpRecoveryAttenuation.Length == 0, "missing TP rate");
    Check(db.LifeStealAttenuation.Length == 2 && db.LifeStealAttenuation[0].limit_value == -1 &&
        (double)BattleUtil.ApplyRecoveryAttenuation(db.LifeStealAttenuation, 90, 30) == 10, "sorted tiers with explicit zero");
    ReadRules("DROP TABLE tp_recovery_at", "CREATE TABLE tp_recovery_at(correction_value REAL)",
        "INSERT INTO tp_recovery_at VALUES(1)", "DROP TABLE hp_drain_at",
        "CREATE TABLE hp_drain_at(limit_value INTEGER)", "INSERT INTO hp_drain_at VALUES(-1)");
    Check(db.TpRecoveryAttenuation.Length == 0 && db.LifeStealAttenuation.Length == 0, "missing limit / drain rate");
    try
    {
        ReadRules("DROP TABLE tp_recovery_at", "CREATE VIEW tp_recovery_at AS SELECT * FROM tp_recovery_at");
        throw new InvalidOperationException("invalid view was treated as missing schema");
    }
    catch (InvalidDataException ex) when (ex.Message.Contains("tp_recovery_at")) { }
}
finally { folder.Delete(true); }

Console.WriteLine("PASS RecoveryPrecisionProbe");

sealed class TestSource : IDataBaseManager
{
    public string DataVer => "probe";
    public byte[] ResolveDatabase() => throw new NotSupportedException();
}
