using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

var received = typeof(BattleUtil).GetMethod("DamageEnergy", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<DoubleWithEx, double, DoubleWithEx>>();
Check((double)received(1.0029d, .5d) == .50145d, "unrounded damage gain");
Check((double)received(0d, double.PositiveInfinity) == 0d, "virtual enemy with no damage");
double virtualGain = received(1d, double.PositiveInfinity);
Check(double.IsFinite(virtualGain) && EnergyPrecision.Normalize(virtualGain, 1000d) == 1000d &&
    virtualGain * 0d == 0d, "virtual enemy with a disabled or ordinary gain");

Check(EnergyPrecision.Normalize(998.998d + received(1.002d, 1d), 1000d) == 1000d, "full after damage");
Check(EnergyPrecision.Normalize(998.998d + 1002 / 1000f, 1000d) == 999.999d, "float counterexample");
Check(EnergyPrecision.Normalize(received(1.0009d, 1d) * 1.5d, 1000d) == 1.501d, "multiply before truncation");
Check(EnergyPrecision.IsFull(999.9999999999997) && !EnergyPrecision.IsFull(999.999), "UB comparison");
Check(EnergyPrecision.Normalize(999.5d, 1000d) == 999.5d, "real deficit");

Console.WriteLine("PASS EnergyPrecisionProbe");
