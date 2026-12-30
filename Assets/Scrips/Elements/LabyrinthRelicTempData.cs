using System;
using System.Collections.Generic;
using System.Linq;
using PCRCaculator;
using PCRCaculator.SQL;

namespace Elements
{
    public class LabyrinthRelicTempData
    {
#if ENABLE_THREADING
        [ThreadStatic]
        private static LabyrinthRelicTempData instance;

        public static LabyrinthRelicTempData Instance => instance ??= new LabyrinthRelicTempData();
#else
        public static readonly LabyrinthRelicTempData Instance = new LabyrinthRelicTempData();
#endif

        private const int PassiveEffectType = 14;
        private const int BattleSkillEffectType = 1;

        public List<PCRCaculator.UnitData> CreateOwnedUnitList(
            int ownedUnitsCount,
            IReadOnlyDictionary<int, int> roleCounts = null,
            IReadOnlyDictionary<int, int> talentCounts = null)
        {
            if (ownedUnitsCount < 0)
                throw new ArgumentOutOfRangeException(nameof(ownedUnitsCount), "持有角色数量不能为负数。");

            ValidateOwnedUnitCounts(roleCounts, ownedUnitsCount, nameof(roleCounts));
            ValidateOwnedUnitCounts(talentCounts, ownedUnitsCount, nameof(talentCounts));
            if (roleCounts != null && roleCounts.Values.Sum(count => (long)count) > ownedUnitsCount)
                throw new ArgumentException("职能人数合计不能超过持有角色总数。", nameof(roleCounts));

            // 这是供遗物统计使用的角色记录，不根据数量推测真实角色 ID。
            // 未提供的职能、属性保持未知；真实 UnitData 仍通过数据库查询职能和属性。
            var units = Enumerable.Range(0, ownedUnitsCount)
                .Select(_ => new LabyrinthOwnedUnitData()).ToList();
            int roleIndex = 0;
            if (roleCounts != null)
            {
                foreach (var pair in roleCounts.OrderBy(pair => pair.Key))
                {
                    for (int i = 0; i < pair.Value; i++)
                        units[roleIndex++].OwnedRoleId = pair.Key;
                }
            }
            if (talentCounts != null)
            {
                // 与真实角色的 talent_id 列表一致，一名角色可以计入多个属性。
                foreach (var pair in talentCounts.OrderBy(pair => pair.Key))
                {
                    for (int i = 0; i < pair.Value; i++)
                        units[i].OwnedTalentIds.Add(pair.Key);
                }
            }
            return units.Cast<PCRCaculator.UnitData>().ToList();
        }

        private static void ValidateOwnedUnitCounts(IReadOnlyDictionary<int, int> counts, int total, string parameterName)
        {
            if (counts == null)
                return;
            foreach (var pair in counts)
            {
                if (pair.Key < 1 || pair.Key > 9)
                    throw new ArgumentException($"职能或属性 ID 必须在 1～9 之间：{pair.Key}。", parameterName);
                if (pair.Value < 0 || pair.Value > total)
                    throw new ArgumentException($"分类人数必须在 0～{total} 之间：ID={pair.Key}, count={pair.Value}。", parameterName);
            }
        }

        public Dictionary<eParamType, long> CreatePassiveParameterDictionary(
            IEnumerable<int> relicIds,
            IEnumerable<PCRCaculator.UnitData> ownUnits,
            int alphaRupee)
        {
            var result = new Dictionary<eParamType, long>(new eParamType_DictComparer());
            var manager = MainManager.Instance;
            if (manager == null || relicIds == null)
                return result;

            var relicDictionary = manager.LabyrinthRelicDic;
            var effectGroupDictionary = manager.LabyrinthRelicEffectGroupDic;
            var effectDictionary = manager.LabyrinthRelicEffectDic;
            if (relicDictionary == null || effectGroupDictionary == null || effectDictionary == null)
                return result;

            var normalizedRelicIds = relicIds.Where(id => id > 0).ToList();
            if (normalizedRelicIds.Count == 0)
                return result;

            var ownUnitList = (ownUnits ?? Enumerable.Empty<PCRCaculator.UnitData>())
                .Where(unit => unit != null)
                .ToList();
            var relicMarkCounts = CreateRelicMarkCounts(normalizedRelicIds, relicDictionary);

            foreach (var relicId in normalizedRelicIds)
            {
                if (!relicDictionary.TryGetValue(relicId, out var relic) ||
                    !effectGroupDictionary.TryGetValue(relic.effect_group_id, out var effectGroup))
                {
                    continue;
                }

                foreach (var effectId in effectGroup.EffectIds)
                {
                    if (!effectDictionary.TryGetValue(effectId, out var effect) ||
                        effect.effect_type != PassiveEffectType ||
                        !TryConvertParamType(effect.effect_value_1, out var paramType))
                    {
                        continue;
                    }

                    int enhanceValue = CalcEnhanceValue(effect, ownUnitList, relicMarkCounts, alphaRupee);
                    if (result.TryGetValue(paramType, out var currentValue))
                        result[paramType] = unchecked(currentValue + enhanceValue);
                    else
                        result[paramType] = enhanceValue;
                }
            }

            return result;
        }

