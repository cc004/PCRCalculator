using UnityEngine;
using State = Elements.UnitCtrl.eAbnormalState;
using Move = PCRCaculator.Battle.eMoveTypes;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

Check((int)UnitCtrl.ActionState.UNION_BURST == 2 && (int)UnitCtrl.ActionState.SUMMON == 6 &&
      (int)UnitCtrl.ActionState.DIE == 7 && (int)UnitCtrl.ActionState.GAME_START == 8, "battle action IDs");
Check(BattleDefine.MAX_DAMAGE == 9_999_999d, "damage limit");
foreach (DirectionType direction in Enum.GetValues<DirectionType>())
{
    bool front = direction is DirectionType.FRONT or DirectionType.FRONT_INCLUDE_FLIGHT or DirectionType.FRONT_WITHOUT_SUMMON;
    Check(UnitActionController.GetAttackSide(direction, new UnitCtrl()) == (front ? 1 : 0) &&
          UnitActionController.GetAttackSide(direction, new UnitCtrl { IsLeftDir = true }) == (front ? -1 : 0),
          $"attack side {direction}");
}

{
    var color = new Skill().BlackoutColor;
    Check(color.r == 0f && color.g == 0f && color.b == 0f && BitConverter.SingleToInt32Bits(color.a) == 0x3F75F5F6,
        "skill uses the default blackout color with the client alpha bits");
}
string Describe(UnitCtrl.ActionState state) =>
    new PCRCaculator.Guild.UnitStateChangeData(0, UnitCtrl.ActionState.IDLE, state).GetMainDescribe();
Check(Describe(UnitCtrl.ActionState.DAMAGE) == "切换到无法行动状态" && Describe(UnitCtrl.ActionState.SUMMON) == "切换到召唤状态" &&
      Describe(UnitCtrl.ActionState.DIE) == "切换到死亡状态" && Describe(UnitCtrl.ActionState.GAME_START) == "切换到开局状态" &&
      Describe(UnitCtrl.ActionState.LOSE) == "切换到败北状态",
    "state names follow the battle action IDs");
typeof(ExcelHelper.ExcelHelper).GetMethod("AddStateColors", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
Check(ExcelHelper.ExcelHelper.stateColors[(int)UnitCtrl.ActionState.DIE] == System.Drawing.Color.FromArgb(135, 135, 135) &&
      ExcelHelper.ExcelHelper.stateColors[(int)UnitCtrl.ActionState.GAME_START] == System.Drawing.Color.FromArgb(172, 255, 167) &&
      ExcelHelper.ExcelHelper.stateColors[(int)UnitCtrl.ActionState.LOSE] == System.Drawing.Color.FromArgb(255, 167, 209),
    "timeline colors follow the battle action IDs");
Check(typeof(BattleDefine).GetField(nameof(BattleDefine.SKILL_ENERGY_MAX))!.FieldType == typeof(double) &&
      typeof(BattleDefine).GetField(nameof(BattleDefine.MIN_CRITICAL_DAMAGE_RATE))!.FieldType == typeof(long),
      "energy cap and critical minimum types");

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

{
    var previousMain = PCRCaculator.MainManager.Instance;
    var previous = BattleManager.Instance;
    try
    {
        BattleManager.Instance = new BattleManager();
        var slots = typeof(DivisionAction).GetField("divisionDataList", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var main = PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
        const int enemyId = 1000123;
        main.EnemyDataDic[enemyId] = new() { unit_id = 207001, skillData = new() { UB = 71 } };
        main.SkillDataDic[71] = new() { skillactions = new[] { 81, 82, 83 } };
        main.SkillActionDic[81] = new() { type = 51, details = new[] { enemyId, 999 } };
        main.SkillActionDic[82] = new() { type = 52, details = new[] { 456, 789 } };
        main.SkillActionDic[83] = new() { type = 15, details = new[] { 123, 4567 } };
        var collect = typeof(PCRCaculator.ABExTool).GetMethod("CollectSummonUnitIdsForPrepare", BindingFlags.NonPublic | BindingFlags.Static)!;
        Check(((IEnumerable<int>)collect.Invoke(null, new object[] { enemyId })!).SequenceEqual(new[] { enemyId, 4567 }),
            "prepare division and summon resources, not body width");
        var prefab = new GameObject();
    const int mappedEnemy = 610019401;
    main.EnemyDataDic[mappedEnemy] = new() { unit_id = 307804, detailData = new() { prefab_id = 307801 } };
    main.EnemyDataDic[610019101] = new() { unit_id = 307801, detailData = new() { prefab_id = 307800 } };
    const int questSummon = 800100112;
    main.databaseCache.summonEnemyParameters[questSummon] = new() { unit_id = 207501, detailData = new() { prefab_id = 207500 } };
    Check(UnitUtility.GetUnitResourceId(questSummon) == 207501 &&
        UnitUtility.GetSummonResourceId(questSummon) == 207500 && UnitUtility.GetSummonResourceId(207501) == 207500,
        "quest summon resolves the same prefab from the enemy and unit IDs");
    var cache = typeof(PCRCaculator.ABExTool).GetField("GetAssetBundleByNameCache", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
    foreach (int resolved in new[] { 207000, 307801, 207500 })
    {
        PCRCaculator.ABExTool.AssetBundleDic[$"all_battleunit_{resolved}.unity3d"] = null;
        PCRCaculator.ABExTool.AssetBundleDic[$"all_battleunit_{resolved / 100 * 100 + 99}.unity3d"] = null;
        cache.GetType().GetMethod("Add")!.Invoke(cache, new object[] {
            (typeof(GameObject), $"all_battleunitprefab_{resolved}.unity3d", "prefab", true), prefab });
    }
    foreach (int id in new[] { 0, enemyId, mappedEnemy, questSummon })
        {
            var division = new DivisionAction
            {
                ActionDetail1 = id, ActionDetail2 = 4567, ActionDetail3 = 8901,
                Value = new ValueDictionary { [eValueNumber.VALUE_3] = 100.2d,
                    [eValueNumber.VALUE_4] = -301d, [eValueNumber.VALUE_5] = Math.BitDecrement(2d) }
            };
            division.Initialize(new UnitCtrl());
            var list = (System.Collections.IList)slots.GetValue(division)!;
            Check(list.Count == (id == 0 ? 0 : 3), "division uses detail 1 for all slots");
            if (id == 0) continue;
            object Read(int i, string key) => list[i]!.GetType().GetProperty(key)!.GetValue(list[i])!;
            Check(Enumerable.Range(0, 3).All(i => (int)Read(i, "DivisionId") == id &&
                ReferenceEquals(Read(i, "Prefab"), prefab)), "resolve the enemy prefab without changing the division ID");
            Check((float)Read(0, "PositionX") == (float)100.2d / 10f && (float)Read(1, "PositionX") == -30.1f,
                "division position converts to Single before division");
            Check(Convert.ToInt32(Read(1, "RespawnPos")) == 1 && Convert.ToInt32(Read(2, "RespawnPos")) == 2,
                "division respawn position uses the absolute remainder and DoubleToInt");
        }
    }
    finally
    {
        BattleManager.Instance = previous;
        PCRCaculator.MainManager.Instance = previousMain;
    }
}

Check(new BattleManager { BattleLeftTime = 89.993f }.GetMiliLimitTime() == 89993, "milliseconds");

{
    var raid = new BattleManager();
    var category = typeof(BattleManager).GetProperty(nameof(BattleManager.BattleCategory))!;
    for (int id = -1; id <= 82; id++)
    {
        category.SetValue(raid, (eBattleCategory)id);
        bool main = id is 25 or 29 or 35 or 80 or 81;
        Check(raid.IsMainStoryRaidBattle == main && raid.IsSubStoryRaidBattle == (id == 26) &&
            raid.IsEmpressBossBattle == (id is 80 or 81), $"story raid category {id}");
        Check(raid.IsAuraRemainBattle() == (main || id == 26), $"story raid aura {id}");
    }
}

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
    var slipTarget = new UnitCtrl();
    typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(slipTarget, manager);
    var extension = (ExtendSlipDamageAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ExtendSlipDamageAction));
    extension.Value = new ValueDictionary { [eValueNumber.VALUE_1] = 8.02d, [eValueNumber.VALUE_2] = 3.25d };
    extension.ExecAction(unit, new BasePartsData { Owner = slipTarget }, 0, branchController,
        new Skill(), 0, new(), branch.Value, null);
    Check(slipTarget.ExtendSlipDamageData.ExtendValue == (float)(8.02d + 100d) / 100f &&
          slipTarget.ExtendSlipDamageData.Duration == 3.25d, "slip extension reads the action before narrowing");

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

    var child = (IfForChildlenAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(IfForChildlenAction));
    child.ActionDetail2 = 101;
    child.ActionDetail3 = 102;
    child.Value = new ValueDictionary { [eValueNumber.VALUE_1] = 11, [eValueNumber.VALUE_2] = 22, [eValueNumber.VALUE_3] = 1 };
    child.TargetList = new() { parts };
    child.TargetNum = 1;
    var failures = new List<string>();
    void Child(int detail, bool expected, double suppliedThreshold = 1)
    {
        child.ActionDetail1 = detail;
        var skill = new Skill();
        var enabled = new Dictionary<int, bool>();
        var values = new ValueDictionary { [eValueNumber.VALUE_3] = suppliedThreshold };
        child.ExecAction(unit, parts, 0, branchController, skill, 0, enabled, values, _ => { });
        if (enabled[101] != expected || enabled[102] == expected || skill.EffectBranchId != (expected ? 11 : 22))
            failures.Add($"child {detail}, expected {expected}");
    }
    flags[(int)State.SLOW] = false;
    foreach (var state in new[] { State.POISON, State.POISON2,
        State.POISON_BY_BEHAVIOUR, State.CURSE, State.CURSE2,
        State.HEX, State.VENOM, State.FLIGHT })
    {
        flags[(int)state] = true;
        Child(502, state is State.POISON or State.POISON2 or State.POISON_BY_BEHAVIOUR);
        Child(501, state is State.CURSE or State.CURSE2);
        Child(1602, state == State.FLIGHT);
        if (Choose(1602) != (state == State.FLIGHT ? 11 : 22)) failures.Add("all 1602");
        flags[(int)state] = false;
    }
    // Only the first target is in range. Its protector is the second target.
    child.TargetList.Add(target.ProtectionTargetData.ProtectionParts);
    Child(2001, false);
    Child(2000, true, 2);
    target.ProtectionTargetData.Enable = true;
    Child(2000, false);
    Child(2001, true);
    child.TargetNum = 2;
    child.Value[eValueNumber.VALUE_3] = 2;
    Child(2001, false, 2);
    child.Value[eValueNumber.VALUE_3] = Math.BitDecrement(2d);
    Child(2001, false, Math.BitDecrement(2d));
    typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(target, manager);
    const long full = (1L << 54) + 1;
    typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(target, full);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(target, (LongWithEx)full);
    Child(900, true);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(target, (LongWithEx)(full - 1));
    Child(900, false);
    Check(failures.Count == 0, string.Join(", ", failures));
}

{
    var oldBattle = BattleManager.Instance;
    try
    {
        BattleManager.Instance = new BattleManager();
        var extend = new AddAbnormalEffectTimeAction { ActionDetail1 = (int)eActionType.SILENCE };
        var selectStates = typeof(AddAbnormalEffectTimeAction).GetMethod("createTargetStateList",
            BindingFlags.Instance | BindingFlags.NonPublic)!
            .CreateDelegate<Func<ValueDictionary, List<State>>>(extend);
        var values = new ValueDictionary
        {
            [eValueNumber.VALUE_4] = 0d, [eValueNumber.VALUE_5] = 1d,
            [eValueNumber.VALUE_6] = 2d, [eValueNumber.VALUE_7] = -1d
        };
        Check(selectStates(values).SequenceEqual(new[] { State.SILENCE, State.UB_SILENCE, State.BERSERK }),
            "extend silence, UB silence and berserk in slot order");
        values[eValueNumber.VALUE_4] = Math.BitIncrement(-1d);
        values[eValueNumber.VALUE_5] = Math.BitDecrement(2d);
        values[eValueNumber.VALUE_6] = 3d;
        Check(selectStates(values).SequenceEqual(new[] { State.SILENCE, State.UB_SILENCE }),
            "skip only exact -1 and truncate target values");
    }
    finally { BattleManager.Instance = oldBattle; }
}

LoopTriggerCheck.Run();
ProtectionCheck.Run();
UnitGroupCheck.Run();
SharedSpineCheck.Run();
CurrentEnemyCheck.Run();
IdleOnlyUnionBurstCheck.Run();
WalkTargetCheck.Run();

foreach (int type in new[] { 1, 2 })
{
    var owner = new UnitCtrl { PlayingNoCutinMotion = true };
    typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(owner, new BattleManager());
    var part = new BasePartsData { Owner = owner };
    int Count() => type == 1 ? part.AbnormalResistIdSetCount : part.DebuffResistIdSetCount;
    var action = (ChangeResistIdAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ChangeResistIdAction));
    action.ActionDetail1 = type;
    action.Value = new();
    var resistTimer = typeof(ChangeResistIdAction).GetMethod("updateResistId", hidden)!
        .CreateDelegate<Func<BasePartsData, int, System.Collections.IEnumerator>>(action);
    action.Value[eValueNumber.VALUE_1] = (double)BattleManager.DeltaTime_60fps + 1e-10;
    var shortTimer = resistTimer(part, Count());
    Check(shortTimer.MoveNext() && !shortTimer.MoveNext() && Count() == 1, "resist duration uses float");

    action.Value[eValueNumber.VALUE_1] = 30;
    var stale = resistTimer(part, 0);
    var active = resistTimer(part, Count());
    Check(stale.MoveNext() && active.MoveNext() && active.MoveNext(), "resist active before idle");
    owner.IdleOnly = true;
    Check(!stale.MoveNext() && Count() == 1, "old timer must not overwrite newer resistance");
    Check(!active.MoveNext() && Count() == 2, "idle restores battle start resistance");
}

