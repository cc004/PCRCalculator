using System;
using System.Runtime.CompilerServices;

namespace Elements
{
    // CN 11.7.2: SetEnergy -> DoubleToPerMile after clamping the new balance.
    // Quantizing the gain instead loses fractional carry on drains and near a cap.
    public static class EnergyPrecision
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Normalize(double value, double maximum) =>
            BattleUtil.DoubleToPerMille(Math.Max(Math.Min(value, maximum), 0d));

        // CheckIsSkillReady and ConsumeEnergy use the same comparison as the client.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsFull(double value) => BattleUtil.LessThanOrApproximately(1000d, value);
    }
}
