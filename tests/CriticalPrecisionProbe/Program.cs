using System.Reflection;
using PCRCaculator.Guild;
using Rule = PCRCaculator.Guild.GuildRandomSpecialData;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

WorkerRandomCheck.Run();

Check(BattleUtil.GetCriticalRate(34, 364, 364) == 0.017f, "single precision critical");
Check(BattleUtil.CriticalRollCount(0) == 0 && BattleUtil.CriticalRollCount(1f) == 1000, "critical endpoints");
Check(BattleUtil.CriticalRollCount(MathF.BitDecrement(.198f)) == 199, "critical grid");
var guarantee = typeof(BattleUtil).GetMethod("GuaranteedCriticalSegment", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<double, int, bool>>();
Check(guarantee(-.1, 3) && guarantee(1.5, 0) && !guarantee(1.5, 1) && guarantee(2, 1), "guaranteed segment");

ShakeTimingCheck.Run();

var decide = typeof(BattleUtil).GetMethod("IsCritical", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<float, float, bool, bool>>();
Check(!decide(0f, 0f, false) && decide(0f, 0f, true) && !decide(1f, 1f, true), "override semantics");
for (int i = 0; i < 1000; i++)
{
    float grid = i / 1000f;
    foreach (float p in new[] { MathF.BitDecrement(grid), grid, MathF.BitIncrement(grid) })
    {
        int count = 0;
        for (int j = 0; j < 1000; j++)
        {
            float roll = j / 1000f;
            bool pass = p >= 8f * float.Epsilon &&
                (roll < p || MathF.Abs(roll - p) < 1e-5f * MathF.Max(roll, p));
            if (pass) count++;
            if (decide(roll, p, false) != pass) throw new Exception($"critical grid {j} / {p:R}");
        }
        Check(BattleUtil.CriticalRollCount(p) == count, "probability count");
    }
}
var target = new Target();
float rate = BattleUtil.GetDodgeByLevelDiff(100, target);
Check(rate == 1f - 16f / 100f && .84f < rate, "strict status hit at level gap 16");
target.Owner.IsBoss = true;
Check(BattleUtil.GetDodgeByLevelDiff(100, target) == 1f, "boss exception");

// Use the same rule matching and frame gates as the guild editor and /simulate.
var actor = new UnitCtrl { AbnormalStateDodgeHit = 10_000, MainSkillIdList = new() { 1040012, 1005003 } };
var victim = new Target();
var skill = new Skill { SkillId = 1040012, Level = 116 };
var rule = new Rule
{
    sourceNum = Rule.UnitType.ALLPLAYER, targetNum = Rule.UnitType.ALLPLAYER,
    sourceSkillNum = Rule.skillNameType.SKILL1, sourceSkillType = Rule.skillType.SLIP_DAMAGE,
    fixTimeExec = true, startFream = 237, endFream = 237, resuleType = Rule.ResultType.FORCE_MISS
};
var settings = new GuildRandomData { randomSpecialDatas = new() { rule } };
bool Dot(int frame, float chance, bool blocked = false)
{
    UnityEngine.Random.InitState(8128);
    int before = BattleManager.randomCounter;
    bool hit = RngRegression.RollDot(settings, actor, victim.Owner, skill, frame, 104001205, 1, chance, blocked);
    Check(BattleManager.randomCounter == before + 1 && UnityEngine.Random.Range(0, 1000) == 336,
        "DOT always consumes exactly one roll");
    return hit;
}
float pp = BattleUtil.CalcHitRateByLevelDiffUseParam(skill.Level, actor, victim, false);
Check(pp == 2f && !Dot(237, pp) && Dot(238, pp), "forced DOT miss above 100% only on the selected frame");
Check(!Dot(238, .046f) && Dot(238, MathF.BitIncrement(.046f)), "strict natural DOT comparison");
var dotCritical = new Rule { sourceNum = rule.sourceNum, targetNum = rule.targetNum,
    sourceSkillNum = rule.sourceSkillNum, sourceSkillType = rule.sourceSkillType, resuleType = Rule.ResultType.FORCE_CRI };
settings.randomSpecialDatas = new() { dotCritical };
Check(Dot(237, pp), "a critical rule cannot suppress a DOT");
dotCritical.resuleType = Rule.ResultType.FORCE_NORMAL;
Check(!Dot(237, 0f), "a noncritical rule cannot force a DOT");
settings.randomSpecialDatas.Add(rule);
Check(!Dot(237, pp), "an explicit miss overrides the natural roll");
settings.randomSpecialDatas.Reverse();
Check(!Dot(237, pp), "a later critical rule cannot erase a DOT miss");
var force = (AbnormalStateForceHitAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AbnormalStateForceHitAction));
force.ActionDetail1 = (int)eActionType.SLIP_DAMAGE;
void Grant(int count, int first, int second)
{
    force.ExecAction(actor, victim, 0, null, skill, 0f, null, new ValueDictionary
    {
        [eValueNumber.VALUE_1] = count, [eValueNumber.VALUE_4] = first, [eValueNumber.VALUE_5] = second,
        [eValueNumber.VALUE_6] = -1, [eValueNumber.VALUE_7] = first
    }, null);
}
Grant(3, 1, 2);
Grant(2, 2, 1);
Grant(1, 1, 3);
Check(victim.Owner.AbnormalStateForceHitData.Count == 2 && victim.Owner.IsForceHit(eActionType.SLIP_DAMAGE, 1)
    && !victim.Owner.IsForceHit(eActionType.SLIP_DAMAGE, -1), "replace identical sets, ignore duplicate values and -1");
Check(Dot(237, pp) && !Dot(237, pp, true), "state bypasses a miss but not the HP gate");
Check(!victim.Owner.IsForceHit(eActionType.SLIP_DAMAGE, 2) && !victim.Owner.IsForceHit(eActionType.SLIP_DAMAGE, 3),
    "all matching grants consumed, including on the HP-gated attempt");
Grant(0, 1, 2);
Check(Dot(237, pp) && Dot(237, pp), "non-positive count remains usable");
victim.Owner.AbnormalStateForceHitData.Clear();
dotCritical.resuleType = Rule.ResultType.FORCE_CRI;
rule.resuleType = Rule.ResultType.FORCE_ACC;
Check(Dot(237, 0f) && !Dot(238, 0f) && !Dot(237, pp, true), "DOT hit remains independent of critical rules");
settings.randomSpecialDatas = new() { rule };

rule.sourceSkillNum = Rule.skillNameType.SKILL2;
rule.sourceSkillType = Rule.skillType.ATK;
rule.targetNum = Rule.UnitType.BOSS;
skill.SkillId = 1005003;
victim.Owner.IsBoss = victim.Owner.IsOther = true;
const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
var managerForHit = new BattleManager { skipping = true };
var stateForHit = new TempData { isGuildBattle = true, randomData = settings };
var mainForHit = new PCRCaculator.MainManager();
typeof(PCRCaculator.MainManager).GetField("playerSetting", instance)!.SetValue(
    mainForHit, new PCRCaculator.PlayerSetting { tpCalculationChanged = true });
new UnityEngine.GameObject().AddComponent(actor);
actor.Awake();
new UnityEngine.GameObject().AddComponent(victim.Owner);
victim.Owner.Awake();
typeof(UnitCtrl).GetField("staticBattleManager", instance)!.SetValue(victim.Owner, managerForHit);
typeof(UnitCtrl).GetField("_idleOnly", instance)!.SetValue(victim.Owner, true);
var states = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", instance)!.GetValue(victim.Owner)!;
// At 60 Hz the scheduler accumulates float time and advances a frame
// only on yield. The first eligible hit here has already reached 0.40000013.
AttackAction NewCast()
{
    var action = (ProbeAttack)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ProbeAttack));
    action.Initialize();
    action.HitOnceProbDic = new();
    action.ActionDetail1 = (int)AttackActionBase.eAttackType.PHYSICAL;
    action.EnergyChargeMultiple = 1;
    action.UsedChargeEnergyByReceiveDamage = new();
    typeof(ActionParameter).GetField("staticBattleManager", instance)!.SetValue(action, managerForHit);
    action.ActionExecTimeList = new() { new(), new(), new() };
    action.ActionWeightSum = 3;
    action.ExecTime = new[] { .4f, .7f, 1f };
    action.ActionType = eActionType.ATTACK;
    action.CriticalDataDictionary = new();
    action.TotalDamageDictionary = new();
    var totals = typeof(AttackAction).GetProperty(nameof(AttackAction.TotalDamageDictionaryForFollowUpDamage))!;
    totals.SetValue(action, Activator.CreateInstance(totals.PropertyType));
    return action;
}

