using UnityEngine;
using Move = PCRCaculator.Battle.eMoveTypes;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

// HTTP frame counts are approximate. Check the actual countdown independently.
var resultSeconds = typeof(PCRCaculator.Guild.GuildCalculator)
    .GetMethod("ResultSeconds", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<eBattleResult, float, bool, int>>();
Check(resultSeconds(eBattleResult.WIN, 70.25f, false) == 71, "ceil fractional time");
Check(resultSeconds(eBattleResult.WIN, 70.25f, true) == 91, "clan boss win adds 20 seconds");
Check(resultSeconds(eBattleResult.LOSE, 70.25f, true) == 71, "no carry on defeat");
Check(resultSeconds(eBattleResult.WIN, 70f, true) == 90, "exact second");
Check(resultSeconds(eBattleResult.TIME_OVER, .01f, true) == 0, "timeout overrides residual time");
Check(resultSeconds(eBattleResult.WIN, MathF.BitIncrement(70f), false) == 71, "first float above a whole second");
Check(resultSeconds(eBattleResult.WIN, MathF.BitDecrement(70f), false) == 70, "last float below a whole second");
Check(resultSeconds(eBattleResult.LOSE, -.01f, false) == 0, "clamp negative time");

Check(new BattleManager { BattleLeftTime = 89.993f }.GetMiliLimitTime() == 89993, "milliseconds");

const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
var unit = new UnitCtrl { PlayingNoCutinMotion = true };
var lists = (Dictionary<UnitCtrl.eAbnormalState, List<int>>)typeof(UnitCtrl)
    .GetField("overlapAbnormalStateIndexList", hidden)!.GetValue(unit)!;
var states = (Dictionary<int, AbnormalStateCategoryData>)typeof(UnitCtrl)
    .GetField("overlapAbnormalStateData", hidden)!.GetValue(unit)!;
lists[UnitCtrl.eAbnormalState.SLOW_OVERLAP].Add(1);
states[1] = new AbnormalStateCategoryData { MainValue = -1d };
Check(unit.CalcAbnormalStateSpeed() == (double).1f, "opposing speeds");
states[1].MainValue = -1.25d;
Check(unit.CalcAbnormalStateSpeed() == (double).1f, "negative combined speed");
states[1].MainValue = -.123456789d;
Check(unit.CalcAbnormalStateSpeed() == (float)(1d - .123456789d), "one final float conversion");

{
    var manager = new BattleManager();
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(manager, new CoroutineManager());
    var branchController = new UnitActionController();
    typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(branchController, manager);
    var target = new UnitCtrl { SkillExecCountDictionary = new() };
    var parts = new BasePartsData { Owner = target };
    var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", hidden)!.GetValue(target)!;
    var branch = (IfForAllAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(IfForAllAction));
    branch.ActionDetail1 = 1501;
    branch.Value = new ValueDictionary { [eValueNumber.VALUE_1] = Math.BitDecrement(11d), [eValueNumber.VALUE_2] = Math.BitDecrement(22d) };
    foreach (bool slow in new[] { false, true })
    {
        flags[(int)UnitCtrl.eAbnormalState.SLOW] = slow;
        target.SkillExecCountDictionary[0] = slow ? 0 : 1;
        var skill = new Skill();
        branch.ExecAction(unit, parts, 0, branchController, skill, 0, new(), branch.Value);
        Check(skill.EffectBranchId == (slow ? 11 : 22), "1501 follows SLOW, independent of skill count");
    }
    var protector = new UnitCtrl { ToadDatas = new() };
    typeof(UnitCtrl).GetProperty("AtkType")!.SetValue(target, 1);
    typeof(UnitCtrl).GetProperty("AtkType")!.SetValue(protector, 2);
    target.ProtectionTargetData = new ProtectionData { Enable = true, ProtectionParts = new BasePartsData { Owner = protector } };
    Check(target.GetIsProtected(), "active protection");
    branch.TargetList = new() { parts };
    branch.TargetNum = 1;
    branch.Value[eValueNumber.VALUE_3] = 1;
    int Choose(int detail)
    {
        branch.ActionDetail1 = detail;
        var skill = new Skill();
        branch.ExecAction(unit, parts, 0, branchController, skill, 0, new(), new ValueDictionary { [eValueNumber.VALUE_3] = 2 });
        return skill.EffectBranchId;
    }
    Check(Choose(2000) == 22 && Choose(2001) == 11, "count the protector by attack type using the action threshold");
    typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.SealDictionary))!.SetValue(target, new Dictionary<eStateIconType, SealData>());
    target.SealDictionary[(eStateIconType)1] = new SealData { Count = 1, Max = 1 };
    branch.Value[eValueNumber.VALUE_4] = 1;
    Check(Choose(721) == 22, "protected seal owner is skipped");
    target.ProtectionTargetData.Enable = false;
    Check(Choose(721) == 11 && Choose(2000) == 11, "unprotected owner counts");
}

