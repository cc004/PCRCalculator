using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using SQLite4Unity3d;
using PCRCaculator.Guild;
using Elements;
using OfficeOpenXml.FormulaParsing.Excel.Functions.Text;
using PCRCalcularor;

namespace PCRCaculator.SQL
{
    public class RecoveryAttenuation
    {
        public int limit_value { get; set; }
        public double correction_value { get; set; }
    }

    public class dodge_tp_recovery
    {
        public int system_id { get; set; }
        public double recovery_ratio { get; set; }
    }

    public class tp_recovery_at : RecoveryAttenuation { }
    public class hp_drain_at : RecoveryAttenuation { }

    public class resist_variation_data
    {
        public int resist_variation_id { get; set; }
        public int value_1 { get; set; }
        public int value_2 { get; set; }
        public int value_3 { get; set; }
        public int value_4 { get; set; }
    }

    public class DbBaseData
    {
        public double hp { get; set; }
        public double atk { get; set; }
        public double magic_str { get; set; }
        public double def { get; set; }
        public double magic_def { get; set; }
        public double physical_critical { get; set; }
        public double magic_critical { get; set; }
        public double wave_hp_recovery { get; set; }
        public double wave_energy_recovery { get; set; }
        public double dodge { get; set; }
        public double physical_penetrate { get; set; }
        public double magic_penetrate { get; set; }
        public double life_steal { get; set; }
        public double hp_recovery_rate { get; set; }
        public double energy_recovery_rate { get; set; }
        public double energy_reduce_rate { get; set; }
        public double accuracy { get; set; }
        public BaseData GetBaseData()
        {
            return new BaseData(hp, atk, def, magic_str, magic_def, physical_critical,//0-5
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery, //6-9
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,//10-13
            energy_reduce_rate, accuracy);
        }
        /// <summary>主表原值，顺序同 BaseData，不舍入到百分位。</summary>
        public double[] GetRawValues()
        {
            return new[] { hp, atk, def, magic_str, magic_def, physical_critical,//0-5
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery, //6-9
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,//10-13
            energy_reduce_rate, accuracy };
        }
    }

    public class enemy_m_parts
    {
        [PrimaryKey]
        public int enemy_id { get; set; }
        public string name { get; set; }
        public int child_enemy_parameter_1 { get; set; }
        public int child_enemy_parameter_2 { get; set; }
        public int child_enemy_parameter_3 { get; set; }
        public int child_enemy_parameter_4 { get; set; }
        public int child_enemy_parameter_5 { get; set; }
    }
    public class hatsune_special_battle
    {
        public int wave_group_id { get; set; }
        public int purpose_type { get; set; }
        public int purpose_count { get; set; }
    }