DamageData Hit(AttackAction action, Target part, int index, int frame,
    double selector = 0, double multiplier = 1.5, float rate = .5f, long rawTotal = 300, float actionTime = .40000013f)
{
    var damage = new DamageData
    {
        Source = actor, Target = part, ActionType = eActionType.ATTACK,
        DamageType = DamageData.eDamageType.ATK, Damage = rawTotal, TotalDamageForLogBarrier = rawTotal,
        CriticalRate = selector < 0 || selector == index + 1 ? 1f : rate,
        CriticalRateForLogBarrier = rate, CriticalDamageRate = multiplier, TargetIncludeMyTeam = true
    };
    action.IgnoreTriggerCausedByTrigger = true;
    ((ProbeAttack)action).Input = damage;
    part.DodgeRate = 0;
    skill.ActionParameters = new() { action };
    var values = new ValueDictionary { [eValueNumber.VALUE_5] = selector };
    var previousGame = MyGameCtrl.Instance;
    var previousData = previousGame?.tempData;
    var previousMain = PCRCaculator.MainManager.Instance;
    int previousFrame = BattleHeaderController.CurrentFrameCount;
    try
    {
        MyGameCtrl.Instance ??= new MyGameCtrl();
        MyGameCtrl.Instance.tempData = stateForHit;
        PCRCaculator.MainManager.Instance = mainForHit;
        BattleHeaderController.CurrentFrameCount = frame;
        action.ExecAction(actor, part, index, null, skill, actionTime, null, values, null);
    }
    finally
    {
        BattleHeaderController.CurrentFrameCount = previousFrame;
        PCRCaculator.MainManager.Instance = previousMain;
        MyGameCtrl.Instance = previousGame;
        if (previousGame != null) previousGame.tempData = previousData;
    }
    var segments = action.CriticalDataDictionary[part];
    Check((long)damage.TotalDamageForLogBarrier == segments.Sum(x => (long)x.ExpectedDamage), "one coherent first roll");
    Check(damage.IsLogBarrierCritical == segments[index].IsCritical &&
        (long)damage.LogBarrierExpectedDamage == (long)segments[index].ExpectedDamage, "no swap at impact");
    return damage;
}

void Attack(int frame, bool globalCrit, string expected, long barrierTotal,
    UnitCtrl.eAbnormalState shield = UnitCtrl.eAbnormalState.NONE, string shieldFrames = "000",
    double selector = 0, double multiplier = 1.5, float rate = .5f, bool natural = false,
    int[] frames = null)
{
    frames ??= new[] { 400, 417, 435 };
    rule.startFream = rule.endFream = frame;
    rule.resuleType = globalCrit ? Rule.ResultType.FORCE_NORMAL : Rule.ResultType.FORCE_CRI;
    settings.ForceCritical_player = globalCrit && !natural;
    settings.ForceNoCritical_player = !globalCrit && !natural;
    const long normalHit = 50; // Equal weights, DEF 100, TP DEF 0.
    var draws = new List<RandomData>();
    var previous = BattleManager.OnCallRandom;
    BattleManager.OnCallRandom = draws.Add;
    try
    {
        UnityEngine.Random.InitState(4);
        BattleManager.randomCounter = 0;
        Array.Clear(states);
        var action = NewCast();
        if (frames[0] == frames[1]) action.ExecTime[1] = action.ExecTime[0];
        if (frames[1] == frames[2]) action.ExecTime[2] = action.ExecTime[1];
        var hits = new DamageData[3];
        for (int i = 0; i < hits.Length; i++)
        {
            if (shield != UnitCtrl.eAbnormalState.NONE)
                states[(int)shield] = shieldFrames[i] == '1';
            hits[i] = Hit(action, victim, i, frames[i], selector, multiplier, rate);
            Check(draws.Count == 5 + 2 * i && BattleManager.randomCounter == draws.Count,
                "dodge, first pre-roll only, then settlement");
            Check(draws[i == 0 ? 0 : 3 + 2 * i].type == 2 && draws[^1].type == 0, "draw order");
            var roll = draws[i + 1];
            Check(roll.type == 1 && roll.id == i + 1 && roll.criticalSegment == i + 1 &&
                roll.criticalResult == (expected[i] == '1'), "locked pre-roll event");
        }

        for (int i = 0; i < hits.Length; i++)
        {
            var damage = hits[i];
            bool crit = expected[i] == '1';
            Check(damage.IsLogBarrierCritical == crit && (double)damage.critVar == (crit ? 1 : 0), $"critical flag at {frames[i]}");
            long hit = normalHit * (crit ? 3 : 1);
            Check((long)damage.LogBarrierExpectedDamage == hit &&
                (long)damage.LogBarrierExpectedDamageForEnergyCalc == hit * 2, $"damage and TP at {frames[i]}");
            Check((long)damage.TotalDamageForLogBarrier == barrierTotal, $"cached barrier total at {frames[i]}");
        }
    }
    finally { BattleManager.OnCallRandom = previous; }
}

