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
var rollDot = typeof(SlipDamageAction).GetMethod("RollHit", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<GuildRandomData, UnitCtrl, UnitCtrl, Skill, int, int, int, float, bool, bool>>();
bool Dot(int frame, float chance, bool blocked = false)
{
    UnityEngine.Random.InitState(8128);
    int before = BattleManager.randomCounter;
    bool hit = rollDot(settings, actor, victim.Owner, skill, frame, 104001205, 1, chance, blocked);
    Check(BattleManager.randomCounter == before + 1 && UnityEngine.Random.Range(0, 1000) == 336,
        "DOT always consumes exactly one roll");
    return hit;
}
float pp = BattleUtil.CalcDodgeByLevelDiffUseParam(skill.Level, actor, victim, false);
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
victim.Owner.AbnormalStateForceHitData[eActionType.SLIP_DAMAGE] = new() { 1 };
Check(Dot(237, pp) && !Dot(237, pp, true), "state bypasses a miss but not the HP gate");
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
var resolve = typeof(AttackAction).GetMethod("ResolveAttackHit", instance)!;
var states = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", instance)!.GetValue(victim.Owner)!;
var ratio = typeof(UnitCtrl).GetMethod("LogBarrierRatio", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<double, double, double, double>>();
// At 60 Hz the scheduler accumulates float time and advances a frame
// only on yield. The first eligible hit here has already reached 0.40000013.
AttackAction NewCast()
{
    var action = (AttackAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AttackAction));
    action.ActionExecTimeList = new() { new(), new(), new() };
    action.ActionWeightSum = 3;
    action.ExecTime = new[] { .4f, .7f, 1f };
    action.ActionType = eActionType.ATTACK;
    action.CriticalDataDictionary = new();
    action.TotalDamageDictionary = new();
    return action;
}

DamageData Hit(AttackAction action, Target part, int index, int frame,
    double selector = 0, double multiplier = 1.5, float rate = .5f, long rawTotal = 300, float actionTime = .40000013f)
{
    var damage = new DamageData
    {
        Source = actor, Target = part, ActionType = eActionType.ATTACK,
        DamageType = DamageData.eDamageType.ATK, TotalDamageForLogBarrier = rawTotal,
        CriticalRate = rate, CriticalDamageRate = multiplier, TargetIncludeMyTeam = true
    };
    resolve.Invoke(action, new object[] { damage, skill, index, selector, settings, frame, true, actionTime });
    var segments = action.CriticalDataDictionary[part];
    Check((long)damage.TotalDamageForLogBarrier == segments.Sum(x => (long)x.ExpectedDamage), "one coherent first roll");
    Check(damage.IsLogBarrierCritical == segments[index].IsCritical &&
        (long)damage.LogBarrierExpectedDamage == (long)segments[index].ExpectedDamage, "no swap at impact");
    return damage;
}

void Attack(int frame, bool globalCrit, string expected, long barrierTotal,
    UnitCtrl.eAbnormalState shield = UnitCtrl.eAbnormalState.NONE, string shieldFrames = "000",
    double selector = 0, double multiplier = 1.5, float rate = .5f, bool natural = false,
    long rawTotal = 300, (long damage, long tp)[] scaled = null, int[] frames = null)
{
    frames ??= new[] { 400, 417, 435 };
    rule.startFream = rule.endFream = frame;
    rule.resuleType = globalCrit ? Rule.ResultType.FORCE_NORMAL : Rule.ResultType.FORCE_CRI;
    settings.ForceCritical_player = globalCrit && !natural;
    settings.ForceNoCritical_player = !globalCrit && !natural;
    long normalHit = rawTotal / 3 / 2; // Equal weights, DEF 100, TP DEF 0.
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
            hits[i] = Hit(action, victim, i, frames[i], selector, multiplier, rate, rawTotal);
            Check(draws.Count == 3 && BattleManager.randomCounter == 3, "only the first hit draws all three rolls");
            var roll = draws[i];
            Check(roll.type == 1 && roll.id == i && roll.criticalSegment == i + 1 &&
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
            if (scaled != null)
            {
                double factor = ratio((long)damage.TotalDamageForLogBarrier, 100_000, 10_000_000);
                Check(BattleUtil.DoubleToLong((long)damage.LogBarrierExpectedDamage * factor) == scaled[i].damage &&
                    BattleUtil.DoubleToLong((long)damage.LogBarrierExpectedDamageForEnergyCalc * factor) == scaled[i].tp,
                    $"global barrier damage and TP at {frames[i]}");
            }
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

// Crossing the global threshold in either direction affects even the first hit.
Attack(417, true, "101", 9_800_000, rawTotal: 8_400_000,
    scaled: new[] { (4_200_000L, 8_400_000L), (1_400_000L, 2_800_000L), (4_200_000L, 8_400_000L) });
Attack(417, false, "010", 12_500_000, rawTotal: 15_000_000,
    scaled: new[] { (2_065_161L, 4_130_323L), (6_195_485L, 12_390_971L), (2_065_161L, 4_130_323L) });
Check(ratio(9_999_999, 100_000, 10_000_000) == 1d && ratio(10_000_000, 100_000, 10_000_000) == 1d
    && ratio(10_000_001, 100_000, 10_000_000) < 1d, "strict global threshold");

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

var reset = NewCast();
var resetRolls = typeof(ActionParameter).GetMethod("ResetCriticalRolls", instance)!;
resetRolls.Invoke(reset, null);
Hit(reset, victim, 0, 400);
var firstRolls = reset.CriticalDataDictionary[victim];
resetRolls.Invoke(reset, null);
Check(reset.CriticalDataDictionary.Count == 0 && reset.TotalDamageDictionary.Count == 0, "reset clears both roll stores");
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
Check(BattleManager.randomCounter == 3, "no new roll at settlement");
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
            Check(BattleManager.randomCounter == 3, "recording must not draw");
            return recorder.AllRandomDataList;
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
        var missed = recorder.AllRandomDataList[0].criticalDecision;
        Check(missed.MatchFrame == null && missed.RuleNumber == 1 && missed.Origin == CriticalDecision.Source.Special,
            "a missed segment cannot use a later frame");
        recorder.AllRandomDataList.Clear();
        Hit(NewCast(), victim, 0, 400, selector: 2);
        var guaranteed = recorder.AllRandomDataList[1].criticalDecision;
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
void Settlement(string shield, long threshold, long[] damage, double[] tp)
{
    var battle = new BattleManager { skipping = true, allLogBarrierStartValue = threshold, allLogBarrierEffectValue = 5000 };
    var part = new Target();
    var unit = part.Owner;
    new UnityEngine.GameObject().AddComponent(unit);
    unit.Awake();
    unit.IsOther = true;
    rule.targetNum = Rule.UnitType.ALLPLAYER;
    var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", instance)!.GetValue(unit)!;
    typeof(UnitCtrl).GetField("staticBattleManager", instance)!.SetValue(unit, battle);
    typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 1_000_000L);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)1_000_000L);
    typeof(UnitCtrl).GetProperty("skillStackValDmg", instance)!.SetValue(unit, .001d);
    unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.LOG_ALL_BARRIR, new() { MainValue = 5000, SubValue = 10000 });
    var cast = NewCast();
    skill.ActionParameters = new() { cast };
    skill.AweValue = 1d;
    var callbacks = new List<(long, bool)>();
    unit.OnDamage = (_, amount, critical) => callbacks.Add((amount, critical));
    rule.startFream = rule.endFream = 417;
    rule.resuleType = Rule.ResultType.FORCE_CRI;
    settings.ForceNoCritical_player = true;
    settings.ForceCritical_player = false;
    BattleManager.randomCounter = 0;
    var draws = new List<RandomData>();
    BattleManager.OnCallRandom = draws.Add;
    for (int i = 0; i < 3; i++)
    {
        flags[(int)UnitCtrl.eAbnormalState.LOG_ALL_BARRIR] = shield[i] == '1';
        if (i == 1) rule.startFream = rule.endFream = 500;
        var input = Hit(cast, part, i, i == 0 ? 400 : i == 1 ? 418 : 435, rawTotal: 30000);
        input.IgnoreStrikeBackAndAllUnitDamageCutTrigger = true;
        long start = unit.Hp;
        long dealt = unit.SetDamage(input, true, cast.ActionId, _hasEffect: false, _skill: skill, _noMotion: true);
        Check(dealt == damage[i] && start - unit.Hp == dealt && callbacks.Count == i + 1 &&
            callbacks[i] == (dealt, i == 1), $"settled damage {shield} segment {i}");
        Check(Math.Abs(unit.Energy - tp[i]) < 1e-8, $"settled TP {shield} segment {i}");
        Check(BattleManager.randomCounter == 4 + i, "one settlement draw, no second pre-roll");
        Check(draws[3 + i].preRollId == draws[i].id, "settlement refers to this segment's original roll");
        var trace = draws[i].criticalDecision;
        Check(trace.Origin == (i == 1 ? CriticalDecision.Source.Frame : CriticalDecision.Source.Global) &&
            trace.MatchFrame == new[] { 400, 417, 435 }[i] && trace.RuleNumber == (i == 1 ? 1 : 0),
            "settlement keeps the original decision after rule edits and timing changes");
    }
    RandomSheetCheck.CheckSettlement(draws);
}