        public IReadOnlyList<LabyrinthRelicBattleSkillSpec> CreateBattleSkillSpecs(IEnumerable<int> relicIds)
        {
            var result = new List<LabyrinthRelicBattleSkillSpec>();
            var manager = MainManager.Instance;
            if (manager == null || relicIds == null)
                return result;

            var relicDictionary = manager.LabyrinthRelicDic;
            var effectGroupDictionary = manager.LabyrinthRelicEffectGroupDic;
            var effectDictionary = manager.LabyrinthRelicEffectDic;
            var markEffectDictionary = manager.LabyrinthRelicMarkEffectDic;
            var relicSkillExecTimeDictionary = manager.RelicSkillExecTimeDic;
            if (relicDictionary == null ||
                effectGroupDictionary == null ||
                effectDictionary == null ||
                relicSkillExecTimeDictionary == null)
            {
                return result;
            }

            var normalizedRelicIds = relicIds.Where(id => id > 0).ToList();
            if (normalizedRelicIds.Count == 0)
                return result;

            foreach (var relicId in normalizedRelicIds)
            {
                if (!relicDictionary.TryGetValue(relicId, out var relic))
                    continue;

                AddBattleSkillSpecs(
                    result,
                    relic.effect_group_id,
                    effectGroupDictionary,
                    effectDictionary,
                    relicSkillExecTimeDictionary);
            }

            if (markEffectDictionary == null)
                return result;

            var relicMarkCounts = CreateRelicMarkCounts(normalizedRelicIds, relicDictionary);
            foreach (var pair in markEffectDictionary.OrderBy(x => x.Key))
            {
                if (!relicMarkCounts.TryGetValue(pair.Key, out int markCount))
                    continue;

                foreach (var markEffect in pair.Value.OrderBy(x => x.trigger_count))
                {
                    if (markCount < markEffect.trigger_count)
                        continue;

                    AddBattleSkillSpecs(
                        result,
                        markEffect.effect_group_id,
                        effectGroupDictionary,
                        effectDictionary,
                        relicSkillExecTimeDictionary);
                }
            }

            return result;
        }

        public IReadOnlyDictionary<int, int> CreateRelicMarkCountDictionary(IEnumerable<int> relicIds)
        {
            var manager = MainManager.Instance;
            if (manager == null || relicIds == null || manager.LabyrinthRelicDic == null)
                return new Dictionary<int, int>();

            var normalizedRelicIds = relicIds.Where(id => id > 0).ToList();
            if (normalizedRelicIds.Count == 0)
                return new Dictionary<int, int>();

            return CreateRelicMarkCounts(normalizedRelicIds, manager.LabyrinthRelicDic);
        }

        internal static void AddBattleSkillSpecs<TGroup, TEffect>(
            ICollection<LabyrinthRelicBattleSkillSpec> result,
            int effectGroupId,
            IReadOnlyDictionary<int, TGroup> effectGroupDictionary,
            IReadOnlyDictionary<int, TEffect> effectDictionary,
            IReadOnlyDictionary<int, List<relic_skill_exec_time>> relicSkillExecTimeDictionary)
            where TGroup : labyrinth_relic_effect_group
            where TEffect : labyrinth_relic_effect
        {
            if (!effectGroupDictionary.TryGetValue(effectGroupId, out var effectGroup))
                return;

            foreach (var effectId in effectGroup.EffectIds)
            {
                if (!effectDictionary.TryGetValue(effectId, out var effect) ||
                    effect.effect_type != BattleSkillEffectType ||
                    effect.effect_value_1 <= 0)
                {
                    continue;
                }

                result.Add(new LabyrinthRelicBattleSkillSpec(effectGroupId, effect, relicSkillExecTimeDictionary));
            }
        }

