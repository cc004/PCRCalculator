using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Elements;

namespace PCRCaculator.SQL
{
    public class unit_ex_equipment_slot
    {
        public int unit_id { get; set; }
        public int slot_category_1 { get; set; }
        public int slot_category_2 { get; set; }
        public int slot_category_3 { get; set; }
    }

    public class ex_equipment_enhance_data
    {
        public int rarity { get; set; }
        public int enhance_level { get; set; }
    }

    public class ex_equipment_sub_status_group : DbBaseData
    {
        public int ex_equipment_id { get; set; }
        public int group_id { get; set; }
    }
    public class ex_equipment_sub_status : DbBaseData
    {
        public int status { get; set; }
        public int group_id { get; set; }
        public int value_1 { get; set; }
        public int value_2 { get; set; }
        public int value_3 { get; set; }
        public int value_4 { get; set; }
        public int value_5 { get; set; }

        public int[] values => new int[] { value_1, value_2, value_3, value_4, value_5 };
    }

    public class ex_equip_5_exceed_limit_group
    {
        public int ex_equipment_id { get; set; }
        public int status_group_id { get; set; }
        public int skill_group_id { get; set; }
    }

    public class ex_equip_5_exceed_limit_skill
    {
        public int group_id { get; set; }
        public int rank { get; set; }
        public int skill_id { get; set; }
    }

    public class ex_equip_5_exceed_limit_status
    {
        public int status_group_id { get; set; }
        public int rank { get; set; }
        public int type_1 { get; set; }
        public int value_1 { get; set; }
        public int type_2 { get; set; }
        public int value_2 { get; set; }
        public int type_3 { get; set; }
        public int value_3 { get; set; }
        public int type_4 { get; set; }
        public int value_4 { get; set; }

        public int GetValue(int type)
        {
            return (type_1 == type ? value_1 : 0) + (type_2 == type ? value_2 : 0)
                + (type_3 == type ? value_3 : 0) + (type_4 == type ? value_4 : 0);
        }
    }

    internal sealed class ExEquipmentLevelOutOfRangeException : ArgumentOutOfRangeException
    {
        internal ExEquipmentLevelOutOfRangeException(int equipmentId, int level, int recordCount)
            : base(nameof(level), level, $"EX equipment {equipmentId}: 0..{recordCount}") { }
    }

    public class ex_equipment_data
    {
        public Dictionary<int, ex_equip_5_exceed_limit_status> exceedStatus;
        public Dictionary<int, int> exceedSkills;
        [Newtonsoft.Json.JsonIgnore]
        public int SliderMax => exceedStatus == null ? levelMax : Math.Min(5, exceedStatus.Keys.Max());

        public int levelMax;
        /// <summary>该星级的强化记录数，国服用它作低星插值的分母。</summary>
        public int enhanceRecordCount;
        internal double GetEnhanceRatio(int level)
        {
            if (level < 0 || level > enhanceRecordCount)
                throw new ExEquipmentLevelOutOfRangeException(ex_equipment_id, level, enhanceRecordCount);
            return (double)level / enhanceRecordCount;
        }

        public ex_equipment_data SetEnhanceLevelMax(int level, int recordCount)
        {
            levelMax = level;
            enhanceRecordCount = recordCount;
            return this;
        }

        public int ex_equipment_id { get; set; }
        public string name { get; set; }
        public int category { get; set; }
        public int rarity { get; set; }
        public bool clan_battle_equip_flag { get; set; }

        public int default_hp { get; set; }
        public int default_atk { get; set; }
        public int default_magic_str { get; set; }
        public int default_def { get; set; }
        public int default_magic_def { get; set; }
        public int default_physical_critical { get; set; }
        public int default_magic_critical { get; set; }
        public int default_wave_hp_recovery { get; set; }
        public int default_wave_energy_recovery { get; set; }
        public int default_dodge { get; set; }
        public int default_physical_penetrate { get; set; }
        public int default_magic_penetrate { get; set; }
        public int default_life_steal { get; set; }
        public int default_hp_recovery_rate { get; set; }
        public int default_energy_recovery_rate { get; set; }
        public int default_energy_reduce_rate { get; set; }
        public int default_accuracy { get; set; }
        public int max_hp { get; set; }
        public int max_atk { get; set; }
        public int max_magic_str { get; set; }
        public int max_def { get; set; }
        public int max_magic_def { get; set; }
        public int max_physical_critical { get; set; }
        public int max_magic_critical { get; set; }
        public int max_wave_hp_recovery { get; set; }
        public int max_wave_energy_recovery { get; set; }
        public int max_dodge { get; set; }
        public int max_physical_penetrate { get; set; }
        public int max_magic_penetrate { get; set; }
        public int max_life_steal { get; set; }
        public int max_hp_recovery_rate { get; set; }
        public int max_energy_recovery_rate { get; set; }
        public int max_energy_reduce_rate { get; set; }
        public int max_accuracy { get; set; }
        public int passive_skill_id_1 { get; set; }
        public int passive_skill_id_2 { get; set; }
        public int passive_skill_powerup { get; set; }
        public int group_id { get; set; }
        public Dictionary<eParamType, int[]> status { get; set; }
            = new Dictionary<eParamType, int[]>();
        public BaseData GetDefaultBaseData()
        {
            return new BaseData(default_hp, default_atk, default_def, default_magic_str, default_magic_def, default_physical_critical,//0-5
            default_magic_critical, default_dodge, default_life_steal, default_wave_hp_recovery, default_wave_energy_recovery, //6-9
            default_physical_penetrate, default_magic_penetrate, default_energy_recovery_rate, default_hp_recovery_rate,//10-13
            default_energy_reduce_rate, default_accuracy);
        }
        public BaseData GetMaxBaseData()
        {
            return new BaseData(max_hp, max_atk, max_def, max_magic_str, max_magic_def, max_physical_critical,//0-5
            max_magic_critical, max_dodge, max_life_steal, max_wave_hp_recovery, max_wave_energy_recovery, //6-9
            max_physical_penetrate, max_magic_penetrate, max_energy_recovery_rate, max_hp_recovery_rate,//10-13
            max_energy_reduce_rate, max_accuracy);
        }
    }
}
