using System;
using System.Collections.Generic;
using PCRCaculator.SQL;

namespace Elements
{
    public partial class InvasionTempData
    {
        private readonly InvasionRelicData master;
        private readonly HashSet<int> equippedRelicSet;

        public InvasionTempData(InvasionRelicData master, IEnumerable<int> relicIds)
        {
            this.master = master;
            equippedRelicSet = new HashSet<int>(relicIds);
            foreach (int id in equippedRelicSet)
                if (!master.Relics.ContainsKey(id))
                    throw new ArgumentException($"找不到 Invasion 遗物 {id}。", nameof(relicIds));
        }

        public Dictionary<eParamType, long> CalcRelicPassiveParam()
        {
            return aggregatePassiveParams(listUpPassiveEffectIds());
        }

        private HashSet<int> listUpPassiveEffectIds()
        {
            var ids = new HashSet<int>();
            foreach (int id in equippedRelicSet)
                ids.UnionWith(master.Groups[master.Relics[id].effect_group_id].EffectIds);
            return ids;
        }

        private Dictionary<eParamType, long> aggregatePassiveParams(HashSet<int> effectIds)
        {
            var result = new Dictionary<eParamType, long>(new eParamType_DictComparer());
            foreach (int id in effectIds)
            {
                var effect = master.Effects[id];
                if (effect.effect_type != 14) continue;
                var key = (eParamType)effect.effect_value_1;
                // Invasion widens the signed value before multiplying by the capped mark count.
                long value = effect.effect_value_2;
                if (effect.effect_value_3 != 0)
                {
                    int count = GetTargetValueForGiveValueAdditiveAction(effect.effect_value_3);
                    value *= Math.Min(count, effect.effect_value_4);
                }
                result.TryGetValue(key, out long current);
                result[key] = unchecked(current + value);
            }
            return result;
        }

        public int GetTargetValueForGiveValueAdditiveAction(int type)
        {
            if (type < 100) throw new InvalidOperationException($"不支持的 Invasion 遗物计数类型 {type}。");
            return CountRelicMark(type - 100);
        }

        public int CountRelicMark(int markId)
        {
            int total = 0;
            foreach (int id in equippedRelicSet)
            {
                var relic = master.Relics[id];
                if (relic.relic_mark_id == markId) total = unchecked(total + relic.relic_mark_count);
            }
            return total;
        }

        public List<IReadOnlyList<LabyrinthRelicBattleSkillSpec>> ListUpRelicSkills()
        {
            var groups = new List<IReadOnlyList<LabyrinthRelicBattleSkillSpec>>();
            void AddGroup(int id)
            {
                var specs = new List<LabyrinthRelicBattleSkillSpec>();
                LabyrinthRelicTempData.AddBattleSkillSpecs(specs, id, master.Groups, master.Effects, master.Timings);
                groups.Add(specs);
            }

            var counts = new Dictionary<int, int>();
            foreach (int id in equippedRelicSet)
            {
                var relic = master.Relics[id];
                AddGroup(relic.effect_group_id);
                counts.TryGetValue(relic.relic_mark_id, out int current);
                counts[relic.relic_mark_id] = unchecked(current + relic.relic_mark_count);
            }
            foreach (var pair in counts)
            {
                if (!master.Marks.TryGetValue(pair.Key, out var marks)) continue;
                foreach (var mark in marks)
                    if (mark.trigger_count <= pair.Value) AddGroup(mark.effect_group_id);
            }
            return groups;
        }
    }
}