        internal static IReadOnlyList<float> GetExecTimes(
            int skillId, IReadOnlyDictionary<int, List<relic_skill_exec_time>> timingMaster)
        {
            if (!timingMaster.TryGetValue(skillId, out var rows) || rows == null)
                return Array.Empty<float>();

            var timings = new List<float>(rows.Count);
            foreach (var row in rows)
                addExecTimingListForSkill(timings, row);
            return timings;
        }

        private static void addExecTimingListForSkill(List<float> timings, relic_skill_exec_time master)
        {
            float time = (float)master.exec_time;
            timings.Add(time);
            int count = master.repeat_count;
            if (count == 0)
                return;

            float interval = (float)master.repeat_interval;
            int limit = (int)Math.Floor((180f - time) / interval);
            if (count == -1)
                count = limit;
            count = Math.Min(count, limit);
            for (int i = 0; i < count; i++)
            {
                time += interval;
                timings.Add(time);
            }
        }

        private static Dictionary<int, int> CreateRelicMarkCounts(
            IEnumerable<int> relicIds,
            IReadOnlyDictionary<int, labyrinth_relic> relicDictionary)
        {
            var result = new Dictionary<int, int>();
            foreach (var relicId in relicIds)
            {
                if (!relicDictionary.TryGetValue(relicId, out var relic) ||
                    relic.relic_mark_id <= LabyrinthDefine.RELIC_NO_MARK_ID ||
                    relic.relic_mark_count == 0)
                {
                    continue;
                }

                result[relic.relic_mark_id] = result.GetValueOrDefault(relic.relic_mark_id, 0) + relic.relic_mark_count;
            }

            return result;
        }

        private static int CalcEnhanceValue(
            labyrinth_relic_effect effect,
            IReadOnlyList<PCRCaculator.UnitData> ownUnits,
            IReadOnlyDictionary<int, int> relicMarkCounts,
            int alphaRupee)
        {
            int baseValue = effect.effect_value_2;
            int additiveType = effect.effect_value_3;
            if (additiveType == 0)
                return baseValue;

            int targetValue = GetTargetValueForAdditiveType(additiveType, ownUnits, relicMarkCounts, alphaRupee);
            int cappedValue = Math.Min(targetValue, effect.effect_value_4);
            // The client sign-extends the Int32 product only when adding it to the Int64 total.
            return unchecked(baseValue * cappedValue);
        }

        internal static int GetTargetValueForAdditiveType(
            int additiveType,
            IReadOnlyList<PCRCaculator.UnitData> ownUnits,
            IReadOnlyDictionary<int, int> relicMarkCounts,
            int alphaRupee)
        {
            if (additiveType == 1)
                return ownUnits.Count;

            if (additiveType >= 10 && additiveType <= 19)
            {
                int roleId = additiveType - 10;
                return ownUnits.Count(unit => unit is LabyrinthOwnedUnitData ownedUnit
                    ? ownedUnit.OwnedRoleId == roleId : GetUnitRoleId(unit.unitId) == roleId);
            }

            if (additiveType >= 20 && additiveType <= 29)
            {
                int talentId = additiveType % 10;
                return ownUnits.Count(unit => unit is LabyrinthOwnedUnitData ownedUnit
                    ? ownedUnit.OwnedTalentIds.Contains(talentId) : HasTalent(unit.unitId, talentId));
            }

            if (additiveType == 30)
                return alphaRupee;

            if (additiveType > 99)
            {
                int relicMarkId = additiveType - 100;
                return relicMarkCounts.TryGetValue(relicMarkId, out var count) ? count : 0;
            }

            return 0;
        }

        private static int GetUnitRoleId(int unitId)
        {
            var manager = MainManager.Instance;
            if (manager == null)
                return 0;

            if (manager.UnitRoleDataDic != null &&
                manager.UnitRoleDataDic.TryGetValue(unitId, out var roleData))
            {
                return roleData.unit_role_id;
            }

            if (manager.UnitRarityDic != null &&
                manager.UnitRarityDic.TryGetValue(unitId, out var rarityData))
            {
                return rarityData.detailData?.unit_role_id ?? 0;
            }

            return 0;
        }

        private static bool HasTalent(int unitId, int talentId)
        {
            if (talentId <= 0)
                return false;

            var talents = MainManager.Instance?.GetTalentIds(unitId);
            return talents != null && talents.Contains(talentId);
        }