lists[UnitCtrl.eAbnormalState.SLOW].Add(2);
lists[UnitCtrl.eAbnormalState.HASTE].Add(3);
lists[UnitCtrl.eAbnormalState.HASTE_OVERLAP].Add(4);
unit.CureAbnormalState(CureAction.eCureActionType.SLOW);
Check(lists[UnitCtrl.eAbnormalState.SLOW].Count == 0 && lists[UnitCtrl.eAbnormalState.SLOW_OVERLAP].Count == 0 &&
    lists[UnitCtrl.eAbnormalState.HASTE].Count == 1 && lists[UnitCtrl.eAbnormalState.HASTE_OVERLAP].Count == 1,
    "remove both slow lists without removing haste");
unit.CureAbnormalState(CureAction.eCureActionType.HASTE);
Check(lists[UnitCtrl.eAbnormalState.HASTE].Count == 0 && lists[UnitCtrl.eAbnormalState.HASTE_OVERLAP].Count == 0,
    "remove both haste lists");

var timer = new TranscendDamageDataForSkillAction { Timer = unit.DeltaTimeForPause, Target = unit };
var job = (System.Collections.IEnumerator)typeof(TranscendDamageDataForSkillAction)
    .GetMethod("updateTimer", hidden)!.Invoke(timer, null)!;
Check(job.MoveNext() && timer.Timer > 0, "wait before first tick");
Check(job.MoveNext() && timer.Timer == 0, "survive exact zero");
Check(!job.MoveNext(), "expire below zero");

