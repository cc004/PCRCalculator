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

Console.WriteLine("PASS RecoveryPrecisionProbe");