Attack(417, false, "010", 250);
Attack(400, false, "100", 250);
Attack(417, true, "101", 350);
Attack(417, false, "010", 250, natural: true, rate: 0f);
Attack(417, true, "101", 350, natural: true, rate: 1f);
Attack(417, true, "111", 450, selector: 2);
Attack(417, true, "111", 450, selector: -1);
Attack(417, false, "000", 150, multiplier: 0);
Attack(417, false, "011", 350, frames: new[] { 400, 417, 417 });
Attack(400, false, "110", 350, frames: new[] { 400, 400, 435 });
Attack(417, false, "010", 250, UnitCtrl.eAbnormalState.LOG_ATK_BARRIR, "111");
Attack(400, false, "100", 250, UnitCtrl.eAbnormalState.LOG_ALL_BARRIR, "111");
Attack(417, false, "010", 250, UnitCtrl.eAbnormalState.LOG_MGC_BARRIR, "111");

// Gaining or losing a barrier cannot change the selected pre-roll.
Attack(417, false, "010", 250, UnitCtrl.eAbnormalState.LOG_ALL_BARRIR, "011");
Attack(400, false, "100", 250, UnitCtrl.eAbnormalState.LOG_ALL_BARRIR, "011");
Attack(435, false, "001", 250, UnitCtrl.eAbnormalState.LOG_ATK_BARRIR, "110");
Attack(400, false, "100", 250, UnitCtrl.eAbnormalState.LOG_ALL_BARRIR, "110");
Attack(417, true, "101", 350, UnitCtrl.eAbnormalState.LOG_ALL_BARRIR, "010");

rule.fixTimeExec = false;
Attack(417, false, "111", 450);
rule.fixTimeExec = true;
var untimed = new Rule { sourceNum = rule.sourceNum, targetNum = rule.targetNum,
    sourceSkillNum = rule.sourceSkillNum, resuleType = Rule.ResultType.FORCE_NORMAL };
settings.randomSpecialDatas = new() { rule, untimed };
Attack(417, false, "000", 150);
settings.randomSpecialDatas.Reverse();
Attack(400, false, "100", 250, natural: true, rate: 1f);
Attack(417, false, "010", 250, natural: true, rate: 1f);
rule.fixCountExec = true;
rule.countEcexNum = 2;
actor.MySkillExecDic[skill.SkillId] = 1;
Attack(417, false, "000", 150);
actor.MySkillExecDic[skill.SkillId] = 2;
Attack(417, false, "010", 250);
rule.fixCountExec = false;
var match = typeof(GuildRandomData).GetMethod("AttackRule", instance)!;
Rule Match(bool critical) => (Rule)match.Invoke(settings, new object[] { actor, victim.Owner, skill, 417, critical, 0 });
Check(Match(false) == null && Match(true) == rule, "forcing critical leaves accuracy alone");
untimed.resuleType = Rule.ResultType.FORCE_ACC;
settings.randomSpecialDatas.Reverse();
Check(Match(false) == untimed && Match(true) == rule, "accuracy does not suppress a critical override");
settings.randomSpecialDatas = new() { untimed };
Check(Match(true) == null, "accuracy alone leaves critical random");
settings.randomSpecialDatas = new() { rule };

// A preset targeting another skill must not project every hit of this cast.
var needsClock = typeof(GuildRandomData).GetMethod("NeedsAttackClock", instance)!;
bool NeedsClock(int frame) => (bool)needsClock.Invoke(settings, new object[] { actor, victim.Owner, skill, frame });
Check(NeedsClock(400) && NeedsClock(417) && !NeedsClock(418), "future, inclusive and expired windows");
rule.sourceSkillNum = Rule.skillNameType.SKILL1;
Check(!NeedsClock(400), "different skill");
rule.sourceSkillNum = Rule.skillNameType.SKILL2;
rule.targetNum = Rule.UnitType.ALLPLAYER;
Check(!NeedsClock(400), "different target");
rule.targetNum = Rule.UnitType.BOSS;
rule.fixCountExec = true;
rule.countEcexNum = 3;
Check(!NeedsClock(400), "different cast number");
rule.fixCountExec = false;
var actualSkills = actor.MainSkillIdList;
actor.MainSkillIdList = new() { 1040012 };
Check(!actor.JudgeIsTargetSkill(skill.SkillId, 2) && !NeedsClock(400) && Match(true) == null,
    "a missing second slot cannot satisfy the preset");
actor.MainSkillIdList = actualSkills;
settings.randomSpecialDatas = new() { null, untimed, rule };
Check(NeedsClock(400), "skip empty rules without losing a later override");
settings.randomSpecialDatas = new() { rule };

var followUp = new FollowUpDamageData { FollowUpDamageRate = .5, FollowUpDamageLimit = 0 };
Check(followUp.CalcFollowUpDamage(4_294_967_299L) == 2_147_483_649.5, "follow-up keeps the 64-bit total");
followUp.FollowUpDamageLimit = 30.5;
Check(followUp.CalcFollowUpDamage(100) == 30.5 && followUp.CalcFollowUpDamage(0) == 0, "follow-up cap before rounding");
followUp.FollowUpDamageLimit = -1;
Check(followUp.CalcFollowUpDamage(65) == 32.5, "negative follow-up cap is disabled");

