using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

Check(BattleUtil.DoubleToLong(16_777_216.999999996) == 16_777_217L, "wide round");
Check(BattleUtil.DoubleToLong(2_147_483_648.9999995) == 2_147_483_649L, "64-bit conversion");
Check(BattleUtil.DoubleToIntReverseTruncate(1000.00001) == 1001, "positive reverse");
Check(BattleUtil.DoubleToLongReverseTruncate(-1000.00001) == -1001L, "negative reverse");
Check(BattleUtil.DoubleToLongReverseTruncate(Math.BitIncrement(1000d)) == 1000L, "near integer");
Check(BattleUtil.DoubleToPerMille(3_123_456.7891) == 3_123_456.789, "uncapped per mille");
Check((double)BattleUtil.ReverseTruncateParameter(-1000.00001) == -1001, "shield parameter");

var weights = Enumerable.Repeat(new Elements.ActionExecTime { Weight = 1.3d }, 10);
var action = (AttackAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AttackAction));
foreach (var beat in weights) action.ActionWeightSum += beat.Weight;
Check(action.ActionWeightSum == 13.000000000000002d, "unrounded sequential weights");

var td = new TranscendDamageDataForSkillAction { TranscendRate = 2, TranscendLimit = 3 };
double Extra(double hit, double total) => td.CalcTranscendDamage((DoubleWithEx)hit, (DoubleWithEx)total);
Check(Extra(3, 0) == 0 && Extra(3, 10) == .9d, "transcend operation order");

Console.WriteLine("PASS DamagePrecisionProbe");