        private static bool TryConvertParamType(int value, out eParamType paramType)
        {
            if (!Enum.IsDefined(typeof(eParamType), value))
            {
                paramType = eParamType.NONE;
                return false;
            }

            paramType = (eParamType)value;
            return paramType != eParamType.INVALID_VALUE &&
                   paramType != eParamType.NONE &&
                   paramType != eParamType.BASE_PARAMETER_NUM;
        }
    }

    // 仅用于遗物持有角色统计，不加入战斗的参战角色列表。
    public sealed class LabyrinthOwnedUnitData : PCRCaculator.UnitData
    {
        public int? OwnedRoleId { get; set; }
        public HashSet<int> OwnedTalentIds { get; } = new HashSet<int>();
    }

    public sealed class LabyrinthRelicBattleSkillSpec
    {
        public int EffectGroupId { get; }
        public int EffectId { get; }
        public int SkillId { get; }
        public int SkillLevel { get; }
        private readonly IReadOnlyList<float> execTimes;
        private readonly IReadOnlyDictionary<int, List<relic_skill_exec_time>> timingMaster;

        public IReadOnlyList<float> ExecTimes => GetExecTimes(SkillId);

        internal LabyrinthRelicBattleSkillSpec(int effectGroupId, labyrinth_relic_effect effect,
            IReadOnlyDictionary<int, List<relic_skill_exec_time>> timingMaster)
            : this(effectGroupId, effect.effect_id, effect.effect_value_1, effect.effect_value_2, null)
        {
            this.timingMaster = timingMaster;
        }

        internal IReadOnlyList<float> GetExecTimes(int skillId) =>
            timingMaster == null ? execTimes : LabyrinthRelicTempData.GetExecTimes(skillId, timingMaster);

        public LabyrinthRelicBattleSkillSpec(
            int effectGroupId,
            int effectId,
            int skillId,
            int skillLevel,
            IReadOnlyList<float> execTimes)
        {
            EffectGroupId = effectGroupId;
            EffectId = effectId;
            SkillId = skillId;
            SkillLevel = skillLevel;
            this.execTimes = execTimes ?? Array.Empty<float>();
        }
    }

    public sealed class LabyrinthRelicBattleSkillData
    {
        private readonly UnitCtrl unitController;
        private readonly Queue<(float execTime, Skill skill)> sortedSkillQueue;
        private Queue<(float execTime, Skill skill)> execSkillQueue;

        private LabyrinthRelicBattleSkillData(
            UnitCtrl unitController,
            IEnumerable<(float execTime, Skill skill)> sortedSkills)
        {
            this.unitController = unitController;
            sortedSkillQueue = new Queue<(float execTime, Skill skill)>(sortedSkills);
            execSkillQueue = new Queue<(float execTime, Skill skill)>(sortedSkillQueue);
        }

        public int ExecSkillRemainCount => execSkillQueue.Count;

        public static bool TryCreate(
            UnitCtrl unitController,
            LabyrinthRelicBattleSkillSpec spec,
            out LabyrinthRelicBattleSkillData skillData)
        {
            skillData = null;
            return spec != null && TryCreateGroup(unitController, new[] { spec }, out skillData);
        }

        internal static bool TryCreateGroup(
            UnitCtrl unitController,
            IReadOnlyList<LabyrinthRelicBattleSkillSpec> specs,
            out LabyrinthRelicBattleSkillData skillData)
        {
            skillData = null;
            if (unitController?.unitActionController == null) return false;

            var timings = new List<(float execTime, Skill skill)>();
            foreach (var spec in specs)
            {
                // Even a skill without a scheduled cast runs its start actions and SetLevel.
                if (spec == null) continue;
                var skill = unitController.unitActionController.CreateLabyrinthRelicSkill(spec.SkillId, spec.SkillLevel);
                if (skill == null) continue;
                foreach (float time in spec.GetExecTimes(skill.SkillId)) timings.Add((time, skill));
            }
            // One queue per group. Equal times retain the original effect slot order.
            skillData = new LabyrinthRelicBattleSkillData(unitController, timings.OrderBy(x => x.execTime));
            return true;
        }

        public void TryExec(float passedTime)
        {
            while (execSkillQueue.Count > 0 &&
                   BattleUtil.LessThanOrApproximately(execSkillQueue.Peek().execTime, passedTime))
            {
                var skillInfo = execSkillQueue.Dequeue();
                unitController.unitActionController.StartAction(skillInfo.skill.SkillId, skillInfo.skill);
            }
        }

