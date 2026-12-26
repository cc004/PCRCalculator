using PCRCaculator;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

var baseData = new BaseData(99_999_999, 10000.49, 10000.50, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
Check(baseData.RealHp == 99_999_999 && baseData.CurrentHp == 99_999_999, "initial HP");
baseData = BaseData.Round(baseData);
Check(baseData.dataint[1] == 1_000_000 && baseData.dataint[2] == 1_000_100, "stat midpoint");

baseData.realhp = 99_999_999;
baseData.CurrentHp = 99_999_993;
Check(baseData.CurrentHp == 99_999_993 && baseData.RealHp == 99_999_999, "override stays independent");
var cap = typeof(BattleUtil).GetMethod("GetEffectiveParameter", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<LongWithEx, LongWithEx, LongWithEx>>();
Check((long)cap(1_900_000_000, 300_000_000) == 2_000_000_000, "upper bound");
Check((long)cap(2_100_000_000, -200_000_000) == 1_900_000_000, "clamp after adjustments");
Check((long)cap(-10, 30) == 30, "nonnegative base");
var ceil = typeof(BaseData).GetMethod("DivideRoundingUp", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<long, long, long>>();
Check(ceil(10100L * (100 + 100), 1_000_000) == 3, "same slot");
Check(2 * ceil(10100L * 100, 1_000_000) == 4, "separate slots");
Check(ceil(-199, 100) == -1, "negative ceiling");

Console.WriteLine("PASS AttributePrecisionProbe");
