using UnityEngine;

namespace Elements
{
  public class AccumulativeDamageData
  {
    public eAccumulativeDamageType AccumulativeDamageType { get; set; }

    public double FixedValue { get; set; }

    public double PercentageValue { get; set; }

    public int DamagedCount { get; set; }

    public int CountLimit { get; set; }
		public LongWithEx CalcAdditionalDamage(int _count, LongWithEx _baseDamage)
		{
			long num = Mathf.Min(_count, CountLimit);
			return AccumulativeDamageType switch
			{
				eAccumulativeDamageType.FIXED => BattleUtil.DoubleToLong(num * FixedValue),
				eAccumulativeDamageType.PERCENTAGE => BattleUtil.DoubleToLong((_baseDamage * num) * PercentageValue / 100f),
				_ => 0,
			};
		}
	}
}
