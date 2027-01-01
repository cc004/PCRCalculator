using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using PCRCaculator;
using PCRCaculator.SQL;
using static Elements.ConnectRankDefine;
using static Elements.AttackActionBase;

namespace Elements
{
    public class ConnectRankBonusParameter
    {
        public int MaxBonusLevel { get; private set; }
        public long PrimaryValue { get; private set; }
        public long SecondaryValue { get; private set; }

        public ConnectRankBonusParameter(int _maxBonusLevel, long _primary, long _secondary)
        {
            MaxBonusLevel = _maxBonusLevel;
            PrimaryValue = _primary;
            SecondaryValue = _secondary;
        }

        public ConnectRankBonusParameter WithAddition(int _maxBonusLevel, long _primary, long _secondary)
            => new(_maxBonusLevel, unchecked(PrimaryValue + _primary), unchecked(SecondaryValue + _secondary));
    }

    public class ConnectRankTempData
    {
#if ENABLE_THREADING
        [ThreadStatic]
        private static ConnectRankTempData instance;

        private static int cacheGeneration;

        public static ConnectRankTempData Instance => instance ??= new ConnectRankTempData();
#else
        public static readonly ConnectRankTempData Instance = new ConnectRankTempData();
#endif

        private readonly Dictionary<int, IReadOnlyDictionary<eBonusType, ConnectRankBonusParameter>> bonusCache = new();
        private readonly Dictionary<(int roleId, int rank, eAttackType attackType), IReadOnlyDictionary<eParamType, long>> statusCache = new();
#if ENABLE_THREADING
        private int localCacheGeneration;
#endif

        public void ClearCache()
        {
#if ENABLE_THREADING
            int currentGeneration = Interlocked.Increment(ref cacheGeneration);
            localCacheGeneration = currentGeneration;
#endif
            statusCache.Clear();
            bonusCache.Clear();
        }

        public IReadOnlyDictionary<eParamType, long> CreateRankStatusDictionary(int roleId, int rank, eAttackType attackType)
        {
#if ENABLE_THREADING
            EnsureCurrentCache();
#endif
            var key = (roleId, rank, attackType);
            if (statusCache.TryGetValue(key, out var cached))
                return cached;

            if (rank == 0)
            {
                var zeroDictionary = new Dictionary<eParamType, long>(CreateRankStatusDictionary(roleId, 1, attackType));
                foreach (var type in zeroDictionary.Keys.ToList())
                    zeroDictionary[type] = 0L;
                statusCache[key] = new Dictionary<eParamType, long>(zeroDictionary, new eParamType_DictComparer());
                return zeroDictionary;
            }

            var result = new Dictionary<eParamType, long>();
            var manager = MainManager.Instance;
            if (manager == null ||
                manager.ConnectRankStatusDic == null ||
                !manager.ConnectRankStatusDic.TryGetValue(roleId, out var statusList))
                return result;

            foreach (var status in statusList.OrderBy(x => x.rank_from))
            {
                if (status.rank_from > rank)
                    break;

                int endRank = Math.Min(rank, status.rank_to);
                var endKey = (roleId, endRank, attackType);
                if (statusCache.TryGetValue(endKey, out var snapshot))
                {
                    result = new Dictionary<eParamType, long>(snapshot, new eParamType_DictComparer());
                    continue;
                }

                int totalRank = unchecked(endRank - status.rank_from + 1);
                foreach (var parameter in status.Parameters)
                    addParameterToDictionary(attackType, parameter, result, totalRank);

                statusCache[endKey] = new Dictionary<eParamType, long>(result, new eParamType_DictComparer());
            }

            return result;
        }

        public IReadOnlyDictionary<eParamType, (long before, long after)> CreateRankStatusDiffDictionary(
            int roleId,
            int fromRank,
            int toRank,
            eAttackType attackType)
        {
            var before = CreateRankStatusDictionary(roleId, fromRank, attackType);
            var after = CreateRankStatusDictionary(roleId, toRank, attackType);
            var result = new Dictionary<eParamType, (long, long)>();
            foreach (var pair in after)
            {
                if (!before.TryGetValue(pair.Key, out long previous))
                    result[pair.Key] = (0L, pair.Value);
                else if (unchecked(pair.Value - previous) > 0)
                    result[pair.Key] = (previous, pair.Value);
            }
            return result;
        }

        private void addParameterToDictionary(eAttackType attackType, (int paramType, int value) parameter,
            Dictionary<eParamType, long> dictionary, int totalRank)
        {
            if (!TryConvertParamType(parameter.paramType, attackType, out var type))
                return;

            if (dictionary.ContainsKey(type))
                dictionary[type] = unchecked(dictionary[type] + (long)totalRank * parameter.value);
            else
                dictionary[type] = unchecked((long)totalRank * parameter.value);
        }