SharedSpineCheck.Run();
CurrentEnemyCheck.Run();

var timer = new TranscendDamageDataForSkillAction { Timer = unit.DeltaTimeForPause, Target = unit };
var job = (System.Collections.IEnumerator)typeof(TranscendDamageDataForSkillAction)
    .GetMethod("updateTimer", hidden)!.Invoke(timer, null)!;
Check(job.MoveNext() && timer.Timer > 0, "wait before first tick");
Check(job.MoveNext() && timer.Timer == 0, "survive exact zero");
Check(!job.MoveNext(), "expire below zero");

BattleFrameBoundaryCheck.Run();

var shot = new Shot();
Check(shot.Test(10, 1) && shot.Test(-10, -1), "linear pass-through");
Check(!shot.Test(-10, 1) && !shot.Test(10, -1), "not reached");
Check(!shot.Test(10, 1, Move.HORIZONTAL), "horizontal overlap only");
Check(!shot.Test(10, 1, Move.PARABORIC), "arc overlap only");
Check(shot.Test(0, 1, Move.HORIZONTAL), "horizontal contact");

var previousManager = BattleManager.Instance;
try
{
    // A reused worker can arrive here after a boss occupied MAIN_POS_1.
    // Check the actual assignment and the X coordinate used by WaveStartProcess.
    var manager = new BattleManager { EnemyList = new(), HasBoss = true };
    BattleManager.Instance = manager;
    var managerType = typeof(BattleManager);
    managerType.GetProperty("BlackOutUnitList")!.SetValue(manager, new List<UnitCtrl>());
    managerType.GetProperty("CoroutineManager")!.SetValue(manager, new CoroutineManager());
    var setup = managerType.GetMethod("setupEnemyProcess", hidden)!.CreateDelegate<Action>(manager);
    var place = typeof(UnitCtrl).GetMethod("resetPosForEnemyUnit", hidden)!
        .CreateDelegate<Action<UnitCtrl, eUnitRespawnPos>>();
    for (int i = 0; i < 5; ++i)
    {
        var enemy = new UnitCtrl
        {
            gameObject = new GameObject(), IsOther = true, ToadDatas = new(), BossPartsListForBattle = new()
        };
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(enemy, manager);
        manager.EnemyList.Add(enemy);
    }
    setup();
    Check(!manager.HasBoss, "a wave without a rear boss must release MAIN_POS_1");
    for (int i = 0; i < manager.EnemyList.Count; ++i)
    {
        var enemy = manager.EnemyList[i];
        Check(enemy.RespawnPos == BattleDefine.GetUnitRespawnPos(i, true), $"arena slot {i}");
        place(enemy, enemy.RespawnPos);
        Check(enemy.transform.localPosition.x == 560f + i * 200f, $"arena opening X {i}");
    }

    manager.BossUnit = manager.EnemyList[0];
    managerType.GetProperty("IsBossBattle")!.SetValue(manager, true);
    manager.HasBoss = true;
    managerType.GetProperty(nameof(BattleManager.FrameCount))!.SetValue(manager, 17911);
    managerType.GetMethod("ResetPerBattleTransientState", hidden)!.Invoke(manager, null);
    Check(manager.FrameCount == 0, "unit initialization must not see the previous battle clock");
    Check(!manager.HasBoss && manager.BossUnit == null && !manager.IsBossBattle,
        "previous boss cleared before player creation");
}
finally
{
    BattleManager.Instance = previousManager;
}

Console.WriteLine("PASS TimingPrecisionProbe");

sealed class Target : BasePartsData
{
    public override Vector3 GetPosition() => Vector3.zero;
    public override Vector3 GetColliderCenter() => Vector3.zero;
    public override Vector3 GetColliderSize() => new Vector3(2, 0, 0);
}

sealed class Shot : FirearmCtrl2
{
    public Shot() : base("probe") { FireTarget = new Target(); data = new FirearmCtrlData(); }
    public bool Test(float x, float direction, Move mode = Move.LINEAR)
    {
        data.MoveType = mode;
        speed = new Vector3(direction, 0, 0);
        position = new Vector3(x, 0, 0);
        return (bool)typeof(FirearmCtrl2).GetMethod("collisionDetection",
            BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(this, new object[] { false, 1f })!;
    }
}