var reset = NewCast();
reset.ExecedMultiBossList = new();
reset.AllSealDamageCutExecValueDic = new();
reset.ReadyAction(actor, null, skill);
Hit(reset, victim, 0, 400);
var firstRolls = reset.CriticalDataDictionary[victim];
reset.TotalDamageDictionaryForFollowUpDamage[victim] = 999;
reset.ReadyAction(actor, null, skill);
Check(reset.CriticalDataDictionary.Count == 0 && reset.TotalDamageDictionary.Count == 0, "reset clears both roll stores");
Check(reset.TotalDamageDictionaryForFollowUpDamage.Count == 0, "reset clears follow-up totals");
Hit(reset, victim, 0, 440);
Check(!ReferenceEquals(firstRolls, reset.CriticalDataDictionary[victim]), "new cast has its own rolls");

// Slot selection is final before an intervening UB. A shift, cancellation,
// or a rule change cannot revise the first hit or consume the rolls again.
var locked = NewCast();
BattleManager.randomCounter = 0;
var initial = Hit(locked, victim, 0, 400);
var frozen = locked.CriticalDataDictionary[victim];
Check((long)initial.TotalDamageForLogBarrier == 250 && frozen[1].IsCritical, "future override in first total");
rule.startFream = rule.endFream = 435;
Check(Hit(locked, victim, 1, 418).IsLogBarrierCritical && !Hit(locked, victim, 2, 435).IsLogBarrierCritical,
    "actual impact does not rematch a frame rule");
Check(BattleManager.randomCounter == 9, "two draws per hit and one set of three pre-rolls");
rule.startFream = rule.endFream = 417;
var other = new Target { Owner = victim.Owner, Index = 2 };
Check((long)Hit(locked, other, 0, 401).TotalDamageForLogBarrier == 150 &&
    !ReferenceEquals(frozen, locked.CriticalDataDictionary[other]), "separate part");
Check((long)Hit(NewCast(), victim, 0, 440).TotalDamageForLogBarrier == 150, "separate cast");
var delayed = NewCast();
Check(Hit(delayed, victim, 1, 417, actionTime: .70000005f).IsLogBarrierCritical &&
    (long)Hit(delayed, victim, 2, 435).TotalDamageForLogBarrier == 250, "first eligible index after miss");

// A forced critical and a natural critical can have identical draws and outcomes.
// Use the real recorder, then change the rule after the pre-roll.
void CheckCriticalTrace()
{
    var callback = BattleManager.OnCallRandom;
    var old = MyGameCtrl.Instance;
    var oldMain = PCRCaculator.MainManager.Instance;
    var oldFrame = BattleHeaderController.CurrentFrameCount;
    var state = UnityEngine.Random.state;
    int counter = BattleManager.randomCounter;
    var saved = settings.randomSpecialDatas;
    bool noCrit = settings.ForceNoCritical_player;
    try
    {
        MyGameCtrl.Instance = new MyGameCtrl { CurrentSeedForSave = 8128 };
        PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
        var recorder = new GuildCalculator { AllRandomDataList = new() };
        BattleManager.OnCallRandom = recorder.AppendCallRandom;
        settings.ForceNoCritical_player = false;
        var window = new Rule { sourceNum = rule.sourceNum, targetNum = rule.targetNum, sourceSkillNum = rule.sourceSkillNum,
            sourceSkillType = Rule.skillType.ATK, resuleType = Rule.ResultType.FORCE_CRI, fixTimeExec = true,
            startFream = 417, endFream = 417 };
        var lower = new Rule { sourceNum = window.sourceNum, targetNum = window.targetNum, sourceSkillNum = window.sourceSkillNum,
            sourceSkillType = Rule.skillType.ATK, resuleType = Rule.ResultType.FORCE_NORMAL };
        List<RandomData> Capture(params Rule[] rules)
        {
            UnityEngine.Random.InitState(8128);
            BattleManager.randomCounter = 0;
            BattleHeaderController.CurrentFrameCount = 400;
            recorder.AllRandomDataList = new();
            settings.randomSpecialDatas = new(rules);
            Hit(NewCast(), victim, 0, 400);
            Check(BattleManager.randomCounter == 5, "recording must not draw");
            return recorder.AllRandomDataList.Where(row => row.type == 1).ToList();
        }
        var natural = Capture();
        var forced = Capture(lower, window);
        window.resuleType = Rule.ResultType.FORCE_NORMAL;
        var opposite = Capture(lower, window);
        Check(natural[1].criticalResult == true && forced[1].criticalResult == true && opposite[1].criticalResult == false &&
            natural[1].randomResult == forced[1].randomResult && forced[1].randomResult == opposite[1].randomResult,
            "matched rule is independent of the observed result");
        RandomSheetCheck.CheckCriticalRows(new() { natural[1], forced[1], opposite[1], forced[0] });

        window.fixCountExec = true;
        window.countEcexNum = actor.MySkillExecDic[skill.SkillId];
        var both = Capture(window);
        Check(both[1].criticalDecision.Origin == CriticalDecision.Source.FrameAndCount, "time and cast number");
        window.fixTimeExec = false;
        var countOnly = Capture(window);
        Check(countOnly[1].criticalDecision.Origin == CriticalDecision.Source.Count &&
            countOnly[1].criticalDecision.MatchFrame == null, "no invented frame for a cast-only rule");
        window.fixTimeExec = true;
        window.fixCountExec = false;
        window.startFream = window.endFream = 417;
        settings.randomSpecialDatas = new() { lower, window };
        recorder.AllRandomDataList.Clear();
        Hit(NewCast(), victim, 1, 417, actionTime: .70000005f);
        var missed = recorder.AllRandomDataList[1].criticalDecision;
        Check(missed.MatchFrame == null && missed.RuleNumber == 1 && missed.Origin == CriticalDecision.Source.Special,
            "a missed segment cannot use a later frame");
        recorder.AllRandomDataList.Clear();
        Hit(NewCast(), victim, 0, 400, selector: 2);
        var guaranteed = recorder.AllRandomDataList[2].criticalDecision;
        Check(guaranteed.Origin == CriticalDecision.Source.Guaranteed && guaranteed.RuleNumber == 0, "guarantee beats preset");
        recorder.AllRandomDataList.Clear();
        Hit(NewCast(), victim, 0, 400, multiplier: 0);
        Check(recorder.AllRandomDataList[1].criticalDecision.Origin == CriticalDecision.Source.NoMultiplier,
            "disabled critical multiplier beats preset");
    }
    finally
    {
        settings.randomSpecialDatas = saved;
        settings.ForceNoCritical_player = noCrit;
        BattleManager.randomCounter = counter;
        UnityEngine.Random.state = state;
        BattleHeaderController.CurrentFrameCount = oldFrame;
        MyGameCtrl.Instance = old;
        PCRCaculator.MainManager.Instance = oldMain;
        BattleManager.OnCallRandom = callback;
    }
}
CheckCriticalTrace();