var moveOffset = typeof(MoveAction).GetMethod("calculatePosotion", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<UnitCtrl, BasePartsData, UnitActionController, ValueDictionary, Vector3>>();
var moveValues = new ValueDictionary { [eValueNumber.VALUE_1] = 16_777_217d };
var movePart = new BasePartsData { Owner = new UnitCtrl { BodyWidth = 2f } };
Check(moveOffset(new UnitCtrl(), movePart, null, moveValues).x == -16_777_216f,
    "round the move distance to Single before adding the two half widths");

var moving = (MoveAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(MoveAction));
typeof(MoveAction).GetProperty("initialState", hidden)!.SetValue(moving, UnitCtrl.ActionState.SKILL);
var idleMover = new UnitCtrl();
typeof(UnitCtrl).GetField("_idleOnly", hidden)!.SetValue(idleMover, true);
var resetHeight = (System.Collections.IEnumerator)typeof(MoveAction).GetMethod("resetPositionY", hidden)!
    .Invoke(moving, new object[] { new Skill(), idleMover })!;
Check(!resetHeight.MoveNext(), "idle-only mover exits before reading animation or changing height");
var controller = new UnitActionController();
var interrupted = new Skill { SkillId = 42 };
var nextSkill = new Skill { SkillId = 43 };
typeof(UnitActionController).GetProperty("skillDictionary")!.SetValue(controller,
    new Dictionary<int, Skill> { [42] = interrupted, [43] = nextSkill });
var returnEnd = (System.Collections.IEnumerator)typeof(MoveAction).GetMethod("moveType4ReturnEnd", hidden)!
    .Invoke(moving, new object[] { controller, new UnitCtrl(), interrupted })!;
Check(!returnEnd.MoveNext() && interrupted.Cancel && !nextSkill.Cancel, "interrupted return cancels only the moving skill");

{
    var oldGame = MyGameCtrl.Instance;
    try
    {
        MyGameCtrl.Instance = new MyGameCtrl { IsAutoMode = true };
        var manager = new BattleManager { skipping = true, UnitList = new() };
        typeof(BattleManager).GetProperty("GameState")!.SetValue(manager, eBattleGameState.PLAY);
        typeof(BattleManager).GetProperty("LKLFFOFDCHK", hidden)!.SetValue(manager, true);
        var owner = new UnitCtrl();
        var actor = new UnitCtrl { ToadDatas = new(), unitActionController = new(), UnionBurstSkillId = 1, StandByDone = true };
        new GameObject().AddComponent(actor);
        actor.Awake();
        var battleField = typeof(UnitCtrl).GetField("staticBattleManager", hidden)!;
        battleField.SetValue(owner, manager);
        battleField.SetValue(actor, manager);
        var hp = typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!;
        hp.SetValue(actor, (LongWithEx)1L);
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Energy))!.SetValue(actor, (DoubleWithEx)1000d);
        actor.SkillLevels[1] = 1;
        typeof(UnitCtrl).GetProperty("skillTargetList", hidden)!.SetValue(actor, new List<UnitCtrl> { owner });

        Check(actor.IsAutoOrUbExecTrying(), "regular unit can auto without a summon source");
        foreach (var type in new[] { SummonAction.eSummonType.SUMMON, SummonAction.eSummonType.PHANTOM })
        {
            actor.SummonType = type;
            actor.SummonSource = owner;
            hp.SetValue(owner, (LongWithEx)1L);
            Check(actor.IsAutoOrUbExecTrying(), "living source allows auto UB");
            hp.SetValue(owner, (LongWithEx)0L);
            Check(!actor.IsAutoOrUbExecTrying(), "zero source HP blocks auto UB even before death state");
            actor.pressing = true;
            Check(actor.IsAutoOrUbExecTrying(), "explicit MZQ input still takes precedence");
            actor.pressing = false;
            actor.SummonSource = null;
            Check(!actor.IsAutoOrUbExecTrying(), "missing source blocks auto UB");
        }

        actor.SummonType = SummonAction.eSummonType.NONE;
        actor.TauntSource = new BasePartsData { Owner = owner };
        var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", hidden)!.GetValue(actor)!;
        foreach (bool side in new[] { false, true })
        {
            owner.IsOther = actor.IsOther = side;
            flags[(int)UnitCtrl.eAbnormalState.TAUNT] = false;
            Check(actor.IsSkillReady && actor.IsSkillReadyExceptEnergy, "expired taunt ignores the old source");
            actor.UnionBurstCoolDownTime = (float)5.55d;
            actor.SubtractCoolDownTime(1f, true);
            Check(actor.UnionBurstCoolDownTime == (float)5.55d, "blackout freezes UB cooldown");
            for (int frame = 0; frame < 332; ++frame)
                actor.SubtractCoolDownTime(BattleManager.DeltaTime_60fps, false);
            Check(!actor.IsSkillReady && !actor.IsSkillReadyExceptEnergy, "remaining cooldown blocks both UB gates");
            actor.SubtractCoolDownTime(BattleManager.DeltaTime_60fps, false);
            Check(actor.UnionBurstCoolDownTime == -1.7140060663223267e-05f && actor.IsSkillReady && actor.IsSkillReadyExceptEnergy,
                "333 single-precision subtractions release both UB gates without clamping the remainder");
            flags[(int)UnitCtrl.eAbnormalState.TAUNT] = true;
            Check(!actor.IsSkillReady && !actor.IsSkillReadyExceptEnergy, "same-side taunt blocks both UB gates");
            owner.IsOther = !side;
            Check(actor.IsSkillReady && actor.IsSkillReadyExceptEnergy, "opposing taunt still permits UB");
        }
    }
    finally
    {
        MyGameCtrl.Instance = oldGame;
    }
}

BattleFrameBoundaryCheck.Run();
SpineTrackCheck.Run();

UbEffectSkipCheck.Run();
var beforeAction = BattleManager.Instance;
var flying = new UnitCtrl();
var flyingBattle = typeof(UnitCtrl).GetField("staticBattleManager", hidden)!;
var beforeFlyingBattle = flyingBattle.GetValue(flying);
try
{
    BattleManager.Instance = new BattleManager { UnitList = new(), EnemyList = new(), skipping = true };
    {
        var owner = new UnitCtrl { gameObject = new GameObject() };
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(owner, BattleManager.Instance);
        owner.DummyPartsData = new BasePartsData { Owner = owner };
        typeof(UnitCtrl).GetField("bottomTransform", hidden)!.SetValue(owner, owner.gameObject.transform);
        var ctrl = new UnitActionController { Owner = owner, transform = owner.transform };
        typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(ctrl, BattleManager.Instance);
        var shield = new AllUnitSealDamageCutAction { ActionDetail1 = 101, ActionDetail2 = 102 };
        var direct = new ActionParameter { ActionId = 101, ActionChildrenIndexes = new() { 3 } };
        var buff = new ActionParameter { ActionId = 102, ActionChildrenIndexes = new() };
        var dependent = new ActionParameter { ActionChildrenIndexes = new() { 4 } };
        var grandchild = new ActionParameter { ActionChildrenIndexes = new() };
        var triggered = new Skill { ActionParameters = new() { shield, direct, buff, dependent, grandchild }, HasParentIndexes = new() { 3, 4 } };
        foreach (var param in triggered.ActionParameters)
        {
            param.Initialize();
            param.ActionType = param == shield ? eActionType.ALL_UNIT_SEAL_DAMAGE_CUT : eActionType.BUFF_DEBUFF;
            param.TargetAssignment = eTargetAssignment.OWNER_SITE;
            param.TargetSort = PriorityPattern.FORWARD;
            param.TargetNum = 99;
            param.TargetList = new();
            param.Value = new() { [eValueNumber.VALUE_1] = 0 };
        }
        shield.ExecActionOnStart(triggered, owner, ctrl);
        shield.ReadyAction(owner, ctrl, triggered);
        var summon = new UnitCtrl { SummonType = SummonAction.eSummonType.SUMMON, SummonSource = owner };
        summon.DummyPartsData = new BasePartsData { Owner = summon };
        summon.DummyPartsData.SetAbnormalResistId(0, true);
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(summon, BattleManager.Instance);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(summon, (LongWithEx)1000L);
        var team = BattleManager.Instance.UnitList;
        team.Add(summon);
        ctrl.ExecSkillWithTargetPartsAndActionList(triggered, owner.DummyPartsData, new() { buff }, true);
        Check(buff.TargetList.Count == 1 && buff.TargetList[0].Owner == summon, "a summon arriving after cast receives the triggered buff");
        Check(direct.NoDelayExecByTriggerOnly && buff.NoDelayExecByTriggerOnly && dependent.NoDelayExecByTriggerOnly &&
            !shield.NoDelayExecByTriggerOnly && !grandchild.NoDelayExecByTriggerOnly, "seal damage cut marks targets and direct children only");

        team.Clear();
        ctrl.ExecSkillWithTargetPartsAndActionList(triggered, owner.DummyPartsData, new() { buff }, true);
        Check(!ctrl.ExecActionWithDelayAndTarget(buff, triggered, summon.DummyPartsData, 0).MoveNext(),
            "a trigger-only action does not start on its own delay");
        Check(buff.TargetList.Count == 0, "a departed summon is not targeted again");
    }

    var filter = typeof(UnitActionController).GetMethod("filterTargetByFlight", hidden)!
        .CreateDelegate<Action<ActionParameter>>(new UnitActionController());
    flyingBattle.SetValue(flying, BattleManager.Instance);
    var air = new BasePartsData { Owner = flying };
    var ground = new BasePartsData { Owner = new UnitCtrl() };
    var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", hidden)!.GetValue(flying)!;
    flags[(int)UnitCtrl.eAbnormalState.FLIGHT] = true;
    flying.gameObject = new GameObject();
    flying.DummyPartsData = air;
    typeof(UnitCtrl).GetField("bottomTransform", hidden)!.SetValue(flying, flying.gameObject.transform);
    var reflectionController = new UnitActionController { Owner = flying, transform = flying.transform };
    typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(reflectionController, BattleManager.Instance);
    var reflection = new AttackAction
    {
        ActionType = eActionType.REFLEXIVE, TargetAssignment = eTargetAssignment.OWNER_SITE,
        TargetSort = PriorityPattern.ABSOLUTE_POSITION, TargetNum = 1, TargetList = new(),
        Value = new() { [eValueNumber.VALUE_1] = 0 }, ActionChildrenIndexes = new() { 1 }
    };
    var child = new AttackAction
    {
        ReferencedByReflection = true, TargetAssignment = eTargetAssignment.OTHER_SIDE, TargetNum = 2,
        TargetSort = PriorityPattern.FORWARD, TargetList = new(), Value = new() { [eValueNumber.VALUE_1] = 0 }
    };
    var skill = new Skill { ActionParameters = new() { reflection, child } };
    typeof(UnitActionController).GetProperty("skillDictionary")!.SetValue(reflectionController, new Dictionary<int, Skill> { [1] = skill });
    foreach (int detail in new[] { 1, 2, 3, 4 })
    {
        reflection.ActionDetail1 = detail;
        reflectionController.SearchTargetByAction(1);
        Check(child.IsFlightStateTargetByReflection == (detail == 1 || detail == 4), "center state " + detail);
        child.TargetList = new() { ground, air };
        filter(child);
        Check(child.TargetList.Single() == (detail == 1 || detail == 4 ? air : ground), "reflection center " + detail);
    }
    flags[(int)UnitCtrl.eAbnormalState.FLIGHT] = false;
    reflectionController.SearchTargetByAction(1);
    Check(!child.IsFlightStateTargetByReflection, "do not retain a previous target's flight state");

    air.SetAbnormalResistId(0, true);
    ground.SetAbnormalResistId(0, true);
    foreach (var (limit, reflected, effect, expected) in new[]
    {
        (-1, true, false, 0), (0, true, false, 1), (1, true, false, 1), (3, true, false, 2),
        (2, false, false, 0), (2, true, true, 0)
    })
    {
        var action = new ActionParameter
        {
            ActionType = eActionType.ATTACK, ActionId = 9, ActionChildrenIndexes = new(), Value = new(),
            ReferencedByReflection = reflected, ReferencedByEffect = effect, TargetNum = limit,
            TargetList = new() { ground, air }
        };
        action.Initialize();
        var trigger = new Skill { Cancel = true, ActionParameters = new() { action }, HasParentIndexes = new() { 0 } };
        reflectionController.ExecSkillWithTargetId(trigger, 9);
        Check(trigger.Cancel && action.AlreadyExecedData.Count == expected &&
            action.IsAppendTargetNum(ground.Owner) == (expected > 0), "trigger target count and cancel");
    }
    var awe = (List<AweAction.AweData>)typeof(UnitCtrl).GetProperty("aweDatas", hidden)!.GetValue(flying)!;
    awe.Add(new AweAction.AweData { Value = .25d });
    foreach (var (reflectionRef, effectRef, expected) in new[] { (true, false, true), (true, true, false), (false, false, false) })
    {
        var action = new PartsAction
        {
            ActionType = eActionType.ATTACK, ActionChildrenIndexes = new(), Value = new(),
            ReferencedByReflection = reflectionRef, ReferencedByEffect = effectRef, TargetNum = 1,
            TargetAssignment = eTargetAssignment.OTHER_SIDE, TargetList = new()
        };
        action.Initialize();
        action.IsSearchAndSorted = true;
        var trigger = new Skill { ActionParameters = new() { action }, HasParentIndexes = new() { 0 } };
        reflectionController.ExecSkillWithTargetParts(trigger, ground);
        Check(action.PreparedBy == flying && trigger.AweValue == .75d, "the caster supplies readiness and awe");
        Check(action.IsAppendTargetNum(ground.Owner) == expected, "only reflection can activate a referenced child");
    }
    awe.Clear();
    foreach (bool normalStart in new[] { false, true })
    foreach (int center in new[] { 1, 4 })
    {
        var parent = new ActionParameter
        {
            ActionType = eActionType.REFLEXIVE, ActionDetail1 = center, ActionId = 8,
            ActionChildrenIndexes = new() { 1 }, Value = new(), TargetList = new(), NoDelayExecByTriggerOnly = !normalStart
        };
        var repeated = new ActionParameter
        {
            ActionType = eActionType.ATTACK, ActionId = 9, ActionChildrenIndexes = new(), Value = new(),
            ReferencedByReflection = true, TargetNum = 1, TargetList = new() { ground }, NoDelayExecByTriggerOnly = !normalStart
        };
        parent.Initialize();
        repeated.Initialize();
        parent.IsSearchAndSorted = true;
        var reused = new Skill { ActionParameters = new() { parent, repeated }, HasParentIndexes = new() { 1 } };
        if (normalStart) reflectionController.ExecExSkill(reused);
        else reflectionController.ExecSkillWithTargetId(reused, 9);
        Check(repeated.TargetList.Count == 0 && repeated.AlreadyExecedData.Count == 0,
            $"empty reflection center {center} must clear old targets before registration, normalStart={normalStart}");
    }
    var normal = new Skill { Cancel = true, ActionParameters = new() };
    reflectionController.ExecExSkill(normal);
    Check(!normal.Cancel, "normal start still clears cancel");
}
finally
{
    flyingBattle.SetValue(flying, beforeFlyingBattle);
    BattleManager.Instance = beforeAction;
}

