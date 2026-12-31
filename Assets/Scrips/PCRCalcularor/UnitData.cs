using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using ActionParameterSerializer;
using Elements;
using ExcelDataReader.Log;
using Newtonsoft.Json;
using PCRCaculator.Battle;
using PCRCaculator.Guild;
using PCRCalcularor;
using SQLite4Unity3d;
using UnityEngine;
using DirectionType = PCRCaculator.Battle.DirectionType;
using eMoveTypes = PCRCaculator.Battle.eMoveTypes;
using eStateIconType = Elements.eStateIconType;
using eTargetAssignment = PCRCaculator.Battle.eTargetAssignment;

/// <summary>
/// 每个角色的所有数据类
/// </summary>
namespace PCRCaculator
{
    public enum PositionType { frount = 0, middle = 1, backword = 2 }//站位，前中后

    public static class ExtraEquipDefine
    {
        public enum ePriorityItemType
        {
            ENHANCE_PT_ITEM,
            EXTRA_EQUIP
        }

        public enum eEquipType
        {
            NORMAL,
            CLAN_BATTLE,
            MAX
        }

        public enum eSearchFilterType
        {
            NONE,
            ITEM_LIST,
            RECOMMENDED_ENHANCE,
            RECOMMENDED_RECYCLE,
            AUTO_RECYCLE,
            ENHANCE_FILTER,
            SHOP_FILTER
        }

        public enum eSlotCategory
        {
            WEAPON,
            ARMOR,
            ACCESSORY
        }

        public static bool IsRateParam(eParamType _param)
		{
			if (_param == eParamType.NONE || (uint)(_param - 8) <= 9u)
			{
				return false;
			}
			return true;
		}

	}

    /// <summary>
    /// 角色基础面板数据，数据由数据库中的unit_rarity表以及其他类生成~
    /// </summary>
    [Serializable]
    public class UnitRarityData : IComparer<UnitRarityData>, IComparable<UnitRarityData>, IOverride<UnitRarityData>, IOverride2<UnitRarityData>
    {
        public int unitId;
        public string unitName;
        public PositionType unitPositionType;
        public List<double[]> raritydatas = new List<double[]>();
        public List<double[]> ratitydatas_rate = new List<double[]>();
        public int unit_material_id { get => (unitId - 100001) / 100 + 31000; }//这个材质id暂时没用
        public UnitRankData rankData;
        public UnitDetailData detailData;
        public UnitSkillData skillData;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public UnitSkillData conversionSkillData;

        internal UnitSkillData GetSkillData(int rarity)
            => rarity >= 6 && conversionSkillData != null ? conversionSkillData : skillData;

        public SQL.unlock_rarity_6[] unlockRarity6;

        private BaseData AddHighRarityParameters(BaseData result, UnitData unit, bool forDamagedEnergy)
        {
            var slots = unit.unlock_rarity_6_item;
            if (unit.rarity != 5 || slots == null) return result;

            SQL.unlock_rarity_6 GetSlot(byte slotId, int level)
            {
                if (forDamagedEnergy && level <= 0) return null;
                byte unlockLevel = unchecked((byte)level);
                var row = unlockRarity6 == null ? null : Array.Find(unlockRarity6,
                    r => r.slot_id == slotId && r.unlock_level == unlockLevel);
                if (forDamagedEnergy && row == null)
                    throw new KeyNotFoundException($"unlock_rarity_6: unit={unitId}, slot={slotId}, level={unlockLevel}");
                return row;
            }

            var first = GetSlot(1, slots.slot_1);
            var second = GetSlot(2, slots.slot_2);
            var third = GetSlot(3, slots.slot_3);
            for (int i = 0; i < result.dataint.Length; i++)
            {
                var type = (eParamType)(i + 1);
                int sum = unchecked((first?.GetParam(type) ?? 0) + (second?.GetParam(type) ?? 0)
                    + (third?.GetParam(type) ?? 0));
                long current = result.GetTruncatedParameter(type);
                long total = forDamagedEnergy || type == eParamType.HP
                    ? unchecked(current + sum)
                    : unchecked((int)current + sum);
                result.SetWholeParameter(type, total);
            }
            return result;
        }

        public BaseData GetBonusData(UnitData a)
        {
            var result = CalcEquipParameter(a);
            if (a.love >= 0 && unitId <= 200000)
            {
                foreach (int id0 in MainManager.Instance.UnitStoryEffectDic[unitId])
                {
                    if (a.playLoveDic != null && a.playLoveDic.TryGetValue(id0, out int loveLevel))
                    {
                        if (!MainManager.Instance.UnitStoryDic.ContainsKey(id0))
                        {
                            Debug.LogError($"{id0}: key not found");
                        }
                        result += MainManager.Instance.UnitStoryDic[id0].GetLoveValues(loveLevel);
                    }
                }
            }
            return result;
        }

        private double[] CalcNormalEquipParameter(UnitData unit)
        {
            var totals = new double[17];
            if (unitId >= 200000) return totals;
            for (int i = 0; i < 6; i++)
            {
                if (unit.equipLevel[i] < 0) continue;
                int id = unit.rank <= rankData.rankEquipments.Count ? rankData.rankEquipments[unit.rank - 1][i] : 999999;
                if (MainManager.Instance.EquipmentDic.TryGetValue(id, out var equipment))
                    equipment.AddEquipmentValues(totals, unit.equipLevel[i]);
            }
            return totals;
        }

        private BaseData CalcEquipParameter(UnitData unit)
        {
            var totals = CalcNormalEquipParameter(unit);
            SQL.unique_equip_enhance_rate[] first = null, second = null;
            if (unitId <= 200000 && unit.uniqueEqLv > 0)
                MainManager.Instance.UniqueEquipmentDataDic.TryGetValue(unit.unitId, out first);
            if (unitId <= 200000 && unit.uniqueEq2Lv >= 0)
                MainManager.Instance.UniqueEquipment2DataDic.TryGetValue(unit.unitId, out second);
            return totals.CalcEquipParameter(first, unit.uniqueEqLv, second, unit.uniqueEq2Lv, unit.uniqueEqPlus);
        }

        public UnitRarityData() { }
        public UnitRarityData(int id, List<double[]> d1, List<double[]> d2, UnitRankData unitRankData, UnitDetailData detailData, UnitSkillData skillData)
        {
            unitId = id;
            raritydatas = d1;
            ratitydatas_rate = d2;
            rankData = unitRankData;
            this.detailData = detailData;
            unitName = detailData.name;
            this.skillData = skillData;
            if (detailData.searchAreaWidth < 300)
            {
                unitPositionType = PositionType.frount;
            }
            else if (detailData.searchAreaWidth < 600)
            {
                unitPositionType = PositionType.middle;
            }
            else
            {
                unitPositionType = PositionType.backword;
            }
        }
        /*
        public UnitRarityData(string data)
        {
            string[] data0 = data.Split('~');
            unitId = int.Parse(data0[0]);
            unitName = data0[1];
            raritydatas = new List<BaseData>();
            List<string> s1 = JsonConvert.DeserializeObject<List<string>>(data0[2]);
            foreach (string a in s1)
            {
                raritydatas.Add(new BaseData(a));
            }
            ratitydatas_rate = new List<BaseData>();
            List<string> s2 = JsonConvert.DeserializeObject<List<string>>(data0[3]);
            foreach (string a in s2)
            {
                ratitydatas_rate.Add(new BaseData(a));
            }
            rankData = new UnitRankData(data0[4]);
            detailData = new UnitDetailData(data0[5]);
            //skillData = new UnitSkillData(data0[6]);
            skillData = JsonConvert.DeserializeObject<UnitSkillData>(data0[6]);
            if (detailData.searchAreaWidth < 300)
            {
                unitPositionType = PositionType.frount;
            }
            else if (detailData.searchAreaWidth < 600)
            {
                unitPositionType = PositionType.middle;
            }
            else
            {
                unitPositionType = PositionType.backword;
            }
        }*/
        /// <summary>
        /// 获取角色的详细数据（随等级等改变的数据）
        /// </summary>
        /// <param name="a">玩家可更改的数据</param>
        /// <param name="usedic_save">使用的数据集，默认用当前数据集，选是用最近的存档数据</param>
        /// <returns>全部详细数据</returns>
        private BaseData CalcBaseParameters(int rarity, int level, int rank, double[] bonus)
        {
            var initial = raritydatas[rarity - 1];
            var growth = ratitydatas_rate[rarity - 1];
            var promotion = rank > 1 ? rankData.datas[rank - 2] : null;
            var result = new BaseData();
            for (int i = 0; i < result.dataint.Length; i++)
            {
                var type = (eParamType)(i + 1);
                double value = initial[i] + level * growth[i];
                if (promotion != null)
                    value += (float)promotion[i];
                if (type >= eParamType.HP && type <= eParamType.PHYSICAL_CRITICAL)
                    value += rank * growth[i];
                if (bonus != null)
                    value += (double)(decimal)(float)bonus[i];
                result.SetWholeParameter(type, UnitUtility.round(value));
            }
            return result;
        }

        public BaseData GetBaseData(UnitData a, bool usedic_save = false, bool jjc_otherside = false)
            => GetBattleBaseData(a, 0, usedic_save, jjc_otherside);

        internal BaseData GetBattleBaseData(UnitData a, int levelBonus, bool usedic_save = false, bool jjc_otherside = false)
        {
            try
            {


                if (a.unitId != unitId)
                {
                    Debug.LogError("角色id不匹配！" + a.unitId + "!=" + unitId);
                }
                if (a.rarity > raritydatas.Count || a.rarity <= 0)
                {
                    a.rarity = 5;
                }
                if (a.rank - 2 >= rankData.datas.Count)
                {
                    a.rank = 1 + rankData.datas.Count;
                }

                MainManager.Instance.Rbs.TryGetValue(a.unitId, out var bonuses);
                var rankBonus = bonuses != null && bonuses.TryGetValue(a.rank, out var row) ? row.GetRawValues() : null;
                BaseData result = CalcBaseParameters(a.rarity, unchecked(a.level + levelBonus), a.rank, rankBonus);
                result += CalcEquipParameter(a);
                BaseData d1 = new BaseData();

                //计算羁绊加成
                if (a.love >= 0 && unitId <= 200000)
                {
                    foreach (int id0 in MainManager.Instance.UnitStoryEffectDic[unitId])
                    {
                        if (a.playLoveDic != null && a.playLoveDic.TryGetValue(id0, out int loveLevel))
                        {
                            if (!MainManager.Instance.UnitStoryDic.ContainsKey(id0))
                            {
                                Debug.LogError($"{id0}: key not found");
                            }
                            d1 += MainManager.Instance.UnitStoryDic[id0].GetLoveValues(loveLevel);
                        }
                        else if (MainManager.Instance.JudgeWeatherShowThisUnit(id0) && MainManager.Instance.unitDataDic.ContainsKey(id0))
                        {
                            if (!jjc_otherside)
                            {
                                d1 += MainManager.Instance.UnitStoryDic[id0].GetLoveValues(
                                    usedic_save ? MainManager.Instance.unitDataDic_save[id0].love2 :
                                    MainManager.Instance.unitDataDic[id0].love2);
                            }
                            else
                            {

                                d1 += MainManager.Instance.UnitStoryDic[id0].GetLoveValues(a.love2);

                            }
                        }
                    }
                }

                result += BaseData.Round(d1);
                result = AddHighRarityParameters(result, a, false);

                var exBonus = new int[17];
                for (int slot = 0; slot < 3; ++slot)
                {
                    if (a.exEquip[slot] == 0) continue;
                    var equip = MainManager.Instance.UnitExEquips[a.unitId][slot][a.exEquip[slot]];
                    var def = equip.GetDefaultBaseData();
                    bool isFiveStar = equip.rarity == 5;
                    SQL.ex_equip_5_exceed_limit_status exceed = null;
                    if (isFiveStar) equip.exceedStatus?.TryGetValue(a.ExceedRank(slot), out exceed);
                    var max = isFiveStar ? null : equip.GetMaxBaseData();
                    double levelRatio = isFiveStar ? 0d : equip.GetEnhanceRatio(a.exEquipLevel[slot]);
                    int[] subs = null;
                    if (isFiveStar) a.exEquipSubs?.TryGetValue(slot, out subs);
                    var types = subs == null ? null : equip.status.Keys.ToArray();

                    for (int j = 0; j < exBonus.Length; ++j)
                    {
                        var type = (eParamType)(j + 1);
                        int value = exceed?.GetValue(j + 1) ?? (int)def.GetTruncatedParameter(type);
                        if (!isFiveStar)
                        {
                            int maxValue = (int)max.GetTruncatedParameter(type);
                            value = Elements.BattleUtil.TruncateToInt32(Math.Ceiling(levelRatio * unchecked(maxValue - value) + value));
                        }
                        for (int k = 0; subs != null && k < 8 && k + 1 < subs.Length; k += 2)
                        {
                            int statusIndex = subs[k];
                            int statusLevel = subs[k + 1];
                            if (statusIndex >= 0 && statusIndex < types.Length && types[statusIndex] == type &&
                                statusLevel >= 0 && statusLevel < equip.status[type].Length)
                            {
                                value = unchecked(value + equip.status[type][statusLevel]);
                            }
                        }

                        // Combine this slot's rates before rounding its contribution.
                        int bonus = value;
                        if (ExtraEquipDefine.IsRateParam(type))
                        {
                            long status = result.GetTruncatedParameter(type);
                            if (type != eParamType.HP) status = unchecked((int)status);
                            long product = unchecked(status * value);
                            bonus = Elements.BattleUtil.TruncateToInt32(Math.Ceiling((double)product / 10000.0));
                        }
                        // 国服用 Int32 累加三个槽位。
                        exBonus[j] = unchecked(exBonus[j] + bonus);
                    }
                }
                for (int j = 0; j < exBonus.Length; ++j)
                {
                    var type = (eParamType)(j + 1);
                    long current = result.GetTruncatedParameter(type);
                    long total = type == eParamType.HP
                        ? Math.Max(unchecked(current + exBonus[j]), 0L)
                        : Math.Max(unchecked((int)current + exBonus[j]), 0);
                    result.SetWholeParameter(type, total);
                }
                return result;
            }
#if UNITY_EDITOR
            catch(NotImplementedException e)
#else
            catch (Exception e) when (!(e is SQL.ExEquipmentLevelOutOfRangeException))
#endif
            {
                Debug.LogError("加载角色" + a.unitId + "时发生错误：" + e);
                //MainManager.Instance.WindowConfigMessage("加载角色" + a.unitId + "时发生错误：" + e.Message, null);
                return new BaseData();
            }
        }
        /// <summary>
        /// 计算角色战斗力
        /// </summary>
        /// <param name="a">基础数据</param>
        /// <returns>战斗力</returns>
        public int GetPowerValue(UnitData a, bool usedic_save = false, bool jjc_otherside = false)
        {
            return GetBaseData(a, usedic_save, jjc_otherside).GetPowerValue(a, GetSkillList(a));
        }
        public int[] GetRankEquipments(int rank)
        {
            if (rank > rankData.rankEquipments.Count || rank <= 0 || rankData.rankEquipments == null)
            {
                return new int[6] { 999999, 999999, 999999, 999999, 999999, 999999 };
            }
            return rankData.rankEquipments[rank - 1];
        }
        public int[] GetSkillList(UnitData a)
        {
            var data = GetSkillData(a?.rarity ?? 0);
            var skills = data.GetSkillList(a);
            if (data == conversionSkillData)
            {
                skills[0] = data.UB_ev;
                skills[1] = a.uniqueEqPlus ? data.skill_1_rev : data.skill_1_ev;
                skills[2] = a.uniqueEq2Lv >= 0 ? data.skill_2_ev : data.skill_2;
                skills[3] = data.EXskill_ev;
            }
            return skills;
        }
        public int[] GetFullSkillList()
        {
            return skillData.GetFullSkillList();
        }
        /// <summary>
        /// 获取角色攻击力（物理/魔法）
        /// </summary>
        /// <param name="a">角色属性</param>
        /// <returns>物理/魔法攻击力</returns>
        public float GetAtk(UnitData a)
        {
            BaseData b = GetBaseData(a);
            if (b.Atk >= b.Magic_str)
            {
                return b.Atk;
            }
            return b.Magic_str;
        }
        public void ChangeRankData(UnitRankData rankData)
        {
            this.rankData = rankData;
        }
        public UnitRankData GetRankData()
        {
            return rankData;
        }
        public int GetMaxRarity()
        {
            if (raritydatas.Count == 6)
            {
                return 6;
            }
            return 5;
        }
        public int GetMaxLoveLevel()
        {
            if (GetMaxRarity() == 6)
                return 12;
            return 8;
        }
        public BaseData GetBattleValuesApplyedEX(UnitData a, bool jjc_otherside = false)
        {
            var panel = GetBaseData(a, false, jjc_otherside);
            return panel + GetEXSkillBonus(a, GetSkillList(a)[3], panel, jjc_otherside);
        }

        public BaseData GetEXSkillValue(UnitData a, bool jjc_otherside = false)
            => GetEXSkillBonus(a, GetSkillList(a)[3], null, jjc_otherside);

        public BaseData GetEXSkillValueNoEv(UnitData a, bool jjc_otherside = false)
            => GetEXSkillBonus(a, GetSkillData(a.rarity).EXskill, null, jjc_otherside);