// Exercise the real HP, TP and critical callbacks. The full first roll is
// 5,000 + 15,000 + 5,000. TP uses the other DEF and a 0.001 charge ratio.
void Settlement(string shield, long threshold, long[] damage, double[] tp,
    long rawTotal = 30000, long coefficient = 5000, bool invert = false)
{
    var battle = new BattleManager { skipping = true, allLogBarrierStartValue = threshold, allLogBarrierEffectValue = coefficient };
    var part = new Target();
    var unit = part.Owner;
    // Suppress only the idle animation in the headless scene.
    typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { unit });
    typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
    new UnityEngine.GameObject().AddComponent(unit);
    unit.Awake();
    unit.IsOther = true;
    rule.targetNum = Rule.UnitType.ALLPLAYER;
    var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", instance)!.GetValue(unit)!;
    typeof(UnitCtrl).GetField("staticBattleManager", instance)!.SetValue(unit, battle);
    typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 100_000_000L);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)100_000_000L);
    typeof(UnitCtrl).GetProperty("SkillStackValDmg", instance | BindingFlags.IgnoreCase)!.SetValue(unit, rawTotal > 30000 ? .000001d : .001d);
    unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.LOG_ALL_BARRIR, new() { MainValue = 5000, SubValue = 10000 });
    var cast = NewCast();
    skill.AweValue = 1d;
    cast.TriggerCall = true;
    cast.TargetAssignment = eTargetAssignment.OTHER_SIDE;
    bool gaveCritical = false;
    actor.OnGiveCriticalDamage = () =>
    {
        Check(skill.DamagedPartsList.Contains(part), "damage precedes the critical callback");
        gaveCritical = true;
    };
    actor.OnActionByCritical = () => Check(gaveCritical, "critical trigger precedes action trigger");
    var callbacks = new List<(long, bool)>();
    unit.OnDamage = (_, amount, critical) => callbacks.Add((amount, critical));
    rule.startFream = rule.endFream = 417;
    rule.resuleType = invert ? Rule.ResultType.FORCE_NORMAL : Rule.ResultType.FORCE_CRI;
    settings.ForceNoCritical_player = !invert;
    settings.ForceCritical_player = invert;
    BattleManager.randomCounter = 0;
    var draws = new List<RandomData>();
    BattleManager.OnCallRandom = draws.Add;
    for (int i = 0; i < 3; i++)
    {
        flags[(int)UnitCtrl.eAbnormalState.LOG_ALL_BARRIR] = shield[i] == '1';
        if (i == 1) rule.startFream = rule.endFream = 500;
        skill.DamagedPartsList.Clear();
        gaveCritical = false;
        long start = unit.Hp;
        Hit(cast, part, i, i == 0 ? 400 : i == 1 ? 418 : 435, rawTotal: rawTotal);
        Check(gaveCritical == ((i == 1) != invert), "critical callback only for a critical segment");
        long dealt = start - unit.Hp;
        Check(dealt == damage[i] && callbacks.Count == i + 1 &&
            callbacks[i] == (dealt, (i == 1) != invert), $"settled damage {shield} segment {i} damage {dealt} TP {(double)unit.Energy:R}");
        Check(Math.Abs(unit.Energy - tp[i]) < 1e-8, $"settled TP {shield} segment {i} damage {dealt} TP {(double)unit.Energy:R}");
        Check(BattleManager.randomCounter == 5 + 2 * i, "one dodge and settlement draw, no second pre-roll");
        Check(draws[4 + 2 * i].preRollId == draws[1 + i].id, "settlement refers to this segment's original roll");
        var trace = draws[1 + i].criticalDecision;
        Check(trace.Origin == (i == 1 ? CriticalDecision.Source.Frame : CriticalDecision.Source.Global) &&
            trace.MatchFrame == new[] { 400, 417, 435 }[i] && trace.RuleNumber == (i == 1 ? 1 : 0),
            "settlement keeps the original decision after rule edits and timing changes");
    }
    actor.OnGiveCriticalDamage = null;
    actor.OnActionByCritical = null;
    if (!invert) RandomSheetCheck.CheckSettlement(draws.Where(row => row.type != 2).ToList());
}

