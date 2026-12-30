using System.Collections.Generic;

namespace PCRCaculator.SQL
{
    // JP 10071920. Older character databases and CN 12.6.1 have the accessories,
    // but no ex_equip_5_exceed_limit_* tables. Only these 50 IDs overlap.
    internal static class ExEquipmentRankSnapshot
    {
        private static readonly int[] MainRates = { 354, 441, 528, 615, 702 };
        private static readonly int[] UbPercent = { 3, 4, 5, 7, 9 };
        private static readonly int[] SkillPercent = { 6, 8, 10, 14, 18 };

        internal static bool Apply(ex_equipment_data equip)
        {
            int id = equip.ex_equipment_id;
            int index = id % 1000 - 511;
            if (index < 0 || index >= 10) return false;
            var (type, firstStatus) = (id / 1000) switch
            {
                4301 => (2, 203101),
                4302 => (1, 203201),
                4303 => (2, 203301),
                4304 => (4, 203401),
                4305 => (4, 203501),
                _ => (0, 0)
            };
            if (type == 0) return false;

            // The last ten items all reference a single status group.
            int statusGroup = firstStatus == 203501 ? firstStatus : firstStatus + index;
            equip.exceedStatus = new();
            equip.exceedSkills = new();
            for (int i = 0; i < MainRates.Length; i++)
            {
                int rank = i + 1;
                equip.exceedStatus.Add(rank, new ex_equip_5_exceed_limit_status
                {
                    status_group_id = statusGroup, rank = rank, type_1 = type, value_1 = MainRates[i]
                });
                equip.exceedSkills.Add(rank, (type == 4 ? 5000101 : 5000011) + index * 5 + i);
            }
            return true;
        }

        // Pairs of skill IDs share the same four actions. The first five groups
        // affect UB, the next five affect skills. Retain both conditions and dependencies.
        internal static void AddSkills(Dictionary<int, SkillData> skills, Dictionary<int, SkillAction> actions)
        {
            for (int index = 0; index < 10; ++index)
            for (int i = 0; i < MainRates.Length; ++i)
            {
                int talent = index % 5 + 1;
                int skillId = 5000011 + index * 5 + i;
                int first = skillId * 100 + 1;
                bool ub = index < 5;
                int rate = ub ? UbPercent[i] : SkillPercent[i];
                string name = $"五星 EX · {(ub ? "UB" : "技能")}伤害 +{rate}%";
                void AddSkill(int id, int icon)
                {
                    var ids = new int[20];
                    var depends = new int[20];
                    for (int k = 0; k < 4; ++k) ids[k] = first + k;
                    depends[2] = first + 1;
                    depends[3] = first + 2;
                    skills.TryAdd(id, new SkillData(id, name, 0, 0, 0, 0, ids, depends, "", icon));
                }

                AddSkill(skillId, 3001);
                AddSkill(skillId + 90, 3003);
                actions.TryAdd(first, new SkillAction(first, 1, 901, new int[3], new double[7],
                    0, 0, 0, 0, 0, 0, "", ""));
                actions.TryAdd(first + 1, new SkillAction(first + 1, 1, 23, new[] { 4000 + talent, first + 2, 0 },
                    new double[] { 1, 2, 0, 0, 0, 0, 0 }, 2, 3, 2160, 7, 0, 1, "", ""));
                actions.TryAdd(first + 2, new SkillAction(first + 2, 1, 23, new[] { 705, first + 3, 0 },
                    new double[] { 1, 2, 0, 0, 0, 0, 0 }, 2, 3, 2160, 14000 + talent, 0, 99, "", ""));
                actions.TryAdd(first + 3, new SkillAction(first + 3, 1, 135, new[] { ub ? 10 : 20, 1, 0 },
                    new double[] { rate, 0, 90, 0, 0, 0, 0 }, 2, 2, 0, 7, 0, 1, "", ""));
            }
        }
    }
}