{
    var previous = PCRCaculator.MainManager.Instance;
    try
    {
        var db = PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
        db.databaseCache.SpSkillBaseIds[21] = 11;
        db.databaseCache.SpSkillBaseIds[22] = 99;
        var data = new UnitParameter { SkillData = new MasterUnitSkillData.UnitSkillData(
            union_burst: 1, union_burst_evolution: 2, main_skill_1: 11, main_skill_evolution_1: 12,
            main_skill_revolution_1: 13, ex_skill_1: 31, ex_skill_evolution_1: 32,
            sp_skill_1: 21, sp_skill_evolution_1: 23, sp_skill_revolution_1: 25,
            sp_skill_2: 22, sp_skill_evolution_2: 24, sp_skill_revolution_2: 26) };
        var actor = new UnitCtrl { SkillLevels = new()
            { [1] = 1, [2] = 2, [11] = 11, [12] = 12, [13] = 13, [31] = 31, [32] = 32 } };
        typeof(UnitCtrl).GetProperty("Level")!.SetValue(actor, 80);
        var spLevel = typeof(UnitCtrl).GetMethod("searchSpSkillLevel", hidden)!
            .CreateDelegate<Func<int, UnitParameter, int>>(actor);
        Check(spLevel(1, data) == 2 && spLevel(31, data) == 32, "SP references UB and EX evolutions");
        var levels = typeof(UnitCtrl).GetMethod("createSpSkillLevels", hidden)!
            .CreateDelegate<Func<UnitParameter, List<SkillLevelInfo>>>(actor)(data);
        Check(actor.LevelFixedSpSkillIdList.SequenceEqual(new[] { 25, 23, 21 }), "only mapped SP levels are fixed");
        Skill Make(int id) => new Skill { SkillId = id, ActionParameters = new(),
            Level = levels.Single(row => row.SkillId == id).SkillLevel };
        var ctrl = actor.unitActionController = new UnitActionController
        {
            SpecialSkillList = new() { Make(21), Make(22) },
            SpecialSkillEvolutionList = new() { Make(23), Make(24) },
            SpecialSkillRevolutionList = new() { Make(25), Make(26) }
        };
        Check(ctrl.SpecialSkillRevolutionList[1].Level == 80, "missing base skill uses unit level");
        typeof(UnitCtrl).GetProperty("attackPatternDictionary", hidden)!.SetValue(actor,
            new Dictionary<int, List<int>> { [3] = new() });
        actor.ChangeAttackPattern(3, 42);
        foreach (var list in new[] { ctrl.SpecialSkillList, ctrl.SpecialSkillEvolutionList, ctrl.SpecialSkillRevolutionList })
            Check(list[0].Level == 13 && list[1].Level == 42, "pattern changes only unfixed SP levels");
        actor.SkillLevels[13] = 0;
        Check(spLevel(11, data) == 12, "SP inherits main evolution when revolution is inactive");
        actor.SkillLevels[12] = 0;
        Check(spLevel(11, data) == 11, "SP inherits base skill when both upgrades are inactive");
    }
    finally { PCRCaculator.MainManager.Instance = previous; }
}

var shot = new Shot();
FirearmTargetCheck.Run();
Check(shot.Test(10, 1) && shot.Test(-10, -1), "linear pass-through");
Check(!shot.Test(-10, 1) && !shot.Test(10, -1), "not reached");
Check(!shot.Test(10, 1, Move.HORIZONTAL), "horizontal overlap only");
Check(!shot.Test(10, 1, Move.PARABORIC), "arc overlap only");
Check(shot.Test(0, 1, Move.HORIZONTAL), "horizontal contact");