void CheckStatusApplication()
{
    var part = new Target();
    var unit = part.Owner;
    new UnityEngine.GameObject().AddComponent(unit);
    unit.Awake();
    unit.IsBoss = true;
    var battle = new BattleManager { skipping = true, UnitList = new(), EnemyList = new() };
    typeof(BattleManager).GetProperty("GameState")!.SetValue(battle, eBattleGameState.PLAY);
    var routines = new Elements.CoroutineManager();
    routines.Init(new());
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
    typeof(UnitCtrl).GetField("staticBattleManager", instance)!.SetValue(unit, battle);
    unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.CURSE, new());
    var dot = (SlipDamageAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(SlipDamageAction));
    dot.Initialize();
    dot.ActionEffectList = new();
    dot.ActionId = 105100201;
    dot.ActionType = eActionType.SLIP_DAMAGE;
    dot.ActionDetail1 = 3;
    dot.AppendTargetNum(unit, 0);
    dot.Value = new() { [eValueNumber.VALUE_6] = 0d };
    dot.MasterData = new MasterSkillAction.SkillAction(new PCRCaculator.SkillAction {
        actionid = dot.ActionId, type = 9, details = new[] { 3, 0, 0 }, values = new[] { 2.4, 2.4, 12d, 0d, 0d, 0d, 0d }
    });
    dot.SetLevel(9);
    string message = null;
    int draws = BattleManager.randomCounter;
    dot.ExecAction(actor, part, 0, null, new Skill { SkillId = 1051002, Level = 9 }, 0f, null, dot.Value, text => message = text);
    Check(unit.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.CURSE) == 24 && message.Contains("参数1：24") &&
        BattleManager.randomCounter == draws + 1, "curse coefficient rounds at application");

    // The target is level 116. At skill level 1 the ordinary level roll cannot pass.
    unit.ToadDatas = new();
    var stacks = new AbnormalStateCategoryData();
    unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.STACKABLE_SLIP, stacks);
    int count = unit.GetNegativeEffectCount();
    var observer = new UnitCtrl();
    int triggers = 0;
    observer.OnSlipDamageForEnemy = (enemy, action) => { if (enemy == unit && action == dot) ++triggers; };
    (unit.IsOther ? battle.UnitList : battle.EnemyList).Add(observer);
    dot.ActionDetail1 = 12;
    dot.ActionDetail2 = 2;
    dot.Value[eValueNumber.VALUE_5] = 0.25d;
    dot.Value[eValueNumber.VALUE_7] = 2;
    var stackEvents = new List<int>();
    unit.OnChangeStateNum = (_, icon, value) =>
    {
        if (icon == eStateIconType.STACKABLE_SLIP) stackEvents.Add(value);
    };
    foreach (int expectedStacks in new[] { 1, 2, 2 })
    {
        dot.AlreadyExecedData.Clear();
        dot.AlreadyExecedKeys.Clear();
        dot.AppendTargetNum(unit, 0);
        dot.ExecAction(actor, part, 0, null, new Skill { Level = 9 }, 0f, null, dot.Value, null);
        Check(stacks.StackNum == expectedStacks && unit.IsSlipDamageState()
            && unit.GetNegativeEffectCount() == count + 1, "stackable DOT caps and counts as one effect");
    }
    Check(stackEvents.SequenceEqual(new[] { 1, 2, 2 }), "stack icon receives the capped layer count on each application");
    Check(triggers == 3 && unit.IsReleaseSlipDamageDic[UnitCtrl.eAbnormalState.STACKABLE_SLIP] == null,
        "stack limit replaces the HP gate and notifies the opposing side");
    var tick = (System.Collections.IEnumerator)typeof(UnitCtrl).GetMethod("UpdateSlipDamage", instance)!
        .Invoke(unit, new object[] { UnitCtrl.eAbnormalState.STACKABLE_SLIP, 3 })!;
    tick.MoveNext();
    var amount = tick.GetType().GetFields(instance).Single(f => f.Name.StartsWith("<damage>"));
    Check((long)(LongWithEx)amount.GetValue(tick)! == 30, "two stack DOT tick uses the raw fractional multiplier");
    unit.EnableAbnormalState(UnitCtrl.eAbnormalState.STACKABLE_SLIP, false, _skipRestartField: true);
    Check(stacks.StackNum == 0 && unit.GetNegativeEffectCount() == count, "expire stackable DOT");
    unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.BERSERK, new());
    unit.SetAbnormalState(actor, UnitCtrl.eAbnormalState.BERSERK, 2f, dot, skill);
    Check(unit.IsSilenceOrBerserk() && unit.GetNegativeEffectCount() == count + 1, "berserk blocks skill use");
    var revival = (AutoRevivalData)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoRevivalData));
    typeof(AutoRevivalData).GetField("owner", instance)!.SetValue(revival, unit);
    typeof(AutoRevivalData).GetMethod("cureUnableAbnormalState", instance)!.Invoke(revival, null);
    Check(!unit.IsSilenceOrBerserk() && unit.GetNegativeEffectCount() == count, "revival cures berserk");

    unit.IsBoss = false;
    unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.WORLD_LIGHTNING, new());
    foreach (int detail in new[] { 1, 10 })
    {
        var effect = (DamageByBehaviourAction)System.Runtime.CompilerServices.RuntimeHelpers
            .GetUninitializedObject(typeof(DamageByBehaviourAction));
        effect.Initialize();
        effect.ActionEffectList = new();
        effect.ActionType = eActionType.DAMAGE_BY_ATTACK;
        effect.ActionDetail1 = detail;
        effect.AppendTargetNum(unit, 0);
        int before = BattleManager.randomCounter;
        var parameters = new ValueDictionary { [eValueNumber.VALUE_1] = 5, [eValueNumber.VALUE_3] = 2 };
        effect.ExecAction(actor, part, 0, null, new Skill { Level = 1 }, 0, null, parameters);
        Check(effect.AlreadyExecedData[unit][0].AlreadyExeced == (detail == 10), "only world lightning ignores level dodge");
        Check(BattleManager.randomCounter == before + 1, "consume exactly one behaviour damage roll");
    }
    Check(triggers == 3, "world lightning does not notify opposing slip triggers");
    int notifications = 0;
    observer.OnSlipDamageForEnemy = (_, _) => notifications++;
    battle.CallTriggerSlipDamageForEnemy(unit, null);
    Check(notifications == 0, "a missing action cannot participate in trigger deduplication");
    bool invalidLimit = false;
    try
    {
        unit.SetAbnormalState(actor, UnitCtrl.eAbnormalState.STACKABLE_SLIP, 2f, dot, skill, _stackMax: 0);
    }
    catch (ArgumentException)
    {
        invalidLimit = true;
    }
    Check(invalidLimit, "CN Math.Clamp rejects a stack upper bound below one");


    var trigger = (TriggerAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(TriggerAction));
    typeof(ActionParameter).GetField("staticBattleManager", instance)!.SetValue(trigger, battle);
    var noFront = typeof(TriggerAction).GetMethod("judgeNoFront", instance)!
        .CreateDelegate<Func<UnitCtrl, UnitCtrl, bool>>(trigger);
    var source = new UnitCtrl();
    new UnityEngine.GameObject().AddComponent(source);
    source.transform.parent = new UnityEngine.GameObject().transform;
    source.transform.parent.localScale = UnityEngine.Vector3.one;
    source.DummyPartsData = new BasePartsData { Owner = source };
    var boss = new UnitCtrl();
    new UnityEngine.GameObject().AddComponent(boss);
    boss.BossPartsList.Add(new PartsData { Owner = boss, PositionX = -540 });
    boss.BossPartsList.Add(new PartsData { Owner = boss, PositionX = 54 });
    boss.BossPartsListForBattle = boss.BossPartsList;
    Check(!noFront(boss, source), "front check selects the part nearest the left field boundary");
    source.IsLeftDir = true;
    Check(noFront(boss, source), "left-facing source accepts that same part");
    unit.IsBoss = true;

    unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.UB_SILENCE, new());
    var charm = (CharmAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(CharmAction));
    charm.Value = new ValueDictionary { [eValueNumber.VALUE_5] = 1d, [eValueNumber.VALUE_6] = 0d };
    charm.ExecActionOnStart(null, unit, null);
    Check(!charm.IgnoreProtect, "guaranteed charm hit does not bypass protection");
    charm.Value[eValueNumber.VALUE_5] = 0d;
    charm.Value[eValueNumber.VALUE_6] = Math.BitDecrement(1d);
    charm.ExecActionOnStart(null, unit, null);
    Check(charm.IgnoreProtect && charm.IsIgnoreDebuffImmune(), "charm snapshots ignore-protect from VALUE_6");
    charm.Value[eValueNumber.VALUE_6] = 1d + 1e-8;
    Check(charm.IgnoreProtect && !charm.IsIgnoreDebuffImmune(), "ignore-protect is captured at start");
    charm.ExecActionOnStart(null, unit, null);
    Check(!charm.IgnoreProtect, "next charm refreshes its double precision flag");

    var silence = (SilenceAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(SilenceAction));
    silence.Initialize();
    silence.ActionEffectList = new();
    silence.ActionId = 111501310;
    silence.ActionType = eActionType.SILENCE;
    silence.ActionDetail1 = silence.ActionDetail2 = 1;
    silence.AppendTargetNum(unit, 0);
    var values = new ValueDictionary { [eValueNumber.VALUE_1] = 2d, [eValueNumber.VALUE_3] = 0d };
    draws = BattleManager.randomCounter;
    values[eValueNumber.VALUE_6] = 0d;
    silence.Value = values;
    silence.ExecAction(unit, part, 0, null, new Skill { SkillId = 1115013, Level = 1 }, 0f, null, values);
    Check(unit.IsAbnormalState(UnitCtrl.eAbnormalState.UB_SILENCE) && BattleManager.randomCounter == draws + 1,
        "guaranteed UB silence still consumes its roll");

    var blind = (BlindAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(BlindAction));
    blind.Initialize();
    blind.ActionType = eActionType.BLIND;
    blind.AppendTargetNum(unit, 0);
    Check(blind.JudgeLastAndNotExeced(unit, 0), "dispatch final blind target");
    var priorRules = settings.randomSpecialDatas;
    settings.randomSpecialDatas = new() { new Rule { sourceNum = Rule.UnitType.ALLPLAYER,
        targetNum = Rule.UnitType.BOSS, sourceSkillNum = Rule.skillNameType.SKILL2,
        sourceSkillType = Rule.skillType.BLIND, resuleType = Rule.ResultType.FORCE_MISS } };
    unit.IsOther = true;
    values[eValueNumber.VALUE_3] = 100d;
    draws = BattleManager.randomCounter;
    blind.ExecAction(actor, part, 0, null, skill, 0f, null, values, text => message = text);
    Check(message == "MISS" && BattleManager.randomCounter == draws + 1, $"blind miss wins over 100 percent: {message}, draws {BattleManager.randomCounter-draws}");
    settings.randomSpecialDatas = priorRules;

    var speed = (ChangeSpeedAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ChangeSpeedAction));
    speed.Initialize();
    speed.ActionType = eActionType.CHANGE_SPEED;
    speed.ActionDetail1 = (int)ChangeSpeedAction.eChangeSpeedType.CRYSTALIZE;
    speed.ActionDetail2 = (int)ChangeSpeedAction.eCancelTriggerType.MAX_HP;
    speed.AppendTargetNum(unit, 0);
    Check(speed.JudgeLastAndNotExeced(unit, 0), "dispatch final crystal target");
    typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 100L);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)99L);
    values[eValueNumber.VALUE_6] = 99d;
    unit.AbnormalStateForceHitData.Add(new ForceHitData(eActionType.CHANGE_SPEED, new() { speed.ActionDetail1 }, 0));
    draws = BattleManager.randomCounter;
    message = null;
    speed.ExecAction(actor, part, 0, null, skill, 0f, null, values, text => message = text);
    Check(message == "MISS" && BattleManager.randomCounter == draws + 1,
        "the HP cutoff blocks guaranteed crystal at the exact threshold");

    ActionParameter taunt = (TauntAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(TauntAction));
    taunt.ActionDetail1 = 1;
    taunt.Initialize();
    taunt.AppendTargetNum(unit, 0);
    var sourceFlags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", instance)!.GetValue(actor)!;
    sourceFlags[(int)UnitCtrl.eAbnormalState.SPY] = true;
    draws = BattleManager.randomCounter;
    try
    {
        taunt.ExecAction(actor, part, 0, null, null, 0f, null, values);
        Check(BattleManager.randomCounter == draws + 1, "eight-argument taunt rolls before checking spy");
        taunt.ExecAction(actor, part, 0, null, null, 0f, null, values, null);
        Check(BattleManager.randomCounter == draws + 2, "logging entry uses the same single draw");
    }
    finally { sourceFlags[(int)UnitCtrl.eAbnormalState.SPY] = false; }

    unit.IsBoss = false;
    var savedRoll = BattleManager.OnCallRandom;
    // A successful roll may still be blocked by immunity.
    var tauntFlags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", instance)!.GetValue(unit)!;
    unit.TauntSource = part;
    Check(unit.GetTauntSource() == null, "a stored source cannot target an immune unit");
    tauntFlags[(int)UnitCtrl.eAbnormalState.TAUNT] = true;
    Check(unit.GetTauntSource() == part, "an active taunt supplies the source for targeting");
    tauntFlags[(int)UnitCtrl.eAbnormalState.TAUNT] = false;
    unit.TauntSource = null;
    double tauntChance = 1;
    BattleManager.OnCallRandom = r => tauntChance = r.targetResult;
    try
    {
        taunt.ExecAction(actor, part, 0, null, new Skill { Level = 16 }, 0f, null, values);
        Check(tauntChance == 0d && BattleManager.randomCounter == draws + 3, "taunt uses the level threshold after drawing");
    }
    finally { BattleManager.OnCallRandom = savedRoll; }

    var attack = NewCast();
    var multiplier = typeof(AttackAction).GetMethod("getCriticalDamageRate", instance)!;
    values[eValueNumber.VALUE_6] = 1e-17;
    Check((double)multiplier.Invoke(attack, new object[] { values })! == 1d, "near-zero critical coefficient");
    values[eValueNumber.VALUE_6] = .5d;
    Check((double)multiplier.Invoke(attack, new object[] { values })! == .5d, "normal critical coefficient");
}

