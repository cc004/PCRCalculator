using System;
using System.Runtime.CompilerServices;

namespace Elements
{
    // CN 11.7.2: SetEnergy -> DoubleToPerMile after clamping the new balance.
    // Quantizing the gain instead loses fractional carry on drains and near a cap.
    public static class EnergyPrecision
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool Close(double a, double b) =>
            Math.Abs(b - a) < Math.Max(1e-14 * Math.Max(Math.Abs(a), Math.Abs(b)), 2.220446049250313e-16);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Normalize(double value, double maximum)
        {
            double scaled = Math.Max(Math.Min(value, maximum), 0d) * 1000d;
            double ceiling = Math.Ceiling(scaled);
            return (Close(scaled, ceiling) ? ceiling : Math.Floor(scaled)) / 1000d;
        }

        // CheckIsSkillReady and ConsumeEnergy use LessThanOrApproximately(1000, Energy).
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsFull(double value) => value >= 1000d || Close(1000d, value);
    }
}