{
    var saved = BattleManager.Instance;
    var savedGame = MyGameCtrl.Instance;
    try
    {
        MyGameCtrl.Instance = new MyGameCtrl { firearmPrefab = new GameObject() };
        var routines = new CoroutineManager();
        routines.Init(new());
        var battle = BattleManager.Instance = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
        var source = new UnitCtrl { FirearmCtrlsOnMe = new() };
        var victim = new UnitCtrl { FirearmCtrlsOnMe = new(), ActionsTargetOnMe = new() };
        var target = new Target { Owner = victim };
        var pending = victim.FirearmCtrlsOnMe;
        FirearmCtrl2 Launch(float x, bool absolute = false, Move mode = Move.LINEAR)
        {
            var fire = new FirearmCtrl2("probe")
            {
                position = new Vector3(x, 0, 0),
                data = new FirearmCtrlData { MoveType = mode, MoveRate = 60f, HitDelay = .05f }
            };
            fire.Initialize(target, new(), new Skill(), new(), source, 0, false, absolute,
                Vector3.zero, new(), eTargetBone.BOTTOM);
            return fire;
        }

        void Tick(params FirearmCtrl2[] active)
        {
            foreach (var fire in active) fire._Update();
            routines._Update();
        }

        var near = Launch(-2f);
        var far = Launch(-6f);
        Check(pending.Count == 2 && source.FirearmCtrlsOnMe.Count == 0 && victim.ActionsTargetOnMe.Count == 0,
            "in-flight projectiles belong to the target independently of queued actions");
        bool hit = false;
        near.OnHitAction = _ =>
        {
            hit = true;
            Check(pending.Count == 1 && ReferenceEquals(pending[0], far),
                "remove only the landed projectile before invoking its hit action");
        };
        for (int i = 0; i < 8; ++i) Tick(near, far);
        Check(hit && pending.Count == 0, "stopping without a hit callback releases the other projectile");

        // A horizontal shot moving away from its target expires without hitting.
        var missed = Launch(1f, false, Move.HORIZONTAL);
        missed.OnHitAction = _ => throw new InvalidOperationException("a missed shot must not hit");
        for (int i = 0; i < 4; ++i) Tick(missed);
        Check(pending.Count == 0, "range expiry releases the target");

        // One unit per tick. Crossing the destination sets the hit flag, not reaching it exactly.
        var center = Launch(-3f, true);
        int hits = 0;
        center.OnHitAction = _ => ++hits;
        for (int i = 0; i < 4; ++i) Tick(center);
        Check(hits == 0 && pending.Count == 1, "absolute shot waits for crossing and hit delay");
        Tick(center);
        Check(hits == 1 && pending.Count == 0, "absolute shot fires after crossing the destination");

        var delayed = Launch(-1f, true, Move.HORIZONTAL);
        delayed.OnHitAction = _ => ++hits;
        for (int i = 0; i < 4; ++i) Tick(delayed);
        Check(pending.Count == 0 && hits == 1, "range expiry releases the target during hit delay");
        Tick(delayed);
        Check(hits == 2, "range expiry keeps the pending absolute hit");

        var effects = new UnitActionController
        {
            Owner = source,
            transform = new FixedTransformMonoBehavior.FixedTransform(new GameObject().transform)
        };
        typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(effects, battle);
        var create = typeof(UnitActionController).GetMethod("createNormalEffectPrefab2", hidden)!;
        void Fire(GameObject prefab, ActionParameter aim = null)
        {
            var effect = new NormalSkillEffect
            {
                EffectBehavior = eEffectBehavior.FIREARM, EffectTarget = eEffectTarget.OWNER,
                TargetBone = eTargetBone.BOTTOM, FireArmEndTargetBone = eTargetBone.BOTTOM,
                Prefab = prefab, PrefabLeft = prefab, TargetAction = aim,
                FireArmEndTarget = aim == null ? eEffectTarget.ALL_TARGET : eEffectTarget.TARGET_CENTER_FOR_FIREARM
            };
            create.Invoke(effects, new object[] { effect, new Skill(), target, target, true, 0f, false, 0, false });
        }

        var first = new Target { Owner = victim, Position = new Vector3(2, 0, 0) };
        var second = new Target { Owner = victim, Position = new Vector3(10, 0, 0) };
        var aim = new ActionParameter { TargetList = new() { first, second } };
        var group = new GameObject("center");
        group.AddComponent<FirearmCtrl>().SetDatas(new FirearmCtrlData
            { MoveType = Move.HORIZONTAL, MoveRate = 60f, HitDelay = 0f });
        foreach (int limit in new[] { 1, 0, 2, -1, 3 })
        {
            first.Reads = second.Reads = 0;
            aim.TargetNum = limit;
            Fire(group, aim);
            var fire = (FirearmCtrl2)pending.Single();
            float endX = limit == 1 || limit == -1 ? 2f : 6f;
            Check(fire.TargetPos.x == endX && fire.IsAbsolute, "center uses the signed target limit");
            Check(first.Reads == 2 && second.Reads == (endX == 2f ? 0 : 2),
                "read each included part separately for the maximum and minimum");
            Check(aim.TargetList.Count == 2 && aim.TargetList[0] == first && aim.TargetList[1] == second,
                "computing the center preserves the shared list");
            int landed = 0;
            fire.OnHitAction = _ =>
            {
                ++landed;
                Check(pending.Count == 0, "center releases the target before the callback");
            };
            for (int i = 0; i < endX + 1; ++i) Tick(fire);
            Check(landed == 0 && pending.Count == 1, "center waits through the crossing tick");
            Tick(fire);
            Check(landed == 1 && pending.Count == 0, "center hits one tick after crossing");
            Tick(fire);
            Check(!fire.IsPlaying && landed == 1, "ordinary shot stops after one callback");
        }

        var visual = new GameObject("summon");
        visual.AddComponent<SpineFireArm>().SetDatas(new FirearmCtrlData());
        Fire(visual);
        Check(pending.Count == 0, "SpineFireArm plays its own animation without reserving the target");

        var prepareSpine = typeof(PCRCaculator.ABExTool).GetMethod("GetSpineBundleNames",
            BindingFlags.Static | BindingFlags.NonPublic)!;
        var names = (IEnumerable<string>)prepareSpine.Invoke(null, new object[] { 103301 })!;
        Check(names.Contains("spine_skilleffect_1033001_01.unity3d"), "prepare the attack track before the cow lands");

        target.Position = new Vector3(0f, 1.75f, 0f);
        foreach (bool left in new[] { false, true })
        {
            var prefab = new GameObject("cow");
            var cow = prefab.AddComponent<SpineCowFireArm>();
            typeof(SpineCowFireArm).GetField("isLeftDir", hidden)!.SetValue(cow, left);
            cow.SetDatas(new FirearmCtrlData { MoveType = Move.HORIZONTAL, MoveRate = left ? -2.5f : 2.5f, HitDelay = 0f });
            Fire(prefab);
            var fire = (FirearmCtrl2)pending.Single();
            const float edge = 4.6296296f; // Client float table, 0x409425ed. Mono can keep inline division at higher precision.
            Check(fire.position.x == (left ? edge : -edge) && fire.position.y == target.GetPosition().y,
                "cow starts at the prefab's edge at target height");
            int landed = 0;
            fire.OnHitAction = shot =>
            {
                Check(pending.Count == 0 && shot.IsPlaying, "release before the cow hit callback");
                shot.OnHitAction = _ => throw new InvalidOperationException("a returning cow cannot hit twice");
                ++landed;
            };
            for (int i = 0; i < 80; ++i) Tick(fire);
            Check(landed == 0 && pending.Count == 1, "cow must cross the stage before contact");
            for (int i = 0; i < 40; ++i) Tick(fire);
            Check(landed == 1 && pending.Count == 0, "cow hits once and releases its target");
            Check(fire.OnHitAction == null && fire.IsPlaying, "cow clears its callback and returns after impact");
            for (int i = 0; i < 140 && fire.IsPlaying; ++i) Tick(fire);
            Check(!fire.IsPlaying && landed == 1 && (left ? fire.position.x > edge : fire.position.x < -edge),
                "returning cow crosses its launch edge without another hit");
        }

        // Crossing sets a pending hit. A death turn on the next tick must not cancel its cleanup.
        var contact = new GameObject("cow");
        var onContact = contact.AddComponent<SpineCowFireArm>();
        onContact.SetDatas(new FirearmCtrlData
            { MoveType = Move.HORIZONTAL, MoveRate = 2.5f, HitDelay = 0f, ColliderBoxSize = new float[3] });
        Fire(contact);
        var crossing = (FirearmCtrl2)pending.Single();
        int contacts = 0;
        crossing.OnHitAction = _ => ++contacts;
        for (int i = 0; i < 120 && crossing.position.x < -1f; ++i) Tick(crossing);
        Check(contacts == 0 && crossing.position.x > -1f, "contact detected before the callback");
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(victim, battle);
        victim.IsDead = true;
        Tick(crossing);
        Check(contacts == 1 && crossing.OnHitAction == null && pending.Count == 0, "death and pending contact");
        for (int i = 0; i < 150; ++i) Tick(crossing);
        Check(!crossing.IsPlaying && contacts == 1, "a pending hit consumes the return callback once");
        victim.IsDead = false;

        var delayedTurn = new FirearmCtrl2("turn") { data = new FirearmCtrlData { MoveRate = 2.5f } };
        var attack = (System.Collections.IEnumerator)typeof(FirearmCtrl2).GetMethod("updateAttack", hidden)!
            .Invoke(delayedTurn, new object[] { 0.6666667f })!; // 1033001_effect_attack
        var velocity = typeof(FirearmCtrl2).GetProperty("speed", hidden)!;
        battle.IsPausingEffectSkippedInThisFrame = true;
        Check(attack.MoveNext(), "paused cow attack waits without advancing");
        battle.IsPausingEffectSkippedInThisFrame = false;
        for (int i = 1; i <= 40; ++i)
            Check(attack.MoveNext() && ((Vector3)velocity.GetValue(delayedTurn)!).x == 0f, "wait for cow attack animation");
        Check(!attack.MoveNext() && ((Vector3)velocity.GetValue(delayedTurn)!).x == -2.5f, "turn after the final animation tick");

        var returning = new GameObject("cow");
        var returningCow = returning.AddComponent<SpineCowFireArm>();
        returningCow.SetDatas(new FirearmCtrlData { MoveType = Move.HORIZONTAL, MoveRate = 2.5f });
        Fire(returning);
        var flight = (FirearmCtrl2)pending.Single();
        flight.OnHitAction = _ => throw new InvalidOperationException("returning cow must not hit");
        for (int i = 0; i < 8; ++i) Tick(flight);
        float atDeath = flight.position.x;
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(victim, battle);
        victim.IsDead = true;
        Tick(flight);
        Check(flight.position.x < atDeath, "cow turns back when its target dies before contact");
        for (int i = 0; i < 12; ++i) Tick(flight);
        Check(!flight.IsPlaying, "returning cow leaves the stage at the launch edge");
    }
    finally
    {
        MyGameCtrl.Instance = savedGame;
        BattleManager.Instance = saved;
    }
}