        private BaseData GetEXSkillBonus(UnitData unit, int skillId, BaseData panel, bool otherSide)
        {
            var result = new BaseData();
            if (skillId == 0 || unit.rank < 7 || unit.skillLevel[3] == 0) return result;

            var passives = new Dictionary<eParamType, PassiveActionValue>();
            foreach (int id in MainManager.Instance.SkillDataDic[skillId].skillactions)
            {
                if (id == 0 || !MainManager.Instance.SkillActionDic.TryGetValue(id, out var action)
                    || action.type != 90 || action.target_assigment != (int)UnitCtrl.ePassiveSideType.OWNER)
                    continue;
                UnitCtrl.appendPassiveSkill(passives, new MasterSkillAction.SkillAction(action), unit.skillLevel[3]);
            }

            if (passives.Count == 0) return result;
            panel ??= GetBaseData(unit, false, otherSide);
            foreach (var pair in passives)
            {
                if (pair.Key < eParamType.HP || pair.Key > eParamType.ACCURACY) continue;
                long start = panel.GetRoundedParameter(pair.Key);
                var bonus = pair.Value;
                long total = Elements.BattleUtil.DoubleToLong(Math.Ceiling(start * (bonus.Percentage + 100.0) / 100.0 + bonus.Value));
                result.SetWholeParameter(pair.Key, total - start);
            }
            return result;
        }

        public void OverrideWith(UnitRarityData other)
        {
            unitName = other.unitName;
            detailData = other.detailData;
            skillData = other.skillData;
            conversionSkillData = other.conversionSkillData;
            while (rankData.datas.Count < other.rankData.datas.Count)
            {
                rankData.datas.Add(new double[17]);
                Debug.LogWarning($"rankData.datas length increased to {rankData.datas.Count}.");
            }
            for (int i = 0; i < other.rankData.datas.Count; ++i)
            {
                var d = other.rankData.datas[i];
                rankData.datas[i] = d;
            }

            for (int i = 0; i < other.rankData.rankEquipments.Count; ++i)
            {
                var r = other.rankData.rankEquipments[i];
                if (r.Max() != 999999) rankData.rankEquipments[i] = r;
            }
        }

        public void Override2With(UnitRarityData other)
        {
            other.detailData.name = detailData.name;
            other.unitName = unitName;
        }

        public override string ToString()
        {
            List<string> s1 = new List<string>();
            foreach (var initial in raritydatas)
            {
                s1.Add(JsonConvert.SerializeObject(initial));
            }
            List<string> s2 = new List<string>();
            foreach (var growth in ratitydatas_rate)
            {
                s2.Add(JsonConvert.SerializeObject(growth));
            }
            string[] da = new string[7]
            {
            unitId+"",unitName,
            JsonConvert.SerializeObject(s1),
            JsonConvert.SerializeObject(s2),
            rankData.ToString(),
            detailData.ToString(),
            skillData.ToString()
            };
            return string.Join("~", da);
        }
        public int Compare(UnitRarityData x, UnitRarityData y)
        {
            return x.detailData.searchAreaWidth - y.detailData.searchAreaWidth;
        }
        public int CompareTo(UnitRarityData other)
        {
            if (detailData.searchAreaWidth == other.detailData.searchAreaWidth)
                return detailData.unitid - other.detailData.unitid;
            return detailData.searchAreaWidth - other.detailData.searchAreaWidth;

        }

        public BaseData GetBaseDataForEnergyCalc(UnitData a)
        {

            if (a.unitId != unitId)
            {
                Debug.LogError("角色id不匹配！" + a.unitId + "!=" + unitId);
            }
            if (a.rarity > raritydatas.Count || a.rarity <= 0)
            {
                a.rarity = 5;
            }
            if (a.rank - 2 >= rankData.datas.Count)
            {
                a.rank = 1 + rankData.datas.Count;
            }

            var rank = a.rank;

            while (MainManager.Instance.Rbs.ContainsKey(unitId) && MainManager.Instance.Rbs[unitId].ContainsKey(rank - 1))
                --rank;

            BaseData result = CalcBaseParameters(a.rarity, a.level, rank, null);
            BaseData d1;
            if (unitId < 200000 && (!MainManager.Instance.Rbs.ContainsKey(unitId) || !MainManager.Instance.Rbs[unitId].ContainsKey(a.rank)))
            {
                d1 = CalcNormalEquipParameter(a).CalcEquipParameter(null, 0, null, 0);
                result += d1;
            }

            return AddHighRarityParameters(result, a, true);
        }
    }
    /// <summary>
    /// 玩家可以更改的角色数据，用于存档
    /// </summary>
    [Serializable]
    public class UnitData
    {
        public int enemyid;
        private int _unitId;
        public int unitId
        {
            get => _unitId;
            set
            {
                _unitId = value;
                SetDefaultLoveDict();
            }
        }
        //public PositionType positionType = PositionType.frount;
        public int level = 1;
        public int rarity = 1;
        public int love => 114514;//好感度
        public int rank = 1;
        public int[] equipLevel = new int[6] { -1, -1, -1, -1, -1, -1 };//装备等级，-1-未装备，0~5表示强化等级
        public int[] skillLevel = new int[4] { 0, 0, 0, 1 };//技能等级，0123对应UB/技能1/技能2/EX技能
        public Dictionary<int, int> playLoveDic = new Dictionary<int, int>();
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Calc.Unlock6Item unlock_rarity_6_item;
        public int uniqueEqLv;//专武等级
        public int uniqueEq2Lv = -1;//专武2等级
        public int connectRank;
        public int connectRankLimit;
        public bool uniqueEqPlus = false; // SP+
        public bool uniqueEq2Plus = false; // SP+
        public int[] exEquip = new int[] { 0, 0, 0 };
        public int[] exEquipLevel = new int[] { 0, 0, 0 };
        public int[] exEquipExceedRank = new int[3];
        public int ExceedRank(int slot) => exEquipExceedRank != null && slot >= 0 && slot < exEquipExceedRank.Length
            ? Math.Max(0, Math.Min(5, exEquipExceedRank[slot])) : 0;
        public Dictionary<int, int[]> exEquipSubs = new Dictionary<int, int[]>        
        {
            { 0, new int[] { 0, 0, 0, 0, 0, 0, 0, 0 } },
            { 1, new int[] { 0, 0, 0, 0, 0, 0, 0, 0 } },
            { 2, new int[] { 0, 0, 0, 0, 0, 0, 0, 0 } }
        };

        [JsonIgnore]
        public string name;
        public int love2 => playLoveDic == null ? 0 : playLoveDic.TryGetValue(unitId, out var val) ? val : 0;
        private int _prefabId;
        public const int JitaUnitId = 105701;
        public const int JitaSixStarBattlePrefabId = 170301;
        public const int JitaSixStarIconId = 105761;

        public int PrefabId
        {
            get => GetBattlePrefabId(unitId, rarity, _prefabId);
            set => _prefabId = NormalizeStoredBattlePrefabId(unitId, rarity, value);
        }

        public static int GetBattlePrefabId(int unitId, int rarity, int prefabId)
        {
            if (unitId == JitaUnitId)
            {
                if (rarity == 6 && (prefabId == 0 || prefabId == unitId || prefabId == JitaSixStarBattlePrefabId))
                    return JitaSixStarBattlePrefabId;
                if (rarity != 6 && prefabId == JitaSixStarBattlePrefabId)
                    return unitId;
            }

            return prefabId == 0 ? unitId : prefabId;
        }

        private static int NormalizeStoredBattlePrefabId(int unitId, int rarity, int prefabId)
        {
            return unitId == JitaUnitId ? GetBattlePrefabId(unitId, rarity, prefabId) : prefabId;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            _prefabId = NormalizeStoredBattlePrefabId(unitId, rarity, _prefabId);
        }

        public static int GetDisplayPrefabId(UnitData data)
        {
            return data.unitId == JitaUnitId && data.rarity == 6 ? data.unitId : data.PrefabId;
        }
        public void SetDefaultLoveDict()
        {
            if (playLoveDic != null && playLoveDic.ContainsKey(unitId)) return;
            playLoveDic = new Dictionary<int, int>();
            if (!MainManager.Instance.UnitStoryEffectDic.ContainsKey(unitId)) return;
            List<int> effectUnitList = MainManager.Instance.UnitStoryEffectDic[unitId];
            foreach (var unit in effectUnitList)
            {
                playLoveDic.Add(unit, 0);
            }
        }

        public UnitData()
        {
        }
        public UnitData(int id)
        {
            unitId = id;
        }
        public UnitData(int id, int rarity)
        {
            unitId = id;
            if (rarity >= 1 && rarity <= 6)
                this.rarity = rarity;
            else
                this.rarity = 1;
        }
        public UnitData(int id, int rarity, int prefabId)
        {
            unitId = id;
            this.rarity = rarity;
            PrefabId = prefabId;
        }
        /// <summary>
        /// 召唤物使用，技能等级随召唤物等级
        /// </summary>
        /// <param name="id"></param>
        /// <param name="lv"></param>
        /// <param name="ra"></param>
        /// <param name="rank"></param>
        public UnitData(int id, int lv, int ra, int rank)
        {
            unitId = id;
            level = lv;
            rarity = ra;
            this.rank = rank;
            skillLevel = new int[4] { lv, lv, lv, lv };
        }

        public UnitData(int id, int lv, int ra, int lov, int rank, int[] eqlv, int[] sklv, Dictionary<int, int> playLoveDic = null, int uniqueeqlv = 0, int uniqueeq2lv = -1, bool uniqueEqPlus = false, bool uniqueEq2Plus = false, int connectRank = 0, int connectRankLimit = 0)
        {
            unitId = id;
            level = lv;
            rarity = ra;
            //love = lov;
            this.rank = rank;
            equipLevel = eqlv;
            skillLevel = sklv;
            if (playLoveDic != null)
            {
                this.playLoveDic = new Dictionary<int, int>();
                foreach (KeyValuePair<int, int> keyValuePair in playLoveDic)
                {
                    this.playLoveDic.Add(keyValuePair.Key, keyValuePair.Value);
                }
            }
            uniqueEqLv = uniqueeqlv;
            uniqueEq2Lv = uniqueeq2lv;
            this.uniqueEqPlus = uniqueEqPlus;
            this.uniqueEq2Plus = uniqueEq2Plus;
            this.connectRank = connectRank;
            this.connectRankLimit = connectRankLimit;
        }

        public void SetMaxLove()
        {
            if (MainManager.Instance.UnitStoryEffectDic2.TryGetValue(unitId, out var effectUnitList))
            {
                foreach (int effectUnitId in effectUnitList)
                {
                    if (MainManager.Instance.UnitStoryEffectDic2.ContainsKey(effectUnitId) &&
                        MainManager.Instance.UnitRarityDic.TryGetValue(effectUnitId, out var unitRarityData))
                    {
                        playLoveDic[effectUnitId] = unitRarityData.GetMaxLoveLevel();
                    }
                }
            }
        }

        public void ClampLevel(int maxLevel)
        {
            level = Math.Max(1, Math.Min(level, maxLevel));
            for (int i = 0; i < skillLevel.Length; i++)
            {
                skillLevel[i] = Math.Min(skillLevel[i], level);
            }
        }

        public int GetConnectRankLimit()
        {
            return connectRankLimit > 0
                ? connectRankLimit
                : Math.Max(0, ConnectRankTempData.Instance.GetDefaultConnectRankLimit());
        }

        public bool CanEquipUniqueEqPlus()
        {
            return rank >= 7
                && connectRank >= 6
                && MainManager.Instance.JudgeWeatherAllowUniqueEq(unitId)
                && uniqueEqLv > 0
                && MainManager.Instance.UnitRarityDic.TryGetValue(unitId, out var unitRarityData)
                && unitRarityData.GetSkillData(rarity)?.skill_1_rev > 0;
        }

        /*
        battle_mode: 0-会战, 1-普通, 2-jjc
        */
        public void SetMax(int battle_mode = 0, bool ex_equip_full = true, bool equip_second_full = false)
        {
            if (MainManager.Instance.UnitRarityDic.TryGetValue(unitId, out UnitRarityData un))
            {
                PlayerSetting playerSetting = MainManager.Instance.PlayerSetting;
                connectRankLimit = GetConnectRankLimit();
                connectRank = connectRankLimit;
                // Automatic training follows released bonuses. Manual input still uses the editor's limits.
                var ranks = ConnectRankTempData.Instance;
                int bonusLevel = ranks.GetConnectRankBonusLevel(connectRank);
                var bonuses = bonusLevel > 0 ? ranks.CreateRankBonusDictionary(bonusLevel) : null;
                int playerLevel = MainManager.Instance.GetLevelMax(battle_mode);
                if ((battle_mode != 0 || playerSetting.enableGuildLevelBonus) && bonuses != null &&
                    bonuses.TryGetValue(ConnectRankDefine.eBonusType.UNIT_LEVEL_LIMIT_EXCEED, out var cap))
                    playerLevel = unchecked(playerLevel + Convert.ToInt32(cap.PrimaryValue));
                level = playerLevel;
                skillLevel[0] = playerLevel;
                skillLevel[1] = playerLevel;
                skillLevel[2] = playerLevel;
                skillLevel[3] = playerLevel;
                //love = GetMaxRarity() == 6 ? 12 : 8;
                rarity = GetMaxRarity();
                rank = playerSetting.GetMaxRank() - (equip_second_full ? 1 : 0);
                for (int i = 0; i < 6; i++)
                {
                    if (!equip_second_full && playerSetting.GetEquipmentIsAble()[i])
                    {
                        int equipmentID = un.GetRankEquipments(rank)[i];
                        if (MainManager.Instance.EquipmentDic.ContainsKey(equipmentID))
                            equipLevel[i] = MainManager.Instance.EquipmentDic[equipmentID].GetMaxLevel();
                        else
                            equipLevel[i] = -1;
                    }
                    else
                    {
                        equipLevel[i] = -1;
                    }
                }

                uniqueEqLv = MainManager.Instance.JudgeWeatherAllowUniqueEq(unitId) ? playerSetting.maxUniqueEqLv : -1;
                uniqueEq2Lv = MainManager.Instance.JudgeWeatherAllowUniqueEq2(unitId) ? 5 : -1;
                uniqueEqPlus = rank >= 7 && rarity >= 5 && uniqueEqLv > 0 &&
                    uniqueEqLv >= MainManager.Instance.UniqueEqLevelLimit &&
                    un.GetSkillData(rarity)?.skill_1_rev > 0 &&
                    bonuses != null && bonuses.ContainsKey(ConnectRankDefine.eBonusType.UNLOCK_EX_UNIQUE_EQUIPMENT_1) &&
                    ConnectRankTempData.IsExUniqueEquipment1Released(unitId);
                MainManager.Instance.UnitExEquips.TryGetValue(unitId, out var temp);
                if (ex_equip_full) exEquipExceedRank = new int[3];
                //会战ex装备
                if (battle_mode == 0 && ex_equip_full)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var validEquip = temp[i]
                            .Where(e => e.Value.clan_battle_equip_flag && e.Value.rarity == 3)
                            .FirstOrDefault();

                        exEquip[i] = validEquip.Value != null ? validEquip.Key : 0;
                        if (validEquip.Value != null)
                        {
                            exEquipLevel[i] = 5;
                        }
                    }
                }
                else if (battle_mode != 0 && ex_equip_full)
                {
                    
                    var equipSource = (battle_mode == 2 &&
                                      playerSetting.UnitExEquipDefault.TryGetValue(unitId, out int[] unitDefaultExEquip))
                                      ? unitDefaultExEquip
                                      : null;

                    if (equipSource != null)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            int equipId = equipSource.Length > i ? equipSource[i] : 0;
                            if (equipId == 0) continue;
                            if (temp == null || temp.Length <= i || !temp[i].ContainsKey(equipId))
                            {
                                equipSource = null;
                                break;
                            }
                        }
                    }

