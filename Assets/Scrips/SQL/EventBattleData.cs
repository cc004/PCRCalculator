using System;
using System.Collections.Generic;
using System.Linq;
using Elements.Battle;
using Elements;

namespace PCRCaculator.SQL
{
    public class trial_battle_data
    {
        public int quest_id { get; set; }
        public int wave_group_id { get; set; }
        public int limit_time { get; set; }
        public int enemy_id_1 { get; set; }
    }

    public class sekai_boss_mode
    {
        public int sekai_enemy_id { get; set; }
        public int limit_time { get; set; }
    }

    public class hunt_enemy_parameter : labyrinth_enemy_parameter { }
    public class hunt_wave_group_data : labyrinth_wave_group_data { }

    public class hunt_quest_data
    {
        public int schedule_id { get; set; }
        public int quest_id { get; set; }
        public int wave_group_id { get; set; }
        public int limit_time { get; set; }
    }

    public class invasion_enemy_parameter : labyrinth_enemy_parameter { }
    public class invasion_wave_group_data : labyrinth_wave_group_data { }
    public class invasion_difficulty_enemy : labyrinth_difficulty_enemy_data { }
    public class invasion_relic : labyrinth_relic { }
    public class invasion_relic_effect_group : labyrinth_relic_effect_group { }
    public class invasion_relic_effect : labyrinth_relic_effect { }
    public class invasion_relic_mark_effect : labyrinth_relic_mark_effect { }

    public class invasion_relic_schedule
    {
        public int schedule_id { get; set; }
        public int relic_id { get; set; }
    }

    public sealed class InvasionRelicData
    {
        public Dictionary<int, invasion_relic> Relics = new();
        public Dictionary<int, HashSet<int>> ScheduleRelics = new();

        // Match jp's five-slot input limit without restricting raw effect aggregation.
        public const int LoadoutSlots = 5;

        public int[] SelectRelics(int scheduleId, IEnumerable<int> saved)
        {
            if (saved == null || !ScheduleRelics.TryGetValue(scheduleId, out var allowed))
                return Array.Empty<int>();
            return saved.Where(id => allowed.Contains(id) && Relics.ContainsKey(id))
                .Distinct().Take(LoadoutSlots).ToArray();
        }

        public List<labyrinth_relic> SelectRelicsForSchedule(int scheduleId) =>
            ScheduleRelics.TryGetValue(scheduleId, out var available)
                ? available.Where(Relics.ContainsKey).Select(id => (labyrinth_relic)Relics[id]).ToList()
                : new List<labyrinth_relic>();

        public string LoadoutError(int scheduleId, IEnumerable<int> relicIds)
        {
            var ids = new HashSet<int>(relicIds);
            if (ids.Count > LoadoutSlots)
                return $"讨魔战线最多可装备 {LoadoutSlots} 件不同的遗物。";
            foreach (int id in ids)
            {
                if (!Relics.ContainsKey(id)) return $"找不到讨魔战线遗物 {id}。";
                if (!ScheduleRelics.TryGetValue(scheduleId, out var available) || !available.Contains(id))
                    return $"讨魔战线第 {scheduleId} 期没有可用的遗物 {id}。";
            }
            return null;
        }
        public Dictionary<int, invasion_relic_effect_group> Groups = new();
        public Dictionary<int, invasion_relic_effect> Effects = new();
        public Dictionary<int, List<invasion_relic_mark_effect>> Marks = new();
        public Dictionary<int, List<relic_skill_exec_time>> Timings = new();
    }

    public class invasion_quest_data
    {
        public int schedule_id { get; set; }
        public int quest_id { get; set; }
        public int wave_group_id { get; set; }
        public int limit_time { get; set; }
    }

    public class invasion_boss_difficulty
    {
        public int quest_id { get; set; }
        public int position_id { get; set; }
        public int difficulty { get; set; }
    }

