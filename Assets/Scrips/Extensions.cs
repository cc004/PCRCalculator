using PCRCaculator;
using PCRCaculator.SQL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public static class Extensions
{
    public static BaseData CalcUniqueValue(this unique_equip_enhance_rate[] rates, int level)
    {
        BaseData s = rates[0].baseData.GetBaseData();
        if (rates[0].legacyGrowth != null && (rates[0].isLegacyRate || rates.All(x => level < x.min_lv - 1)))
            return AddLegacyGrowth(s, rates[0].legacyGrowth, level);
        
        foreach (var rate in rates)
        {
            if (level < rate.min_lv) break;
            s += rate.GetBaseData() * ((rate.max_lv == -1 ? level : Math.Min(rate.max_lv, level)) - rate.min_lv + 1);
        }

        return BaseData.Round(BaseData.CeilToInt(s));
    }

    // 国服在没有命中分段时查旧强化表，等级偏移 -1。
    private static BaseData AddLegacyGrowth(BaseData value, double[] growth, int level)
    {
        for (int i = 0; i < value.dataint.Length; i++)
            value.dataint[i] += (long)Math.Ceiling((double)(decimal)(float)growth[i] * (level - 1)) * 100;
        return value;
    }
}
