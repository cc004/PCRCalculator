using PCRCaculator.SQL;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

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

Console.WriteLine("PASS RecoveryPrecisionProbe");
