using System;
using System.Collections.Generic;
using System.Linq;
using Elements;

namespace PCRCaculator.SQL
{
    public class hunt_enemy_parameter : labyrinth_enemy_parameter { }
    public class hunt_wave_group_data : labyrinth_wave_group_data { }

    public class hunt_quest_data
    {
        public int quest_id { get; set; }
        public int wave_group_id { get; set; }
        public int limit_time { get; set; }
    }

    // One configured encounter. Keep the lookup keys from the selected region together.
    public sealed class EventBattleStage
    {
        public eBattleCategory Category;
        public eSystemId SystemId;
        public int WaveGroupId;
        public int LimitTime;
        public talentFormationData Formation;
        public extra_effect_data ExtraEffect;

        public long GetTalentBonusPermyriad(int talentId, int count)
        {
            if (count <= 0 || Formation == null) return 0;
            return Formation.formation_bonus_values[talentId - 1][Math.Min(count, 5) - 1];
        }
    }

    public sealed class EventBattleData
    {
        public Dictionary<int, EnemyData> Enemies = new();
        public Dictionary<int, EventBattleStage> Stages = new();
        public Dictionary<int, int> MissingUnits = new();

        public string MissingUnitMessage(int enemyId) => MissingUnits.TryGetValue(enemyId, out int unitId)
            ? $"活动敌人 {enemyId} 缺少单位 {unitId} 的基础数据、技能或行动循环。" : null;

        public EventBattleStage Find(int enemyId) => Stages.TryGetValue(enemyId, out var stage) ? stage : null;
    }

    public sealed partial class SQLData
    {
        internal EventBattleData ReadEventBattles()
        {
            var data = new EventBattleData();
            var quests = GetOptionalDatasDic<hunt_quest_data>(q => q.wave_group_id);
            foreach (var wave in GetOptionalDatas<hunt_wave_group_data>())
            {
                if (quests.TryGetValue(wave.wave_group_id, out var quest))
                    data.Stages.Add(wave.enemy_id_1, CreateStage(eBattleCategory.HUNT_QUEST,
                        eSystemId.HUNT, quest.wave_group_id, quest.limit_time));
            }
            AddEventEnemies<hunt_enemy_parameter>(data);
            return data;
        }

        private void AddEventEnemies<T>(EventBattleData data) where T : labyrinth_enemy_parameter, new()
        {
            foreach (var pair in GetEventEnemyDataDic<T>(data.MissingUnits))
                data.Enemies.Add(pair.Key, pair.Value);
        }

        private EventBattleStage CreateStage(eBattleCategory category, eSystemId systemId, int waveGroupId, int limitTime)
        {
            // SearchTalentFormationBonus and SearchExtraEffectList use the full key, not the row ID.
            var formation = TalentFormationDic.Values.FirstOrDefault(row => row.content_type == (int)category
                && row.target_value_1 == waveGroupId && row.target_value_2 == 0);
            if (formation == null) TalentFormationDic.TryGetValue(1, out formation);
            return new EventBattleStage
            {
                Category = category,
                SystemId = systemId,
                WaveGroupId = waveGroupId,
                LimitTime = limitTime,
                Formation = formation,
                ExtraEffect = ExtraEffectDataDic.Values.FirstOrDefault(row => row.content_type == (int)category
                    && row.target_value_1 == waveGroupId && row.target_value_2 == 0)
            };
        }
    }
}
