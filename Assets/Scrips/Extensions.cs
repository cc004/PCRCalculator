using Elements;
using PCRCaculator;
using PCRCaculator.SQL;
using System;
using System.Linq;

public static class Extensions
{
    public static BaseData CalcUniqueValue(this unique_equip_enhance_rate[] rates, int level)
        => CalcEquipParameter(new double[17], rates, level, null, 0);

    internal static BaseData CalcEquipParameter(this double[] totals, unique_equip_enhance_rate[] first, int firstLevel,
        unique_equip_enhance_rate[] second, int secondLevel, bool firstSpecialized = false)
    {
        if (first != null) AddUniqueValues(totals, first, firstLevel, firstSpecialized);
        if (second != null) AddUniqueValues(totals, second, secondLevel, false);

        var equipment = new BaseData();
        // 两件专武的基础值和成长都计入后，才对整套装备的属性取整。
        for (int i = 0; i < totals.Length; i++)
            equipment.SetWholeParameter((eParamType)(i + 1), UnitUtility.round(totals[i]));
        return equipment;
    }

    private static void AddUniqueValues(double[] totals, unique_equip_enhance_rate[] rates, int level, bool isSpecialized)
    {
        var item = rates[0].baseData;
        var normal = item.normalRate;
        var current = normal == null ? rates.Where(r => !r.isBaseOnly && !r.isLegacy).OrderByDescending(r => r.min_lv)
            .FirstOrDefault(r => r.min_lv - 1 <= level) : null;
        var legacy = normal == null && current == null ? rates.FirstOrDefault(r => r.isLegacy) : null;
        var bonus = current == null ? null : item.bonuses?.OrderByDescending(b => b.min_lv)
            .FirstOrDefault(b => b.min_lv <= level);
        for (int i = 0; i < totals.Length; i++)
        {
            var type = (eParamType)(i + 1);
            double baseValue = ConvertFloatToDouble(item.GetFloatValue(type));
            double addition;
            if (current != null)
            {
                double start = 0;
                foreach (var prior in rates)
                {
                    if (prior.isLegacy || prior.max_lv == -1 || prior.max_lv >= current.min_lv) continue;
                    start += ConvertFloatToDouble(prior.GetFloatValue(type) * (prior.max_lv - prior.min_lv + 1));
                }

                float growth = current.GetFloatValue(type) * (level - current.min_lv + 1);
                float inner = (bonus?.GetFloatValue(type) ?? 0f) + growth;
                addition = Math.Ceiling(start + ConvertFloatToDouble(inner));
            }
            else
            {
                DbBaseData rate = (DbBaseData)normal ?? legacy;
                int offset = normal == null ? -1 : 0;
                addition = Math.Ceiling(rate == null ? 0d : ConvertFloatToDouble(rate.GetFloatValue(type)) * (level + offset));
            }
            double value = baseValue + addition;
            if (current != null && isSpecialized && item.specialization != null)
                value += (double)item.specialization.GetValue(type);
            totals[i] += value;
        }
    }

    private static double ConvertFloatToDouble(float value) => (double)(decimal)value;

    internal static float GetFloatValue(this DbBaseData row, eParamType type) => (float)(type switch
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