{
    var routines = new CoroutineManager();
    routines.Init(new());
    var battle = new BattleManager();
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
    var channelController = new UnitActionController();
    typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(channelController, battle);
    var channel = (ContinuousAttackAction)System.Runtime.CompilerServices.RuntimeHelpers
        .GetUninitializedObject(typeof(ContinuousAttackAction));
    channel.ActionDetail1 = (int)ContinuousAttackAction.eContinuouAttackType.HP_RESUCE;
    channel.Value = new ValueDictionary { [eValueNumber.VALUE_1] = 0, [eValueNumber.VALUE_3] = 10 };
    var enemy = new UnitCtrl();
    var managerField = typeof(UnitCtrl).GetField("staticBattleManager", hidden)!;
    managerField.SetValue(unit, battle);
    managerField.SetValue(enemy, battle);
    unit.SetMaxHp(1000);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(enemy, (LongWithEx)100L);
    channel.ExecAction(unit, new BasePartsData { Owner = enemy }, 0, channelController, new Skill(), 0, null, channel.Value);
    routines._Update();
    Check(channel.ContinuousTargetCount == 1, "continuous attack registers a live target");
    enemy.SetCurrentHpZero();
    routines._Update();
    Check(channel.ContinuousTargetCount == 0, "continuous attack releases a defeated target");
}

var previousManager = BattleManager.Instance;
try
{
    Check(AbromalStateIconController.HasStatusIcon(eStateIconType.SWORD_SEAL) &&
        !AbromalStateIconController.HasStatusIcon(eStateIconType.NONE) &&
        !AbromalStateIconController.HasStatusIcon(eStateIconType.INVALID_VALUE), "no status atlas");
    var savedUi = PCRCaculator.Battle.BattleUIManager.Instance;
    try
    {
        var placeholder = new Sprite { name = "AtlasAbnormalState_placeholder" };
        new PCRCaculator.Battle.BattleUIManager
        {
            buffDebuffIcons = new()
            {
                placeholder, new Sprite { name = "AtlasAbnormalState_0" }, placeholder,
                new Sprite { name = "icon_status_112" }, new Sprite { name = "icon_status_113_bad" },
                new Sprite { name = "icon_status_0" }, new Sprite { name = "icon_status_-1" }
            }
        }.Awake();
        Check(AbromalStateIconController.HasStatusIcon((eStateIconType)1) &&
            !AbromalStateIconController.HasStatusIcon((eStateIconType)2), "indexed icon and placeholder");
    }
    finally { PCRCaculator.Battle.BattleUIManager.Instance = savedUi; }

    foreach (var icon in new[] { eStateIconType.SWORD_SEAL, eStateIconType.PHANTOMCORE_WEDGE,
                                 eStateIconType.NONE, eStateIconType.INVALID_VALUE })
    {
        var ticks = new CoroutineManager();
        ticks.Init(new());
        var sealBattle = BattleManager.Instance = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(sealBattle, ticks);
        var owner = new UnitCtrl();
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(owner, sealBattle);
        typeof(UnitCtrl).GetProperty("SealDictionary")!.SetValue(owner, new Dictionary<eStateIconType, SealData>());
        int changes = 0, counts = 0;
        owner.OnChangeState += (_, _, _) => changes++;
        owner.OnChangeStateNum += (_, _, _) => counts++;
        var seal = new SealAction { ActionDetail1 = 1, ActionDetail3 = 1,
            Value = new ValueDictionary { [eValueNumber.VALUE_5] = Math.BitDecrement(3d) } };
        seal.Initialize();
        seal.AppendTargetNum(owner, 0);
        void ApplySeal(double amount, double flag) => seal.ExecAction(owner, new BasePartsData { Owner = owner },
            0, null, new Skill(), 0, new(), new ValueDictionary
            {
                [eValueNumber.VALUE_1] = 4, [eValueNumber.VALUE_2] = (int)icon, [eValueNumber.VALUE_3] = 30,
                [eValueNumber.VALUE_4] = amount, [eValueNumber.VALUE_5] = flag
            });
        // The release count comes from the action, not from the modified values of this cast.
        ApplySeal(1, 9);
        var data = owner.SealDictionary[icon];
        var cancel = (SealDamageCountCancelData)data.SealCancelData;
        cancel.OnDamage();
        ApplySeal(1, 9);
        Check(cancel == data.SealCancelData && data.Count == 2, "additional seals keep the damage counter");
        cancel.OnDamage();
        Check(data.Count == 1, "damage threshold truncates to int");
        ApplySeal(Math.BitIncrement(-1d), Math.BitDecrement(1d));
        Check(data.Count == 0, "passive removal advances the timer immediately");
        Check(icon == eStateIconType.SWORD_SEAL ? changes == 2 && counts == 4 : changes == 0 && counts == 0,
            "icon notifications are independent of seal effects");
        ApplySeal(1, 9);
        ApplySeal(-1, 0);
        Check(data.Count == 1, "normal removal waits for the timer");
        ticks._Update();
        Check(data.Count == 0, "normal removal on the next tick");
    }

    // A reused worker can arrive here after a boss occupied MAIN_POS_1.
    // Check the actual assignment and the X coordinate used by WaveStartProcess.
    var manager = new BattleManager { EnemyList = new(), HasBoss = true };
    BattleManager.Instance = manager;
    var managerType = typeof(BattleManager);
    managerType.GetProperty("BlackOutUnitList")!.SetValue(manager, new List<UnitCtrl>());
    managerType.GetProperty("CoroutineManager")!.SetValue(manager, new CoroutineManager());
    var fields = new Dictionary<int, List<AbnormalStateDataBase>>();
    managerType.GetProperty("FieldDataDictionary", hidden)!.SetValue(manager, fields);
    var source = new UnitCtrl();
    source.BossPartsList.Add(new PartsData { Owner = source });
    var part = new HealPart { Owner = source };
    var heal = new HealFieldAction { ActionDetail1 = 1 };
    typeof(HealFieldAction).GetField("parts", hidden)!.SetValue(heal, part);
    heal.ExecAction(source, part, 0, null, new Skill(), 0, null,
        new ValueDictionary { [eValueNumber.VALUE_1] = 2, [eValueNumber.VALUE_3] = 1,
            [eValueNumber.VALUE_5] = 10, [eValueNumber.VALUE_7] = 100 });
    Check(((HealFieldData)fields[0].Single()).Value == 40_000_003d * 11000d / 10000d,
        "heal field reads the full part stat before heal enhancement");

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
        enemy.UnitParameter = new UnitParameter
        {
            UniqueData = new Elements.UnitData(100101, default, 1, 1, 1, 1, 1, default, new(), new(), new(), new(), 0, 0)
        };
        manager.EnemyList.Add(enemy);
    }
    var beforeSetup = MyGameCtrl.Instance;
    MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
    try { setup(); }
    finally { MyGameCtrl.Instance = beforeSetup; }
    Check(!manager.HasBoss, "a wave without a rear boss must release MAIN_POS_1");
    for (int i = 0; i < manager.EnemyList.Count; ++i)
    {
        var enemy = manager.EnemyList[i];
        Check(enemy.RespawnPos == BattleDefine.GetUnitRespawnPos(i, true), $"arena slot {i}");
        place(enemy, enemy.RespawnPos);
        Check(enemy.transform.localPosition.x == 560f + i * 200f, $"arena opening X {i}");
        float slotY = enemy.transform.localPosition.y;
        enemy.IsBonusEnemy = true;
        place(enemy, enemy.RespawnPos);
        var spawn = enemy.transform.localPosition;
        Check(spawn.x == 1500f && spawn.y == slotY && spawn.z == 0f,
            $"bonus enemy keeps its slot height at fixed X {i}");
        enemy.IsBonusEnemy = false;
        place(enemy, enemy.RespawnPos);
    }

    manager.BossUnit = manager.EnemyList[0];
    managerType.GetProperty("IsBossBattle")!.SetValue(manager, true);
    manager.HasBoss = true;
    var knock = new KnockAction();
    knock.Initialize();
    var knockSource = new UnitCtrl();
    var victim = new UnitCtrl { IsOther = true, ModeChangeUnableStateBarrier = true };
    var horizontal = (System.Collections.IEnumerator)typeof(KnockAction).GetMethod("updateKnockBackCoroutine", hidden)!
        .Invoke(knock, new object[] { victim, knockSource, 100f, 0.5f })!;
    var vertical = (System.Collections.IEnumerator)typeof(KnockAction).GetMethod("updateKnockUpDown", hidden)!
        .Invoke(knock, new object[] { victim })!;
    victim.IsUnbeatableForAutoRevival = true;
    Check(!horizontal.MoveNext() && !vertical.MoveNext() && victim.KnockBackEnableCount == 0,
        "revival between scheduling and the first tick cancels both displacements");
    victim.IsUnbeatableForAutoRevival = false;
    var first = new BasePartsData { Owner = victim };
    var second = new BasePartsData { Owner = victim };
    int triggers = 0;
    victim.OnSetCrowndControlForLoopTriggerList.Add(() => { triggers++; return true; });
    void Hit(BasePartsData part, int hit) => knock.ExecAction(knockSource, part, hit, null, null, 0, null, null, _ => { });
    Hit(first, 0);
    Hit(second, 0);
    Hit(first, 1);
    Check(triggers == 2, "one knockback check per hit and owner");
    knock.ReadyAction(knockSource, null, null);
    Hit(second, 0);
    knockSource.IsOther = true;
    Hit(first, 1);
    Check(triggers == 3, "new cast clears knockback targets and allies skip the control trigger");

    managerType.GetProperty(nameof(BattleManager.FrameCount))!.SetValue(manager, 17911);
    managerType.GetMethod("ResetPerBattleTransientState", hidden)!.Invoke(manager, null);
    Check(manager.FrameCount == 0, "unit initialization must not see the previous battle clock");
    Check(!manager.HasBoss && manager.BossUnit == null && !manager.IsBossBattle,
        "previous boss cleared before player creation");
}
finally
{
    AbromalStateIconController.StaticRelease();
    BattleManager.Instance = previousManager;
}
Check(AbromalStateIconController.HasStatusIcon(eStateIconType.PHANTOMCORE_WEDGE), "release clears the icon set");