        public int GetConnectRankBonusLevel(int connectRank)
        {
            if (connectRank == 0)
                return 0;

            var chart = MainManager.Instance?.ConnectRankChartDic;
            return chart != null && chart.TryGetValue(connectRank, out var row) ? row.bonus_level : 0;
        }

        public IReadOnlyDictionary<eBonusType, ConnectRankBonusParameter> CreateRankBonusDictionary(int targetBonusLevel)
        {
#if ENABLE_THREADING
            EnsureCurrentCache();
#endif
            if (bonusCache.TryGetValue(targetBonusLevel, out var cached))
                return cached;

            var result = new Dictionary<eBonusType, ConnectRankBonusParameter>();
            var bonusList = MainManager.Instance?.ConnectRankBonusList;
            if (targetBonusLevel <= 0 || bonusList == null)
                return result;

            for (int level = 1; level <= targetBonusLevel; level++)
            {
                if (bonusCache.TryGetValue(level, out var previous))
                {
                    result = new Dictionary<eBonusType, ConnectRankBonusParameter>(previous);
                    continue;
                }

                foreach (var bonus in bonusList.Where(x => x.bonus_level == level).OrderBy(x => x.bonus_number))
                {
                    var type = (eBonusType)bonus.bonus_type;
                    if (type == eBonusType.NONE)
                        continue;
                    if (result.TryGetValue(type, out var parameter))
                        result[type] = parameter.WithAddition(level, bonus.value_1, bonus.value_2);
                    else
                        result.Add(type, new ConnectRankBonusParameter(level, bonus.value_1, bonus.value_2));
                }

                bonusCache[level] = new Dictionary<eBonusType, ConnectRankBonusParameter>(result);
            }

            return result;
        }

        public IReadOnlyDictionary<eBonusType, ConnectRankBonusParameter> CreateRankBonusDictionaryForUnit(
            int unitId,
            int targetBonusLevel)
        {
            bool isExUniqueEquipmentReleased = IsExUniqueEquipment1Released(unitId);
            return CreateRankBonusDictionary(targetBonusLevel)
                .Where(pair => isExUniqueEquipmentReleased || pair.Key != eBonusType.UNLOCK_EX_UNIQUE_EQUIPMENT_1)
                .ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        public int GetDefaultConnectRankLimit()
        {
            var limitCommon = MainManager.Instance?.ConnectRankLimitCommonDic;
            if (limitCommon != null && limitCommon.Count > 0)
                return limitCommon.Keys.Max();

            var chart = MainManager.Instance?.ConnectRankChartDic;
            return chart != null && chart.Count > 0 ? chart.Keys.Max() : 0;
        }

        public IReadOnlyDictionary<eParamType, long> CreateScaledRankStatusDictionary(
            int roleId,
            int rank,
            int attackType,
            int systemId,
            bool applyBoost = true)
        {
            var statusDictionary = CreateRankStatusDictionary(roleId, rank, (eAttackType)attackType);
            var coefficient = 100;
            var boostDic = MainManager.Instance?.ConnectRankBoostDic;
            if (applyBoost && boostDic != null && boostDic.TryGetValue(systemId, out var boost))
                coefficient += boost.coefficient;

            return statusDictionary.ToDictionary(pair => pair.Key, pair => unchecked(pair.Value * coefficient) / 100);
        }

#if ENABLE_THREADING
        private void EnsureCurrentCache()
        {
            int currentGeneration = Volatile.Read(ref cacheGeneration);
            if (localCacheGeneration == currentGeneration)
                return;

            statusCache.Clear();
            bonusCache.Clear();
            localCacheGeneration = currentGeneration;
        }
#endif

        private static bool TryConvertParamType(int connectRankParamType, eAttackType attackType, out eParamType paramType)
        {
            switch (connectRankParamType)
            {
                case 1:
                    paramType = eParamType.HP;
                    return true;
                case 2:
                    paramType = attackType == eAttackType.MAGIC ? eParamType.MAGIC_ATK : eParamType.ATK;
                    return true;
                case 3:
                    paramType = eParamType.DEF;
                    return true;
                case 4:
                    paramType = eParamType.MAGIC_DEF;
                    return true;
                case 5:
                    paramType = eParamType.WHOLE_DAMAGE_UP;
                    return true;
                case 6:
                    paramType = eParamType.WHOLE_DAMAGE_CUT;
                    return true;
                default:
                    paramType = eParamType.NONE;
                    return false;
            }
        }

        internal static bool IsExUniqueEquipment1Released(int unitId)
        {
            var firstSlot = MainManager.Instance?.UniqueEquipmentDataDic;
            if (firstSlot == null || !firstSlot.TryGetValue(unitId, out var rates))
                return false;

            // GetUEQData(1) joins ex_unique_equipment_1 by the first slot's equipment ID.
            return rates?.FirstOrDefault()?.baseData?.specialization != null;
        }
    }
}
