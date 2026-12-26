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