        public void ResetExecStatus()
        {
            execSkillQueue.Clear();
            execSkillQueue = new Queue<(float execTime, Skill skill)>(sortedSkillQueue);
        }
    }

    public sealed class LabyrinthRelicBattleSkillExecutor
    {
        private readonly List<LabyrinthRelicBattleSkillData> relicSkillList = new List<LabyrinthRelicBattleSkillData>();
        private List<LabyrinthRelicBattleSkillData> execSkillList = new List<LabyrinthRelicBattleSkillData>();

        public void Clear()
        {
            relicSkillList.Clear();
            execSkillList.Clear();
        }

        public void Initialize(UnitCtrl unitController, IReadOnlyList<LabyrinthRelicBattleSkillSpec> specs)
        {
            Clear();
            if (unitController == null || specs == null || specs.Count == 0)
                return;

            foreach (var spec in specs)
            {
                if (LabyrinthRelicBattleSkillData.TryCreate(unitController, spec, out var skillData))
                    relicSkillList.Add(skillData);
            }

            ResetExecedFlag();
        }

        public void InitializeInvasion(UnitCtrl unitController, InvasionTempData invasion)
        {
            Clear();
            foreach (var group in invasion.ListUpRelicSkills())
                if (LabyrinthRelicBattleSkillData.TryCreateGroup(unitController, group, out var skillData))
                    relicSkillList.Add(skillData);
            ResetExecedFlag();
        }

        public void TryExec(float passedTime)
        {
            for (int i = execSkillList.Count - 1; i >= 0; i--)
            {
                var skillData = execSkillList[i];
                skillData.TryExec(passedTime);
                if (skillData.ExecSkillRemainCount == 0)
                    execSkillList.RemoveAt(i);
            }
        }

        private void ResetExecedFlag()
        {
            execSkillList = new List<LabyrinthRelicBattleSkillData>(relicSkillList);
            foreach (var skillData in execSkillList)
                skillData.ResetExecStatus();
        }
    }

    public class LabyrinthEnhanceTempData
    {
#if ENABLE_THREADING
        [ThreadStatic]
        private static LabyrinthEnhanceTempData instance;

        public static LabyrinthEnhanceTempData Instance => instance ??= new LabyrinthEnhanceTempData();
#else
        public static readonly LabyrinthEnhanceTempData Instance = new LabyrinthEnhanceTempData();
#endif

        private const int ParameterEffectType = 1;
        private const int TalentBonusEffectType = 2;

        public Dictionary<eParamType, long> CreateBuffParameterDictionary(IEnumerable<int> enhancedNodeIds)
        {
            var result = new Dictionary<eParamType, long>(new eParamType_DictComparer());
            var manager = MainManager.Instance;
            if (manager == null || enhancedNodeIds == null)
                return result;

            var nodeDictionary = manager.LabyrinthEnhanceNodeDic;
            var effectDictionary = manager.LabyrinthEnhanceDataDic;
            if (nodeDictionary == null || effectDictionary == null)
                return result;

            foreach (int nodeId in enhancedNodeIds.Where(id => id > 0))
            {
                if (!nodeDictionary.TryGetValue(nodeId, out var node) ||
                    !effectDictionary.TryGetValue(node.effect_id, out var effect))
                {
                    continue;
                }

                eParamType paramType;
                int enhanceValue;
                if (effect.effect_type == ParameterEffectType)
                {
                    if (!TryConvertParamType(effect.effect_value_1, out paramType))
                        continue;

                    enhanceValue = effect.effect_value_2;
                }
                else if (effect.effect_type == TalentBonusEffectType)
                {
                    paramType = eParamType.TALENT_BONUS;
                    enhanceValue = effect.effect_value_1;
                }
                else
                {
                    continue;
                }

                if (result.TryGetValue(paramType, out var currentValue))
                    result[paramType] = unchecked(currentValue + enhanceValue);
                else
                    result[paramType] = enhanceValue;
            }

            return result;
        }

        private static bool TryConvertParamType(int value, out eParamType paramType)
        {
            if (!Enum.IsDefined(typeof(eParamType), value))
            {
                paramType = eParamType.NONE;
                return false;
            }

            paramType = (eParamType)value;
            return paramType != eParamType.INVALID_VALUE &&
                   paramType != eParamType.NONE &&
                   paramType != eParamType.BASE_PARAMETER_NUM;
        }
    }
}
