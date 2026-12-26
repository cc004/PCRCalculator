using System.Reflection;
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

Console.WriteLine("PASS CriticalPrecisionProbe");

sealed class Target : BasePartsData
{
    public Target() { Owner = new UnitCtrl(); }
    public override int GetLevel() => 116;
}
