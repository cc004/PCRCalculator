using System;
using System.Collections.Generic;
#if DONT_USE_EX
using Amount = System.Double;
#else
using Amount = Elements.DoubleWithEx;
#endif

namespace Elements
{
    public class TranscendDamageParameter
    {
        public long TranscendDamageRate { get; }
        public long TranscendDamageLimit { get; }

        public TranscendDamageParameter(long _transcendDamageRate, long _transcendDamageLimit)
        {
            TranscendDamageRate = _transcendDamageRate;
            TranscendDamageLimit = _transcendDamageLimit;
        }

        public bool IsSame(TranscendDamageParameter _other) =>
            TranscendDamageRate == _other.TranscendDamageRate && TranscendDamageLimit == _other.TranscendDamageLimit;

        public int CompareTo(TranscendDamageParameter _other) =>
            TranscendDamageRate != _other.TranscendDamageRate
                ? TranscendDamageRate.CompareTo(_other.TranscendDamageRate)
                : TranscendDamageLimit.CompareTo(_other.TranscendDamageLimit);
    }

    public class TranscendDamageCalcurateParameter
    {
        private readonly TranscendDamageParameter transcendDamageParameter;
        private long transcendDamageApplyCount;

        public TranscendDamageCalcurateParameter(TranscendDamageParameter _parameter)
        {
            transcendDamageParameter = _parameter;
            transcendDamageApplyCount = 1;
        }

        public void AddApplyCount() => ++transcendDamageApplyCount;

        public bool IsSame(TranscendDamageParameter _otherParameter) => transcendDamageParameter.IsSame(_otherParameter);

        public int CompareTo(TranscendDamageCalcurateParameter _other) =>
            transcendDamageParameter.CompareTo(_other.transcendDamageParameter);

        public Amount CalcTranscendDamage(Amount _damage, Amount _totalDamage)
        {
#if DONT_USE_EX
            if (_totalDamage == 0.0)
                return 0.0;
            double rate = (double)transcendDamageParameter.TranscendDamageRate / 10000.0;
            double extra = Math.Min(rate * _totalDamage, (double)transcendDamageParameter.TranscendDamageLimit);
            return (double)transcendDamageApplyCount * (extra * _damage / _totalDamage);
#else
            var nonzero = _totalDamage.Select(x => x == 0.0 ? 0.0 : 1.0, "Nonzero");
            var denominator = _totalDamage.Select(x => x == 0.0 ? 1.0 : x, "NonzeroTotal");
            double rate = (double)transcendDamageParameter.TranscendDamageRate / 10000.0;
            var extra = (rate * _totalDamage).Min((double)transcendDamageParameter.TranscendDamageLimit);
            return nonzero.SelectCritical((double)transcendDamageApplyCount * (extra * _damage / denominator), 0.0);
#endif
        }
    }

    public class TranscendDamageParameterContainer
    {
        private readonly List<TranscendDamageCalcurateParameter> transcendDamageParameters =
            new List<TranscendDamageCalcurateParameter>();

        public void Reset() => transcendDamageParameters.Clear();

        public void AddParameter(TranscendDamageParameter _parameter)
        {
            foreach (var entry in transcendDamageParameters)
            {
                if (entry.IsSame(_parameter))
                {
                    entry.AddApplyCount();
                    return;
                }
            }
            transcendDamageParameters.Add(new TranscendDamageCalcurateParameter(_parameter));
            transcendDamageParameters.Sort((a, b) => a.CompareTo(b));
        }

        public Amount CalcTranscendDamage(Amount _damage, Amount _totalDamage)
        {
            Amount result = 0.0;
            foreach (var entry in transcendDamageParameters)
                result += entry.CalcTranscendDamage(_damage, _totalDamage);
            return result;
        }
    }
}