var savedRandomCallback = BattleManager.OnCallRandom;
var oldGame = MyGameCtrl.Instance;
var oldMain = PCRCaculator.MainManager.Instance;
try
{
    MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData { isGuildBattle = true, randomData = settings } };
    PCRCaculator.MainManager.Instance = mainForHit;
    CheckStatusApplication();
    // 25,000 with the local shield becomes 10,000 + 5,000 * ln(4).
    // At a global threshold of 20,000 only the unshielded first segment is scaled globally.
    Settlement("011", 20000, new long[] { 4693, 10158, 3386 }, new[] { 9.386, 29.703, 36.475 });
    Settlement("011", 25000, new long[] { 5000, 10158, 3386 }, new[] { 10d, 30.317, 37.089 });
    Settlement("110", 25001, new long[] { 3386, 10158, 5000 }, new[] { 6.772, 27.089, 37.089 });
    // Total 25,000. The ratio is just below one when the threshold is lower by one.
    Settlement("000", 25001, new long[] { 5000, 15000, 5000 }, new[] { 10d, 40d, 50d });
    Settlement("000", 25000, new long[] { 5000, 15000, 5000 }, new[] { 10d, 40d, 50d });
    Settlement("000", 24999, new long[] { 4999, 14999, 4999 }, new[] { 9.999, 39.998, 49.997 });
    // Forcing the middle hit off/on puts the cached total on opposite sides of 10,000,000.
    Settlement("000", 10_000_000, new long[] { 4_200_000, 1_400_000, 4_200_000 },
        new[] { 8.4, 11.2, 19.6 }, 8_400_000, 100_000, invert: true);
    // The middle segment's TP damage is independently capped at 9,999,999 before scaling.
    Settlement("000", 10_000_000, new long[] { 2_065_161, 6_195_485, 2_065_161 },
        new[] { 4.130, 14.129, 18.259 }, 15_000_000, 100_000);
    Settlement("000", 10000, new long[] { 3386, 10158, 3386 }, new[] { 6.772, 27.089, 33.861 });
}
finally
{
    BattleManager.OnCallRandom = savedRandomCallback;
    rule.targetNum = Rule.UnitType.BOSS;
    MyGameCtrl.Instance = oldGame;
    PCRCaculator.MainManager.Instance = oldMain;
}