Check(typeof(BattleManager).GetProperty("ChangeSpeedOverwriteFieldCounter")!.GetSetMethod(true)!.IsPrivate, "private field counter setter");

DamageResumeCheck.Run();

var beforeEnvironment = BattleManager.Instance;
try
{
    var caster = new UnitCtrl();
    var blackout = new List<UnitCtrl> { caster };
    var routines = new CoroutineManager();
    routines.Init(blackout);
    var battle = BattleManager.Instance = new BattleManager { EnvironmentCounterDic = new(), CurrentEnvironmentId = 7 };
    typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, blackout);
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
    typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(caster, battle);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(caster, (LongWithEx)1L);
    var environment = new EnvironmentData { SourceUnit = caster, LimitTime = BattleManager.DeltaTime_60fps };
    battle.ExecEnvironment(environment, false);
    Check(environment.Enable && environment.environmentId == 7 && battle.CurrentEnvironmentId == 8, "assign one environment ID");
    routines._Update();
    routines._Update();
    Check(environment.timer == 0f, "the caster's blackout does not advance a global environment");
    blackout.Clear();
    routines._Update();
    Check(environment.timer == battle.DeltaTime && environment.Enable, "first active tick counts and equality stays active");
    routines._Update();
    Check(environment.timer == 2 * battle.DeltaTime && !environment.Enable, "stop on the first tick beyond the limit");

    var next = new EnvironmentData { SourceUnit = caster, LimitTime = 10f };
    battle.ExecEnvironment(next, false);
    Check(next.Enable && battle.EnvironmentCounterDic[0] == 1, "expired environment can start again");
    var other = new EnvironmentData { SourceUnit = new UnitCtrl { IsOther = true }, LimitTime = 10f };
    typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(other.SourceUnit, battle);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(other.SourceUnit, (LongWithEx)1L);
    battle.ExecEnvironment(other, true);
    Check(other.WaitingAnotherEnvironmentEnd && battle.EnvironmentCounterDic[0] == 2, "second environment waits");
    next.StopEnvironmentImmediately();
    Check(!other.WaitingAnotherEnvironmentEnd && battle.EnvironmentCounterDic[0] == 1, "resume the other side at one remaining environment");

    void CheckWaveStop(EnvironmentData current, eBattleGameState state)
    {
        typeof(BattleManager).GetProperty("GameState")!.SetValue(battle, state);
        routines._Update();
        Check(!current.Enable && battle.EnvironmentCounterDic[0] == 0, "environment stops at " + state);
    }
    CheckWaveStop(other, eBattleGameState.WAIT_WAVE_END);
    var last = new EnvironmentData { SourceUnit = caster, LimitTime = 10f };
    battle.ExecEnvironment(last, false);
    CheckWaveStop(last, eBattleGameState.NEXT_WAVE_PROCESS);

    typeof(BattleManager).GetProperty("GameState")!.SetValue(battle, eBattleGameState.PLAY);
    var alternate = new EnvironmentData { EnvironmentType = 1, SourceUnit = caster, LimitTime = 10f };
    battle.ExecEnvironment(alternate, false);
    Check(battle.EnvironmentCounterDic[0] == 0, "switching type must not stop an expired environment twice");
    var replay = new EnvironmentData { SourceUnit = caster, LimitTime = 10f };
    battle.ExecEnvironment(replay, false);
    Check(replay.Enable && !replay.WaitingAnotherEnvironmentEnd && battle.EnvironmentCounterDic[0] == 1 &&
        battle.EnvironmentCounterDic[1] == 0, "switching back does not wait for a stale environment");
}
finally
{
    BattleManager.Instance = beforeEnvironment;
}

var fieldTarget = new UnitCtrl();
const BindingFlags fieldFlags = BindingFlags.Instance | BindingFlags.NonPublic;
var indices = (Dictionary<UnitCtrl.eAbnormalState, List<int>>)typeof(UnitCtrl)
    .GetField("overlapAbnormalStateIndexList", fieldFlags)!.GetValue(fieldTarget)!;
var fieldStates = (Dictionary<int, AbnormalStateCategoryData>)typeof(UnitCtrl)
    .GetField("overlapAbnormalStateData", fieldFlags)!.GetValue(fieldTarget)!;
var haste = UnitCtrl.eAbnormalState.HASTE;
indices[haste] = new List<int> { 1, 2 };
fieldStates[1] = new() { enable = true, ActionId = 42, SourceFieldIndex = 4 };
fieldStates[2] = new() { enable = true, ActionId = 42, SourceFieldIndex = 5 };
fieldTarget.DisableAbnormalStateById(haste, 42, false, 4);
Check(indices[haste].SequenceEqual(new[] { 2 }), "exiting an older field preserves the newer copy");
fieldTarget.DisableAbnormalStateById(haste, 42, false);
Check(indices[haste].Count == 0, "non-field removal still matches by action");
var overwrite = new OverwriteAbnormalStateData(null, fieldTarget, null, null, default, 1.00000003d);
Check(overwrite.EffectValue == 1.00000003d, "field speed stays double");