    public class sre_enemy_parameter : labyrinth_enemy_parameter { }
    public class sre_wave_group_data : labyrinth_wave_group_data { }
    public class sre_quest_difficulty_data
    {
        public int sre_boss_id { get; set; }
        public int difficulty { get; set; }
        public int wave_group_id { get; set; }
    }

    public class sre_boss_data
    {
        public int sre_boss_id { get; set; }
        public int limit_time { get; set; }
    }

    public class miroku_boss_data : sre_boss_data { }
    public class miroku_special_battle : hatsune_special_battle
    {
        public int sre_boss_id { get; set; }
        public int mode { get; set; }
        public double action_start_second { get; set; }
        public int trigger_hp { get; set; }
    }

    public class sre_effective_unit
    {
        public int sre_boss_id { get; set; }
        public int unit_id { get; set; }
        public int effect_id { get; set; }
        public int support_effect_id { get; set; }
    }

    public class sre_effect
    {
        public int effect_id { get; set; }
        public int bonus_1 { get; set; }
        public int bonus_2 { get; set; }
        public int bonus_3 { get; set; }
        public int bonus_4 { get; set; }
        public int bonus_5 { get; set; }

        public void ApplySkillBonuses(Elements.UnitData unit)
        {
            static void Add(SkillLevelInfo skill, int value) =>
                skill.SetSkillLevel(unchecked(skill.SkillLevel + value));

            Add(unit.UnionBurst[0], bonus_2);
            if (unit.MainSkill.Count > 0) Add(unit.MainSkill[0], bonus_3);
            if (unit.MainSkill.Count > 1) Add(unit.MainSkill[1], bonus_4);
            if (unit.ExSkill.Count > 0) Add(unit.ExSkill[0], bonus_5);
        }
    }

    public class sre_battle_bonus
    {
        public int sre_battle_effect_id { get; set; }
        public string title { get; set; }
    }

    public class sre_battle_bonus_effect
    {
        public int sre_battle_effect_id { get; set; }
        public int enemy_id { get; set; }
        public int skill_id { get; set; }
    }

    [Serializable]
    public sealed class StoryRaidEventBurstDownParameter
    {
        public int BattleBonusId;
        public int RemainTime = -1;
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
        public invasion_difficulty_enemy InvasionDifficulty;
        public int QuestId;
        public int HuntScheduleId;
        public int InvasionScheduleId;
        public int ScheduleId => SystemId == eSystemId.HUNT ? HuntScheduleId : InvasionScheduleId;
        public int TrialQuestId;
        public miroku_special_battle Miroku;
        public Dictionary<int, sre_effective_unit> EffectiveUnits;
        public int StoryDifficulty;
        public int[] ExtraTargets = Array.Empty<int>();
        public int[] BurstEnemyIds;
        public Dictionary<int, sre_battle_bonus_effect> BurstEffects;

        public List<BattleManager.BonusEnemyData> GetBurstEnemyData(
            IEnumerable<StoryRaidEventBurstDownParameter> burstDown, IEnumerable<int> burstEnd)
        {
            var result = new List<BattleManager.BonusEnemyData>();
            void Add(int id)
            {
                if (!BurstEffects.TryGetValue(id, out var effect))
                    throw new ArgumentException($"波组 {WaveGroupId} 没有剧情团战效果 {id}。");
                var enemy = result.Find(item => item.Id == effect.enemy_id);
                if (enemy == null)
                {
                    enemy = new BattleManager.BonusEnemyData { Id = effect.enemy_id, SkillIdAndBonusIdList = new() };
                    result.Add(enemy);
                }
                var pair = (effect.skill_id, effect.sre_battle_effect_id);
                if (!enemy.SkillIdAndBonusIdList.Contains(pair)) enemy.SkillIdAndBonusIdList.Add(pair);
            }

            foreach (var entry in burstDown)
                if (entry.RemainTime > -2) Add(entry.BattleBonusId);
            foreach (var id in burstEnd) Add(id);
            return result;
        }