var manager = (BattleManager)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(BattleManager));
typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(manager, new List<UnitCtrl> { actor });
typeof(BattleManager).GetField("blackoutTime", instance)!.SetValue(manager, 2 * BattleManager.DeltaTime_60fps);
var black = NewCast();
typeof(ActionParameter).GetField("staticBattleManager", instance)!.SetValue(black, manager);
rule.startFream = rule.endFream = 415;
Check((long)Hit(black, victim, 0, 400).TotalDamageForLogBarrier == 250 &&
    black.CriticalDataDictionary[victim][1].IsCritical, "only remaining blackout ticks freeze time");
var paused = NewCast();
manager.SetPauseTimeLimit(true);
typeof(ActionParameter).GetField("staticBattleManager", instance)!.SetValue(paused, manager);
Check((long)Hit(paused, victim, 0, 415).TotalDamageForLogBarrier == 450, "frozen end-of-wave frame");

var magicLimit = NewCast();
magicLimit.LimitDamageDictionaryAtk = new();
magicLimit.LimitDamageDictionaryMgc = new();
states[(int)UnitCtrl.eAbnormalState.DAMAGE_LIMIT_MGC] = true;
victim.Owner.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_MGC, new() { MainValue = Math.BitDecrement(40d) });
Hit(magicLimit, victim, 0, 400);
Check(magicLimit.LimitDamageDictionaryAtk[victim] == 40 && !magicLimit.LimitDamageDictionaryMgc.ContainsKey(victim),
    "first-hit magic limit uses the ATK dictionary and DoubleToLong");
states[(int)UnitCtrl.eAbnormalState.DAMAGE_LIMIT_MGC] = false;

var allLimit = NewCast();
allLimit.LimitDamageDictionaryAtk = new() { [victim] = 60 };
allLimit.LimitDamageDictionaryMgc = new() { [victim] = 100 };
states[(int)UnitCtrl.eAbnormalState.DAMAGE_LIMIT_ALL] = true;
victim.Owner.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL, new() { MainValue = 90d });
Hit(allLimit, victim, 0, 400);
Check(allLimit.LimitDamageDictionaryAtk[victim] == 60 && allLimit.LimitDamageDictionaryMgc[victim] == 90,
    "all-damage limit clamps existing ATK and MGC entries separately");
states[(int)UnitCtrl.eAbnormalState.DAMAGE_LIMIT_ALL] = false;

RngRegression.Run(new UnitCtrl(), new Target(), new Skill(), NewCast());
RandomSheetCheck.Run(NewCast());
DodgeAndUpperLimitCheck.Run();
Console.WriteLine("PASS CriticalPrecisionProbe");

sealed class Target : BasePartsData
{
    public Target() { Owner = new UnitCtrl(); }
    public override LongWithEx GetDefZero() => 100;
    public override LongWithEx GetMagicDefZero() => 0;
    public override LongWithEx GetDefZeroForDamagedEnergy() => 0;
    public float DodgeRate { get; set; } = 1f;
    public int DodgeReads;
    public override float GetDodgeRate(long accuracy)
    {
        DodgeReads++;
        return DodgeRate;
    }
    public int Misses { get; private set; }
    public override void SetMissAtk(UnitCtrl source, eMissLogType kind, eDamageEffectType effect, float scale) => Misses++;
    public override int GetLevel() => 116;
}


// Supply a controlled pre-defence amount at the existing virtual boundary.
// ExecAction, dodge, pre-roll, defence, shields and SetDamage all run normally.
sealed class ProbeAttack : AttackAction
{
    public DamageData Input;
    protected override DamageData createDamageData(UnitCtrl source, BasePartsData target, int index,
        ValueDictionary values, eAttackType type, bool critical, Skill skill, eActionType actionType, bool physical)
        => Input;
}