var savedBattle = BattleManager.Instance;
var savedMain = PCRCaculator.MainManager.Instance;
try
{
    BattleManager.Instance = new BattleManager { skipping = true };
    var main = PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
    var data = new PCRCaculator.SkillData { skillid = 1 };
    data.skillactions[0] = 7;
    main.SkillDataDic.Add(1, data);
    main.SkillActionDic.Add(7, new PCRCaculator.SkillAction
    {
        actionid = 7, type = (int)eActionType.ATTACK, target_range = 1,
        details = new int[3], values = new double[7]
    });
    var asset = ScriptableObject.CreateInstance<ExSkillScriptable>();
    asset.KnockAnimationCurve = new AnimationCurve();
    asset.KnockDownAnimationCurve = new AnimationCurve();
    asset.EffectType = eEffectType.NONE;
    // Use the normal manifest and typed bundle cache without downloading game data.
    const string bundle = "all_equipment_skill_0000001.unity3d";
    var registry = PCRCaculator.ABExTool.mgrCharacter.registries;
    registry.Add("a/" + bundle, new PCRApi.Content());
    var cache = typeof(PCRCaculator.ABExTool).GetField("GetAssetBundleByNameCache",
        BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    cache.GetType().GetMethod("Add")!.Invoke(cache, new object[]
    {
        (typeof(ExSkillScriptable), bundle, "equipment_skill_0000001", false), asset
    });
    var exController = new UnitActionController { Owner = unit };
    typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(exController, BattleManager.Instance);
    main.databaseCache.masterUnitSkillDataRf = new MasterUnitSkillDataRf { dict = new() };
    var timedSkill = new Skill { SkillMotionType = SkillMotionType.ATTACK };
    var masterSkill = new MasterSkillData.SkillData(new PCRCaculator.SkillData
    {
        skillid = 3127001, casttime = Math.BitIncrement(1d), boss_ub_cool_time = 5.55d, areawidth = 100
    });
    typeof(UnitActionController).GetMethod("setSkillParameter", hidden)!
        .Invoke(exController, new object[] { timedSkill, masterSkill, -1 });
    Check(masterSkill.skill_cast_time == Math.BitIncrement(1d) && masterSkill.boss_ub_cool_time == 5.55d &&
          timedSkill.CastTime == 1f && timedSkill.UnionBurstCoolDownTime == (float)5.55d,
          "setSkillParameter narrows both Double timers to Single");
    var ex = new ExSkillData();
    ex.Initialize(1, unit, exController, BattleManager.Instance);
    var skillField = typeof(ExSkillData).GetField("skill", hidden)!;
    var action = ((Skill)skillField.GetValue(ex)!).ActionParameters.Single();
    Check(action.IsExEquipSkillAction && ReferenceEquals(action.KnockAnimationCurve, asset.KnockAnimationCurve) &&
          ReferenceEquals(action.KnockDownAnimationCurve, asset.KnockDownAnimationCurve) &&
          action.EffectType == eEffectType.NONE, "EX action uses both curves and the effect from its skill asset");
    registry.Remove("a/" + bundle);
    try
    {
        ex.Initialize(1, unit, exController, BattleManager.Instance);
        throw new InvalidOperationException("missing EX skill asset accepted");
    }
    catch (NullReferenceException) { }
    registry.Add("a/" + bundle, new PCRApi.Content());

    var stage = new TempData { IsLabyrinthBattle = true };
    typeof(BattleManager).GetField("tempData", hidden)!.SetValue(BattleManager.Instance, stage);
    main.LabyrinthSkillActionReplaceDic[7] = new PCRCaculator.SkillAction
    {
        actionid = 7, type = (int)eActionType.RATIO_DAMAGE, target_range = 23,
        details = new int[3], values = new[] { Math.BitIncrement(1d), 0d, 0d, 0d, 0d, 0d, 0d }
    };
    unit.BossPartsListForBattle = new();
    main.databaseCache.masterUnitSkillDataRf ??= new MasterUnitSkillDataRf { dict = new() };
    data.skillactions[1] = 8;
    data.dependactions[0] = 8;
    main.SkillActionDic[8] = new PCRCaculator.SkillAction
    {
        actionid = 8, type = (int)eActionType.ATTACK, target_range = 1, details = new int[3], values = new double[7]
    };
    var original = new MasterSkillData.SkillData(data);
    var wasEnemy = unit.IsOther;
    foreach (bool enemy in new[] { false, true })
    {
        unit.IsOther = enemy;
        ex.Initialize(1, unit, exController, BattleManager.Instance);
        var selected = ((Skill)skillField.GetValue(ex)!).ActionParameters[0];
        Check(selected.DepenedActionId == 8 && selected.TargetWidth == (enemy ? 1f : 23f) &&
              selected.MasterData.action_value_1 == (enemy ? 0d : Math.BitIncrement(1d)),
              "only allied labyrinth actions use the replacement and retain Double values");
    }
    Skill RegisterSkill(MasterSkillData.SkillData input)
    {
        var skill = new Skill { SkillMotionType = SkillMotionType.ATTACK };
        var timings = new ActionParameterOnPrefab { ActionType = eActionType.ATTACK };
        foreach (float time in new[] { .25f, .75f })
            timings.Details.Add(new() { ExecTimeForPrefab = new() { new ActionExecTime { Time = time } } });
        skill.ActionParametersOnPrefab.Add(timings);
        typeof(UnitActionController).GetMethod("setSkillParameter", hidden)!
            .Invoke(exController, new object[] { skill, input, -1 });
        return skill;
    }
    foreach (var (labyrinth, enemy) in new[] { (true, false), (true, true), (false, false) })
    {
        unit.IsOther = enemy;
        stage.IsLabyrinthBattle = labyrinth;
        var actions = RegisterSkill(original).ActionParameters;
        bool replace = labyrinth && !enemy;
        Check(actions[0].ActionType == (replace ? eActionType.RATIO_DAMAGE : eActionType.ATTACK) &&
            (double)actions[0].Value[eValueNumber.VALUE_1] == (replace ? Math.BitIncrement(1d) : 0d),
            "only allied labyrinth skills change action type and values");
        Check(actions[1].ActionChildrenIndexes.SequenceEqual(new[] { 0 }) &&
            actions[0].ExecTime.Single() == .25f && actions[1].ExecTime.Single() == .75f,
            "replacement preserves the dependency and consumes the original attack's timing slot");
    }
    data.skillactions[1] = data.dependactions[0] = 0;
    unit.IsOther = wasEnemy;
    stage.IsLabyrinthBattle = false;
    var clocks = new CoroutineManager();
    clocks.Init(new List<UnitCtrl>());
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(BattleManager.Instance, clocks);
    typeof(UnitCtrl).GetProperty("Level")!.SetValue(unit, 350);
    main.SkillActionDic[7] = new PCRCaculator.SkillAction
    {
        actionid = 7, type = (int)eActionType.EX_CONDITION_PASSIVE, target_range = 1,
        details = new[] { (int)eExSkillCondition.DODGE, 0, 1 },
        values = new[] { .01d, .0001d, 0d, 2d, Math.BitDecrement(10d), 0d, 0d }
    };
    ex.Initialize(1, unit, exController, BattleManager.Instance);
    Check(new MasterSkillAction.SkillAction(action_type: 902).action_type == 902, "master constructor keeps UInt16");
    Check(RegisterSkill(new MasterSkillData.SkillData(data)).ActionParameters.Single().ActionType ==
        eActionType.EX_CONDITION_PASSIVE, "normal skill dispatch keeps UInt16 action 902");
    var passive = ex.ExSkillConditionData[eExSkillCondition.DODGE];
    var clockGroups = (CoroutineData[])typeof(CoroutineManager).GetField("coroutineDataDictionary", hidden)!.GetValue(clocks)!;
    Check(clockGroups[(int)ePauseType.SYSTEM].CoroutineDataDictionary.ContainsKey(unit),
        "EX cooldown is scheduled on its owner");
    Check(BitConverter.SingleToInt32Bits(passive.HitRate) == 0x3D3851EC && !(0.045f > passive.HitRate),
        "EX passive keeps double precision until storing the rate");
    Check((int)passive.IconType == 10, "EX passive icon corrects the double immediately below ten");
}
finally
{
    PCRCaculator.MainManager.Instance = savedMain;
    BattleManager.Instance = savedBattle;
}

// Optional integration check with an unmodified spine_skilleffect_1033001_01 bundle.
if (Environment.GetEnvironmentVariable("PCRCALC_COW_EFFECT_BUNDLE") is { Length: > 0 } bundlePath)
{
    const string bundleName = "spine_skilleffect_1033001_01.unity3d";
    var previousSpine = PCRCaculator.SpineCreator.Instance;
    var oldMain = PCRCaculator.MainManager.Instance;
    // The headless probe only needs text assets. Do not fetch the rendering dependency.
    bool skipShader = PCRCaculator.ABExTool.AssetBundleDic.TryAdd("shader_common.unity3d", null);
    try
    {
        PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
        PCRCaculator.SpineCreator.Instance = new PCRCaculator.SpineCreator();
        var bundle = (AssetBundle)typeof(AssetBundle).GetMethod("LoadFromMemory", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { File.ReadAllBytes(bundlePath) })!;
        Check(bundle != null, "load the cow effect bundle");
        PCRCaculator.ABExTool.AssetBundleDic.Add(bundleName, bundle);
        var cow = new GameObject().AddComponent<SpineCowFireArm>();
        typeof(SpineCowFireArm).GetField("skillId", hidden)!.SetValue(cow, 1033001);
        typeof(SpineCowFireArm).GetField("index", hidden)!.SetValue(cow, 1);
        float duration = (float)typeof(SpineCowFireArm).GetMethod("GetAttackDuration", hidden)!.Invoke(cow, null)!;
        Check(duration == 2f / 3f, "load the attack track from the skill atlas, without the bundle index");
    }
    finally
    {
        if (skipShader) PCRCaculator.ABExTool.AssetBundleDic.Remove("shader_common.unity3d");
        PCRCaculator.ABExTool.AssetBundleDic.Remove(bundleName);
        PCRCaculator.SpineCreator.Instance = previousSpine;
        PCRCaculator.MainManager.Instance = oldMain;
    }
}

Console.WriteLine("PASS TimingPrecisionProbe");

sealed class PartsAction : ActionParameter
{
    public UnitCtrl PreparedBy;

    public override void ReadyAction(UnitCtrl source, UnitActionController controller, Skill skill)
    {
        base.ReadyAction(source, controller, skill);
        PreparedBy = source;
    }
}

sealed class Target : BasePartsData
{
    public override Vector3 GetBottomTransformPosition() => Vector3.zero;
    public Vector3 Position;
    public int Reads;
    public override Vector3 GetPosition()
    {
        ++Reads;
        return Position;
    }
    public override Vector3 GetColliderCenter() => Vector3.zero;
    public override Vector3 GetColliderSize() => new Vector3(2, 0, 0);
}

sealed class HealPart : BasePartsData
{
    public override Vector3 GetLocalPosition() => Vector3.zero;
    public override long GetAtkZero()
    {
        Owner.HealEnhance = 1000;
        return 40_000_001;
    }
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