                    if (equipSource != null)
                    {
                        // jjc装备
                        for (int i = 0; i < 3; i++)
                        {
                            exEquip[i] = equipSource[i];
                            var selected = exEquip[i] == 0 ? null : temp[i][exEquip[i]];
                            exEquipLevel[i] = selected?.levelMax ?? 0;
                            exEquipExceedRank[i] = selected?.exceedStatus != null ? selected.SliderMax : 0;
                            //彩装
                            if (exEquip[i] / 100 % 10 == 5)
                            {
                                // 角色专属词条
                                if (playerSetting.TryGetUnitExEquipSubsDefault(unitId, exEquip[i], out var defaultExEquipSubs))
                                {
                                    exEquipSubs[i] = defaultExEquipSubs;
                                }
                                // 其余彩装词条，武器防具满贯，饰品攻击
                                else if (temp != null && temp.Length > i && temp[i].TryGetValue(exEquip[i], out var exEquipData))
                                {
                                    int typeIndex = 0;
                                    var statusKeys = exEquipData.status.Keys.ToList();
                                    for (int index = 0; index < statusKeys.Count; index++)
                                    {
                                        var key = statusKeys[index];
                                        bool isAtkType = key == eParamType.MAGIC_ATK || key == eParamType.ATK;
                                        bool isPenetrateType = key == eParamType.PHYSICAL_PENETRATE || key == eParamType.MAGIC_PENETRATE;

                                        if ((exEquipData.category > 300 && isAtkType) || (exEquipData.category <= 300 && isPenetrateType))
                                        {
                                            typeIndex = index;
                                            break;
                                        }
                                    }
                                    exEquipSubs[i] = new int[] { typeIndex, 4, typeIndex, 4, typeIndex, 4, typeIndex, 4 };
                                }
                                else
                                {
                                    // 如果无法获取装备数据，使用默认满贯配置
                                    exEquipSubs[i] = new int[] { 5, 4, 5, 4, 5, 4, 5, 4 };
                                }
                            }
                        }
                    }
                    else
                    {
                        // 使用拉满装备
                        for (int i = 0; i < 3; i++)
                        {
                            var validEquip = temp[i]
                                .Where(e => e.Value.ex_equipment_id != 0 &&
                                            playerSetting.ExEquipDefault.ContainsKey(e.Value.category) &&
                                            playerSetting.ExEquipDefault[e.Value.category] == e.Key)
                                .FirstOrDefault();

                            exEquip[i] = validEquip.Value != null ? validEquip.Key : 0;
                            var selected = exEquip[i] == 0 ? null : temp[i][exEquip[i]];
                            exEquipLevel[i] = selected?.levelMax ?? 0;
                            exEquipExceedRank[i] = selected?.exceedStatus != null ? selected.SliderMax : 0;
                        }
                    }
                }
                else if (ex_equip_full)
                {
                    exEquip = new int[] { 0, 0, 0 };
                }
            }
            else
            {
                Debug.LogError("未找到" + unitId + "的对应角色数据！");
            }
        }
        public int GetMaxRarity()
        {
            if (MainManager.Instance.PlayerSetting.allowRarity6 && MainManager.Instance.UnitRarityDic.TryGetValue(unitId, out var data))
            {
                return data.GetMaxRarity();
            }
            return 5;
        }
        /// <summary>
        /// 深度复制当前类
        /// </summary>
        /// <returns></returns>
        public UnitData Copy()
        {
            return new UnitData(unitId, level, rarity, love, rank, equipLevel, skillLevel, playLoveDic, uniqueEqLv, uniqueEq2Lv, uniqueEqPlus, uniqueEq2Plus, connectRank, connectRankLimit)
            {
                exEquip = this.exEquip?.ToArray(),
                exEquipLevel = this.exEquipLevel?.ToArray(),
                exEquipExceedRank = new[] { ExceedRank(0), ExceedRank(1), ExceedRank(2) },
                exEquipSubs = this.exEquipSubs?.ToDictionary(kv => kv.Key, kv => kv.Value?.ToArray()),
                unlock_rarity_6_item = unlock_rarity_6_item?.Clone()
            };
        }

        public UnitData Clone()
        {
            return new UnitData
            {
                enemyid = this.enemyid,
                _unitId = this._unitId,
                level = this.level,
                rarity = this.rarity,
                rank = this.rank,
                equipLevel = this.equipLevel?.ToArray(),
                skillLevel = this.skillLevel?.ToArray(),
                playLoveDic = this.playLoveDic != null ? new Dictionary<int, int>(this.playLoveDic) : null,
                unlock_rarity_6_item = this.unlock_rarity_6_item?.Clone(),
                uniqueEqLv = this.uniqueEqLv,
                uniqueEq2Lv = this.uniqueEq2Lv,
                connectRank = this.connectRank,
                connectRankLimit = this.connectRankLimit,
                uniqueEqPlus = this.uniqueEqPlus,
                uniqueEq2Plus = this.uniqueEq2Plus,
                exEquip = this.exEquip?.ToArray(),
                exEquipLevel = this.exEquipLevel?.ToArray(),
                exEquipExceedRank = new[] { ExceedRank(0), ExceedRank(1), ExceedRank(2) },
                exEquipSubs = this.exEquipSubs?.ToDictionary(kv => kv.Key, kv => kv.Value?.ToArray()),
                name = this.name,
                _prefabId = this._prefabId
            };
        }
        /// <summary>
        /// 比较相同角色是否有所提升
        /// </summary>
        /// <param name="old"></param>
        /// <returns></returns>
        public bool CompairIsUp(UnitData old)
        {
            if (unitId != old.unitId)
            {
                Debug.LogError("不能比较不同的角色！");
                return false;
            }
            if (level > old.level) { return true; }
            if (rank > old.rank) { return true; }
            if (rank == old.rank)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (equipLevel[i] > old.equipLevel[i])
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        public List<int> GetRequiredEquipment(UnitData old)
        {
            if (unitId != old.unitId)
            {
                Debug.LogError("不能比较不同的角色！");
                return new List<int>();
            }
            UnitRarityData rarityData = MainManager.Instance.UnitRarityDic[unitId];
            List<int> equipList = new List<int>();
            if (old.rank < rank)
            {
                for (int k = 0; k < 6; k++)
                {
                    if (old.equipLevel[k] < 0)
                    {
                        equipList.Add(rarityData.GetRankEquipments(old.rank)[k]);
                    }
                }
                for (int i = old.rank + 1; i < rank; i++)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        equipList.Add(rarityData.GetRankEquipments(i)[k]);
                    }
                }
            }
            for (int k = 0; k < 6; k++)
            {
                if (equipLevel[k] >= 0)
                {
                    if (old.rank < rank || old.equipLevel[k] < 0)
                    {
                        equipList.Add(rarityData.GetRankEquipments(rank)[k]);
                    }
                }
            }
            return equipList;
        }

        public string GetUnitName()
        {
            if (!string.IsNullOrEmpty(name)) { return name; }
            return name = MainManager.Instance.GetUnitNickName(unitId);
        }

        public string GetUnitNameInternal()
        {
            if (MainManager.Instance.UnitName_cn.TryGetValue(unitId, out string name0))
            {
                return name0;
            }
            return MainManager.Instance.UnitRarityDic[unitId].unitName;
        }
        public string GetNicName()
        {
            return MainManager.Instance.GetUnitNickName(unitId);
        }
        public string GetRankDescribe()
        {
            string result = "R" + rank + "-";
            int count = 0;
            bool special = false;
            for (int i = 0; i < equipLevel.Length; i++)
            {
                if (equipLevel[i] == 5)
                    count++;
                else if (equipLevel[i] > 0)
                    special = true;
            }
            result += count;
            if (special)
                result += "*";
            // if (uniqueEqLv > 0)
            //     result += "(" + uniqueEqLv + ")";
            return result;
        }
        public string GetUniqueEqLvDescribe()
        {
            string result = "无";
            if (uniqueEqLv > 0)
                result = uniqueEqLv.ToString();
            return result;
        }

        public string GetUniqueEq2LvDescribe()
        {
            string result = "无";
            if (uniqueEq2Lv >= 0)
                result = uniqueEq2Lv.ToString();
            return result;
        }
        public string GetUniqueEqsDescribe()
        {
            string result = GetUniqueEqLvDescribe();

            if (uniqueEq2Lv >= 0)
            {
                result += " / " + GetUniqueEq2LvDescribe();
            }

            return result;
        }
        public string GetExEquipDescribe()
        {
            var result = new List<string>();
            for (int i = 0; i < exEquip.Length; i++)
            {
                int currentEquip = exEquip[i];
                int currentLevel = exEquipLevel[i];
                string exEquipStr = currentEquip.ToString();
                string value = currentEquip == 0 ? "-" :
                    (exEquipStr.Length >= 3 && exEquipStr[^3] == '5' ? $"R{ExceedRank(i)}" :
                    (exEquipStr.Length >= 3 && exEquipStr[^3] == '4' ? $"P{currentLevel}" :
                    (exEquipStr.Length >= 3 && exEquipStr[^3] == '3' ? $"G{currentLevel}" :
                    (exEquipStr.Length >= 3 && exEquipStr[^3] == '2' ? $"S{currentLevel}" : "-"))));
                result.Add(value);
            }
            return string.Join("/", result);
        }
        public string GetExEquipName(int equipIndex)
        {
            if (equipIndex < 0 || equipIndex >= exEquip.Length)
                return "";

            int equip_id = exEquip[equipIndex];

            // 尝试从中文名称缓存中获取装备名称，如果找不到则使用默认名称
            if (MainManager.Instance.UnitExEquips.TryGetValue(unitId, out var equipDataArray) &&
                equipDataArray.Length > equipIndex &&
                equipDataArray[equipIndex].ContainsKey(equip_id))
            {
                var data = equipDataArray[equipIndex][equip_id];
                var name = MainManager.Instance.databaseCache.exEquipmentName_cn.TryGetValue(equip_id, out var cnName) ? cnName : data.name;
                return name;
            }

            // 如果以上方式获取不到，则返回空字符串或默认值
            return "";
        }
        public string GetLevelDescribe()
        {
            string result = "" + level;
            bool special = false;
            foreach (int lv in skillLevel)
                if (lv != level)
                    special = true;
            if (special)
                result += "*";
            return result;
        }
        public int[] GetEvlotionSkillLv()
        {
            int[] li = new int[3] { 0, 0, 0 };
            if (rarity == 6)
                li[0] = skillLevel[0];
            if (uniqueEqLv > 0)
                li[1] = skillLevel[1];
            if (uniqueEq2Lv >= 0)
                li[2] = skillLevel[2];

            return li;
        }

        public int[] GetRevlotionSkillLv()
        {
            int[] li = new int[3] { 0, 0, 0 };
            if (uniqueEqPlus)
            {
                li[1] = skillLevel[1];
            }
            if (uniqueEq2Plus)
            {
                li[2] = skillLevel[2];
            }
            return li;
        }

        public new long GetHashCode()
        {
            unchecked
            {
                long hashCode = enemyid;
                hashCode = (hashCode * 397) ^ _unitId;
                hashCode = (hashCode * 397) ^ level;
                hashCode = (hashCode * 397) ^ rarity;
                hashCode = (hashCode * 397) ^ rank;
                hashCode = (hashCode * 397) ^ equipLevel[0];
                hashCode = (hashCode * 397) ^ equipLevel[1];
                hashCode = (hashCode * 397) ^ equipLevel[2];
                hashCode = (hashCode * 397) ^ equipLevel[3];
                hashCode = (hashCode * 397) ^ equipLevel[4];
                hashCode = (hashCode * 397) ^ equipLevel[5];
                hashCode = (hashCode * 397) ^ skillLevel[0];
                hashCode = (hashCode * 397) ^ skillLevel[1];
                hashCode = (hashCode * 397) ^ skillLevel[2];
                hashCode = (hashCode * 397) ^ skillLevel[3];
                if (rarity == 5 && unlock_rarity_6_item != null)
                {
                    hashCode = (hashCode * 397) ^ unlock_rarity_6_item.slot_1;
                    hashCode = (hashCode * 397) ^ unlock_rarity_6_item.slot_2;
                    hashCode = (hashCode * 397) ^ unlock_rarity_6_item.slot_3;
                }
                hashCode = (hashCode * 397) ^ uniqueEqLv;
                hashCode = (hashCode * 397) ^ uniqueEq2Lv;
                hashCode = (hashCode * 397) ^ connectRank;
                hashCode = (hashCode * 397) ^ connectRankLimit;
                hashCode = (hashCode * 397) ^ (uniqueEqPlus ? 1 : 0);
                hashCode = (hashCode * 397) ^ (uniqueEq2Plus ? 1 : 0);
                hashCode = (hashCode * 397) ^ exEquip[0];
                hashCode = (hashCode * 397) ^ exEquip[1];
                hashCode = (hashCode * 397) ^ exEquip[2];
                hashCode = (hashCode * 397) ^ exEquipLevel[0];
                hashCode = (hashCode * 397) ^ exEquipLevel[1];
                hashCode = (hashCode * 397) ^ exEquipLevel[2];
                for (int slot = 0; slot < 3; ++slot) hashCode = (hashCode * 397) ^ ExceedRank(slot);
                foreach (var unit in playLoveDic.Keys.OrderBy(x => x))
                    hashCode = (hashCode * 397) ^ playLoveDic[unit];
                return hashCode;
            }
        }

        public string TalentLevelDescribe()
        {
            List<int> talentIds = MainManager.Instance.GetTalentIds(this.unitId);
            if (talentIds.Count == 0)
                return "无";
            string talentType = talentIds[0] switch
            {
                1 => "火",
                2 => "水",
                3 => "风",
                4 => "光",
                5 => "暗",
                _ => "无"
            };
            string level = MainManager.Instance.TeamEnhanceData.GetTalentLevel(talentIds[0]).ToString();
            return string.IsNullOrEmpty(talentType) ? level : $"{talentType}{level}";
        }
        public string RoleMasteryDescribe()
        {
            // 获取unit_role_id
            int unit_role_id = MainManager.Instance.UnitRoleDataDic[unitId].unit_role_id;

            // 根据unit_role_id获取所有的masteryId
            var masteryDataList = MainManager.Instance.UnitRoleMasteryIdDic.Values
                .Where(data => data.unit_role_id == unit_role_id)
                .OrderBy(data => data.slot_id)
                .ToList();

            // 获取玩家组的数据
            var playerGroup = GuildManager.Instance?.SettingData?.GetCurrentPlayerGroup();
            if (playerGroup?.roleMastery == null || masteryDataList.Count == 0)
            {
                return "0-0/0-0\n0-0/0-0";
            }

            // 构建结果字符串
            string[] lines = new string[2];
            for (int line = 0; line < 2; line++)
            {
                string lineStr = "";
                for (int col = 0; col < 2; col++)
                {
                    int index = line * 2 + col;
                    if (index < masteryDataList.Count)
                    {
                        int masteryId = masteryDataList[index].mastery_id;
                        var (slotLevel, enhanceLevel) = playerGroup.roleMastery.TryGetValue(masteryId, out var value) ? value : (0, 0);
                        lineStr += $"{slotLevel}-{enhanceLevel}";
                    }
                    else
                    {
                        lineStr += "0-0";
                    }

                    if (col == 0)
                    {
                        lineStr += "/";
                    }
                }
                lines[line] = lineStr;
            }

            return string.Join("\n", lines);
        }
    }
    /// <summary>
    /// 角色的RANK数据，对应数据库中的unit_promotion_status表和unit_promotion表%
    /// </summary>
    [Serializable]
    public class UnitRankData
    {
        public List<int[]> rankEquipments = new List<int[]>();
        public List<double[]> datas = new List<double[]>();

        public UnitRankData() { }
        public UnitRankData(List<int[]> eq, List<double[]> datas)
        {
            rankEquipments = eq;
            this.datas = datas;
        }
        public UnitRankData(string data)
        {
            string[] data0 = data.Split('%');
            rankEquipments = JsonConvert.DeserializeObject<List<int[]>>(data0[0]);
            List<string> datastr = JsonConvert.DeserializeObject<List<string>>(data0[1]);
            datas = new List<double[]>();
            foreach (string s in datastr)
            {
                datas.Add(JsonConvert.DeserializeObject<double[]>(s));
            }
        }
        public override string ToString()
        {
            List<string> de = new List<string>();
            foreach (var promotion in datas)
            {
                de.Add(JsonConvert.SerializeObject(promotion));
            }
            return JsonConvert.SerializeObject(rankEquipments) + "%" + JsonConvert.SerializeObject(de);
        }
    }
    /// <summary>
    /// 角色技能数据，对应数据库中的unit_skill_data表和unit_attack_pattern表?
    /// </summary>
    [Serializable]
    public class UnitSkillData
    {
        public int UB;
        public int UB_ev;
        public int skill_1;
        public int skill_1_ev;
        public int skill_1_rev;
        public int skill_2;
        public int skill_2_ev;
        public int skill_2_rev;
        public int skill_3;
        public int skill_4;
        public int skill_5;
        public int skill_6;
        public int skill_7;
        public int skill_8;
        public int skill_9;
        public int skill_10;

        public int EXskill;
        public int EXskill_ev;
        public int EXskill_2;
        public int EXskill_ev2;
        public int EXskill_3;
        public int EXskill_ev3;
        public int EXskill_4;
        public int EXskill_ev4;
        public int EXskill_5;
        public int EXskill_ev5;

        public int SPskill_1;
        public int SPskill_2;
        public int SPskill_3;
        public int SPskill_4;
        public int SPskill_5;
        public int SPskill_1_ev;
        public int SPskill_1_rev;
        public int SPskill_2_ev;
        public int SPskill_2_rev;

        public int SPUB;


        public int loopStart;
        public int loopEnd;
        public int[] atkPatterns;//长度为20
        /// <summary>
        /// 不要用这个构造函数！
        /// </summary>
        public UnitSkillData() { }
        /// <summary>
        /// 角色技能构造函数
        /// </summary>
        /// <param name="skills">数组长度为10</param>
        /// <param name="atkpatterns">数组长度20</param>
        public UnitSkillData(int[] skills, int a, int b, int[] atkpatterns)
        {
            UB = skills[0];
            UB_ev = skills[1];
            skill_1 = skills[2];
            skill_1_ev = skills[3];
            skill_2 = skills[4];
            skill_2_ev = skills[5];
            EXskill = skills[6];
            EXskill_ev = skills[7];
            SPskill_1 = skills[8];
            SPskill_2 = skills[9];
            loopStart = a;
            loopEnd = b;
            atkPatterns = atkpatterns;
        }
        /*public UnitSkillData(string data)
        {
            string[] skills = data.Split('?');
            UB = int.Parse(skills[0]);
            UB_ev = int.Parse(skills[1]);
            skill_1 = int.Parse(skills[2]);
            skill_1_ev = int.Parse(skills[3]);
            skill_2 = int.Parse(skills[4]);
            skill_2_ev = int.Parse(skills[5]);
            EXskill = int.Parse(skills[6]);
            EXskill_ev = int.Parse(skills[7]);
            SPskill_1 = int.Parse(skills[8]);
            SPskill_2 = int.Parse(skills[9]);
            loopStart = int.Parse(skills[10]);
            loopEnd = int.Parse(skills[11]);
            atkPatterns = JsonConvert.DeserializeObject<int[]>(skills[12]);
        }*/
        /// <summary>
        /// 获取技能列表
        /// </summary>
        /// <param name="rarity">星级（5*开ex+，6*开ub+）</param>
        /// <param name="isUnitEquip">是否开专武</param>
        /// <returns>返回一个长度为4的数组，对应UB,SKILL1,SKILL2,EXSKILL的skillid</returns>
        public int[] GetSkillList(UnitData unitData = null)
        {
            if (unitData == null)
            {
                unitData = new UnitData(0, 5, 5, 5);
            }
            int rarity = unitData.rarity;
            bool isUnitEquip = unitData.uniqueEqLv > 0;
            bool isUnitEquip2 = unitData.uniqueEq2Lv >= 0;
            bool isUnitEquipPlus = unitData.uniqueEqPlus;
            bool isUnitEquip2Plus = unitData.uniqueEq2Plus;
            List<int> skills = new List<int> { UB, skill_1, skill_2, EXskill };

            if (rarity >= 5) { skills[3] = EXskill_ev; }
            if (rarity == 6 && UB_ev != 0) { skills[0] = UB_ev; }
            if (isUnitEquipPlus && skill_1_rev != 0)
            {
                skills[1] = skill_1_rev;
            }
            else if (isUnitEquip)
            {
                skills[1] = skill_1_ev == 0 ? skills[1] : skill_1_ev;
            }
            if (isUnitEquip2)
            {
                skills[2] = skill_2_ev == 0 ? skills[2] : skill_2_ev;
            }

            int sp1 = SPskill_1;
            if (SPskill_1_rev != 0 && skill_1_rev != 0 && isUnitEquipPlus && unitData.skillLevel[1] != 0)
                sp1 = SPskill_1_rev;
            else if (SPskill_1_ev != 0 && skill_1_ev != 0 && isUnitEquip && unitData.skillLevel[1] != 0)
                sp1 = SPskill_1_ev;
            int sp2 = SPskill_2;
            if (SPskill_2_rev != 0 && skill_2_rev != 0 && isUnitEquip2Plus && unitData.skillLevel[2] != 0)
                sp2 = SPskill_2_rev;
            else if (SPskill_2_ev != 0 && skill_2_ev != 0 && isUnitEquip2 && unitData.skillLevel[2] != 0)
                sp2 = SPskill_2_ev;
            if (sp1 > 0) skills.Add(sp1);
            if (sp2 > 0) skills.Add(sp2);

            return skills.ToArray();
        }
        public int[] GetFullSkillList()
        {
            int[] li = new int[8] { UB, skill_1, skill_2, EXskill, UB_ev, skill_1_ev, skill_2_ev, EXskill_ev };
            return li;
        }
        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
    }
    /// <summary>
    /// 所有的技能数据，对应数据库中的skill_data表@
    /// </summary>
    [Serializable]
    public class SkillData : IOverride2<SkillData>
    {
        public int skillid;
        public string name = "空技能";
        public int type;
        public int areawidth;
        public double casttime;
        [JsonRequired] // 旧缓存缺少冷却时间，需要从技能表重建。
        public double boss_ub_cool_time;
        public int[] skillactions = new int[20] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };//长度为20
        public int[] dependactions = new int[20] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };//长度为20
        public string describes = "";
        public int icon;
        public static string[] num = new string[20] { "①", "②", "③", "④", "⑤", "⑥", "⑦", "⑧", "⑨", "⑩", "⑪", "⑫", "⑬", "⑭", "⑮", "⑯", "⑰", "⑱", "⑲", "⑳" };
        /// <summary>
        /// 不要用这个构造函数！
        /// </summary>
        public SkillData() { }
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="id"></param>
        /// <param name="name"></param>
        /// <param name="ty"></param>
        /// <param name="area"></param>
        /// <param name="time"></param>
        /// <param name="bossUbCoolTime">Boss UB 冷却秒数</param>
        /// <param name="actions">长度为20</param>
        /// <param name="deactions">长度为20</param>
        /// <param name="des"></param>
        /// <param name="ir">图标</param>
        public SkillData(int id, string name, int ty, int area, double time, double bossUbCoolTime,
            int[] actions, int[] deactions, string des, int ir)
        {
            skillid = id;
            this.name = name;
            type = ty;
            areawidth = area;
            casttime = time;
            boss_ub_cool_time = bossUbCoolTime;
            skillactions = actions;
            dependactions = deactions;
            describes = des;
            icon = ir;
        }
        public SkillData(string data)
        {
            string[] data0 = data.Split('@');
            skillid = int.Parse(data0[0]);
            name = data0[1];
            type = int.Parse(data0[2]);
            areawidth = int.Parse(data0[3]);
            casttime = double.Parse(data0[4]);
            boss_ub_cool_time = data0.Length > 9 ? double.Parse(data0[9]) : 0d;
            skillactions = JsonConvert.DeserializeObject<int[]>(data0[5]);
            dependactions = JsonConvert.DeserializeObject<int[]>(data0[6]);
            describes = data0[7];
            icon = int.Parse(data0[8]);
        }
        /// <summary>
        /// 获取技能描述文字
        /// </summary>
        /// <param name="lv">技能等级</param>
        /// <returns>描述字符串</returns>
        public string GetSkillDetails(int pos, UnitData data)
        {
            float atk = MainManager.Instance.UnitRarityDic[data.unitId].GetAtk(data);
            return GetSkillDetails(data.skillLevel[pos], atk, false);
        }

        public string GetSkillDetailsEnemy(int lv, float atk)
        {
            return GetSkillDetails(lv, atk, true);
        }

        private string GetSkillDetails(int level, float atk, bool isEnemy)
        {
            int[] parents = dependactions ?? Array.Empty<int>();
            var context = new ActionDescriptionContext(skillactions.Select((actionId, slot) =>
                (actionId, slot < parents.Length ? parents[slot] : 0)));
            string detail = "释放时间：" + casttime + "s\n";
            for (int slot = 0; slot < skillactions.Length; slot++)
            {
                int actionId = skillactions[slot];
                if (actionId == 0)
                    continue;

                int parentId = slot < parents.Length ? parents[slot] : 0;
                string actionDetail = MainManager.Instance.SkillActionDic[actionId].GetDetail(level, atk, parentId, context, isEnemy);
                if (!string.IsNullOrEmpty(actionDetail))
                    detail += num[slot] + actionDetail + "\n";
            }
            return detail;
        }

        public void Override2With(SkillData other)
        {
            other.name = name;
            other.describes = describes;
        }

        public override string ToString()
        {
            string[] da = new string[10]
            {
            skillid+"",name,
            type+"",areawidth+"",
            casttime.ToString("R"),JsonConvert.SerializeObject(skillactions),
            JsonConvert.SerializeObject(dependactions),describes,
            icon+"",boss_ub_cool_time.ToString("R")
            };
            return string.Join("@", da);
        }

    }
    /// <summary>
    /// 所有技能基础数据，对应数据库中的skill_action表#
    /// </summary>
    [Serializable]
    public class SkillAction : IOverride2<SkillAction>
    {
        public int actionid;
        public int classid;//1或2，一般为1，只有yls为2
        public int type;//18到92
        public int[] details;//长度为3
        public double[] values;//长度为7
        public int target_assigment;//对方-1，己方-2，所有-3，未知-0 OTHER_SIDE=1,OWNER_SIDE=2,ALL=3 eTargetAssignment
        public int target_area;//FRONT=1,FRONT_AND_BACK=2,ALL=3  DirectionType
        public int target_range;//-1到4320以及9999
        public int target_type;//排序优先度（枚举PirorityPattern)
        public int target_number;//目标优先顺序，0-第一，1-第二……
        public int target_count;//目标数量
        public string description = "";//小技能描述
        public string levelupdes = "";//小技能升级描述
        public static string[] skillTypeName = new string[94]
            {"?","ATTACK","MOVE","KNOCK","HEAL","CURE","BARRIER","REFLEXIVE","CHANGE_SPEED","SLIP_DAMAGE",//10
        "BUFF_DEBUFF","CHARM","BLIND","SILENCE","MODE_CHANGE","SUMMON","CHARGE_ENERGY","TRIGER","DAMAGE_CHANGE","CHARGE","DECOY",//20
        "NO_DAMAGE","CHANGE_PATTERN","IF_FOR_CHILDREN","REVIVAL","CONTINUOUS_ATTACK","GIVE_VALUE_AS_ADDITIVE","GIVE_VALUE_AS_MULTIPLE",//27
        "IF_FOR_ALL","SEARCH_AREA_CHANGE","DESTROY","CONTINUOUS_ATTACK_NEARBY","ENCHANT_LIFE_STEAL","ENCHANT_STRIKE_BACK",//33
        "ACCUMULATIVE_DAMAGE","SEAL","ATTACK_FIELD","HEAL_FIELD","CHANGE_PARAMETER_FIELD","ABNORMAL_STATE_FIELD","KETSUBAN",//40
        "UB_CHANGE_TIME","LOOP_TRIGGER","IF_HAS_TARGET","WAVE_START_IDLE","SKILL_EXEC_COUNT","RATIO_DAMAGE","UPPER_LIMIT_ATTACK",//47
        "REGENERATION","BUFF_DEBUFF_CLEAR","LOOP_MOTION_BUFF_DEBUFF","DIVISION","CHANGE_BODY_WIDTH","IF_EXISTS_FIELD_FOR_ALL",//53
        "STEALTH","MOVE_PARTS","COUNT_BLIND","COUNT_DOWN","STOP_FIELD","INHIBIT_HEAL","ATTACK_SEAL",//60
        "FEAR","AWE","LOOP_MOTION_REPEAT","?","?","?","?","?","TOAD","FORCE_HP_CHANGE",//70
        "KNGHT_GUARD","DAMAGE_CUT","LOG_BARRIER","GIVE_VALUE_AS_DIVIDE","?","?","?","?","?","?",//80
        "?","?","?","?","?","?","?","?","?","PASSIVE",//90
        "PASSIVE_INTERMITTENT","?","?"//93
            };
        /// <summary>
        /// 不要用这个构造函数！
        /// </summary>
        public SkillAction() { }
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="id"></param>
        /// <param name="ty"></param>
        /// <param name="de">长度为3</param>
        /// <param name="val">长度为7</param>
        /// <param name="t1"></param>
        /// <param name="t2"></param>
        /// <param name="t3"></param>
        /// <param name="t4"></param>
        /// <param name="t5"></param>
        /// <param name="t6"></param>
        /// <param name="des"></param>
        /// <param name="lvdes"></param>
        public SkillAction(int acid, int id, int ty, int[] de, double[] val, int t1, int t2, int t3, int t4, int t5, int t6, string des, string lvdes)
        {
            actionid = acid;
            classid = id;
            type = ty;
            details = de;
            values = val;
            target_assigment = t1;
            target_area = t2;
            target_range = t3;
            target_type = t4;
            target_number = t5;
            target_count = t6;
            description = des;
            levelupdes = lvdes;
        }
        public SkillAction(string dat)
        {
            string[] data = dat.Split('#');
            actionid = int.Parse(data[12]);
            classid = int.Parse(data[0]);
            type = int.Parse(data[1]);
            details = JsonConvert.DeserializeObject<int[]>(data[2]);
            values = JsonConvert.DeserializeObject<double[]>(data[3]);
            target_assigment = int.Parse(data[4]);
            target_area = int.Parse(data[5]);
            target_range = int.Parse(data[6]);
            target_type = int.Parse(data[7]);
            target_number = int.Parse(data[8]);
            target_count = int.Parse(data[9]);
            description = data[10];
            levelupdes = data[11];
        }
        public string GetTargetDescription()
        {
            if (MainManager.Instance.SkillDataDic.TryGetValue(actionid / 100, out SkillData skillData))
            {
                for (int i = 0; i < skillData.skillactions.Length; i++)
                {
                    if (skillData.skillactions[i] == actionid)
                    {
                        if (skillData.dependactions[i] != 0)
                        {
                            int num = skillData.dependactions[i] % 10;
                            return SkillData.num[num - 1] + "的目标";
                        }
                    }
                }
            }
            return ((DirectionType)target_area).GetDescription() + "范围" + (target_range < 1 ? "普攻范围" : target_range.ToString())
                + "按照" + ((PirorityPattern)target_type).GetDescription() + "排列的从第" + (target_number + 1) + "个开始的" + target_count
                + "个" + ((eTargetAssignment)target_assigment).GetDescription() + "目标";
        }


        /// <summary>
        /// 获取技能片段的详情
        /// </summary>
        /// <param name="skilllevel">技能等级</param>
        /// <param name="atk">角色攻击力（物理/魔法）</param>
        /// <returns>技能详情描述字符串</returns>
        public string GetDetail(int skilllevel, float atk, int depend = 0, ActionDescriptionContext context = null, bool isEnemy = false)
        {
            var param = ActionParameterSerializer.Actions.ActionParameter.type(this.type);
            param.init(isEnemy, actionid, depend, classid, type, details[0],
                details[1], details[2], values[0], values[1], values[2], values[3],
                values[4], values[5], values[6], target_assigment, target_area, target_range,
                target_type, target_number, target_count, context);
            UserSettings.expression = UserSettings.EXPRESSION_VALUE;
            return param.describe(skilllevel, new Property()
            {
                atk = atk,
                magicStr = atk
            });
            /*
            string description_old = this.description;
            if (MainManager.Instance.SkillActionDescribe_cn.ContainsKey(actionid))
            {
                description_old = MainManager.Instance.SkillActionDescribe_cn[actionid];
            }
            string description = description_old == "" ? "" : description_old + "\n";
            string detailstr = "";
            switch (type)
            {
                case 1://(ATTACK)伤害类技能，单体/群体物理/魔法攻击类
                    detailstr = string.Format(description, values[0] + values[1] * skilllevel + values[2] * atk) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级+" + values[2] + "✕ATK";
                    break;
                case 2://(MOVE)
                    detailstr = description + "<color=#002DFF>(" + MoveAction.GetActionDescription(details[0]) + ",目标:" + GetTargetDescription();
                    break;
                case 3://(KNOCK)击退类技能
                    if(details[0] == 1)
                    {
                        detailstr = description + "<color=#002DFF>(将目标沿Y轴以" + values[2] + "的速度击飞" + values[0] + ",再以"
                            + values[3] + "的速度降落至原处";
                    }
                    else
                    {
                        string des_2 = values[0] > 0 ? ("击退目标，击退距离："  + values[0]):( "拉近目标，拉近距离：" + Math.Abs(values[0]));
                        detailstr = description + "<color=#002DFF>(" + des_2 + ",速度：" + values[2] +"，并打断对方技能";
                    }
                    detailstr += "，目标：" + GetTargetDescription();
                    break;
                case 4://(HEAL)治疗类技能，包括单奶和群奶等
                    string detail_heal;
                    if(values[0] == 1)
                    {
                        detail_heal = values[1] + "+" + values[2] + "✕技能等级+" + values[3] + "✕ATK";
                    }
                    else
                    {
                        detail_heal = "回复比例：" + values[1] + "%";
                    }
                    detailstr = string.Format(description, values[1] + values[2] * skilllevel + values[3] * atk) +
                    "<color=#002DFF>(" + detail_heal;
                    break;
                case 5://(CURE)只有一个怪有这个技能
                    detailstr = description +
                    "<color=#002DFF>(未知技能片段[CURE]";
                    break;
                case 6://(BARRIER)物理/魔法伤害无效/吸收盾
                    detailstr = string.Format(description, values[0] + values[1] * skilllevel) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级,持续时间：" + values[2];
                    break;
                case 7://(REFLEXIVE)切换视角
                    detailstr = description +
                    "<color=#002DFF>(切换视角至距离目标 " + values[0] + "处，目标：" + GetTargetDescription();
                    break;
                case 8://(CHANGE_SPEED)加速、敌方行动不能
                    string acdetailname = ((ChangeSpeedAction.eChangeSpeedType)details[0]).GetDescription();
                    switch (details[0])
                    {
                        case 1://敌方行动速度降低
                            detailstr = description +
                            "<color=#002DFF>(" + acdetailname +",降低倍率：" + values[0] + "持续时间：" + values[2];
                            break;
                        case 2://己方行动速度提升
                            detailstr = description +
                            "<color=#002DFF>(" + acdetailname + ",提升倍率：" + values[0] + "持续时间：" + values[2];
                            break;
                        case 3://麻痹
                        case 4://冻结
                        case 5://束缚
                        case 6://???
                        case 8://???
                        case 9://???
                        case 10://???
                        case 11://时停
                        case 7://敌方行动不能
                            detailstr = description +
                            "<color=#002DFF>(" + acdetailname + ",成功率等级：" + skilllevel + "持续时间：" + values[2];
                            break;
                        default:
                            detailstr = description +
                            "<color=#002DFF>(未知异常类buff[" + details[0] + "]";
                            break;

                    }
                    break;
                case 9://(SLIP_DAMAGE)DOT伤害
                    detailstr = string.Format(description, values[0] + values[1] * skilllevel) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级,DOT持续时间：" + values[2];
                    break;
                case 10://(BUFF_DEBUFF)
                    //detail1为BUFF类型，尾数0为BUFF，1为DEBUFF，detail2为BUFF开始释放种类，玩家技能都不为2，detail3未知，似乎没啥用
                    //
                    detailstr = string.Format(description, values[1] + values[2] * skilllevel) +
                    "<color=#002DFF>(" + values[1] + "+" + values[2] + "✕技能等级,持续时间：" + values[3] + values[4]*skilllevel;
                    break;
                case 11://(CHARM)混乱/诱惑
                case 12://(BLIND)黑暗
                    detailstr = description +
                    "<color=#002DFF>(成功率等级：" + skilllevel + "持续时间：" + values[0];
                    break;
                case 13://(SCIENCE)沉默 只有敌方有
                    detailstr = description +
                    "<color=#002DFF>(沉默";
                    break;
                case 14://(MODE_CHANGE)变身
                    detailstr = description +
                    "<color=#002DFF>(更改状态";
                    break;
                case 15://(SUMMON)召唤
                    detailstr = description +
                    "<color=#002DFF>(召唤物等级：" + skilllevel;
                    break;
                case 16://(CHARGE_ENERGY)TP回复/流失
                    detailstr = string.Format(description, values[0] + (int)Math.Ceiling(values[1] * skilllevel)) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级(向上取整)";
                    break;
                case 17://(TRIGER)触发特殊技能(比如中二自爆)
                    detailstr = description +
                    "<color=#002DFF>(HP触发比例：" + values[2];
                    break;
                case 18://(DAMAGE_CHARGE)
                    detailstr = description +
                    "<color=#002DFF>(未知技能片段[DAMAGE_CHARGE]";
                    break;
                case 19://(CHARGE)
                    detailstr = description +
                    "<color=#002DFF>(未知技能片段[CHARGE]";
                    break;
                case 20://(DECOY)嘲讽
                    detailstr = description +
                    "<color=#002DFF>(持续时间:" + values[0] + "+" + values[1] + "✕技能等级";
                    break;
                case 21://(NO_DAMAGE)无敌
                    detailstr = description +
                    "<color=#002DFF>(无敌,持续时间:" + values[0] + "+" + values[1] + "✕技能等级";
                    break;
                case 26://加法赋值
                    detailstr = description + "<color=#002DFF>(使" + (details[0] % 10) + "的效果加上" + ((GiveValueAction.eAdditiveValueType)values[0]).GetDescription()
                        + "✕(" + values[1] + "+" + values[2] + "✕技能等级)";
                    break;
                case 27:
                    detailstr = description + "<color=#002DFF>(使" + (details[0] % 10) + "的效果乘以" + ((GiveValueAction.eAdditiveValueType)values[0]).GetDescription()
                        + "比例"+ "✕(" + values[1] + "+" + values[2] + "✕技能等级)";
                    break;
                case 28:
                    detailstr = description +"<color=#002DFF>(排他条件分支";
                    break;
                case 30:
                    detailstr = description +
                    "<color=#002DFF>(技能片段:即死";
                    break;
                case 32:
                    detailstr = "<color=#002DFF>(生命偷取，" + values[0] + "+" + values[1] + "✕技能等级,次数：" + values[3];
                    break;
                case 34://伤害累加，只有狗拳有
                    detailstr = string.Format(description, values[1] + values[2] * skilllevel) +
                    "<color=#002DFF>(" + values[1] + "+" + values[2] + "✕技能等级,追加上限：" + values[3];
                    break;
                case 35:
                    detailstr = description +
                    "<color=#002DFF>(持续时间:" + values[2];
                    break;
                case 36:
                    detailstr = string.Format(description, values[0] + values[1] * skilllevel + values[2] * atk) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级+" + values[2] + "✕ATK,持续时间:" + values[4] + "范围:" + values[6];
                    break;
                case 37:
                    detailstr = string.Format(description, values[0] + values[1] * skilllevel + values[2] * atk) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级+" + values[2] + "✕ATK,持续时间:" + values[4] + "范围:" + values[6];
                    break;
                case 38:
                    detailstr = string.Format(description, values[0] + values[1] * skilllevel) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级,持续时间：" + values[2] + "范围:" + values[4];
                    break;
                case 44:
                    detailstr = description +"<color=#002DFF>(回合开始后在绝对坐标1400处等待" + values[0] + "秒";
                    break;
                case 45:
                    detailstr = description + "<color=#002DFF>(计数器+1，上限" + values[0];
                    break;
                case 46://百分比扣血
                    detailstr = description +
                    "<color=#002DFF>(扣血比例：" + values[0];
                    break;
                case 48://每秒恢复类
                    detailstr = string.Format(description, values[0] + values[1] * skilllevel + values[2] * atk) +
                    "<color=#002DFF>(" + values[0] + "+" + values[1] + "✕技能等级+" + values[2] + "✕ATK,持续时间:" + values[4];
                    break;

                case 50:
                    detailstr = string.Format(description, values[1] + values[2] * skilllevel) +
                    "<color=#002DFF>(" + values[1] + "+" + values[2] + "✕技能等级,持续时间:" + values[3];
                    break;
                case 56:
                    detailstr = description +
                    "<color=#002DFF>(成功率等级：" + skilllevel;
                    break;

                case 90:
                    detailstr = string.Format(description, values[1] + values[2] * skilllevel) +
                    "<color=#002DFF>(" + values[1] + "+" + values[2] + "✕技能等级";
                    break;
                default:
                    detailstr = description +
                    "<color=#002DFF>(未知技能片段[" + type + "]";
                    break;

            }
            //if(description == "") { return ""; }

            if (target_range > 0 && target_count > 1)
            {
                detailstr += ",范围：" + target_range;
            }
            detailstr += ")</color>";
            return detailstr;*/
        }
        public void Override2With(SkillAction other)
        {
            other.description = description;
            other.levelupdes = levelupdes;
        }

        public override string ToString()
        {
            string[] dat = new string[13]
            {
            classid+"",type+"",
            JsonConvert.SerializeObject(details),
            JsonConvert.SerializeObject(values),
            target_assigment+"",target_area+"",
            target_range+"",target_type+"",
            target_number+"",target_count+"",
            description,levelupdes,actionid+""
            };
            return string.Join("#", dat);
        }
    }
    /// <summary>
    /// 装备基础数据，对应数据库中的equipment_data 和 equipment_enhance_rate表,忽视部分鸡肋属性-
    /// </summary>
    [Serializable]
    public class EquipmentData : IOverride2<EquipmentData>
    {
        public int equipment_id;
        public string equipment_name;
        public int promotion_level;
        public string description;
        public bool craftFlg;
        public int equipmentEnhancePoint;
        public int salePrice;
        public int requireLevel;
        public SQL.DbBaseData data;
        public SQL.DbBaseData data_rate;
        public static EquipmentData EMPTYDATA { get => GetEmptyData(); }
        public EquipmentData() { }
        public EquipmentData(int id, string name, int prolevel, SQL.DbBaseData data, SQL.DbBaseData data_rate)
        {
            equipment_id = id;
            equipment_name = name;
            promotion_level = prolevel;
            this.data = data;
            this.data_rate = data_rate;
        }
        public EquipmentData(string data)
        {
            string[] data0 = data.Split('-');
            equipment_id = int.Parse(data0[0]);
            equipment_name = data0[1];
            promotion_level = int.Parse(data0[2]);
            description = data0[3];
            craftFlg = data0[4] == "1" ? true : false;
            equipmentEnhancePoint = int.Parse(data0[5]);
            salePrice = int.Parse(data0[6]);
            requireLevel = int.Parse(data0[7]);
            this.data = JsonConvert.DeserializeObject<SQL.DbBaseData>(data0[8]);
            data_rate = JsonConvert.DeserializeObject<SQL.DbBaseData>(data0[9]);
        }
        public EquipmentData(int equipment_id, string equipment_name, int promotion_level, string description, bool craftFlg,
            int equipmentEnhancePoint, int salePrice, int requireLevel, SQL.DbBaseData data, SQL.DbBaseData data_rate)
        {
            this.equipment_id = equipment_id;
            this.equipment_name = equipment_name;
            this.promotion_level = promotion_level;
            this.description = description;
            this.craftFlg = craftFlg;
            this.equipmentEnhancePoint = equipmentEnhancePoint;
            this.salePrice = salePrice;
            this.requireLevel = requireLevel;
            this.data = data;
            this.data_rate = data_rate;
        }
        public static EquipmentData GetEmptyData()
        {
            return new EquipmentData(999999, "空", 1, "空", false, 0, 0, 1, new SQL.DbBaseData(), new SQL.DbBaseData());
        }

        /// <summary>
        /// 获取装备的最大强化等级
        /// </summary>
        /// <returns></returns>
        public int GetMaxLevel()
        {
            return promotion_level;
        }
        /// <summary>
        /// 获取装备的具体数据
        /// </summary>
        /// <param name="level">装备等级</param>
        /// <returns></returns>
        public BaseData GetEquipmentData(int level)
        {
            var totals = new double[17];
            AddEquipmentValues(totals, Math.Min(level, GetMaxLevel()));
            var result = new BaseData();
            for (int i = 0; i < totals.Length; i++)
                result.dataint[i] = (long)Math.Round(totals[i] * 100d);
            return result;
        }

        internal void AddEquipmentValues(double[] totals, int level)
        {
            for (int i = 0; i < totals.Length; i++)
            {
                var type = (eParamType)(i + 1);
                double baseValue = (double)(decimal)data.GetFloatValue(type);
                double enhancement = data_rate == null ? 0d : (double)(decimal)data_rate.GetFloatValue(type) * level;
                totals[i] += baseValue + Math.Ceiling(enhancement);
            }
        }

        public void Override2With(EquipmentData other)
        {
            other.description = description;
            other.equipment_name = equipment_name;
        }

        public override string ToString()
        {
            string[] str = new string[10] { equipment_id + "", equipment_name, promotion_level + "",description,(craftFlg?"1":"0"),
                equipmentEnhancePoint + "",salePrice + "",requireLevel + "", JsonConvert.SerializeObject(data), JsonConvert.SerializeObject(data_rate) };
            return string.Join("-", str);
        }

    }
    /// <summary>
    /// 角色羁绊类，对应数据库中story_detail和chara_story_status表$
    /// </summary>
    [Serializable]
    public class UnitStoryData
    {
        public int unitid;
        public int loveMax;
        public List<int> effectCharacters;//受影响的角色id列表
        public List<((int, int)[], int)> addValues;//增加的属性，【属性序号，属性值】
        
        /// <summary>
        /// 无参构造函数，用于 JSON 反序列化
        /// </summary>
        public UnitStoryData() 
        {
            effectCharacters = new List<int>();
            addValues = new List<((int, int)[], int)>();
        }
        
        /// <summary>
        /// 角色羁绊类构造函数
        /// </summary>
        /// <param name="id">角色id</param>
        /// <param name="lovemax">羁绊上限</param>
        /// <param name="eff_ch">受影响角色列表</param>
        /// <param name="add_v">增加的属性【序号，值】</param>
        public UnitStoryData(int id, int lovemax, List<int> eff_ch, List<((int, int)[], int)> add_v)
        {
            unitid = id;
            loveMax = lovemax;
            effectCharacters = eff_ch;
            addValues = add_v;
        }
        public UnitStoryData(string data)
        {
            string[] data0 = data.Split('$');
            unitid = int.Parse(data0[0]);
            loveMax = int.Parse(data0[1]);
            effectCharacters = JsonConvert.DeserializeObject<List<int>>(data0[2]);
            addValues = JsonConvert.DeserializeObject<List<((int, int)[], int)>>(data0[3]);
        }
        /// <summary>
        /// 获取角色羁绊对应的奖励属性
        /// </summary>
        /// <param name="love">羁绊等级</param>
        /// <returns></returns>
        public BaseData GetLoveValues(int love)
        {
            if (love < 0 || love > 12)
            {
                string word = "羁绊值设置错误！";
                MainManager.Instance.WindowConfigMessage("<color=#FF0000>" + word + "</color>", null);
                love = love < 0 ? 0 : 8;
            }
            //int k = Mathf.Min(love - 2,addValues.Count-1);
            BaseData bt = new BaseData();
            //string message = "";
            foreach (var (arr, k) in addValues)
            {
                if (k > love) break;
                //message += "属性：" + values[0] + "+" + values[1]+",";
                foreach (var (type, val) in arr)
                {
                    switch (type)
                    {
                        case 1: bt.Hp += val; break;
                        case 2: bt.Atk += val; break;
                        case 3: bt.Def += val; break;
                        case 4: bt.Magic_str += val; break;
                        case 5: bt.Magic_def += val; break;
                        case 6: bt.Physical_critical += val; break;
                        case 7: bt.Magic_critical += val; break;
                        case 8: bt.Dodge += val; break;
                        case 9: bt.Life_steal += val; break;
                        case 10: bt.Wave_hp_recovery += val; break;//HP自动回复
                        case 11: bt.Wave_energy_recovery += val; break;//技能自动回复
                        case 12: bt.Physical_penetrate += val; break;
                        case 13: bt.Magic_penetrate += val; break;
                        case 14: bt.Energy_recovery_rate += val; break;//TP上升
                        case 15: bt.Hp_recovery_rate += val; break;//回复量上升
                        case 16: bt.Enerey_reduce_rate += val; break;

                        case 0:
                            break;

                        case 17://妹弓12级羁绊有这个，暂时不知道是啥
                                //Debug.LogError("未知属性……"); 
                            bt.Accuracy += val;
                            break;
                        default:
                            Debug.LogError("未定义该属性！"); break;
                    }
                }
            }
            //Debug.Log(message + "共" + bt.magic_def + "&" + bt.def + "&" + bt.dodge);
            return bt;
        }
        public override string ToString()
        {
            return unitid + "$" + loveMax + "$" + JsonConvert.SerializeObject(effectCharacters) + "$" +
                JsonConvert.SerializeObject(addValues);
        }
    }
    /// <summary>
    /// 角色基础信息以及战斗相关数据*
    /// </summary>
    public class UnitDetailData
    {
        public int unitid;
        public int prefabIdBattle;
        public string name;
        public int minrarity;//初始星级
        public int motionType;//武器动作类型
        public int seType;//武器类型
        public int searchAreaWidth;//普攻距离
        public int moveSpeed; // 移速 有的角色移速是0！
        public int atkType;//攻击方式
        public float normalAtkCastTime;//普攻间隔
        public int guildId;
        public List<int> talent_id;
        public int unit_role_id;

        /// <summary>
        /// 不要用这个构造函数！
        /// </summary>
        public UnitDetailData() { }
        public UnitDetailData(string data)
        {
            string[] data0 = data.Split('*');
            unitid = int.Parse(data0[0]);
            name = data0[1];
            minrarity = int.Parse(data0[2]);
            motionType = int.Parse(data0[3]);
            seType = int.Parse(data0[4]);
            searchAreaWidth = int.Parse(data0[5]);
            atkType = int.Parse(data0[6]);
            normalAtkCastTime = float.Parse(data0[7]);
            guildId = int.Parse(data0[8]);

        }
        public UnitDetailData(int id, string name, int rarity, int motion, int se, int searchWidth,
            int atk, float casetime, int guid, List<int> talent_id, int unit_role_id)
        {
            unitid = id; this.name = name; minrarity = rarity; motionType = motion;
            seType = se; searchAreaWidth = searchWidth; atkType = atk;
            normalAtkCastTime = casetime; guildId = guid; this.talent_id = talent_id; this.unit_role_id = unit_role_id;
        }
        public override string ToString()
        {
            return unitid + "*" + name + "*" + minrarity + "*" + motionType + "*" + seType
                + "*" + searchAreaWidth + "*" + atkType + "*" + normalAtkCastTime + "*" + guildId;
        }
    }
    /// <summary>
    /// 数据基类，+
    /// </summary>
    [Serializable]
    public class BaseData
    {
        /*public float hp, atk, magic_str, def, magic_def, physical_critical,//0-5
            magic_critical, wave_hp_recovery, wave_energy_recovery, dodge,//6-9
            physical_penetrate, magic_penetrate, life_steal, hp_recovery_rate,//10-13
            energy_recovery_rate, enerey_reduce_rate, accuracy;//14-16*/
        public long[] dataint;//数据为*100后的整数，计算升级数据等时用整数计算避免浮点数误差累积。(用decimal不就好了）
        public long realhp = 0;
        [JsonIgnore]
        public long RealHp => realhp == 0 ? GetRoundedParameter(eParamType.HP) : realhp;

        internal void SetWholeParameter(eParamType type, long value) => dataint[(int)type - 1] = checked(value * 100);

        internal long GetTruncatedParameter(eParamType type) => dataint[(int)type - 1] / 100;

        internal long GetRoundedParameter(eParamType type)
        {
            long whole = Math.DivRem(dataint[(int)type - 1], 100, out long fraction);
            long distance = Math.Abs(fraction);
            return distance > 50 || (distance == 50 && (whole & 1) != 0)
                ? whole + Math.Sign(fraction)
                : whole;
        }
        [JsonIgnore]
        public float Hp
        {
            get => dataint[0] / 100.0f;
            set
            {
                if (value > int.MaxValue / 100)
                    dataint[0] = (long)(value * 100.0);
                else
                    dataint[0] = Mathf.RoundToInt((value * 100));
            }
        }
        [JsonIgnore]
        public float Atk { get => dataint[1] / 100.0f; set => dataint[1] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Def { get => dataint[2] / 100.0f; set => dataint[2] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Magic_str { get => dataint[3] / 100.0f; set => dataint[3] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Magic_def { get => dataint[4] / 100.0f; set => dataint[4] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Physical_critical { get => dataint[5] / 100.0f; set => dataint[5] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Magic_critical { get => dataint[6] / 100.0f; set => dataint[6] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Dodge { get => dataint[7] / 100.0f; set => dataint[7] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Life_steal { get => dataint[8] / 100.0f; set => dataint[8] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Wave_hp_recovery { get => dataint[9] / 100.0f; set => dataint[9] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Wave_energy_recovery { get => dataint[10] / 100.0f; set => dataint[10] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Physical_penetrate { get => dataint[11] / 100.0f; set => dataint[11] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Magic_penetrate { get => dataint[12] / 100.0f; set => dataint[12] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Energy_recovery_rate { get => dataint[13] / 100.0f; set => dataint[13] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Hp_recovery_rate { get => dataint[14] / 100.0f; set => dataint[14] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Enerey_reduce_rate { get => dataint[15] / 100.0f; set => dataint[15] = Mathf.RoundToInt((value * 100)); }
        [JsonIgnore]
        public float Accuracy { get => dataint[16] / 100.0f; set => dataint[16] = Mathf.RoundToInt((value * 100)); }
        //public int[] Dataint { get => dataint; set => dataint = value; }

        //public int[] Dataint { get => dataint;private set => dataint = value; }

        public BaseData()
        {
            dataint = new long[17] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        }
        public BaseData(double a, double b, double c, double d, double e, double f,
            double g, double h, double i, double j,
            double k, double l, double m, double n,
            double o, double p, double q)
        {
            dataint = new long[17]
            {
                ToHundredths(a), ToHundredths(b), ToHundredths(c), ToHundredths(d), ToHundredths(e),
                ToHundredths(f), ToHundredths(g), ToHundredths(h), ToHundredths(i), ToHundredths(j),
                ToHundredths(k), ToHundredths(l), ToHundredths(m), ToHundredths(n), ToHundredths(o),
                ToHundredths(p), ToHundredths(q)
            };
        }
        private static long ToHundredths(double value) => (long)Math.Round(value * 100.0);

        /*public BaseData(int[] data)
        {
            dataint = data;
        }*/
        public BaseData(string data)
        {
            BaseData baseData = JsonConvert.DeserializeObject<BaseData>(data);
            dataint = baseData.dataint;
            /*dataint = new int[17] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

            string[] data0 = data.Split('+');
            for (int i = 0; i < 17; i++)
            {
                this.dataint[i] = int.Parse(data0[i]);
            }*/
        }
        public float[] Data2FloatGroup()
        {
            return new float[17]
            {
                Hp,Atk,Def,Magic_str,Magic_def,Physical_critical,
                Magic_critical,Dodge,Life_steal,Wave_hp_recovery, Wave_energy_recovery,
                Physical_penetrate,Magic_penetrate,Energy_recovery_rate,Hp_recovery_rate ,
                Enerey_reduce_rate,Accuracy
            };
        }
        // 国服 unit_status_coefficient，按 eParamType.HP 到 ACCURACY 的顺序。
        private static readonly double[] powerCoefficients =
        {
            0.1, 1, 4.5, 1, 4.5, 0.5, 0.5, 6, 4.5, 0.1, 0.3, 6, 6, 1.5, 1, 3, 2
        };

        public int GetPowerValue(UnitData unit, int[] skillIds)
        {
            double power = 0d;
            for (int i = 0; i < powerCoefficients.Length; i++)
                power += GetRoundedParameter((eParamType)(i + 1)) * powerCoefficients[i];

            int[] levels = unit.skillLevel;
            bool evolvedUb = SkillDefine.IsEvolutionSkill(skillIds[0]);
            double skillPower = levels[0] * (evolvedUb ? 1.5d : 1d);
            if (evolvedUb)
                skillPower += 200;

            for (int i = 1; i <= 2; i++)
            {
                var type = SkillDefine.CalcEvolutionSkillType(skillIds[i]);
                if (type == SkillDefine.eSkillEvolutionType.NORMAL)
                {
                    skillPower += levels[i];
                    continue;
                }

                bool spPlus = i == 1 && type == SkillDefine.eSkillEvolutionType.REVOLUTION;
                skillPower += levels[i] * (spPlus ? 1.5d : 1.2d);
                skillPower += spPlus ? 20 : 10;
            }

            skillPower += levels[3];
            if (unit.rarity >= 5 && levels[3] > 0)
                skillPower += 15;

            // 当前模拟器输入中 FreeSkill 的等级总和恒为 0，无需累加。
            power += skillPower * 10d;

            if (unit.exEquip != null && MainManager.Instance?.UnitExEquips.TryGetValue(unit.unitId, out var slots) == true)
            {
                for (int i = 0; i < unit.exEquip.Length && i < slots.Length; i++)
                {
                    int id = unit.exEquip[i];
                    if (id != 0 && slots[i].TryGetValue(id, out var equip))
                        power += (double)equip.passive_skill_power;
                }
            }
            return UnitUtility.round(Math.Pow(power, 1d));
        }
        public static BaseData operator +(BaseData a, BaseData b)
        {
            BaseData data = new BaseData();
            for (int i = 0; i < 17; i++)
            {
                data.dataint[i] = a.dataint[i] + b.dataint[i];
            }

            if (a.realhp != 0 || b.realhp != 0)
                data.realhp = a.RealHp + b.RealHp;
            return data;
        }
        public static BaseData operator -(BaseData a, BaseData b)
        {
            BaseData data = new BaseData();
            for (int i = 0; i < 17; i++)
            {
                data.dataint[i] = a.dataint[i] - b.dataint[i];
            }
            return data;
        }
        public static BaseData operator *(int k, BaseData a)
        {
            BaseData data = new BaseData();
            for (int i = 0; i < 17; i++)
            {
                data.dataint[i] = a.dataint[i] * k;
            }
            return data;
        }
        public static BaseData operator *(BaseData a, int k)
        {
            return k * a;
        }


        public BaseData CeilMul(double k)
        {
            BaseData data = new BaseData();
            for (int i = 0; i < 17; i++)
            {
                data.dataint[i] = (long)Math.Ceiling(dataint[i] * k);
            }
            return data;
        }


        // 高rank
        public static BaseData operator *(BaseData a, BaseData b)
        {
            BaseData data = new BaseData();
            for (int i = 0; i < 17; i++)
            {
                data.dataint[i] = (long)Math.Ceiling(a.dataint[i] * b.dataint[i] / 100000000.0) * 100;
            }
            return data;
        }

        public static BaseData Ceiling(BaseData a)
        {
            for (int i = 1; i < a.dataint.Length; i++)
            {
                a.dataint[i] = (int)Math.Ceiling(a.dataint[i] / 100.0);
            }
            return a;
        }

        public static BaseData CeilToInt(BaseData a)
        {
            for (int i = 1; i < a.dataint.Length; i++)
            {
                a.dataint[i] = 100 * DivideRoundingUp(a.dataint[i], 100);
            }
            return a;
        }
        internal static long DivideRoundingUp(long value, long divisor)
        {
            long quotient = Math.DivRem(value, divisor, out long remainder);
            return quotient + (remainder > 0 ? 1 : 0);
        }

        public static BaseData Round(BaseData a)
        {
            for (int i = 0; i < a.dataint.Length; i++)
            {
                long whole = Math.DivRem(a.dataint[i], 100, out long fraction);
                a.dataint[i] = 100 * (whole + (fraction >= 50 ? 1 : 0));
            }
            return a;
        }
        public string[] Compare(BaseData b)
        {
            float[] miss = (this - b).Data2FloatGroup();
            string[] result = new string[17]
            {"","","","","","","","","","","","","","","","",""};
            for (int i = 0; i < 17; i++)
            {
                if (miss[i] > 0.01f) { result[i] = "\n<size=10><color=#FF0000>(+" + miss[i] + ")</color></size>"; }
                if (miss[i] < -0.01f) { result[i] = "\n<size=10><color=#0000FF>(" + miss[i] + ")</color></size>"; }
            }
            return result;
        }
        public static string Compare_2(int a, int b)
        {
            string result = "";
            int miss = a - b;
            if (miss > 0) { result = "\n<size=10><color=#FF0000>(+" + miss + ")</color></size>"; }
            if (miss < 0) { result = "\n<size=10><color=#0000FF>(" + miss + ")</color></size>"; }
            return result;
        }
        public override string ToString()
        {
            /*List<string> str = new List<string>();
            foreach (int i in dataint)
            {
                str.Add(i + "");
            }
            return string.Join("+", str.ToArray());*/
            return JsonConvert.SerializeObject(this);
        }

    }

    [Serializable]
    public class PlayerSetting
    {
        public Elements.BattleDefine.eDamageNumEnableType BattleSettingDamageNumEnableTypeNormal;
        public Elements.BattleDefine.eDamageNumEnableType BattleSettingDamageNumEnableTypeUb;
        public Elements.BattleDefine.eDamageNumSizeType BattleSettingDamageNumSizeType;
        public Elements.BattleDefine.eDamageNumSizeType BattleSettingHealNumSizeType;
        public const int MinimumPlayerProcess = 10;
        public bool tpCalculationChanged = true;
        public bool exDivisionFixed = true;
        public int playerLevel; // Initialized from the database after loading.
        public int playerProcess; // 0 selects the database maximum after loading.
        public bool enableGuildLevelBonus = false;
        //public int maxLove = 8;
        public int maxUniqueEqLv; // Initialized from the database after loading.
        //public float bodyWidth = 100;
        public bool allowRarity6 = true;
        public bool showAllUnits = true;
        public int pixFix = 0;
        public bool useDMMpath = false;
        public string dmmPath = "";
        public bool ignoreLogBarrierCritical = false;
        public int maxTPUpValue = 250;//TP上限
        public Dictionary<int, int> talentLevel = new();
        public Dictionary<int, int> talentSkill = new();
        public Dictionary<int, int> teamSkill = new();
        public List<int> invasionRelicIds = new List<int>();
        public List<int> labyrinthRelicIds = new List<int>();
        public List<int> labyrinthEnhancedNodeIds = new List<int>();
        public int labyrinthAlphaRupee;
        public Dictionary<eStateIconType, bool> ShowBuffDic = new Dictionary<eStateIconType, bool>();
        [JsonConverter(typeof(RoleMasteryJsonConverter))]
        public Dictionary<int, (int slotLevel, int enhanceLevel)> roleMastery = new Dictionary<int, (int, int)>();
        public Dictionary<int, int> ExEquipDefault = new Dictionary<int, int>()
        {
            { 101, 4101401 },
            { 102, 4102402 },
            { 103, 4103401 },
            { 104, 4104401 },
            { 105, 4105402 },
            { 106, 4106402 },
            { 107, 4107401 },
            { 108, 4108401 },
            { 109, 4109401 },
            { 110, 4110401 },
            { 201, 4201401 },
            { 202, 4202401 },
            { 203, 4203401 },
            { 204, 4204401 },
            { 301, 4301401 },
            { 302, 4302401 },
            { 303, 4303401 },
            { 304, 4304401 },
            { 305, 4305401 },
        };
        public Dictionary<int, int[]> UnitExEquipDefault = new()
        {
            // { 100101, new[] {0, 0, 0} }, // 猫拳,
            { 100201, new[] { 4110303, 4203302, 4305302 } }, // u1,
            // { 100301, new[] {0, 0, 0} }, // 剑圣,
            // { 100401, new[] {0, 0, 0} }, // 炸弹人,
            { 100501, new[] { 4108501, 4202302, 4302401 } }, // 跳跳虎,
            // { 100601, new[] {0, 0, 0} }, // 妹法,
            { 100701, new[] { 4108501, 4201402, 4302401 } }, // 布丁,
            // { 100801, new[] { 4110303, 4203302, 4305302 } }, // 雪哥,
            // { 100901, new[] {0, 0, 0} }, // 中二,
            // { 101001, new[] {0, 0, 0} }, // 真步,
            { 101101, new[] { 4106401, 4201401, 4301401 } }, // 妹弓,
            // { 101201, new[] {0, 0, 0} }, // 星法,
            // { 101301, new[] { 4109303, 4204301, 4304301 } }, // 77香,
            { 101401, new[] { 4109401, 4203302, 4305401 } }, // 驴,
            // { 101501, new[] {0, 0, 0} }, // 圣母,
            // { 101601, new[] {0, 0, 0} }, // 暴击弓,
            // { 101701, new[] {0, 0, 0} }, // 狗拳,
            // { 101801, new[] { 4109301, 4204301, 4305302 } }, // 老师,
            // { 102001, new[] {0, 0, 0} }, // 兔子,
            // { 102101, new[] {0, 0, 0} }, // 铃铛,
            // { 102201, new[] {0, 0, 0} }, // 姐法,
            // { 102301, new[] {0, 0, 0} }, // 熊锤,
            { 102501, new[] { 4110301, 4203301, 4305302 } }, // 女仆,
            { 102601, new[] { 4104302, 4201303, 4303302 } }, // 松鼠,
            // { 102701, new[] {0, 0, 0} }, // 病娇,
            // { 102801, new[] {0, 0, 0} }, // 充电宝,
            { 102901, new[] { 4108401, 4202302, 4302401 } }, // 偶像,
            // { 103001, new[] {0, 0, 0} }, // 扇子,
            // { 103101, new[] {0, 0, 0} }, // 忍,
            // { 103201, new[] {0, 0, 0} }, // 哈哈剑,
            { 103301, new[] { 4104401, 4202303, 4303401 } }, // 奶牛,
            { 103401, new[] { 4102303, 4201303, 4303302 } }, // 黄骑,
            // { 103601, new[] { 4109303, 4204301, 4304301 } }, // xcw,
            // { 103701, new[] {0, 0, 0} }, // 智,
            // { 103801, new[] {0, 0, 0} }, // 栞,
            // { 104001, new[] {0, 0, 0} }, // 香菜弓,
            // { 104201, new[] {0, 0, 0} }, // 千歌,
            // { 104301, new[] {0, 0, 0} }, // 狼,
            // { 104401, new[] {0, 0, 0} }, // yly,
            // { 104501, new[] {0, 0, 0} }, // 空花,
            // { 104601, new[] {0, 0, 0} }, // 猫剑,
            // { 104701, new[] {0, 0, 0} }, // 黑骑,
            { 104801, new[] { 4104302, 4202302, 4301301 } }, // 子龙,
            { 104901, new[] { 4102303, 4202302, 4303302 } }, // 静流,
            // { 105001, new[] {0, 0, 0} }, // 大眼,
            // { 105101, new[] {0, 0, 0} }, // 深月,
            { 105201, new[] { 4108401, 4202302, 4302401 } }, // 羊驼,
            // { 105301, new[] { 4101303, 4201303, 4303302 } }, // 毛二力,
            // { 105401, new[] { 4107301, 4201303, 4303302 } }, // 裁缝,
            { 105501, new[] { 4104301, 4201303, 4303513 } }, // 路人妹,
            // { 105601, new[] {0, 0, 0} }, // 流夏,
            // { 105701, new[] {0, 0, 0} }, // 姬塔,
            // { 105801, new[] { 4102301, 4202303, 4302301 } }, // 吃货,
            { 105901, new[] { 4104302, 4201303, 4303302 } }, // 普白,
            // { 106001, new[] {0, 0, 0} }, // 黑猫,
            // { 106101, new[] {0, 0, 0} }, // 611,
            // { 106301, new[] {0, 0, 0} }, // yls,
            // { 106401, new[] {0, 0, 0} }, // 雪菲,
            { 106501, new[] { 4107302, 4201301, 4301301 } }, // 龙拳,
            { 106601, new[] { 4105302, 4202303, 4303302 } }, // 龙锤,
            // { 106701, new[] {0, 0, 0} }, // 龙妈,
            // { 106801, new[] {0, 0, 0} }, // 晶,
            // { 106901, new[] { 4101403, 4201301, 4301301 } }, // 霸瞳,
            // { 107001, new[] {0, 0, 0} }, // 似似花,
            // { 107101, new[] {0, 0, 0} }, // 克总,
            // { 107501, new[] {0, 0, 0} }, // 水吃,
            // { 107601, new[] {0, 0, 0} }, // 水白,
            { 107701, new[] { 4110303, 4203302, 4305302 } }, // 水女仆,
            // { 107801, new[] {0, 0, 0} }, // 水黑猫,
            // { 107901, new[] {0, 0, 0} }, // 水猫剑,
            // { 108001, new[] {0, 0, 0} }, // 水子龙,
            // { 108101, new[] {0, 0, 0} }, // 瓜忍,
            { 108201, new[] { 4107302, 4201301, 4303302 } }, // 狼布丁,
            // { 108301, new[] { 4109303, 4204301, 4304301 } }, // 瓜眼,
            { 108401, new[] { 4110301, 4203301, 4305302 } }, // 圣千,
            // { 108501, new[] { 4105302, 4201303, 4302301 } }, // 圣铃,
            // { 108601, new[] {0, 0, 0} }, // 圣锤,
            // { 108701, new[] {0, 0, 0} }, // 春猫,
            // { 108801, new[] {0, 0, 0} }, // 春田,
            { 108901, new[] { 4108501, 4201401, 4302401 } }, // 春剑,
            { 109001, new[] { 4105302, 4201401, 4303401 } }, // 情病,
            // { 109101, new[] {0, 0, 0} }, // 情姐,
            // { 109201, new[] {0, 0, 0} }, // 安,
            // { 109301, new[] {0, 0, 0} }, // 露,
            // { 109401, new[] {0, 0, 0} }, // 龙女,
            // { 109501, new[] {0, 0, 0} }, // 江m,
            // { 109601, new[] {0, 0, 0} }, // 忍扇,
            { 109701, new[] { 4105401, 4201401, 4303401 } }, // 蕾姆,
            // { 109801, new[] {0, 0, 0} }, // 拉姆,
            // { 109901, new[] {0, 0, 0} }, // emt,
            // { 110001, new[] {0, 0, 0} }, // 水暴,
            // { 110101, new[] {0, 0, 0} }, // 水老师,
            { 110301, new[] { 4101303, 4201303, 4301301 } }, // 水电,
            // { 110401, new[] {0, 0, 0} }, // 水狼,
            // { 110501, new[] {0, 0, 0} }, // 水狗,
            // { 110601, new[] {0, 0, 0} }, // 水狐,
            // { 110701, new[] {0, 0, 0} }, // 生菜,
            // { 110801, new[] {0, 0, 0} }, // 华哥,
            // { 110901, new[] {0, 0, 0} }, // 切噜,
            // { 111001, new[] {0, 0, 0} }, // 优妮,
            // { 111101, new[] {0, 0, 0} }, // mcw,
            { 111201, new[] { 4107302, 4201301, 4303302 } }, // 瓜炸,
            // { 111301, new[] {0, 0, 0} }, // 瓜兔,
            // { 111401, new[] {0, 0, 0} }, // 露娜,
            // { 111501, new[] {0, 0, 0} }, // 圣克,
            // { 111601, new[] {0, 0, 0} }, // 圣望,
            { 111701, new[] { 4109501, 4204401, 4304512 } }, // 圣伊,
            // { 111801, new[] {0, 0, 0} }, // 春吃,
            // { 111901, new[] {0, 0, 0} }, // 春妈,
            // { 112001, new[] {0, 0, 0} }, // 春黑,
            // { 112101, new[] {0, 0, 0} }, // 春女仆,
            { 112201, new[] { 4109501, 4203401, 4305514 } }, // 魔驴,
            { 112301, new[] { 4106301, 4201301, 4301301 } }, // 魔栞,
            // { 112401, new[] {0, 0, 0} }, // 卯月,
            // { 112501, new[] {0, 0, 0} }, // 凛,
            // { 112601, new[] {0, 0, 0} }, // 未央,
            // { 112701, new[] {0, 0, 0} }, // 武松,
            // { 112801, new[] {0, 0, 0} }, // 牛叉,
            // { 112901, new[] {0, 0, 0} }, // 爽弓,
            { 113001, new[] { 4104302, 4201303, 4303302 } }, // 路人兔,
            // { 113101, new[] {0, 0, 0} }, // 水流夏,
            // { 113201, new[] {0, 0, 0} }, // 水中二,
            // { 113301, new[] {0, 0, 0} }, // 水77香,
            { 113401, new[] { 4109501, 4204401, 4304512 } }, // 水星,
            // { 113501, new[] {0, 0, 0} }, // 水圣母,
            // { 113601, new[] {0, 0, 0} }, // 水黑骑,
            // { 113701, new[] {0, 0, 0} }, // 天妹,
            // { 113801, new[] {0, 0, 0} }, // 天姐,
            // { 113901, new[] {0, 0, 0} }, // 鬼裁,
            // { 114001, new[] {0, 0, 0} }, // 鬼剑,
            // { 114101, new[] {0, 0, 0} }, // 瓜虎,
            // { 114201, new[] {0, 0, 0} }, // 魔二力,
            // { 114301, new[] {0, 0, 0} }, // 魔智,
            // { 114401, new[] {0, 0, 0} }, // 圣哈,
            // { 114501, new[] {0, 0, 0} }, // 圣电,
            // { 114601, new[] {0, 0, 0} }, // 蛋黄,
            { 114701, new[] { 4103301, 4201301, 4302301 } }, // 512,
            // { 115001, new[] {0, 0, 0} }, // 春花,
            // { 115501, new[] {0, 0, 0} }, // 礼妈,
            // { 115601, new[] {0, 0, 0} }, // 礼田,
            // { 115701, new[] {0, 0, 0} }, // 水驴,
            // { 115801, new[] {0, 0, 0} }, // 灰羊,
            // { 115901, new[] {0, 0, 0} }, // 灰狼,
            // { 116001, new[] {0, 0, 0} }, // 灰狐,
            // { 116201, new[] {0, 0, 0} }, // 圣华,
            // { 116301, new[] {0, 0, 0} }, // 圣切噜,
            // { 116401, new[] {0, 0, 0} }, // 圣优妮,
            // { 116501, new[] {0, 0, 0} }, // 时空龙锤,
            // { 116601, new[] {0, 0, 0} }, // 时空龙拳,
            // { 116701, new[] {0, 0, 0} }, // 工菜,
            // { 116801, new[] {0, 0, 0} }, // 工猫,
            // { 116901, new[] {0, 0, 0} }, // 电子龙,
            // { 117001, new[] {0, 0, 0} }, // 水病娇,
            // { 117101, new[] {0, 0, 0} }, // 水姐,
            // { 117201, new[] {0, 0, 0} }, // 水望,
            // { 117301, new[] { 4110303, 4203302, 4305302 } }, // 水千,
            // { 117401, new[] {0, 0, 0} }, // 水裁,
            { 117501, new[] { 4102303, 4201301, 4303302 } }, // 江月,
            // { 117601, new[] {0, 0, 0} }, // 江雪,
            // { 117701, new[] {0, 0, 0} }, // 瓜狗,
            // { 117801, new[] {0, 0, 0} }, // 瓜扇,
            // { 117901, new[] {0, 0, 0} }, // 瓜爆,
            // { 118001, new[] {0, 0, 0} }, // 富婆,
            // { 118101, new[] {0, 0, 0} }, // 兰法,
            // { 118201, new[] {0, 0, 0} }, // 坏女人,
            { 118501, new[] { 4110303, 4203302, 4305302 } }, // 花凛,
            { 118601, new[] { 4110501, 4203302, 4305402 } }, // 蚊子,
            // { 119001, new[] {0, 0, 0} }, // 黑老师,
            // { 119101, new[] {0, 0, 0} }, // 黑m,
            // { 119201, new[] { 4104302, 4202302, 4303302 } }, // 圣牛,
            // { 119301, new[] {0, 0, 0} }, // 弹弓,
            // { 119901, new[] {0, 0, 0} }, // 但丁,
            { 120001, new[] { 4102303, 4202302, 4303302 } }, // 黑姐,
            // { 120701, new[] {0, 0, 0} }, // 春菲,
            // { 120801, new[] {0, 0, 0} }, // 春流夏,
            // { 120901, new[] {0, 0, 0} }, // 春伊,
            // { 121001, new[] {0, 0, 0} }, // 超吃,
            // { 121101, new[] {0, 0, 0} }, // 超猫,
            // { 121201, new[] {0, 0, 0} }, // 超晶,
            { 121301, new[] { 4105402, 4201303, 4302301 } }, // 舞铃,
            // { 121401, new[] {0, 0, 0} }, // 车眼,
            // { 121501, new[] {0, 0, 0} }, // 怪盗妹,
            // { 121601, new[] {0, 0, 0} }, // 怪盗龙锤,
            // { 121901, new[] {0, 0, 0} }, // 海中二,
            // { 122001, new[] {0, 0, 0} }, // 海忍,
            // { 122101, new[] {0, 0, 0} }, // 野菜,
            // { 122201, new[] {0, 0, 0} }, // 野骑,
            // { 122301, new[] {0, 0, 0} }, // 斑比,
            // { 122401, new[] {0, 0, 0} }, // 水猫拳,
            // { 122501, new[] {0, 0, 0} }, // 水剑,
            // { 122601, new[] {0, 0, 0} }, // 水田,
            // { 122701, new[] {0, 0, 0} }, // scw,
            // { 122801, new[] {0, 0, 0} }, // 水炸,
            // { 122901, new[] {0, 0, 0} }, // 水兔,
            { 123001, new[] { 4110303, 4203302, 4305302 } }, // 爱梅斯,
            // { 123101, new[] {0, 0, 0} }, // 屁狐,
            // { 123201, new[] {0, 0, 0} }, // 野锤,
            { 123301, new[] { 4107302, 4201401, 4301401 } }, // 史莱姆,
            { 123501, new[] { 4104401, 4202303, 4303401 } }, // 瓜松,
            // { 123601, new[] {0, 0, 0} }, // 瓜智,
            // { 123701, new[] { 4110301, 4204301, 4305302 } }, // 瓜七,
            // { 123801, new[] {0, 0, 0} }, // 兔克,
            // { 123901, new[] { 4103401, 4201401, 4301401 } }, // 野虎,
            // { 124001, new[] {0, 0, 0} }, // 圣妹,
            // { 124101, new[] {0, 0, 0} }, // 圣姐,
            // { 124201, new[] {0, 0, 0} }, // 白骑,
            // { 124501, new[] { 4109301, 4203301, 4305302 } }, // 春龙妈,
            // { 124601, new[] {0, 0, 0} }, // 春母,
            // { 124701, new[] {0, 0, 0} }, // 春月,
            // { 124801, new[] {0, 0, 0} }, // 解望,
            // { 124901, new[] {0, 0, 0} }, // 解龙拳,
            // { 125001, new[] {0, 0, 0} }, // 513,
            { 125101, new[] { 4103301, 4201301, 4301301 } }, // 猫咖,
            // { 125201, new[] {0, 0, 0} }, // 猫二力,
            // { 125301, new[] {0, 0, 0} }, // 狗妈,
            // { 125401, new[] {0, 0, 0} }, // 游栞,
            // { 125501, new[] {0, 0, 0} }, // 魔姬,
            // { 125601, new[] {0, 0, 0} }, // 鼠鼠,
            // { 125701, new[] {0, 0, 0} }, // 魔绿,
            { 125801, new[] { 4105401, 4201401, 4303401 } }, // 莉莉,
            // { 126001, new[] {0, 0, 0} }, // 可璃亚,
            // { 126101, new[] { 4110303, 4203302, 4305302 } }, // 猪妹,
            // { 126201, new[] {0, 0, 0} }, // 礼伊,
            // { 126301, new[] {0, 0, 0} }, // 礼雪,
            // { 126401, new[] { 4107302, 4201301, 4301301 } }, // 机娘,
            // { 126501, new[] {0, 0, 0} }, // 莱莱,
            // { 126601, new[] {0, 0, 0} }, // 水花,
            // { 126701, new[] {0, 0, 0} }, // 水哈,
            // { 126801, new[] {0, 0, 0} }, // 水鬼,
            // { 126901, new[] {0, 0, 0} }, // 水兰法,
            { 127001, new[] { 4103501, 4202302, 4302512 } }, // 水m,
            // { 127101, new[] {0, 0, 0} }, // 水忍,
            // { 127201, new[] { 4109303, 4203302, 4305302 } }, // 学猫,
            // { 127301, new[] {0, 0, 0} }, // 学暴,
            // { 127501, new[] {0, 0, 0} }, // 火电,
            // { 127601, new[] {0, 0, 0} }, // 流沙,
            { 127701, new[] { 4110303, 4203302, 4305302 } }, // 琳德,
            // { 127801, new[] {0, 0, 0} }, // 维尔姆,
            // { 127901, new[] { 4108303, 4203302, 4302301 } }, // 圣吃,
            // { 128001, new[] {0, 0, 0} }, // 圣婆,
            // { 128301, new[] { 4105302, 4202303, 4303302 } }, // 春锤,
            // { 128401, new[] {0, 0, 0} }, // 春星,
            // { 128501, new[] { 4109301, 4204301, 4305302 } }, // 春驴,
            // { 128701, new[] {0, 0, 0} }, // 星猫,
            { 128801, new[] { 4101403, 4201301, 4301301 } }, // 星剑,
            // { 128901, new[] {0, 0, 0} }, // 星田,
            { 129001, new[] { 4109303, 4203302, 4305302 } }, // els,
            { 129301, new[] { 4105302, 4201303, 4302301 } }, // 水优妮,
            // { 129401, new[] {0, 0, 0} }, // 水华,
            // { 129501, new[] {0, 0, 0} }, // 水切噜,
            { 129601, new[] { 4103303, 4201401, 4301401 } }, // 银莲,
            { 129701, new[] { 4104402, 4201401, 4303511 } }, // 涅妃,
            // { 129801, new[] {0, 0, 0} }, // 战狼,
            // { 129901, new[] { 4105302, 4201301, 4301301 } }, // 战病,
            // { 130001, new[] {0, 0, 0} }, // 大和,
            { 130101, new[] { 4105302, 4201301, 4302301 } }, // 若菜,
            { 130201, new[] { 4102401, 4201401, 4301401 } }, // 吹雪,
            // { 130701, new[] {0, 0, 0} }, // hcw,
            // { 130801, new[] { 4110301, 4203301, 4305302 } }, // 花女仆,
            // { 130901, new[] { 4109301, 4203301, 4305302 } }, // 库露露,
            { 131001, new[] { 4110501, 4203401, 4305514 } }, // 梦狐,
            // { 131101, new[] {0, 0, 0} }, // 水涅亚,
            // { 131201, new[] {0, 0, 0} }, // 水美空,
            // { 131601, new[] {0, 0, 0} }, // 水莉莉,
            // { 131701, new[] {0, 0, 0} }, // sms,
            // { 131801, new[] {0, 0, 0} }, // 水龙妈,
            { 131901, new[] { 4109501, 4203401, 4304513 } }, // 水emt,
            { 132001, new[] { 4109501, 4204401, 4305515 } }, // 水多娜,
            { 132101, new[] { 4105401, 4201401, 4303512 } }, // 水蕾姆,
            // { 132201, new[] {0, 0, 0} }, // 炼金望,
            // { 132301, new[] {0, 0, 0} }, // 鹿妹,
            // { 132501, new[] {0, 0, 0} }, // 苑,
            // { 132801, new[] {0, 0, 0} }, // 圣莱,
            // { 132901, new[] {0, 0, 0} }, // 圣老师,
            // { 133001, new[] {0, 0, 0} }, // 格蕾丝,
            // { 133101, new[] {0, 0, 0} }, // 紫罗兰,
            // { 133201, new[] {0, 0, 0} }, // 春二力,
            // { 133501, new[] {0, 0, 0} }, // 春电,
            { 133601, new[] { 4107302, 4201301, 4303302 } }, // 美杜莎,
            // { 133701, new[] {0, 0, 0} }, // 原晶,
            { 133801, new[] { 4109501, 4204401, 4305515 } }, // 原花,
            // { 133901, new[] {0, 0, 0} }, // 原克,
            { 134001, new[] { 4110303, 4203302, 4305302 } }, // 菲欧,
            // { 134301, new[] {0, 0, 0} }, // 礼兰法,
            { 134401, new[] { 4109501, 4204401, 4305513 } }, // 礼千,
            { 134501, new[] { 4109501, 4203401, 4305511 } }, // 火机,
            // { 134601, new[] {0, 0, 0} }, // 机菜,
            { 134701, new[] { 4103501, 4201401, 4303511 } }, // 小凤,
            // { 134801, new[] {0, 0, 0} }, // 光裁,
            // { 134901, new[] {0, 0, 0} }, // 花音,
            { 135001, new[] { 4109501, 4203401, 4304513 } }, // sls,
            { 135101, new[] { 4101501, 4201401, 4302514 } }, // 水菲,
            // { 135201, new[] {0, 0, 0} }, // 水猪妹,
            // { 135301, new[] {0, 0, 0} }, // 水盾妹,
            // { 135401, new[] {0, 0, 0} }, // 水银,
            // { 135501, new[] {0, 0, 0} }, // 艾拉,
            // { 135601, new[] {0, 0, 0} }, // 诗夏,
            // { 135701, new[] {0, 0, 0} }, // 沙猫,
            // { 135801, new[] {0, 0, 0} }, // 雪女,
            // { 135901, new[] {0, 0, 0} }, // 鬼妹,
            // { 136001, new[] {0, 0, 0} }, // 水扇,
            // { 170101, new[] {0, 0, 0} }, // 环奈,
            // { 170201, new[] {0, 0, 0} }, // 春环,
            // { 180101, new[] {0, 0, 0} }, // 火猫,
            // { 180201, new[] {0, 0, 0} }, // 飞田,
            // { 180301, new[] { 4101301, 4202303, 4301301 } }, // 风剑,
            // { 180401, new[] {0, 0, 0} }, // 高达,
            { 180501, new[] { 4104302, 4201303, 4303302 } }, // 蝶妈,
            // { 180601, new[] {0, 0, 0} }, // 白猫,
            // { 180701, new[] {0, 0, 0} }, // 星栞,
            // { 180801, new[] {0, 0, 0} }, // 小小甜心,
            // { 180901, new[] {0, 0, 0} }, // 咲哈哈,
            // { 181001, new[] {0, 0, 0} }, // 龙安,
            { 181101, new[] { 4102501, 4202401, 4301514 } }, // 琉璃,
            // { 181201, new[] {0, 0, 0} }, // 白菲,
        };

        public Dictionary<int, Dictionary<int, int[]>> UnitExEquipSubsDefault = new()
        {
            { 100501, new Dictionary<int, int[]> { { 4108501, new[] { 0, 4, 0, 4, 0, 4, 0, 4 } } } }, // 跳跳虎 hp盾牌
            { 100701, new Dictionary<int, int[]> { { 4108501, new[] { 0, 4, 0, 4, 0, 4, 0, 4 } } } }, // 布丁 hp盾牌
            { 108901, new Dictionary<int, int[]> { { 4108501, new[] { 0, 4, 0, 4, 0, 4, 0, 4 } } } }, // 春剑 hp盾牌
            { 118601, new Dictionary<int, int[]> { { 4110501, new[] { 0, 4, 0, 4, 0, 4, 0, 4 } } } }, // 蚊子 hp书
            { 127001, new Dictionary<int, int[]> { { 4103501, new[] { 0, 4, 0, 4, 0, 4, 0, 4 } } } }, // 水m hp匕首
            { 131901, new Dictionary<int, int[]> { { 4109501, new[] { 0, 4, 0, 4, 0, 4, 0, 4 } } } }, // 水emt hp法杖
        };

        public bool TryGetUnitExEquipSubsDefault(int unitId, int exEquipId, out int[] subs)
        {
            subs = null;
            if (UnitExEquipSubsDefault == null ||
                !UnitExEquipSubsDefault.TryGetValue(unitId, out var unitSubsDefault) ||
                unitSubsDefault == null ||
                !unitSubsDefault.TryGetValue(exEquipId, out var configuredSubs) ||
                configuredSubs == null ||
                configuredSubs.Length != 8)
            {
                return false;
            }

            subs = configuredSubs.ToArray();
            return true;
        }

        public int GetLevelMax(int battleMode, int connectRank = 0)
        {
            if (battleMode == 0 && !enableGuildLevelBonus)
                return playerLevel;

            return playerLevel + (connectRank >= 9 ? 15 : 10);
        }

        public void ApplyPlayerLevelLimit(int limit, bool setToMaximum = false)
        {
            if (limit <= 0)
                return;

            playerLevel = setToMaximum || playerLevel <= 0
                ? limit
                : Math.Min(limit, Math.Max(1, playerLevel));
        }

        public void ApplyUniqueEqLevelLimit(int limit, bool setToMaximum = false)
        {
            if (limit <= 0)
                return;

            maxUniqueEqLv = setToMaximum || maxUniqueEqLv <= 0
                ? limit
                : Math.Min(limit, Math.Max(1, maxUniqueEqLv));
        }

        public void ApplyPlayerProcessLimit(int limit)
        {
            if (limit < MinimumPlayerProcess)
                return;

            playerProcess = playerProcess <= 0
                ? limit
                : Math.Min(limit, Math.Max(MinimumPlayerProcess, playerProcess));
        }

        public int GetMaxRank()
        {
            switch (playerProcess)
            {
                case 10:
                    return 8;
                case 11:
                case 12:
                    return 9;
                /*case 13:
                case 14:
                case 15:
                    return 10;
                case 16:
                case 17:
                case 18:
                    return 11;
                case 19:
                case 20:
                case 21:
                    return 12;
                case 22:
                case 23:
                case 24:
                    return 13;
                case 25:
                case 26:
                case 27:
                    return 14;
                case 28:
                case 29:
                case 30:
                    return 15;
                case 31:
                case 32:
                case 33:
                    return 16;
                case 34: 
                case 35: 
                case 36:
                    return 17;
                case 37: 
                case 38: 
                case 39:
                    return 18;*/
                default:
                    return (playerProcess - 13) / 3 + 10;
            }
        }
        public bool[] GetEquipmentIsAble()
        {
            bool[] max = new bool[6] { true, true, true, true, true, true };
            int type = (playerProcess - 15) % 3;
            switch (playerProcess)
            {
                case 10://8-5
                case 12://9-5
                    /*case 15://10-5
                    case 18://11-5
                    case 21://12-5
                    case 24://13-5
                    case 27://14-5
                    case 30://15-5
                    case 33://16-5
                    case 36://17-5
                    case 39://18-5*/
                    max = new bool[6] { false, true, true, true, true, true };
                    break;
                case 11://9-3
                case 13://10-3
                    /*case 16://11-3
                    case 19://12-3
                    case 22://13-3
                    case 25://14-3
                    case 28://15-3
                    case 31://16-3
                    case 34://17-3
                    case 37://18-3*/
                    max = new bool[6] { false, true, false, true, false, true };
                    break;
                case 14://10-4
                    /*case 17://11-4
                    case 20://12-4
                    case 23://13-4
                    case 26://14-4
                    case 29://15-4
                    case 32://16-4
                    case 35://17-4
                    case 38://18-4*/
                    max = new bool[6] { false, true, false, true, true, true };
                    break;
                default:
                    switch (type)
                    {
                        case 0:
                            return new bool[6] { false, true, true, true, true, true };
                        case 1:
                            return new bool[6] { false, true, false, true, false, true };
                        case 2:
                            return new bool[6] { false, true, false, true, true, true };
                    }
                    break;
            }
            return max;
        }
        public string ProcessStr()
        {

            int remainder = (playerProcess - 15) % 3;
            string rankPart = "0";

            if (remainder == 0)
            {
                rankPart = "5";
            }
            else if (remainder == 1)
            {
                rankPart = "3";
            }
            else if (remainder == 2)
            {
                rankPart = "4";
            }
            string rank = "R" + GetMaxRank().ToString() + "-" + rankPart;
            return rank;
        }
    }
    /*
    [Serializable]
    public class AllData
    {
        public Dictionary<int, EquipmentData> equipmentDic;//装备类与装备id的对应字典
        public Dictionary<int, UnitRarityData> unitRarityDic;//角色基础数据与角色id的对应字典 
        public Dictionary<int, UnitStoryData> unitStoryDic;//角色羁绊奖励列表
        public Dictionary<int, List<int>> unitStoryEffectDic;//角色的马甲列表
        public Dictionary<int, SkillData> skillDataDic;//所有的技能列表
        public Dictionary<int, SkillAction> skillActionDic;//所有小技能列表
        public Dictionary<int, string> unitName_cn = new Dictionary<int, string>();//角色中文名字
        public Dictionary<int, string[]> skillNameAndDescribe_cn = new Dictionary<int, string[]>();//技能中文名字和描述
        public Dictionary<int, string> skillActionDescribe_cn = new Dictionary<int, string>();//技能片段中文描述

        public AllData() { }*/
    /*
    public AllData(List<string> equipmentDic,
        List<string> unitRarityDic,
        List<string> unitStoryDic,
        Dictionary<int, List<int>> unitStoryEffectDic,
        List<string> skillDataDic,
        List<string> skillActionDic,
        Dictionary<int, string> unitName_cn,
        Dictionary<int, string[]> skillNameAndDescribe_cn,
        Dictionary<int, string> skillActionDescribe_cn
        )
    {
        this.equipmentDic = equipmentDic;
        this.unitRarityDic = unitRarityDic;
        this.unitStoryDic = unitStoryDic;
        this.unitStoryEffectDic = unitStoryEffectDic;
        this.skillDataDic = skillDataDic;
        this.skillActionDic = skillActionDic;
        this.unitName_cn = unitName_cn;
        this.skillNameAndDescribe_cn = skillNameAndDescribe_cn;
        this.skillActionDescribe_cn = skillActionDescribe_cn;
    }*/
    //}
    [Serializable]
    public class UnitPrefabData
    {
        public Dictionary<string, List<FirearmCtrlData>> unitFirearmDatas;
    }
    [Serializable]
    public class UnitSkillTimeData
    {
        public int unitId;
        public float spineTime_Attack;
        public float spineTime_UB;
        public float spineTime_MainSkill1;
        public float spineTime_MainSkill2;
        public Dictionary<string, float> all_spineTime_Dic = new Dictionary<string, float>();
        public bool useDefaultDelay;
        public Dictionary<int, Dictionary<int, bool>> skillExecDependParentaction;
        public Dictionary<int, Dictionary<int, bool>> skillExecDependEffect;
        public Dictionary<int, float[]> actionExecTime_Attack;
        public Dictionary<int, float[]> actionExecTime_UB;
        public Dictionary<int, float[]> actionExecTime_MainSkill1;
        public Dictionary<int, float[]> actionExecTime_MainSkill2;
        public Dictionary<int, List<EffectData>> actionEffectDic;
    }
    [Serializable]
    public class EffectData
    {
        public float[] execTime;
        public float moveRate;
        public float hitDelay;
        public eMoveTypes moveType;
    }
    [Serializable]
    public class UnitAttackPattern
    {
        public int pattern_id;
        public int unit_id;
        public int loop_start;
        public int loop_end;
        public int[] atk_patterns = new int[20] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public UnitAttackPattern() { }

        public UnitAttackPattern(int pattern_id, int unit_id, int loop_start, int loop_end, int[] atk_patterns)
        {
            this.pattern_id = pattern_id;
            this.unit_id = unit_id;
            this.loop_start = loop_start;
            this.loop_end = loop_end;
            this.atk_patterns = atk_patterns;
        }
    }

    [Serializable, Table("e_reduction")]
    public class EReduction
    {
        public int border { get; set; }
        public int threshold_1 { get; set; }
        public int threshold_2 { get; set; }
        public int threshold_3 { get; set; }
        public int threshold_4 { get; set; }
        public int threshold_5 { get; set; }
        public double value_1 { get; set; }
        public double value_2 { get; set; }
        public double value_3 { get; set; }
        public double value_4 { get; set; }
        public double value_5 { get; set; }

        public IEnumerable<(int, int, double)> GetThresholdPair()
        {
            yield return (threshold_1, threshold_2, value_1);
            yield return (threshold_2, threshold_3, value_2);
            yield return (threshold_3, threshold_4, value_3);
            yield return (threshold_4, threshold_5, value_4);
            yield return (threshold_5, 0, value_5);
        }
    }

    [Serializable]
    public class UniqueEquipmentData
    {
        public int equipment_id;
        public BaseData baseValue;
        public BaseData enhanceValue;

        public BaseData CalcUniqueValue(int level)
        {
            if (level > 0)
            {
                if (enhanceValue == null) return baseValue;
                return baseValue + enhanceValue * (level - 1);
            }
            return new BaseData();
        }
    }

    [Serializable]
    public class GuildBattleData
    {
        public AddedPlayerData players;
        public List<EnemyData> enemyData;
        public Dictionary<int, EnemyData> MPartsDataDic;
        public MasterEnemyMParts.EnemyMParts mParts;
        public List<List<int>> SemanUBExecTimeList = null;
        public List<int> SemanUBSequenceData = null;
        public List<List<float>> UBExecTimeList = null;
        public bool isAutoMode = false;
        public bool isSetMode = false;
        public bool isSemanMode = false;
        public bool useSequenceUB = false;
        public bool forceAutoMode = false;
        public int stopFrame = -1;
        //public bool isViolent = false;
        //public int calSpeed;
        //public int FPSforAnimaton;
        //public int FPSforLogic;
        //public bool playAnimation;
        //public int UBTryingCount;
        //public bool useFixedRandomSeed;
        // public int RandomSeed;
        //public Dictionary<int, UnitAttackPattern> changedATKPatternDic = new Dictionary<int, UnitAttackPattern>();
        public GuildSettingData SettingData;
        public bool skipping;
    }

    [Serializable]
    public class TalentSkillNode : IOverride2<TalentSkillNode>
    {
        public int node_id { get; set; }
        public int page_num { get; set; }
        public int pos_x { get; set; }
        public int pos_y { get; set; }
        public List<int> pre_node_ids { get; set; }// 前置节点数组
        public Dictionary<int, int[]> enhance_level_ids { get; set; } // 强化等级ID字典，键为enhance_level_id，值为对应的enhance_id数组
        public int icon_id { get; set; }
        public int title_id { get; set; }
        public string title_text { get; set; }

        public TalentSkillNode(int nodeId, int pageNum, int posX, int posY, List<int> preNodes, Dictionary<int, int[]> enhanceLevelIds, int iconId, int titleId, string titleText)
        {
            node_id = nodeId;
            page_num = pageNum;
            pos_x = posX;
            pos_y = posY;
            pre_node_ids = preNodes;
            enhance_level_ids = enhanceLevelIds;
            icon_id = iconId;
            title_id = titleId;
            title_text = titleText;
        }
        public void Override2With(TalentSkillNode other)
        {
            other.title_text = title_text;
        }
    }
    [Serializable]
    public class TalentSkillEnhanceData
    {
        public int enhance_id { get; set; }
        public List<int> talent_ids { get; set; }
        public int parameter_type { get; set; }
        public int enhance_value { get; set; }
        public TalentSkillEnhanceData(int enhance_id, List<int> talent_ids, int parameter_type, int enhance_value)
        {
            this.enhance_id = enhance_id;
            this.talent_ids = talent_ids;
            this.parameter_type = parameter_type;
            this.enhance_value = enhance_value;
        }
    }

    [Serializable]
    public class TeamSkillNode : IOverride2<TeamSkillNode>
    {
        public int node_id { get; set; }
        public int pos_x { get; set; }
        public int pos_y { get; set; }
        public int pre_node_id { get; set; }
        public Dictionary<int, int[]> enhance_level_ids { get; set; } // 强化等级ID字典，键为enhance_level_id，值为对应的enhance_id数组
        public int icon_id { get; set; }
        public int noise_id { get; set; }
        public int title_id { get; set; }
        public string title_text { get; set; }
        public List<int> enhance_ids { get; set; } = new List<int>(); // 强化ID数组
        public TeamSkillNode(int nodeId, int posX, int posY, int preNode, Dictionary<int, int[]> enhanceLevelIds, int iconId, int noiseId, int titleId, string titleText)
        {
            node_id = nodeId;
            pos_x = posX;
            pos_y = posY;
            pre_node_id = preNode;
            enhance_level_ids = enhanceLevelIds;
            icon_id = iconId;
            noise_id = noiseId;
            title_id = titleId;
            title_text = titleText;
        }
        public void Override2With(TeamSkillNode other)
        {
            other.title_text = title_text;
        }
    }

    [Serializable]
    public class TeamSkillEnhanceData
    {
        public int enhance_id { get; set; }
        public List<int> talent_ids { get; set; }
        public int parameter_type { get; set; }
        public int enhance_value { get; set; }
        public TeamSkillEnhanceData(int enhance_id, List<int> talent_ids, int parameter_type, int enhance_value)
        {
            this.enhance_id = enhance_id;
            this.talent_ids = talent_ids;
            this.parameter_type = parameter_type;
            this.enhance_value = enhance_value;
        }
    }

    // [Serializable]
    // public class PrincessKnightInfo
    // {
    //     public Dictionary<int, int> TalentLevelData { get; set; } = new Dictionary<int, int>();
    //     public Dictionary<int, Dictionary<int, int>> TalentSkillData { get; set; } = new Dictionary<int, Dictionary<int, int>>();
    //     public Dictionary<int, Dictionary<int, int>> TeamSkillData { get; set; } = new Dictionary<int, Dictionary<int, int>>();

    //     // 合并后的数据
    //     public Dictionary<int, Dictionary<int, int>> TalentInfoData { get; private set; } = new Dictionary<int, Dictionary<int, int>>();

    //     // 事件：当数据变化时触发 UI 更新等操作
    //     public event Action OnDataChanged;

    //     public PrincessKnightInfo()
    //     {
    //         InitializeDictionaries();
    //     }

    //     private void InitializeDictionaries()
    //     {
    //         for (int i = 1; i <= 5; i++)
    //         {
    //             TalentLevelData[i] = 0;
    //             TalentSkillData[i] = new Dictionary<int, int>();
    //             TeamSkillData[i] = new Dictionary<int, int>();
    //             TalentInfoData[i] = new Dictionary<int, int>();
    //         }
    //     }

    //     /// <summary>
    //     /// 从PlayerSetting加载所有数据
    //     /// </summary>
    //     public void LoadFromPlayerSetting(PlayerSetting playerSetting)
    //     {
    //         // 加载属性等级数据
    //         foreach (var kvp in playerSetting.talentLevelDic)
    //         {
    //             TalentLevelData[kvp.Key] = kvp.Value;
    //         }
    //         UpdateCombinedData();
    //     }

    //     /// <summary>
    //     /// 设置属性等级
    //     /// </summary>
    //     public void SetTalentLevels(Dictionary<int, int> levels)
    //     {
    //         foreach (var kvp in levels)
    //         {
    //             TalentLevelData[kvp.Key] = kvp.Value;
    //         }
    //         OnDataChanged?.Invoke();
    //     }

    //     /// <summary>
    //     /// 获取属性等级
    //     /// </summary>
    //     public int GetTalentLevel(int talentId)
    //     {
    //         return TalentLevelData.GetValueOrDefault(talentId, 0);
    //     }

    //     /// <summary>
    //     /// 获取属性攻击力（属性等级 * 20）
    //     /// </summary>
    //     public int GetAttributeAttackPower(int talentId)
    //     {
    //         return GetTalentLevel(talentId) * 20;
    //     }

    //     /// <summary>
    //     /// 清空所有数据
    //     /// </summary>
    //     public void Reset()
    //     {
    //         foreach (var dict in TalentSkillData.Values)
    //             dict.Clear();

    //         foreach (var dict in TeamSkillData.Values)
    //             dict.Clear();

    //         UpdateCombinedData();
    //     }

    //     /// <summary>
    //     /// 添加数据
    //     /// </summary>
    //     public void SetData(DataType type, Dictionary<int, Dictionary<int, int>> data)
    //     {
    //         var target = type == DataType.TalentSkill ? TalentSkillData : TeamSkillData;

    //         foreach (var dict in target.Values)
    //             dict.Clear();

    //         foreach (var talentKvp in data)
    //         {
    //             if (target.TryGetValue(talentKvp.Key, out var paramDict))
    //             {
    //                 foreach (var paramKvp in talentKvp.Value)
    //                 {
    //                     paramDict[paramKvp.Key] = paramKvp.Value;
    //                 }
    //             }
    //         }

    //         UpdateCombinedData();
    //     }

    //     /// <summary>
    //     /// 更新合并后的数据
    //     /// </summary>
    //     public void UpdateCombinedData()
    //     {
    //         TalentInfoData = Merge(TalentSkillData, TeamSkillData);
    //         OnDataChanged?.Invoke();
    //     }

    //     /// <summary>
    //     /// 合并属性技能和大师技能数据
    //     /// </summary>
    //     public static Dictionary<int, Dictionary<int, int>> Merge(
    //         Dictionary<int, Dictionary<int, int>> talentData,
    //         Dictionary<int, Dictionary<int, int>> teamData)
    //     {
    //         var merged = new Dictionary<int, Dictionary<int, int>>();

    //         for (int i = 1; i <= 5; i++)
    //         {
    //             merged[i] = new Dictionary<int, int>();

    //             if (talentData != null && talentData.TryGetValue(i, out var talentParams))
    //             {
    //                 foreach (var kvp in talentParams)
    //                 {
    //                     merged[i][kvp.Key] = kvp.Value;
    //                 }
    //             }

    //             if (teamData != null && teamData.TryGetValue(i, out var teamParams))
    //             {
    //                 foreach (var kvp in teamParams)
    //                 {
    //                     merged[i][kvp.Key] = merged[i].GetValueOrDefault(kvp.Key) + kvp.Value;
    //                 }
    //             }
    //         }

    //         return merged;
    //     }

    //     /// <summary>
    //     /// 数据来源枚举
    //     /// </summary>
    //     public enum DataType
    //     {
    //         TalentSkill,
    //         TeamSkill
    //     }
    // }
}
