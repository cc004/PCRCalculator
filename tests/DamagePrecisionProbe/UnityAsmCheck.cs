#if UNITY_EDITOR && !DONT_USE_EX
// In an isolated Unity project copy this file into Assets/Editor and run
// -executeMethod UnityAsmCheck.Run. The .NET server omits expression trees.
using System;
using System.Reflection;
using System.Text;
using Elements;

public static class UnityAsmCheck
{
    public static void Run()
    {
        var roll = DoubleWithEx.Binomial(.5, true, "rnd:0:499", 0);
        var rounded = BattleUtil.DoubleToLongReverseTruncate(roll * 2.25);
        var root = new StringBuilder();
        typeof(LongWithEx).GetMethod("ToExpression", BindingFlags.Instance | BindingFlags.NonPublic,
            null, new[] { typeof(StringBuilder), typeof(int), typeof(int) }, null)
            .Invoke(rounded, new object[] { root, 1001, 0 });
        var nested = new StringBuilder();
        ((DoubleWithEx)rounded).ToExpression(nested, 1002);
        if ((long)rounded != 3 || !root.ToString().EndsWith("|ceil:2:ReverseLong|", StringComparison.Ordinal)
            || root.ToString() != nested.ToString())
            throw new Exception("ReverseLong root differs from nested expression: " + root);

        var branches = new DoubleWithEx(3, 3.75, 3, 4.5, hash => hash == 1 ? 3 : 4.5);
        var truncated = BattleUtil.DoubleToLong(branches);
        if ((long)truncated != 3 || truncated.Emulate(1) != 3 || truncated.Emulate(2) != 4)
            throw new Exception("Integer draw selected the rounding direction of a different draw");
        var asText = new StringBuilder();
        ((DoubleWithEx)BattleUtil.DoubleToLong(roll * 4.5)).ToExpression(asText, 1004);
        if (!asText.ToString().EndsWith("|floor:2:TruncateLong|", StringComparison.Ordinal))
            throw new Exception("Missing branch-specific rounding: " + asText);

        const double boundary = 1.0000000000000102;
        var expression = new StringBuilder();
        var shield = BattleUtil.ReverseTruncateParameter(roll * boundary);
        shield.ToExpression(expression, 1003);
        var leaf = expression.ToString().Split('|')[1].Split(':');
        if ((double)shield != 2 || leaf[0] != "pure" || double.Parse(leaf[1]) != boundary)
            throw new Exception("ReverseInt input lost precision: " + expression);
    }
}
#endif