var savedRandomCallback = BattleManager.OnCallRandom;
var oldGame = MyGameCtrl.Instance;
var oldMain = PCRCaculator.MainManager.Instance;
try
{
    new UnityEngine.GameObject().AddComponent(actor);
    actor.Awake();
    MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData { isGuildBattle = true, randomData = settings } };
    PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
    typeof(PCRCaculator.MainManager).GetField("playerSetting", instance)!.SetValue(
        PCRCaculator.MainManager.Instance, new PCRCaculator.PlayerSetting { tpCalculationChanged = true });
    // 25,000 with the local shield becomes 10,000 + 5,000 * ln(4).
    // At a global threshold of 20,000 only the unshielded first segment is scaled globally.
    Settlement("011", 20000, new long[] { 4693, 10158, 3386 }, new[] { 9.386, 29.703, 36.475 });
    Settlement("011", 25000, new long[] { 5000, 10158, 3386 }, new[] { 10d, 30.317, 37.089 });
    Settlement("110", 25001, new long[] { 3386, 10158, 5000 }, new[] { 6.772, 27.089, 37.089 });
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

RngRegression.Run(new UnitCtrl(), new Target(), new Skill(), NewCast());
RandomSheetCheck.Run(NewCast());
Console.WriteLine("PASS CriticalPrecisionProbe");

sealed class Target : BasePartsData
{
    public Target() { Owner = new UnitCtrl(); }
    public override LongWithEx GetDefZero() => 100;
    public override LongWithEx GetDefZeroForDamagedEnergy() => 0;
    public float DodgeRate { get; set; } = 1f;
    public override float GetDodgeRate(long accuracy) => DodgeRate;
    public override void SetMissAtk(UnitCtrl source, eMissLogType kind, eDamageEffectType effect, float scale) { }
    public override int GetLevel() => 116;
}
