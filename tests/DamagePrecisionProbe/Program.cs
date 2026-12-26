using System.Reflection;
using Assets.Scrips;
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

// ScriptManager opens logger.txt in the working directory.
var originalDirectory = Environment.CurrentDirectory;
var sandbox = Directory.CreateTempSubdirectory();
try
{
    Environment.CurrentDirectory = sandbox.FullName;
    var manager = new ScriptManager(null);
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    var vars = (Dictionary<string, double>)typeof(ScriptManager).GetField("variables", flags)!.GetValue(manager)!;
    vars["seed"] = 1;
    double Eval(string expression)
    {
        typeof(ScriptManager).GetMethod("CompileScript", flags)!.Invoke(manager, new[] { $"eval {expression},result" });
        var code = (Func<int, (int, bool)>[])typeof(ScriptManager).GetField("compiled", flags)!.GetValue(manager)!;
        code[0](0);
        return vars["result"];
    }
    Check(Eval("pure:2.25|ReverseLong:0") == 3, "earlier ReverseLong root");
    Check(Eval("pure:-2.25|ceil:0:ReverseLong") == -3, "negative reverse root");
    Check(Eval("pure:1.0000000000000102|ceil:0:ReverseInt") == 2, "near tolerance");
    Check(Eval("pure:16777217") == 16777216, "legacy literal");
    Check(Eval("pure:16777216|pure:1|add:0:1") == 16777216, "legacy intermediate");
    Check(Eval("pure:16777217:WideInt") == 16777217, "wide literal");
    Check(Eval("pure:-16777217:WideInt|pure:16777216|add:0:1") == -1, "wide intermediate");
    Check(Eval("pure:2147483649:WideInt|ceil:0:ReverseLong") == 2147483649, "wide reverse");
}
finally
{
    Environment.CurrentDirectory = originalDirectory;
    ((StreamWriter)typeof(ScriptManager).GetField("logger", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Dispose();
    sandbox.Delete(true);
}

Console.WriteLine("PASS DamagePrecisionProbe");
