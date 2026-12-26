using System.Reflection;
using PCRCaculator.Guild;
using Rule = PCRCaculator.Guild.GuildRandomSpecialData;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

Check(BattleUtil.GetCriticalRate(34, 364, 364) == 0.017f, "single precision critical");
Check(BattleUtil.CriticalRollCount(0) == 0 && BattleUtil.CriticalRollCount(1f) == 1000, "critical endpoints");
Check(BattleUtil.CriticalRollCount(MathF.BitDecrement(.198f)) == 199, "critical grid");
var guarantee = typeof(BattleUtil).GetMethod("GuaranteedCriticalSegment", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<double, int, bool>>();
Check(guarantee(-.1, 3) && guarantee(1.5, 0) && !guarantee(1.5, 1) && guarantee(2, 1), "guaranteed segment");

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
var passes = typeof(SlipDamageAction).GetMethod("PassesHitRoll", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<GuildRandomData, UnitCtrl, UnitCtrl, Skill, eActionType, int, float, float, bool>>();
bool Dot(int frame, float chance) => passes(settings, actor, victim.Owner, skill, eActionType.SLIP_DAMAGE, frame, .5f, chance);
float pp = BattleUtil.CalcDodgeByLevelDiffUseParam(skill.Level, actor, victim, false);
Check(pp == 2f && !Dot(237, pp) && Dot(238, pp), "forced DOT miss above 100% only on the selected frame");
Check(!Dot(238, .5f) && Dot(238, MathF.BitIncrement(.5f)), "strict natural DOT comparison");
rule.resuleType = Rule.ResultType.FORCE_ACC;
Check(Dot(237, 0f) && !Dot(238, 0f), "forced DOT hit is independent of chance");

rule.sourceSkillNum = Rule.skillNameType.SKILL2;
rule.sourceSkillType = Rule.skillType.ATK;
rule.targetNum = Rule.UnitType.BOSS;
skill.SkillId = 1005003;
victim.Owner.IsBoss = victim.Owner.IsOther = true;
var resolve = typeof(AttackAction).GetMethod("ResolveAttackHit", BindingFlags.Instance | BindingFlags.NonPublic)!
    .CreateDelegate<Action<AttackAction, DamageData, Skill, int, double, GuildRandomData, int, bool>>();
var states = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.Instance | BindingFlags.NonPublic)!
    .GetValue(victim.Owner)!;
void Attack(int frame, bool globalCrit, string expected, UnitCtrl.eAbnormalState shield = UnitCtrl.eAbnormalState.NONE,
    double selector = 0, double multiplier = 1.5, float rate = .5f, bool natural = false)
{
    var action = (AttackAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AttackAction));
    action.ActionExecTimeList = new() { new(), new(), new() };
    action.ActionWeightSum = 3;
    action.CriticalDataDictionary = new();
    action.TotalDamageDictionary = new();
    rule.startFream = rule.endFream = frame;
    rule.resuleType = globalCrit ? Rule.ResultType.FORCE_NORMAL : Rule.ResultType.FORCE_CRI;
    settings.ForceCritical_player = globalCrit && !natural;
    settings.ForceNoCritical_player = !globalCrit && !natural;
    Array.Clear(states);
    if (shield != UnitCtrl.eAbnormalState.NONE) states[(int)shield] = true;
    int draws = 0;
    var previous = BattleManager.OnCallRandom;
    BattleManager.OnCallRandom = roll => { Check(roll.type == 1, "segment roll"); draws++; };
    try
    {
        int i = 0;
        foreach (int hitFrame in new[] { 400, 417, 435 })
        {
            var damage = new DamageData
            {
                Source = actor, Target = victim, ActionType = eActionType.ATTACK,
                DamageType = DamageData.eDamageType.ATK, TotalDamageForLogBarrier = 300,
                CriticalRate = rate, CriticalDamageRate = multiplier, TargetIncludeMyTeam = true
            };
            resolve(action, damage, skill, i, selector, settings, hitFrame, true);
            bool crit = expected[i] == '1';
            Check(damage.IsLogBarrierCritical == crit && (double)damage.critVar == (crit ? 1 : 0), $"critical flag at {hitFrame}");
            Check((long)damage.LogBarrierExpectedDamage == (crit ? 150 : 50) &&
                (long)damage.LogBarrierExpectedDamageForEnergyCalc == (crit ? 300 : 100), $"damage and TP at {hitFrame}");
            Check(draws == 3, "only the first hit draws all three rolls");
            if (++i == 3) Check((long)damage.TotalDamageForLogBarrier == 150 + 100 * expected.Count(c => c == '1'), "segment total");
        }
    }
    finally { BattleManager.OnCallRandom = previous; }
}

Attack(417, false, "010");
Attack(400, false, "100");
Attack(417, true, "101");
Attack(417, false, "010", natural: true, rate: 0f);
Attack(417, true, "101", natural: true, rate: 1f);
Attack(417, true, "111", selector: 2);
Attack(417, false, "000", multiplier: 0);
Attack(417, false, "000", UnitCtrl.eAbnormalState.LOG_ATK_BARRIR);
Attack(400, false, "111", UnitCtrl.eAbnormalState.LOG_ALL_BARRIR);
Attack(417, false, "010", UnitCtrl.eAbnormalState.LOG_MGC_BARRIR);

Console.WriteLine("PASS CriticalPrecisionProbe");

sealed class Target : BasePartsData
{
    public Target() { Owner = new UnitCtrl(); }
    public override LongWithEx GetDefZero() => 100;
    public override LongWithEx GetDefZeroForDamagedEnergy() => 0;
    public override int GetLevel() => 116;
}