    public class wave_group_data
    {
        public int id { get; set; }
        public int wave_group_id { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }
    }
    public class clan_battle_2_map_data
    {
        public int id { get; set; }
        public int clan_battle_id { get; set; }
        public int phase { get; set; }
        public int wave_group_id_1 { get; set; }
        public int wave_group_id_2 { get; set; }
        public int wave_group_id_3 { get; set; }
        public int wave_group_id_4 { get; set; }
        public int wave_group_id_5 { get; set; }
    }
    public class enemy_parameter
    {
        [PrimaryKey]
        public int enemy_id { get; set; }
        public int unit_id { get; set; }
        public string name { get; set; }
        public int level { get; set; }
        public int rarity { get; set; }
        public int promotion_level { get; set; }
        public long hp { get; set; }
        public int atk { get; set; }
        public int magic_str { get; set; }
        public int def { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int dodge { get; set; }
        public int physical_penetrate { get; set; }
        public int magic_penetrate { get; set; }
        public int life_steal { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int union_burst_level { get; set; }
        public int main_skill_lv_1 { get; set; }
        public int main_skill_lv_2 { get; set; }
        public int main_skill_lv_3 { get; set; }
        public int main_skill_lv_4 { get; set; }
        public int main_skill_lv_5 { get; set; }
        public int main_skill_lv_6 { get; set; }
        public int main_skill_lv_7 { get; set; }
        public int main_skill_lv_8 { get; set; }
        public int main_skill_lv_9 { get; set; }
        public int main_skill_lv_10 { get; set; }
        public int ex_skill_lv_1 { get; set; }
        public int ex_skill_lv_2 { get; set; }
        public int ex_skill_lv_3 { get; set; }
        public int ex_skill_lv_4 { get; set; }
        public int ex_skill_lv_5 { get; set; }
        public int resist_status_id { get; set; }
        public int resist_variation_id { get; set; }
        public int accuracy { get; set; }
        public int unique_equipment_flag_1 { get; set; }
        public int break_durability { get; set; }
        public int virtual_hp { get; set; }

        public BaseData GetBaseData()
        {
            return new BaseData(hp, atk, def, magic_str, magic_def, physical_critical,//0-5
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery, //6-9
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,//10-13
            energy_reduce_rate, accuracy)
            {
                realhp = hp
            };
        }
    }
    public class tower_enemy_parameter
    {
        [PrimaryKey]
        public int enemy_id { get; set; }
        public int unit_id { get; set; }
        public string name { get; set; }
        public int level { get; set; }
        public int rarity { get; set; }
        public int promotion_level { get; set; }
        public long hp { get; set; }
        public int atk { get; set; }
        public int magic_str { get; set; }
        public int def { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int dodge { get; set; }
        public int physical_penetrate { get; set; }
        public int magic_penetrate { get; set; }
        public int life_steal { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int union_burst_level { get; set; }
        public int main_skill_lv_1 { get; set; }
        public int main_skill_lv_2 { get; set; }
        public int main_skill_lv_3 { get; set; }
        public int main_skill_lv_4 { get; set; }
        public int main_skill_lv_5 { get; set; }
        public int main_skill_lv_6 { get; set; }
        public int main_skill_lv_7 { get; set; }
        public int main_skill_lv_8 { get; set; }
        public int main_skill_lv_9 { get; set; }
        public int main_skill_lv_10 { get; set; }
        public int ex_skill_lv_1 { get; set; }
        public int ex_skill_lv_2 { get; set; }
        public int ex_skill_lv_3 { get; set; }
        public int ex_skill_lv_4 { get; set; }
        public int ex_skill_lv_5 { get; set; }
        public int resist_status_id { get; set; }
        public int resist_variation_id { get; set; }
        public int accuracy { get; set; }
        public int enemy_color { get; set; }

        public BaseData GetBaseData()
        {
            return new BaseData(hp, atk, def, magic_str, magic_def, physical_critical,//0-5
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery, //6-9
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,//10-13
            energy_reduce_rate, accuracy)
            {
                realhp = hp
            };
        }
    }
    public class labyrinth_enemy_parameter
    {
        [PrimaryKey]
        public int enemy_id { get; set; }
        public int unit_id { get; set; }
        public string name { get; set; }
        public int level { get; set; }
        public int rarity { get; set; }
        public int promotion_level { get; set; }
        public long hp { get; set; }
        public int atk { get; set; }
        public int magic_str { get; set; }
        public int def { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int dodge { get; set; }
        public int physical_penetrate { get; set; }
        public int magic_penetrate { get; set; }
        public int life_steal { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int union_burst_level { get; set; }
        public int main_skill_lv_1 { get; set; }
        public int main_skill_lv_2 { get; set; }
        public int main_skill_lv_3 { get; set; }
        public int main_skill_lv_4 { get; set; }
        public int main_skill_lv_5 { get; set; }
        public int main_skill_lv_6 { get; set; }
        public int main_skill_lv_7 { get; set; }
        public int main_skill_lv_8 { get; set; }
        public int main_skill_lv_9 { get; set; }
        public int main_skill_lv_10 { get; set; }
        public int ex_skill_lv_1 { get; set; }
        public int ex_skill_lv_2 { get; set; }
        public int ex_skill_lv_3 { get; set; }
        public int ex_skill_lv_4 { get; set; }
        public int ex_skill_lv_5 { get; set; }
        public int resist_status_id { get; set; }
        public int resist_variation_id { get; set; }
        public int accuracy { get; set; }
        public int unique_equipment_flag_1 { get; set; }
        public int break_durability { get; set; }
        public int virtual_hp { get; set; }

        public BaseData GetBaseData()
        {
            return new BaseData(hp, atk, def, magic_str, magic_def, physical_critical,
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery,
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,
            energy_reduce_rate, accuracy)
            {
                realhp = hp
            };
        }
    }
    public class talent_quest_enemy_parameter
    {
        [PrimaryKey]
        public int enemy_id { get; set; }
        public int unit_id { get; set; }
        public string name { get; set; }
        public int level { get; set; }
        public int rarity { get; set; }
        public int promotion_level { get; set; }
        public int hp { get; set; }
        public int atk { get; set; }
        public int magic_str { get; set; }
        public int def { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int dodge { get; set; }
        public int physical_penetrate { get; set; }
        public int magic_penetrate { get; set; }
        public int life_steal { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int union_burst_level { get; set; }
        public int main_skill_lv_1 { get; set; }
        public int main_skill_lv_2 { get; set; }
        public int main_skill_lv_3 { get; set; }
        public int main_skill_lv_4 { get; set; }
        public int main_skill_lv_5 { get; set; }
        public int main_skill_lv_6 { get; set; }
        public int main_skill_lv_7 { get; set; }
        public int main_skill_lv_8 { get; set; }
        public int main_skill_lv_9 { get; set; }
        public int main_skill_lv_10 { get; set; }
        public int ex_skill_lv_1 { get; set; }
        public int ex_skill_lv_2 { get; set; }
        public int ex_skill_lv_3 { get; set; }
        public int ex_skill_lv_4 { get; set; }
        public int ex_skill_lv_5 { get; set; }
        public int resist_status_id { get; set; }
        public int resist_variation_id { get; set; }
        public int accuracy { get; set; }
        public int unique_equipment_flag_1 { get; set; }
        public int break_durability { get; set; }
        public int virtual_hp { get; set; }

        public BaseData GetBaseData()
        {
            return new BaseData(hp, atk, def, magic_str, magic_def, physical_critical,//0-5
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery, //6-9
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,//10-13
            energy_reduce_rate, accuracy)
            {
                realhp = hp
            };
        }
    }
    public class talent_quest_wave_group_data
    {
        [PrimaryKey]
        public int id { get; set; }
        public int wave_group_id { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }
    }
    public class unit_enemy_data
    {
        [PrimaryKey]
        public int unit_id { get; set; }
        public string unit_name { get; set; }
        public int prefab_id { get; set; }
        public int motion_type { get; set; }
        public int se_type { get; set; }
        public int move_speed { get; set; }
        public int search_area_width { get; set; }
        public int atk_type { get; set; }
        public double normal_atk_cast_time { get; set; }
        public int cutin { get; set; }
        public int cutin_star6 { get; set; }
        public int visual_change_flag { get; set; }
        public string comment { get; set; }
    }
    public class unit_attack_pattern
    {
        [PrimaryKey]
        public int pattern_id { get; set; }
        public int unit_id { get; set; }
        public int loop_start { get; set; }
        public int loop_end { get; set; }
        public int atk_pattern_1 { get; set; }
        public int atk_pattern_2 { get; set; }
        public int atk_pattern_3 { get; set; }
        public int atk_pattern_4 { get; set; }
        public int atk_pattern_5 { get; set; }
        public int atk_pattern_6 { get; set; }
        public int atk_pattern_7 { get; set; }
        public int atk_pattern_8 { get; set; }
        public int atk_pattern_9 { get; set; }
        public int atk_pattern_10 { get; set; }
        public int atk_pattern_11 { get; set; }
        public int atk_pattern_12 { get; set; }
        public int atk_pattern_13 { get; set; }
        public int atk_pattern_14 { get; set; }
        public int atk_pattern_15 { get; set; }
        public int atk_pattern_16 { get; set; }
        public int atk_pattern_17 { get; set; }
        public int atk_pattern_18 { get; set; }
        public int atk_pattern_19 { get; set; }
        public int atk_pattern_20 { get; set; }


        public List<int> GetAllPatterns()
        {
            List<int> ids = new List<int>();
            PropertyInfo[] pArray = typeof(unit_attack_pattern).GetProperties();
            foreach (var p in pArray)
            {
                if (p.PropertyType == typeof(int) && p.Name.Contains("atk_pattern_"))
                {
                    int value = (int)(p.GetValue(this) ?? 0);
                    ids.Add(value);
                }
            }

            return ids;
        }

    }
    public class unlock_skill_data
    {
        [PrimaryKey]
        public int unlock_skill { get; set; }
        public int promotion_level { get; set; }
    }
    public class unit_conversion
    {
        [PrimaryKey]
        public int unit_id { get; set; }
        public int original_unit_id { get; set; }
    }
    public class unit_skill_data
    {
        [PrimaryKey]
        public int unit_id { get; set; }
        public int union_burst { get; set; }
        public int main_skill_1 { get; set; }
        public int main_skill_2 { get; set; }
        public int main_skill_3 { get; set; }
        public int main_skill_4 { get; set; }
        public int main_skill_5 { get; set; }
        public int main_skill_6 { get; set; }
        public int main_skill_7 { get; set; }
        public int main_skill_8 { get; set; }
        public int main_skill_9 { get; set; }
        public int main_skill_10 { get; set; }
        public int ex_skill_1 { get; set; }
        public int ex_skill_2 { get; set; }
        public int ex_skill_3 { get; set; }
        public int ex_skill_4 { get; set; }
        public int ex_skill_5 { get; set; }
        public int ex_skill_evolution_1 { get; set; }
        public int ex_skill_evolution_2 { get; set; }
        public int ex_skill_evolution_3 { get; set; }
        public int ex_skill_evolution_4 { get; set; }
        public int ex_skill_evolution_5 { get; set; }
        public int sp_union_burst { get; set; }
        public int sp_skill_1 { get; set; }
        public int sp_skill_2 { get; set; }
        public int sp_skill_3 { get; set; }
        public int sp_skill_4 { get; set; }
        public int sp_skill_5 { get; set; }
        public int union_burst_evolution { get; set; }
        public int main_skill_evolution_1 { get; set; }
        public int main_skill_revolution_1 { get; set; }
        public int main_skill_evolution_2 { get; set; }
        public int main_skill_revolution_2 { get; set; }
        public int sp_skill_evolution_1 { get; set; }
        public int sp_skill_revolution_1 { get; set; }
        public int sp_skill_evolution_2 { get; set; }
        public int sp_skill_revolution_2 { get; set; }

        public List<int> GetAllSkillIDs()
        {
            List<int> ids = new List<int>();
            PropertyInfo[] pArray = typeof(unit_skill_data).GetProperties();
            foreach (var p in pArray)
            {
                if (p.PropertyType == typeof(int) && p.Name != "unit_id")
                {
                    int value = (int)(p.GetValue(this) ?? 0);
                    if (value > 0)
                        ids.Add(value);
                }
            }

            return ids;
        }
        public List<int> GetMainSkillIDs()
        {
            return new List<int>
            {
                main_skill_1,
                main_skill_2,
                main_skill_3,
                main_skill_4,
                main_skill_5,
                main_skill_6,
                main_skill_7,
                main_skill_8,
                main_skill_9,
                main_skill_10
            };
        }
    }
    public class skill_data
    {
        [PrimaryKey]
        public int skill_id { get; set; }
        public string name { get; set; }
        public int skill_type { get; set; }
        public int skill_area_width { get; set; }
        public double skill_cast_time { get; set; }
        public double boss_ub_cool_time { get; set; }
        public int action_1 { get; set; }
        public int action_2 { get; set; }
        public int action_3 { get; set; }
        public int action_4 { get; set; }
        public int action_5 { get; set; }
        public int action_6 { get; set; }
        public int action_7 { get; set; }
        public int action_8 { get; set; }
        public int action_9 { get; set; }
        public int action_10 { get; set; }
        public int action_11 { get; set; }
        public int action_12 { get; set; }
        public int action_13 { get; set; }
        public int action_14 { get; set; }
        public int action_15 { get; set; }
        public int action_16 { get; set; }
        public int action_17 { get; set; }
        public int action_18 { get; set; }
        public int action_19 { get; set; }
        public int action_20 { get; set; }
        public int depend_action_1 { get; set; }
        public int depend_action_2 { get; set; }
        public int depend_action_3 { get; set; }
        public int depend_action_4 { get; set; }
        public int depend_action_5 { get; set; }
        public int depend_action_6 { get; set; }
        public int depend_action_7 { get; set; }
        public int depend_action_8 { get; set; }
        public int depend_action_9 { get; set; }
        public int depend_action_10 { get; set; }
        public int depend_action_11 { get; set; }
        public int depend_action_12 { get; set; }
        public int depend_action_13 { get; set; }
        public int depend_action_14 { get; set; }
        public int depend_action_15 { get; set; }
        public int depend_action_16 { get; set; }
        public int depend_action_17 { get; set; }
        public int depend_action_18 { get; set; }
        public int depend_action_19 { get; set; }
        public int depend_action_20 { get; set; }
        public string description { get; set; }
        public int icon_type { get; set; }
        public List<int> GetAllActionIDs()
        {
            List<int> ids = new List<int>
            {
                action_1,action_2,action_3,action_4,
                action_5,action_6,action_7,action_8,
                action_9,action_10,action_11,action_12,
                action_13,action_14,action_15,action_16,
                action_17,action_18,action_19,action_20
            };

            return ids;
        }
        public List<int> GetAllDependActionIDs()
        {
            List<int> ids = new List<int>
            {
                depend_action_1,depend_action_2,depend_action_3,depend_action_4,
                depend_action_5,depend_action_6,depend_action_7,depend_action_8,
                depend_action_9,depend_action_10,depend_action_11,depend_action_12,
                depend_action_13,depend_action_14,depend_action_15,depend_action_16,
                depend_action_17,depend_action_18,depend_action_19,depend_action_20
            };

            return ids;
        }
    }
    public class labyrinth_skill_action_replace : skill_action { }

    public class skill_action
    {
        [PrimaryKey]
        public int action_id { get; set; }
        public int class_id { get; set; }
        public int action_type { get; set; }
        public int action_detail_1 { get; set; }
        public int action_detail_2 { get; set; }
        public int action_detail_3 { get; set; }
        public double action_value_1 { get; set; }
        public double action_value_2 { get; set; }
        public double action_value_3 { get; set; }
        public double action_value_4 { get; set; }
        public double action_value_5 { get; set; }
        public double action_value_6 { get; set; }
        public double action_value_7 { get; set; }
        public int target_assignment { get; set; }
        public int target_area { get; set; }
        public int target_range { get; set; }
        public int target_type { get; set; }
        public int target_number { get; set; }
        public int target_count { get; set; }
        public string description { get; set; }
        public string level_up_disp { get; set; }

        public int[] GetDE() => new int[3] { action_detail_1, action_detail_2, action_detail_3 };
        public double[] GetValues()
        {
            return new double[7]
            {
                action_value_1,
                action_value_2,
                action_value_3,
                action_value_4,
                action_value_5,
                action_value_6,
                action_value_7
            };
        }
    }
    public class equipment_enhance_data
    {
        public int promotion_level { get; set; }
        public int equipment_enhance_level { get; set; }
    }

    public class experience_team
    {
        [PrimaryKey]
        public int team_level { get; set; }
    }

    public class equipment_data : DbBaseData
    {
        [PrimaryKey]
        public int equipment_id { get; set; }
        public string equipment_name { get; set; }
        public string description { get; set; }
        public int promotion_level { get; set; }
        public bool craft_flg { get; set; }
        public int equipment_enhance_point { get; set; }
        public int sale_price { get; set; }
        public int require_level { get; set; }
        public int enable_donation { get; set; }
        public int display_item { get; set; }
        public int item_type { get; set; }
    }
    public class equipment_enhance_rate : DbBaseData
    {
        [PrimaryKey]
        public int equipment_id { get; set; }
        public string equipment_name { get; set; }
        public string description { get; set; }
        public int promotion_level { get; set; }
    }

    public class promotion_bonus : DbBaseData
    {
        public int unit_id { get; set; }
        public int promotion_level { get; set; }
    }
    public class unlock_rarity_6
    {
        public int unit_id { get; set; }
        public byte slot_id { get; set; }
        public byte unlock_level { get; set; }
        public int hp { get; set; }
        public int atk { get; set; }
        public int def { get; set; }
        public int magic_str { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int dodge { get; set; }
        public int life_steal { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int physical_penetrate { get; set; }
        public int magic_penetrate { get; set; }
        public int energy_recovery_rate { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int accuracy { get; set; }

        public int GetParam(eParamType type) => type switch
        {
            eParamType.HP => hp,
            eParamType.ATK => atk,
            eParamType.DEF => def,
            eParamType.MAGIC_ATK => magic_str,
            eParamType.MAGIC_DEF => magic_def,
            eParamType.PHYSICAL_CRITICAL => physical_critical,
            eParamType.MAGIC_CRITICAL => magic_critical,
            eParamType.DODGE => dodge,
            eParamType.LIFE_STEAL => life_steal,
            eParamType.WAVE_HP_RECOVERY => wave_hp_recovery,
            eParamType.WAVE_ENERGY_RECOVERY => wave_energy_recovery,
            eParamType.PHYSICAL_PENETRATE => physical_penetrate,
            eParamType.MAGIC_PENETRATE => magic_penetrate,
            eParamType.ENERGY_RECOVERY_RATE => energy_recovery_rate,
            eParamType.HP_RECOVERY_RATE => hp_recovery_rate,
            eParamType.ENERGY_REDUCE_RATE => energy_reduce_rate,
            eParamType.ACCURACY => accuracy,
            _ => 0
        };
    }

    public class unit_rarity : DbBaseData
    {
        [PrimaryKey]
        public int unit_id { get; set; }
        [PrimaryKey]
        public int rarity { get; set; }
        public double hp_growth { get; set; }
        public double atk_growth { get; set; }
        public double magic_str_growth { get; set; }
        public double def_growth { get; set; }
        public double magic_def_growth { get; set; }
        public double physical_critical_growth { get; set; }
        public double magic_critical_growth { get; set; }
        public double wave_hp_recovery_growth { get; set; }
        public double wave_energy_recovery_growth { get; set; }
        public double dodge_growth { get; set; }
        public double physical_penetrate_growth { get; set; }
        public double magic_penetrate_growth { get; set; }
        public double life_steal_growth { get; set; }
        public double hp_recovery_rate_growth { get; set; }
        public double energy_recovery_rate_growth { get; set; }
        public double energy_reduce_rate_growth { get; set; }
        public double accuracy_growth { get; set; }
        public int unit_material_id { get; set; }
        public int consume_num { get; set; }
        public int consume_gold { get; set; }
        public double[] GetBaseDataGrowth()
        {
            return new[] { hp_growth, atk_growth, def_growth, magic_str_growth, magic_def_growth, physical_critical_growth,//0-5
            magic_critical_growth, dodge_growth, life_steal_growth, wave_hp_recovery_growth, wave_energy_recovery_growth, //6-9
            physical_penetrate_growth, magic_penetrate_growth, energy_recovery_rate_growth, hp_recovery_rate_growth,//10-13
            energy_reduce_rate_growth, accuracy_growth };
        }
    }
    public class unit_promotion
    {
        [PrimaryKey]
        public int unit_id { get; set; }
        [PrimaryKey]
        public int promotion_level { get; set; }
        public int equip_slot_1 { get; set; }
        public int equip_slot_2 { get; set; }
        public int equip_slot_3 { get; set; }
        public int equip_slot_4 { get; set; }
        public int equip_slot_5 { get; set; }
        public int equip_slot_6 { get; set; }

        public int[] GetEquips()
        {
            return new int[6]
            {
                equip_slot_1 , equip_slot_2 , equip_slot_3,
                equip_slot_4,equip_slot_5,equip_slot_6
            };
        }

    }
    public class unit_promotion_status : DbBaseData
    {
        [PrimaryKey]
        public int unit_id { get; set; }
        [PrimaryKey]
        public int promotion_level { get; set; }
    }
    public class unit_data
    {
        [PrimaryKey]
        public int unit_id { get; set; }
        public string unit_name { get; set; }
        public string kana { get; set; }
        public int prefab_id { get; set; }
        public int prefab_id_battle { get; set; }
        public int is_limited { get; set; }
        public int rarity { get; set; }
        public int motion_type { get; set; }
        public int se_type { get; set; }
        public int move_speed { get; set; }
        public int search_area_width { get; set; }
        public int atk_type { get; set; }
        public double normal_atk_cast_time { get; set; }
        public int cutin_1 { get; set; }
        public int cutin_2 { get; set; }
        public int cutin1_star6 { get; set; }
        public int cutin2_star6 { get; set; }
        public int guild_id { get; set; }
        public int exskill_display { get; set; }
        public string comment { get; set; }
        public int only_disp_owned { get; set; }
        public string start_time { get; set; }
        public string end_time { get; set; }
        public int original_unit_id { get; set; }



    }
    public class story_detail
    {
        public int story_id { get; set; }
        public int love_level { get; set; }
    }
    public class chara_story_status
    {
        [PrimaryKey]
        public int story_id { get; set; }
        public string unlock_story_name { get; set; }
        public int status_type_1 { get; set; }
        public int status_rate_1 { get; set; }
        public int status_type_2 { get; set; }
        public int status_rate_2 { get; set; }
        public int status_type_3 { get; set; }
        public int status_rate_3 { get; set; }
        public int status_type_4 { get; set; }
        public int status_rate_4 { get; set; }
        public int status_type_5 { get; set; }
        public int status_rate_5 { get; set; }
        public int chara_id_1 { get; set; }
        public int chara_id_2 { get; set; }
        public int chara_id_3 { get; set; }
        public int chara_id_4 { get; set; }
        public int chara_id_5 { get; set; }
        public int chara_id_6 { get; set; }
        public int chara_id_7 { get; set; }
        public int chara_id_8 { get; set; }
        public int chara_id_9 { get; set; }
        public int chara_id_10 { get; set; }
        public int chara_id_11 { get; set; }
        public int chara_id_12 { get; set; }
        public int chara_id_13 { get; set; }
        public int chara_id_14 { get; set; }

        public (int, int)[] GetStatesValueList()
        {
            return new (int, int)[]
            {
                ( status_type_1 , status_rate_1 ),
                ( status_type_2 , status_rate_2 ),
                ( status_type_3 , status_rate_3 ),
                ( status_type_4 , status_rate_4 ),
                ( status_type_5 , status_rate_5 )
            };
        }
        public List<int> GetCharIdList()
        {
            return new int[]
            {
                chara_id_1, chara_id_2, chara_id_3, chara_id_4, chara_id_5, chara_id_6, chara_id_7, chara_id_8,
                chara_id_9,chara_id_10, chara_id_11, chara_id_12, chara_id_13, chara_id_14
            }.Where(x => x != 0).Select(x => 100 * x + 1).ToList();
            /*
        List<int> ids = new List<int>();
        PropertyInfo[] pArray = typeof(chara_story_status).GetProperties();
        foreach (var p in pArray)
        {
            if (p.PropertyType == typeof(int) && p.Name.Contains("chara_id_"))
            {
                int value = (int)(p.GetValue(this) ?? 0);
                if (value > 0)
                {
                    int unitid = value * 100 + 1;
                    ids.Add(unitid);

                }
            }
        }

        return ids;*/
        }
    }
    public class unique_equipment_bonus : DbBaseData
    {
        public int equipment_id { get; set; }
        public int min_lv { get; set; }
    }
    public class ex_unique_equipment_1
    {
        [PrimaryKey]
        public int equipment_id { get; set; }
        public int hp { get; set; }
        public int atk { get; set; }
        public int def { get; set; }
        public int magic_str { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int dodge { get; set; }
        public int life_steal { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int penetration { get; set; }
        public int magic_penetration { get; set; }
        public int energy_recovery_rate { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int accuracy { get; set; }

        public int GetValue(eParamType type) => type switch
        {
            eParamType.HP => hp,
            eParamType.ATK => atk,
            eParamType.DEF => def,
            eParamType.MAGIC_ATK => magic_str,
            eParamType.MAGIC_DEF => magic_def,
            eParamType.PHYSICAL_CRITICAL => physical_critical,
            eParamType.MAGIC_CRITICAL => magic_critical,
            eParamType.DODGE => dodge,
            eParamType.LIFE_STEAL => life_steal,
            eParamType.WAVE_HP_RECOVERY => wave_hp_recovery,
            eParamType.WAVE_ENERGY_RECOVERY => wave_energy_recovery,
            eParamType.PHYSICAL_PENETRATE => penetration,
            eParamType.MAGIC_PENETRATE => magic_penetration,
            eParamType.ENERGY_RECOVERY_RATE => energy_recovery_rate,
            eParamType.HP_RECOVERY_RATE => hp_recovery_rate,
            eParamType.ENERGY_REDUCE_RATE => energy_reduce_rate,
            eParamType.ACCURACY => accuracy,
            _ => 0
        };
    }

    public class unique_equipment_data : DbBaseData
    {
        [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.AllowNull)]
        public ex_unique_equipment_1 specialization;
        public equipment_enhance_rate normalRate;
        public unique_equipment_bonus[] bonuses;

        [PrimaryKey]
        public int equipment_id { get; set; }
        public string equipment_name { get; set; }
        public string description { get; set; }
        public int promotion_level { get; set; }
        public int craft_flg { get; set; }
        public int equipment_enhance_point { get; set; }
        public int sale_price { get; set; }
        public int require_level { get; set; }
    }
    public class unique_equipment_enhance_data
    {
        [PrimaryKey]
        public int equip_slot { get; set; }
        [PrimaryKey]
        public int enhance_level { get; set; }
    }

    public class unique_equipment_enhance_rate : unique_equip_enhance_rate
    {
        public unique_equipment_enhance_rate() { isLegacy = true; }
        public override int max_lv { get => -1; }
        public override int min_lv { get => 2; }
    }
    public class unit_unique_equip
    {
        public int unit_id { get; set; }
        public int equip_slot { get; set; }
        public int equip_id { get; set; }
    }
    public class unit_unique_equipment : unit_unique_equip
    {
    }

    public class unique_equip_enhance_rate : DbBaseData
    {
        // JSON 以基类反序列化，不能只依靠运行时类型区分两张成长表。
        public bool isBaseOnly;
        public bool isLegacy;
        public unique_equipment_data baseData;
        public virtual int min_lv { get; set; }
        public virtual int max_lv { get; set; }
        public int equipment_id { get; set; }
    }

    public class reference_chara_type_group
    {
        public int target_id { get; set; }
        public int group_id { get; set; }
        public int chara_type { get; set; }
    }

    public class chara_identity
    {
        public int unit_id { get; set; }
        public int chara_type { get; set; }
        public int chara_type_2 { get; set; }
        public int chara_type_3 { get; set; }

        private List<int> charaTypes;

        [Ignore, Newtonsoft.Json.JsonIgnore]
        public List<int> CharaTypes
        {
            get
            {
                if (charaTypes == null)
                {
                    charaTypes = new List<int>();
                    if (chara_type != 0) charaTypes.Add(chara_type);
                    if (chara_type_2 != 0) charaTypes.Add(chara_type_2);
                    if (chara_type_3 != 0) charaTypes.Add(chara_type_3);
                }
                return charaTypes;
            }
        }
    }

    public class extra_effect_unit_group : DbBaseData
    {
        public int target_id { get; set; }
        public int group_id { get; set; }
        public int unit_id { get; set; }
    }
    public class unit_talent
    {
        public int setting_id { get; set; }
        public int unit_id { get; set; }
        public int talent_id { get; set; }
    }
    public class talent_weakness
    {
        public int resist_id { get; set; }
        public int talent_1 { get; set; }
        public int talent_2 { get; set; }
        public int talent_3 { get; set; }
        public int talent_4 { get; set; }
        public int talent_5 { get; set; }
    }
    public class enemy_talent_weakness
    {
        public int enemy_id { get; set; }
        public int resist_id { get; set; }
    }
    public class talent_formation_overwrite
    {
        public int id { get; set; }
        public int content_type { get; set; }
        public int target_value_1 { get; set; }
        public int target_value_2 { get; set; }
        public int formation_bonus_id_1 { get; set; }
        public int formation_bonus_id_2 { get; set; }
        public int formation_bonus_id_3 { get; set; }
        public int formation_bonus_id_4 { get; set; }
        public int formation_bonus_id_5 { get; set; }
    }
    public class talent_formation_bonus
    {
        public int formation_bonus_id { get; set; }
        public int talent_bonus_1 { get; set; }
        public int talent_bonus_2 { get; set; }
        public int talent_bonus_3 { get; set; }
        public int talent_bonus_4 { get; set; }
        public int talent_bonus_5 { get; set; }
    }
    public class talent_skill_node : DbBaseData
    {
        public int node_id { get; set; }
        public int page_num { get; set; }
        public int pos_x { get; set; }
        public int pos_y { get; set; }
        public int pre_node_1 { get; set; }
        public int pre_node_2 { get; set; }
        public int pre_node_3 { get; set; }
        public int pre_node_4 { get; set; }
        public int pre_node_5 { get; set; }
        public int enhance_level_id_1 { get; set; }
        public int enhance_level_id_2 { get; set; }
        public int enhance_level_id_3 { get; set; }
        public int enhance_level_id_4 { get; set; }
        public int enhance_level_id_5 { get; set; }
        public int icon_id { get; set; }
        public int title_id { get; set; }
    }
    public class team_skill_title : DbBaseData
    {
        public int title_id { get; set; }
        public string title_text { get; set; }
    }
    public class talent_skill_enhance_level : DbBaseData
    {
        public int enhance_level_id { get; set; }
        public int enhance_id_1 { get; set; }
        public int enhance_id_2 { get; set; }
        public int enhance_id_3 { get; set; }
        public int enhance_id_4 { get; set; }
        public int enhance_id_5 { get; set; }
        public int reward_type { get; set; }
        public int item_id { get; set; }
        public int consume_num { get; set; }
        public int consume_gold { get; set; }
    }
    public class talent_skill_enhance_data : DbBaseData
    {
        public int enhance_id { get; set; }
        public int talent_id_1 { get; set; }
        public int talent_id_2 { get; set; }
        public int talent_id_3 { get; set; }
        public int talent_id_4 { get; set; }
        public int talent_id_5 { get; set; }
        public int parameter_type { get; set; }
        public int enhance_value { get; set; }
    }
    public class param_type : DbBaseData
    {
        public int parameter_type { get; set; }
        public string parameter_name { get; set; }
        public int ratio { get; set; }
        public int is_percentage { get; set; }
    }
    public class team_skill_node : DbBaseData
    {
        public int node_id { get; set; }
        public int pos_x { get; set; }
        public int pos_y { get; set; }
        public int pre_node_id { get; set; }
        public int enhance_level_id_1 { get; set; }
        public int enhance_level_id_2 { get; set; }
        public int enhance_level_id_3 { get; set; }
        public int enhance_level_id_4 { get; set; }
        public int enhance_level_id_5 { get; set; }
        public int icon_id { get; set; }
        public int noise_id { get; set; }
        public int title_id { get; set; }
    }
    public class team_skill_enhance_level : DbBaseData
    {
        public int enhance_level_id { get; set; }
        public int enhance_id_1 { get; set; }
        public int enhance_id_2 { get; set; }
        public int enhance_id_3 { get; set; }
        public int enhance_id_4 { get; set; }
        public int enhance_id_5 { get; set; }
        public int reward_type { get; set; }
        public int item_id { get; set; }
        public int consume_num { get; set; }
        public int consume_gold { get; set; }
    }
    public class team_skill_enhance_data : DbBaseData
    {
        public int enhance_id { get; set; }
        public int talent_id_1 { get; set; }
        public int talent_id_2 { get; set; }
        public int talent_id_3 { get; set; }
        public int talent_id_4 { get; set; }
        public int talent_id_5 { get; set; }
        public int parameter_type { get; set; }
        public int enhance_value { get; set; }
    }
    public class talentFormationData
    {
        public int id { get; set; }
        public int content_type { get; set; }
        public int target_value_1 { get; set; }
        public int target_value_2 { get; set; }
        public List<int>[] formation_bonus_values { get; set; }
        public talentFormationData(talent_formation_overwrite overwrite, Dictionary<int, talent_formation_bonus> bonusDic)
        {
            if (overwrite == null)
            {
                // 提供默认值以防止空引用异常
                id = 0;
                content_type = 0;
                target_value_1 = 0;
                target_value_2 = 0;
                formation_bonus_values = new List<int>[5];
                return;
            }

            id = overwrite.id;
            content_type = overwrite.content_type;
            target_value_1 = overwrite.target_value_1;
            target_value_2 = overwrite.target_value_2;

            formation_bonus_values = new List<int>[5];
            if (bonusDic != null)
            {
                // 获取每个formation_bonus_id对应的加成值数组
                formation_bonus_values[0] = GetBonusValues(overwrite.formation_bonus_id_1, bonusDic);
                formation_bonus_values[1] = GetBonusValues(overwrite.formation_bonus_id_2, bonusDic);
                formation_bonus_values[2] = GetBonusValues(overwrite.formation_bonus_id_3, bonusDic);
                formation_bonus_values[3] = GetBonusValues(overwrite.formation_bonus_id_4, bonusDic);
                formation_bonus_values[4] = GetBonusValues(overwrite.formation_bonus_id_5, bonusDic);
            }
        }

        private static List<int> GetBonusValues(int formationBonusId, Dictionary<int, talent_formation_bonus> bonusDic)
        {
            if (!bonusDic.TryGetValue(formationBonusId, out var bonus))
                return new List<int> { 0, 0, 0, 0, 0 };

            return new List<int>
            {
                bonus.talent_bonus_1,
                bonus.talent_bonus_2,
                bonus.talent_bonus_3,
                bonus.talent_bonus_4,
                bonus.talent_bonus_5
            };
        }

        // 获取指定数量的加成值
        public long GetBonusForCount(int count)
        {
            if (formation_bonus_values == null || count < 1 || count > 5)
                return 0;

            var bonusArray = formation_bonus_values[count - 1];
            if (bonusArray == null)
                return 0;

            // 返回对应数量的加成值
            return bonusArray[count - 1];
        }

        // 获取属性指定数量的加成值
        public long GetBonusForCountAndLevel(int count, int level)
        {
            if (formation_bonus_values == null || count < 1 || count > 5 || level < 1 || level > 5)
                return 0;

            var bonusArray = formation_bonus_values[count - 1];
            if (bonusArray == null)
                return 0;

            return bonusArray[level - 1];
        }
    }
    public class extra_effect_data : DbBaseData
    {
        public int extra_effect_id { get; set; }
        public int content_type { get; set; }
        public int target_value_1 { get; set; }
        public int target_value_2 { get; set; }
        public int set_id { get; set; }
        public int exec_timing_1 { get; set; }
        public int exec_timing_2 { get; set; }
        public int exec_timing_3 { get; set; }
        public int exec_timing_4 { get; set; }
        public int exec_timing_5 { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }

        public List<int> enemy_ids
        {
            get
            {
                return new List<int> { enemy_id_1, enemy_id_2, enemy_id_3, enemy_id_4, enemy_id_5 }.Where(x => x != 0).ToList();
            }
        }

        public List<int> exec_timings
        {
            get
            {
                return new List<int> { exec_timing_1, exec_timing_2, exec_timing_3, exec_timing_4, exec_timing_5 }.Where(x => x != 0).ToList();
            }
        }

        [Ignore]
        public IEnumerable<(int enemyId, int execTiming)> EnemySlots
        {
            get
            {
                if (enemy_id_1 != 0) yield return (enemy_id_1, exec_timing_1);
                if (enemy_id_2 != 0) yield return (enemy_id_2, exec_timing_2);
                if (enemy_id_3 != 0) yield return (enemy_id_3, exec_timing_3);
                if (enemy_id_4 != 0) yield return (enemy_id_4, exec_timing_4);
                if (enemy_id_5 != 0) yield return (enemy_id_5, exec_timing_5);
            }
        }
    }
    public class talent_quest_battle_effect : DbBaseData
    {
        public int id { get; set; }
        public int quest_id { get; set; }
        public string icon_name { get; set; }
        public string effect_name { get; set; }
        public string description { get; set; }
    }

    public class ailment_data
    {
        public int ailment_id { get; set; }
        public string ailment_name { get; set; }
        public int ailment_detail_1 { get; set; }
        public int ailment_action { get; set; }
    }

    public class resist_data : DbBaseData
    {
        public int resist_status_id { get; set; }
        public int ailment_1 { get; set; }
        public int ailment_2 { get; set; }
        public int ailment_3 { get; set; }
        public int ailment_4 { get; set; }
        public int ailment_5 { get; set; }
        public int ailment_6 { get; set; }
        public int ailment_7 { get; set; }
        public int ailment_8 { get; set; }
        public int ailment_9 { get; set; }
        public int ailment_10 { get; set; }
        public int ailment_11 { get; set; }
        public int ailment_12 { get; set; }
        public int ailment_13 { get; set; }
        public int ailment_14 { get; set; }
        public int ailment_15 { get; set; }
        public int ailment_16 { get; set; }
        public int ailment_17 { get; set; }
        public int ailment_18 { get; set; }
        public int ailment_19 { get; set; }
        public int ailment_20 { get; set; }
        public int ailment_21 { get; set; }
        public int ailment_22 { get; set; }
        public int ailment_23 { get; set; }
        public int ailment_24 { get; set; }
        public int ailment_25 { get; set; }
        public int ailment_26 { get; set; }
        public int ailment_27 { get; set; }
        public int ailment_28 { get; set; }
        public int ailment_29 { get; set; }
        public int ailment_30 { get; set; }
        public int ailment_31 { get; set; }
        public int ailment_32 { get; set; }
        public int ailment_33 { get; set; }
        public int ailment_34 { get; set; }
        public int ailment_35 { get; set; }
        public int ailment_36 { get; set; }
        public int ailment_37 { get; set; }
        public int ailment_38 { get; set; }
        public int ailment_39 { get; set; }
        public int ailment_40 { get; set; }
        public int ailment_41 { get; set; }
        public int ailment_42 { get; set; }
        public int ailment_43 { get; set; }
        public int ailment_44 { get; set; }
        public int ailment_45 { get; set; }
        public int ailment_46 { get; set; }
        public int ailment_47 { get; set; }
        public int ailment_48 { get; set; }
        public int ailment_49 { get; set; }
        public int ailment_50 { get; set; }
    }

    public class unit_role_data : DbBaseData
    {
        public int unit_id { get; set; }
        public int unit_role_id { get; set; }
    }

    public class connect_rank_status
    {
        [PrimaryKey]
        public int id { get; set; }
        public int role_id { get; set; }
        public int rank_from { get; set; }
        public int rank_to { get; set; }
        public int param_type_1 { get; set; }
        public int param_type_2 { get; set; }
        public int param_type_3 { get; set; }
        public int param_type_4 { get; set; }
        public int param_type_5 { get; set; }
        public int value_1 { get; set; }
        public int value_2 { get; set; }
        public int value_3 { get; set; }
        public int value_4 { get; set; }
        public int value_5 { get; set; }

        [Ignore]
        public IEnumerable<(int paramType, int value)> Parameters
        {
            get
            {
                if (param_type_1 != 0) yield return (param_type_1, value_1);
                if (param_type_2 != 0) yield return (param_type_2, value_2);
                if (param_type_3 != 0) yield return (param_type_3, value_3);
                if (param_type_4 != 0) yield return (param_type_4, value_4);
                if (param_type_5 != 0) yield return (param_type_5, value_5);
            }
        }
    }

    public class connect_rank_chart
    {
        [PrimaryKey]
        public int rank { get; set; }
        public int bonus_level { get; set; }
    }

    public class connect_rank_bonus
    {
        public int bonus_level { get; set; }
        public int bonus_number { get; set; }
        public int bonus_type { get; set; }
        public long value_1 { get; set; }
        public long value_2 { get; set; }
        public int description_type { get; set; }
        public string description { get; set; }
    }

    public class connect_rank_boost
    {
        [PrimaryKey]
        public int system_id { get; set; }
        public int coefficient { get; set; }
    }

    public class connect_rank_limit_common
    {
        [PrimaryKey]
        public int max_rank { get; set; }
        public int required_promotion_level { get; set; }
        public int required_material_count { get; set; }
        public int required_gold { get; set; }
        public int icon_frame_id { get; set; }
        public string outline_color { get; set; }
    }

    public class connect_rank_limit_item
    {
        public int group_id { get; set; }
        public int max_rank { get; set; }
        public int required_item_id_1 { get; set; }
        public int required_item_id_2 { get; set; }
        public int required_item_id_3 { get; set; }
        public int required_item_id_4 { get; set; }
        public int required_item_id_5 { get; set; }
        public int required_item_type_1 { get; set; }
        public int required_item_type_2 { get; set; }
        public int required_item_type_3 { get; set; }
        public int required_item_type_4 { get; set; }
        public int required_item_type_5 { get; set; }
        public int required_item_count_1 { get; set; }
        public int required_item_count_2 { get; set; }
        public int required_item_count_3 { get; set; }
        public int required_item_count_4 { get; set; }
        public int required_item_count_5 { get; set; }
    }

    public class connect_rank_enhance
    {
        public int role_id { get; set; }
        public int rank { get; set; }
        public int required_item_id_1 { get; set; }
        public int required_item_id_2 { get; set; }
        public int required_item_id_3 { get; set; }
        public int required_item_count_1 { get; set; }
        public int required_item_count_2 { get; set; }
        public int required_item_count_3 { get; set; }
    }

    public class labyrinth_difficulty_effect
    {
        [PrimaryKey]
        public int id { get; set; }
        public int difficulty { get; set; }
        public string icon_name { get; set; }
        public string effect_name { get; set; }
        public string description { get; set; }
    }

    public class labyrinth_enhance_node
    {
        [PrimaryKey]
        public int node_id { get; set; }
        public int information_id { get; set; }
        public int cost { get; set; }
        public int effect_id { get; set; }
        public int pos_y { get; set; }
        public int icon_id { get; set; }
        public int pre_node_1 { get; set; }
        public int pos_x { get; set; }
        public int pre_node_3 { get; set; }
        public int is_rare { get; set; }
        public int pre_node_2 { get; set; }
    }
    public class labyrinth_enhance_information
    {
        [PrimaryKey]
        public int information_id { get; set; }
        public string title { get; set; }
        public string description { get; set; }
    }

    public class labyrinth_enhance_data
    {
        [PrimaryKey]
        public int effect_id { get; set; }
        public int effect_value_1 { get; set; }
        public int effect_type { get; set; }
        public int effect_value_2 { get; set; }
    }

    public class labyrinth_setting
    {
        [PrimaryKey]
        public int setting_id { get; set; }
    }

    public class labyrinth_quest_data
    {
        [PrimaryKey]
        public int quest_id { get; set; }
        public int wave_group_id { get; set; }
        public int limit_time { get; set; }
        public int quest_type { get; set; }
        public int reward_id { get; set; }
    }
    public class labyrinth_wave_group_data
    {
        [PrimaryKey]
        public int wave_group_id { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }
    }
    public class labyrinth_difficulty_enemy_data
    {
        [PrimaryKey]
        public int difficulty { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }
        public int exec_timing_1 { get; set; }
        public int exec_timing_2 { get; set; }
        public int exec_timing_3 { get; set; }
        public int exec_timing_4 { get; set; }
        public int exec_timing_5 { get; set; }

        [Ignore]
        public IEnumerable<(int enemyId, int execTiming)> EnemySlots
        {
            get
            {
                if (enemy_id_1 != 0) yield return (enemy_id_1, exec_timing_1);
                if (enemy_id_2 != 0) yield return (enemy_id_2, exec_timing_2);
                if (enemy_id_3 != 0) yield return (enemy_id_3, exec_timing_3);
                if (enemy_id_4 != 0) yield return (enemy_id_4, exec_timing_4);
                if (enemy_id_5 != 0) yield return (enemy_id_5, exec_timing_5);
            }
        }
    }

    public class labyrinth_relic
    {
        [PrimaryKey]
        public int relic_id { get; set; }
        public int rarity { get; set; }
        public string name { get; set; }
        public string effect_description { get; set; }
        public int effect_group_id { get; set; }
        public int relic_mark_id { get; set; }
        public int relic_mark_count { get; set; }
    }

    public class labyrinth_relic_effect_group
    {
        [PrimaryKey]
        public int effect_group_id { get; set; }
        public int effect_id_1 { get; set; }
        public int effect_id_2 { get; set; }
        public int effect_id_3 { get; set; }
        public int effect_id_4 { get; set; }
        public int effect_id_5 { get; set; }

        [Ignore]
        public IEnumerable<int> EffectIds
        {
            get
            {
                if (effect_id_1 != 0) yield return effect_id_1;
                if (effect_id_2 != 0) yield return effect_id_2;
                if (effect_id_3 != 0) yield return effect_id_3;
                if (effect_id_4 != 0) yield return effect_id_4;
                if (effect_id_5 != 0) yield return effect_id_5;
            }
        }
    }

    public class labyrinth_relic_effect
    {
        [PrimaryKey]
        public int effect_id { get; set; }
        public int effect_type { get; set; }
        public int effect_value_1 { get; set; }
        public int effect_value_2 { get; set; }
        public int effect_value_3 { get; set; }
        public int effect_value_4 { get; set; }
    }

    public class labyrinth_relic_mark_effect
    {
        public string description { get; set; }
        public int effect_group_id { get; set; }
        public int relic_mark_id { get; set; }
        public int trigger_count { get; set; }
    }

    public class spskill_lv_initialize_data
    {
        [PrimaryKey]
        public int initialize_skill_id { get; set; }
        public int base_skill_id { get; set; }
    }

    public class relic_action_exec_time
    {
        [PrimaryKey]
        public int id { get; set; }
        public int action_id { get; set; }
        public double exec_time { get; set; }
    }

    public class relic_skill_exec_time
    {
        [PrimaryKey]
        public int id { get; set; }
        public int skill_id { get; set; }
        public double exec_time { get; set; }
        // Old SQLite rows default to zero. Rebuild cached rows that omitted these columns.
        [Newtonsoft.Json.JsonRequired]
        public int repeat_count { get; set; }
        [Newtonsoft.Json.JsonRequired]
        public double repeat_interval { get; set; }
    }

    public class unit_role_mastery_id : DbBaseData
    {
        public int mastery_id { get; set; }
        public int unit_role_id { get; set; }
        public int slot_id { get; set; }
    }
    public class unit_role_mastery_slot_data : DbBaseData
    {
        public int mastery_id { get; set; }
        public int slot_level { get; set; }
        public int icon_id { get; set; }
        public string name { get; set; }
    }
    public class unit_role_mastery_enhance_data : DbBaseData
    {
        public int mastery_id { get; set; }
        public int slot_level { get; set; }
        public int enhance_level { get; set; }
        public int role_param_type_1 { get; set; }
        public int role_param_type_2 { get; set; }
        public int enhance_value_1 { get; set; }
        public int enhance_value_2 { get; set; }
    }
    public class UnitRoleMasterySlotEnhanceData
    {
        public int mastery_id { get; set; }
        public const int MaxLevel = 10;
        public const int MaxStars = 5;
        public Dictionary<int, SlotLevelInfo> slot_level_info { get; set; }

        public EnhanceLevelInfo Enhancement(int level, int stars)
        {
            if (slot_level_info.TryGetValue(level, out var slot))
                return slot.enhance_level_info.GetValueOrDefault(stars);

            // JP 10071920, 32 slots × levels 6–10. Each star adds 1% of Lv5 ★5.
            // Prefer actual rows when present. Only extend the original one-stat slots.
            if (level < 6 || level > MaxLevel || stars < 0 || stars > MaxStars ||
                !slot_level_info.TryGetValue(5, out var fifth) ||
                !fifth.enhance_level_info.TryGetValue(MaxStars, out var baseline) ||
                baseline.role_param_type_2 != 0)
                return null;

            return new EnhanceLevelInfo
            {
                role_param_type_1 = baseline.role_param_type_1,
                enhance_value_1 = baseline.enhance_value_1 * (105 + (level - 6) * 10 + stars) / 100
            };
        }
    }

    public class SlotLevelInfo
    {
        public int icon_id { get; set; }
        public string name { get; set; }
        public Dictionary<int, EnhanceLevelInfo> enhance_level_info { get; set; }
    }
    public class EnhanceLevelInfo
    {
        public int role_param_type_1 { get; set; }
        public int role_param_type_2 { get; set; }
        public int enhance_value_1 { get; set; }
        public int enhance_value_2 { get; set; }
    }
    public class abyss_schedule
    {
        public int abyss_id { get; set; }
    }
    public class abyss_quest_data
    {
        public int abyss_id { get; set; }
        public int difficulty { get; set; }
        public int wave_group_id { get; set; }
    }
    public class abyss_boss_data
    {
        public int abyss_id { get; set; }
        public int boss_id { get; set; }
        public int difficulty { get; set; }
        public int wave_group_id { get; set; }
        [Ignore] public int PositionOnTopView { get; set; }
    }
    public class abyss_boss_display_data
    {
        public int boss_id { get; set; }
        public int position { get; set; }
    }

    public sealed class AbyssPeriod
    {
        public int AbyssId;
        public List<abyss_quest_data> Quests;
        public List<abyss_boss_data> Bosses;

        public int? GetWaveGroupId(int position, int difficulty) => position == 0
            ? Quests.FirstOrDefault(q => q.difficulty == difficulty)?.wave_group_id
            : Bosses.FirstOrDefault(b => b.PositionOnTopView == position && b.difficulty == difficulty)?.wave_group_id;
    }

    public class abyss_wave_group_data : DbBaseData
    {
        public int id { get; set; }
        public int wave_group_id { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }
    }
    public class tdf_wave_group_data : DbBaseData
    {
        public int wave_group_id { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }
    }
    public class abyss_battle_effect : DbBaseData
    {
        public int id { get; set; }
        public int quest_id { get; set; }
        public string icon_name { get; set; }
        public string effect_name { get; set; }
        public string description { get; set; }
    }
    public class abyss_enemy_parameter
    {
        [PrimaryKey]
        public int enemy_id { get; set; }
        public int unit_id { get; set; }
        public string name { get; set; }
        public int level { get; set; }
        public int rarity { get; set; }
        public int promotion_level { get; set; }
        public int hp { get; set; }
        public int atk { get; set; }
        public int magic_str { get; set; }
        public int def { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int dodge { get; set; }
        public int physical_penetrate { get; set; }
        public int magic_penetrate { get; set; }
        public int life_steal { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int union_burst_level { get; set; }
        public int main_skill_lv_1 { get; set; }
        public int main_skill_lv_2 { get; set; }
        public int main_skill_lv_3 { get; set; }
        public int main_skill_lv_4 { get; set; }
        public int main_skill_lv_5 { get; set; }
        public int main_skill_lv_6 { get; set; }
        public int main_skill_lv_7 { get; set; }
        public int main_skill_lv_8 { get; set; }
        public int main_skill_lv_9 { get; set; }
        public int main_skill_lv_10 { get; set; }
        public int ex_skill_lv_1 { get; set; }
        public int ex_skill_lv_2 { get; set; }
        public int ex_skill_lv_3 { get; set; }
        public int ex_skill_lv_4 { get; set; }
        public int ex_skill_lv_5 { get; set; }
        public int resist_status_id { get; set; }
        public int resist_variation_id { get; set; }
        public int accuracy { get; set; }
        public int unique_equipment_flag_1 { get; set; }
        public int break_durability { get; set; }
        public int virtual_hp { get; set; }

        public BaseData GetBaseData()
        {
            return new BaseData(hp, atk, def, magic_str, magic_def, physical_critical,//0-5
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery, //6-9
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,//10-13
            energy_reduce_rate, accuracy)
            {
                realhp = hp
            };
        }
    }
    public class mirage_nemesis_area : DbBaseData, IOverride2<mirage_nemesis_area>
    {

        public int nemesis_id { get; set; }
        public int condition_story_id { get; set; }
        public string nemesis_area_name { get; set; }
        public void Override2With(mirage_nemesis_area other)
        {
            other.nemesis_id = nemesis_id;
            other.condition_story_id = condition_story_id;
            other.nemesis_area_name = nemesis_area_name;
        }
    }
    public class mirage_wave_group_data : DbBaseData
    {
        public int wave_group_id { get; set; }
        public int enemy_id_1 { get; set; }
        public int enemy_id_2 { get; set; }
        public int enemy_id_3 { get; set; }
        public int enemy_id_4 { get; set; }
        public int enemy_id_5 { get; set; }
    }
    public class mirage_battle_effect : DbBaseData, IOverride2<mirage_battle_effect>
    {
        public int id { get; set; }
        public int quest_id { get; set; }
        public string icon_name { get; set; }
        public string effect_name { get; set; }
        public string description { get; set; }

        public void Override2With(mirage_battle_effect other)
        {
            other.icon_name = icon_name;
            other.effect_name = effect_name;
            other.description = description;
        }
    }
    public class mirage_enemy_parameter
    {
        [PrimaryKey]
        public int enemy_id { get; set; }
        public int unit_id { get; set; }
        public string name { get; set; }
        public int level { get; set; }
        public int rarity { get; set; }
        public int promotion_level { get; set; }
        public int hp { get; set; }
        public int atk { get; set; }
        public int magic_str { get; set; }
        public int def { get; set; }
        public int magic_def { get; set; }
        public int physical_critical { get; set; }
        public int magic_critical { get; set; }
        public int wave_hp_recovery { get; set; }
        public int wave_energy_recovery { get; set; }
        public int dodge { get; set; }
        public int physical_penetrate { get; set; }
        public int magic_penetrate { get; set; }
        public int life_steal { get; set; }
        public int hp_recovery_rate { get; set; }
        public int energy_recovery_rate { get; set; }
        public int energy_reduce_rate { get; set; }
        public int union_burst_level { get; set; }
        public int main_skill_lv_1 { get; set; }
        public int main_skill_lv_2 { get; set; }
        public int main_skill_lv_3 { get; set; }
        public int main_skill_lv_4 { get; set; }
        public int main_skill_lv_5 { get; set; }
        public int main_skill_lv_6 { get; set; }
        public int main_skill_lv_7 { get; set; }
        public int main_skill_lv_8 { get; set; }
        public int main_skill_lv_9 { get; set; }
        public int main_skill_lv_10 { get; set; }
        public int ex_skill_lv_1 { get; set; }
        public int ex_skill_lv_2 { get; set; }
        public int ex_skill_lv_3 { get; set; }
        public int ex_skill_lv_4 { get; set; }
        public int ex_skill_lv_5 { get; set; }
        public int resist_status_id { get; set; }
        public int resist_variation_id { get; set; }
        public int accuracy { get; set; }
        public int unique_equipment_flag_1 { get; set; }
        public int break_durability { get; set; }
        public int virtual_hp { get; set; }

        public BaseData GetBaseData()
        {
            return new BaseData(hp, atk, def, magic_str, magic_def, physical_critical,//0-5
            magic_critical, dodge, life_steal, wave_hp_recovery, wave_energy_recovery, //6-9
            physical_penetrate, magic_penetrate, energy_recovery_rate, hp_recovery_rate,//10-13
            energy_reduce_rate, accuracy)
            {
                realhp = hp
            };
        }
    }
}

