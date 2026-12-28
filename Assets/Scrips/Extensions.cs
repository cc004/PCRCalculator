using Elements;
using PCRCaculator;
using PCRCaculator.SQL;
using System;
using System.Linq;

public static class Extensions
{
    public static BaseData CalcUniqueValue(this unique_equip_enhance_rate[] rates, int level)
    {
        var item = rates[0].baseData;
        var result = item.GetBaseData();
        if (rates[0] is unique_equipment_enhance_rate legacy)
        {
            for (int i = 0; i < result.dataint.Length; i++)
            {
                double rate = ConvertFloatToDouble(legacy.GetFloatValue((eParamType)(i + 1)));
                result.dataint[i] += (long)Math.Ceiling(rate * (level - 1)) * 100;
            }
            return result;
        }

        var current = rates.OrderByDescending(r => r.min_lv).FirstOrDefault(r => r.min_lv - 1 <= level);
        if (current == null) return result;

        var bonus = item.bonuses?.OrderByDescending(b => b.min_lv).FirstOrDefault(b => b.min_lv <= level);
        for (int i = 0; i < result.dataint.Length; i++)
        {
            var type = (eParamType)(i + 1);
            double start = 0;
            foreach (var prior in rates)
            {
                if (prior.max_lv == -1 || prior.max_lv >= current.min_lv) continue;
                start += ConvertFloatToDouble(prior.GetFloatValue(type) * (prior.max_lv - prior.min_lv + 1));
            }

            // 国服当前段先用 Single 乘加，转为 Double 后与前段合计，只向上取整一次。
            float growth = current.GetFloatValue(type) * (level - current.min_lv + 1);
            growth = (bonus?.GetFloatValue(type) ?? 0f) + growth;
            result.dataint[i] += (long)Math.Ceiling(start + ConvertFloatToDouble(growth)) * 100;
        }
        return result;
    }

    private static double ConvertFloatToDouble(float value) => (double)(decimal)value;

    private static float GetFloatValue(this DbBaseData row, eParamType type) => (float)(type switch
    {
        eParamType.HP => row.hp,
        eParamType.ATK => row.atk,
        eParamType.DEF => row.def,
        eParamType.MAGIC_ATK => row.magic_str,
        eParamType.MAGIC_DEF => row.magic_def,
        eParamType.PHYSICAL_CRITICAL => row.physical_critical,
        eParamType.MAGIC_CRITICAL => row.magic_critical,
        eParamType.DODGE => row.dodge,
        eParamType.LIFE_STEAL => row.life_steal,
        eParamType.WAVE_HP_RECOVERY => row.wave_hp_recovery,
        eParamType.WAVE_ENERGY_RECOVERY => row.wave_energy_recovery,
        eParamType.PHYSICAL_PENETRATE => row.physical_penetrate,
        eParamType.MAGIC_PENETRATE => row.magic_penetrate,
        eParamType.ENERGY_RECOVERY_RATE => row.energy_recovery_rate,
        eParamType.HP_RECOVERY_RATE => row.hp_recovery_rate,
        eParamType.ENERGY_REDUCE_RATE => row.energy_reduce_rate,
        eParamType.ACCURACY => row.accuracy,
        _ => 0
    });
}