        public long GetTalentBonusPermyriad(int talentId, int count)
        {
            var bonusValueList = Formation.formation_bonus_values[talentId - 1];
            return bonusValueList[Math.Min(count, 5) - 1];
        }
    }

    public sealed class EventBattleData
    {
        public Dictionary<int, EnemyData> Enemies = new();
        public Dictionary<int, string> BurstTitles = new();
        public Dictionary<int, EventBattleStage> Stages = new();
        public Dictionary<int, int> MissingUnits = new();
        public Dictionary<int, sre_effect> SreEffects = new();
        public InvasionRelicData InvasionRelics = new();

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
                if (!quests.TryGetValue(wave.wave_group_id, out var quest)) continue;
                var stage = CreateStage(eBattleCategory.HUNT_QUEST, eSystemId.HUNT, quest.wave_group_id, quest.limit_time);
                stage.QuestId = quest.quest_id;
                stage.HuntScheduleId = quest.schedule_id;
                data.Stages.Add(wave.enemy_id_1, stage);
            }
            AddEventEnemies<hunt_enemy_parameter>(data);
            ReadInvasion(data);
            ReadStoryRaid(data);
            ReadTrialAndSekai(data);
            return data;
        }

        private void ReadTrialAndSekai(EventBattleData data)
        {
            const string trialWaves = " FROM trial_battle_data t JOIN wave_group_data w ON w.wave_group_id = t.wave_group_id";
            var trials = ReadDatas<trial_battle_data>(null, true,
                "SELECT t.quest_id, t.wave_group_id, t.limit_time, w.enemy_id_1" + trialWaves);
            foreach (var quest in trials)
            {
                var stage = CreateStage(eBattleCategory.TRIAL_BATTLE, eSystemId.TRIAL_BATTLE,
                    quest.wave_group_id, quest.limit_time);
                stage.TrialQuestId = quest.quest_id;
                data.Stages.Add(quest.enemy_id_1, stage);
            }
            if (trials.Length > 0)
                AddEventEnemies<labyrinth_enemy_parameter>(data,
                    "SELECT * FROM enemy_parameter WHERE enemy_id IN (SELECT w.enemy_id_1" + trialWaves + ")");

            // Several world raid modes can reuse the same enemy.
            foreach (var mode in GetOptionalDatas<sekai_boss_mode>())
                data.Stages.TryAdd(mode.sekai_enemy_id, CreateStage(eBattleCategory.GLOBAL_RAID,
                    eSystemId.SEKAI, mode.sekai_enemy_id, mode.limit_time));
            AddEventEnemies<labyrinth_enemy_parameter>(data,
                "SELECT sekai_enemy_id AS enemy_id, * FROM sekai_enemy_parameter");
        }

        private void ReadStoryRaid(EventBattleData data)
        {
            var bosses = GetOptionalDatasDic<sre_boss_data>(row => row.sre_boss_id);
            var quests = GetOptionalDatasDic<sre_quest_difficulty_data>(row => row.wave_group_id);
            data.SreEffects = GetOptionalDatasDic<sre_effect>(row => row.effect_id);
            var units = GetOptionalDatas<sre_effective_unit>().ToLookup(row => row.sre_boss_id);
            data.BurstTitles = GetOptionalDatas<sre_battle_bonus>().GroupBy(row => row.sre_battle_effect_id)
                .ToDictionary(g => g.Key, g => g.First().title);
            var effects = GetOptionalDatas<sre_battle_bonus_effect>().ToLookup(row => row.enemy_id);
            var main = GetOptionalDatasDic<miroku_boss_data>(row => row.sre_boss_id);
            var modes = GetOptionalDatasDic<miroku_special_battle>(row => row.wave_group_id);
            foreach (var wave in GetOptionalDatas<sre_wave_group_data>())
            {
                if (quests.TryGetValue(wave.wave_group_id, out var quest)
                    && bosses.TryGetValue(quest.sre_boss_id, out var boss))
                {
                    var stage = CreateStage(eBattleCategory.LEGION_BATTLE_SUB, eSystemId.STORY_RAID_EVENT,
                        wave.wave_group_id, boss.limit_time);
                    stage.EffectiveUnits = units[quest.sre_boss_id].ToDictionary(row => row.unit_id);
                    stage.StoryDifficulty = quest.difficulty;
                    var others = new[] { wave.enemy_id_2, wave.enemy_id_3, wave.enemy_id_4, wave.enemy_id_5 }
                        .Where(id => id != 0).Distinct().ToArray();
                    stage.ExtraTargets = others.Where(id => !effects.Contains(id)).ToArray();
                    stage.BurstEnemyIds = others.Where(effects.Contains).ToArray();
                    stage.BurstEffects = stage.BurstEnemyIds.SelectMany(id => effects[id])
                        .ToDictionary(effect => effect.sre_battle_effect_id);
                    data.Stages.Add(wave.enemy_id_1, stage);
                }
                else if (modes.TryGetValue(wave.wave_group_id, out var mode)
                    && main.TryGetValue(mode.sre_boss_id, out var miroku))
                {
                    var stage = CreateStage(eBattleCategory.MIROKU_BATTLE, eSystemId.STORY_RAID_EVENT,
                        wave.wave_group_id, miroku.limit_time);
                    stage.Miroku = mode;
                    data.Stages.Add(wave.enemy_id_1, stage);
                }
            }
            AddEventEnemies<sre_enemy_parameter>(data);
        }

        private void ReadInvasion(EventBattleData data)
        {
            data.InvasionRelics = new InvasionRelicData
            {
                Relics = GetOptionalDatasDic<invasion_relic>(row => row.relic_id),
                ScheduleRelics = GetOptionalDatas<invasion_relic_schedule>().GroupBy(row => row.schedule_id)
                    .ToDictionary(group => group.Key, group => new HashSet<int>(group.Select(row => row.relic_id))),
                Groups = GetOptionalDatasDic<invasion_relic_effect_group>(row => row.effect_group_id),
                Effects = GetOptionalDatasDic<invasion_relic_effect>(row => row.effect_id),
                Marks = GetOptionalDatas<invasion_relic_mark_effect>().GroupBy(row => row.relic_mark_id)
                    .ToDictionary(group => group.Key, group => group.ToList()),
                Timings = RelicSkillExecTimeDic
            };
            var quests = GetOptionalDatasDic<invasion_quest_data>(row => row.wave_group_id);
            var bosses = GetOptionalDatasDic<invasion_boss_difficulty>(row => row.quest_id);
            var difficulty = GetOptionalDatasDic<invasion_difficulty_enemy>(row => row.difficulty);
            foreach (var wave in GetOptionalDatas<invasion_wave_group_data>())
            {
                if (!quests.TryGetValue(wave.wave_group_id, out var quest)
                    || !bosses.TryGetValue(quest.quest_id, out var boss)) continue;
                var category = boss.position_id == 5 ? eBattleCategory.INVASION_TRIPLE : eBattleCategory.INVASION_SINGLE;
                var stage = CreateStage(category, eSystemId.INVASION, quest.wave_group_id, quest.limit_time);
                stage.QuestId = quest.quest_id;
                stage.InvasionScheduleId = quest.schedule_id;
                stage.InvasionDifficulty = difficulty[boss.difficulty];
                data.Stages.Add(wave.enemy_id_1, stage);
            }
            AddEventEnemies<invasion_enemy_parameter>(data);
        }

        private void AddEventEnemies<T>(EventBattleData data, string query = null) where T : labyrinth_enemy_parameter, new()
        {
            foreach (var pair in GetEventEnemyDataDic<T>(data.MissingUnits, query))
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
