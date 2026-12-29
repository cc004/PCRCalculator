using Elements;
using PCRCaculator;
using PCRCaculator.SQL;
using System;
using System.Linq;

public static class Extensions
{
    public static BaseData CalcUniqueValue(this unique_equip_enhance_rate[] rates, int level)
        => CalcEquipParameter(new BaseData(), rates, level, null, 0);

    internal static BaseData CalcEquipParameter(this BaseData equipment, unique_equip_enhance_rate[] first, int firstLevel,
        unique_equip_enhance_rate[] second, int secondLevel)
    {
        var totals = new double[equipment.dataint.Length];
        for (int i = 0; i < totals.Length; i++)
            totals[i] = equipment.dataint[i] / 100d;
        if (first != null) AddUniqueValues(totals, first, firstLevel);
        if (second != null) AddUniqueValues(totals, second, secondLevel);

        // 两件专武的基础值和成长都计入后，才对整套装备的属性取整。
        for (int i = 0; i < totals.Length; i++)
        {
            int whole = (int)totals[i];
            if (BattleUtil.LessThanOrApproximately(whole + 0.5, totals[i])) whole++;
            equipment.SetWholeParameter((eParamType)(i + 1), whole);
        }
        return equipment;
    }

    private static void AddUniqueValues(double[] totals, unique_equip_enhance_rate[] rates, int level)
    {
        var item = rates[0].baseData;
        var current = rates.Where(r => !r.isLegacy).OrderByDescending(r => r.min_lv)
            .FirstOrDefault(r => r.min_lv - 1 <= level);
        var legacy = current == null ? rates.FirstOrDefault(r => r.isLegacy) : null;
        var bonus = item.bonuses?.OrderByDescending(b => b.min_lv).FirstOrDefault(b => b.min_lv <= level);
        for (int i = 0; i < totals.Length; i++)
        {
            var type = (eParamType)(i + 1);
            totals[i] += ConvertFloatToDouble(item.GetFloatValue(type));
            if (legacy != null)
            {
                totals[i] += Math.Ceiling(ConvertFloatToDouble(legacy.GetFloatValue(type)) * (level - 1));
                continue;
            }
            if (current == null) continue;

            double start = 0;
            foreach (var prior in rates)
            {
                if (prior.isLegacy || prior.max_lv == -1 || prior.max_lv >= current.min_lv) continue;
                start += ConvertFloatToDouble(prior.GetFloatValue(type) * (prior.max_lv - prior.min_lv + 1));
            }

            float growth = current.GetFloatValue(type) * (level - current.min_lv + 1);
            growth = (bonus?.GetFloatValue(type) ?? 0f) + growth;
            totals[i] += Math.Ceiling(start + ConvertFloatToDouble(growth));
        }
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
