using Cute;
using Elements.Battle;
using PCRCaculator.Guild;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

#if DONT_USE_EX
using LimitAmount = System.Int64;
#else
using LimitAmount = Elements.LongWithEx;
#endif

namespace Elements
{
    public class AttackActionBase : ActionParameter
    {
        public enum eCriticalReference
        {
            NORMAL = 0,
            PHYSICAL,
            MAGIC,
            SUM
        }

        private const int CRITICAL_RATE_MAX = 1;
        private BasePartsData parts;
        public bool UseCopyAtkParam; // 0x1B0
        public LongWithEx CopyAtk; // 0x1B4

        public AttackActionBase.eCriticalReference CriticalReference { get; set; }
        public long AdditionalCritical { get; set; }

        public override void ReadyAction(
          UnitCtrl _source,
          UnitActionController _sourceActionController,
          Skill _skill)
        {
            base.ReadyAction(_source, _sourceActionController, _skill);
            for (int index = 0; index < HitOnceKeyList.Count; ++index)
                HitOnceDic[HitOnceKeyList[index]] = false;
            CriticalDataDictionary.Clear();
            TotalDamageDictionary.Clear();
        }

        public override void ExecActionOnStart(
          Skill _skill,
          UnitCtrl _source,
          UnitActionController _sourceActionController)
        {
            base.ExecActionOnStart(_skill, _source, _sourceActionController);
            parts = null;
            if (_source.BossPartsListForBattle == null) return;

            foreach (var part in _source.BossPartsListForBattle)
            {
                if (part.Index != _skill.ParameterTarget) continue;
                parts = part;
                break;
            }
        }

        public override void ExecAction(
          UnitCtrl _source,
          BasePartsData _target,
          int _num,
          UnitActionController _sourceActionController,
          Skill _skill,
          float _starttime,
          Dictionary<int, bool> _enabledChildAction,
          ValueDictionary _valueDictionary)
        {
        }

        private InvalidOperationException MissingPart(UnitCtrl source, Skill skill) =>
            new InvalidOperationException($"找不到攻击部位，单位 {source.UnitId}，技能 {skill.SkillId}，动作 {ActionId}，部位 {skill.ParameterTarget}");

        protected bool judgeMiss(BasePartsData _target, UnitCtrl _source, int _num, Skill _skill, eAttackType _actionDetail1)
        {
            var data = new RandomData(_source, _target.Owner, ActionId, 2, 0);
            float roll = BattleManager.DrawRoll(ref data);
            long accuracy = _source.IsPartsBoss ? (parts ?? throw MissingPart(_source, _skill)).GetAccuracyZero() : _source.AccuracyZero;
            var battle = MyGameCtrl.Instance.tempData;
            var settings = battle.isGuildBattle ? battle.randomData : null;
            bool forceHit = settings?.IgnoresDodge(_source) == true;
            bool alreadyBlind = _skill.CountBlind && _skill.CountBlindType == _actionDetail1;
            bool applyBlind = false;
            if (!alreadyBlind && _source.IsAbnormalState(UnitCtrl.eAbnormalState.COUNT_BLIND))
            {
                _skill.CountBlindType = (eAttackType)_source.GetAbnormalStateSubValue(UnitCtrl.eAbnormalStateCategory.COUNT_BLIND);
                applyBlind = _skill.CountBlindType == _actionDetail1;
            }
            if (alreadyBlind || applyBlind)
            {
                BattleManager.RecordHit(data, forceHit, forceHit ? "全局必中" : "次数致盲");
                if (forceHit) return false;
                _target.Owner.OnDodge.Call();
                if (applyBlind)
                {
                    _skill.CountBlind = true;
                    _source.DecreaseCountBlind();
                }
                _target.SetMissAtk(_source, eMissLogType.DODGE_ATTACK_DARK, ActionExecTimeList[_num].DamageNumType, ActionExecTimeList[_num].DamageNumScale);
                return true;
            }
            float dodgeRate = _target.GetDodgeRate(accuracy);
            data.targetResult = dodgeRate;
            bool? forced = forceHit ? true : settings?.ForcedHit(_source, _target.Owner, _skill,
                ActionType, BattleHeaderController.CurrentFrameCount);
            bool dodge = forced.HasValue ? !forced.Value :
                _actionDetail1 == eAttackType.PHYSICAL && roll < dodgeRate;
            BattleManager.RecordHit(data, !dodge, forceHit ? "全局必中" : forced.HasValue ? "指定判定" : null);
            if (dodge)
            {
                _target.SetMissAtk(_source, eMissLogType.DODGE_ATTACK, ActionExecTimeList[_num].DamageNumType, ActionExecTimeList[_num].DamageNumScale);
                _target.Owner.OnDodge.Call();
                return true;
            }
            return judgeDarkMiss(UnitCtrl.eAbnormalState.PHYSICS_DARK, _actionDetail1, _target, _source, _num)
                || judgeDarkMiss(UnitCtrl.eAbnormalState.MAGIC_DARK, _actionDetail1, _target, _source, _num);
        }
        private bool judgeDarkMiss(UnitCtrl.eAbnormalState _abnormalState, eAttackType _attackType, BasePartsData _target, UnitCtrl _source, int _num)
        {
            if (!_source.IsAbnormalState(_abnormalState))
                return false;
            bool flag = _abnormalState == UnitCtrl.eAbnormalState.PHYSICS_DARK;
            eAttackType eAttackType = flag ? eAttackType.PHYSICAL : eAttackType.MAGIC;
            if (_attackType != eAttackType)
                return false;
            UnitCtrl.eAbnormalStateCategory _abnormalStateCategory = flag ? UnitCtrl.eAbnormalStateCategory.PHYSICAL_DARK : UnitCtrl.eAbnormalStateCategory.MAGIC_DARK;
            var randomData = new RandomData(_source, _target.Owner, ActionId, 3, 0);
            float roll = BattleManager.DrawRoll(ref randomData);
            double probability = 1.0 - _source.GetAbnormalStateMainValue(_abnormalStateCategory) / 100.0;
            randomData.targetResult = probability;
            var battle = MyGameCtrl.Instance.tempData;
            bool forceHit = battle.isGuildBattle && battle.randomData?.IgnoresDodge(_source) == true;
            bool miss = roll < probability && !forceHit;
            BattleManager.RecordHit(randomData, !miss, forceHit ? "全局必中" : null);
            if (!miss)
                return false;
            ActionExecTime actionExecTime = ActionExecTimeList[_num];
            _target.SetMissAtk(_source, eMissLogType.DODGE_ATTACK_DARK, actionExecTime.DamageNumType, actionExecTime.DamageNumScale);
            _target.Owner.OnDodge.Call();
            return true;
        }


        /*protected DamageData createDamageData(
          UnitCtrl _source,
          BasePartsData _target,
          int _num,
          Dictionary<eValueNumber, FloatWithEx> _valueDictionary,
          eAttackType _actionDetail1,
          bool _isCritical,
          Skill _skill,
          eActionType _actionType)
        {

            bool flag = judgeIsPhysical(_actionDetail1);
            FloatWithEx num1;
            int num2;
            int level;
            if (!_source.IsPartsBoss)
            {
                num1 = (flag ? _source.AtkZero : _source.MagicStrZero);
                num2 = flag ? _source.PhysicalCriticalZero : _source.MagicCriticalZero;
                level = _source.Level;
            }
            else
            {
                num1 = flag ? parts.GetAtkZero() : parts.GetMagicStrZero();
                num2 = flag ? parts.GetPhysicalCriticalZero() : parts.GetMagicCriticalZero();
                level = parts.GetLevel();
            }
            var num3 = BattleUtil.FloatToInt(_valueDictionary[eValueNumber.VALUE_1] + num1 * _valueDictionary[eValueNumber.VALUE_3]);
             var num4 = BattleUtil.FloatToInt((_valueDictionary[eValueNumber.VALUE_1] + num1 * _valueDictionary[eValueNumber.VALUE_3]) * ActionExecTimeList[_num].Weight / ActionWeightSum);
             if (_target.Owner.AccumulativeDamageDataDictionary.ContainsKey(_source))
             {
                 AccumulativeDamageData accumulativeDamageData = _target.Owner.AccumulativeDamageDataDictionary[_source];
                 switch (accumulativeDamageData.AccumulativeDamageType)
                 {
                     case eAccumulativeDamageType.FIXED:
                         num4 = num4 + (float)(int)(accumulativeDamageData.DamagedCount * (double)accumulativeDamageData.FixedValue);
                         break;
                     case eAccumulativeDamageType.PERCENTAGE:
                         num4 = num4 + (float)(int)((double)(num4 * (float)accumulativeDamageData.DamagedCount) * accumulativeDamageData.PercentageValue / 100.0);
                         break;
                 }
                 accumulativeDamageData.DamagedCount = Mathf.Min(accumulativeDamageData.DamagedCount + 1, accumulativeDamageData.CountLimit);
             }           

            float num5 = getCriticalDamageRate(_valueDictionary) * (flag ? _source.PhysicalCriticalDamageRateOrMin / 100f : (int)_source.MagicCriticalDamageRateOrMin / 100f);
            return new DamageData
            {
                TotalDamageForLogBarrier = num3,
                Damage = num4,
                Target = _target,
                Source = _source,
                DamageType = flag ? DamageData.eDamageType.ATK : DamageData.eDamageType.MGC,
                CriticalRate = _isCritical ? 1f : BattleUtil.GetCriticalRate(num2, level, _target.GetLevel()),
                DamegeEffectType = ActionExecTimeList[_num].DamageNumType,
                DamegeNumScale = ActionExecTimeList[_num].DamageNumScale,
                DefPenetrate = flag ? _source.PhysicalPenetrateZero : _source.MagicPenetrateZero,
                LifeSteal = _source.IsPartsBoss ? parts.GetLifeStealZero() : (int)_source.LifeStealZero,
                CriticalDamageRate = num5,
                ActionType = _actionType
            };
        }*/
        protected virtual DamageData createDamageData(
          UnitCtrl _source,
          BasePartsData _target,
          int _num,
          ValueDictionary _valueDictionary,
          eAttackType _actionDetail1,
          bool _isCritical,
          Skill _skill,
          eActionType _actionType,
          bool _isPhysicalForTarget)
        {
            bool flag = judgeIsPhysical(_actionDetail1);
            bool everyCritical = _source.JudgeEveryAttackCritical(flag, TargetAssignment == eTargetAssignment.OWNER_SITE);
            LongWithEx num = 0;
            long num2;
            int num3 = 0;
            if (!_source.IsPartsBoss)
            {
                num = (flag ? _source.AtkZero : _source.MagicStrZero);
                num2 = (flag ? _source.PhysicalCriticalZero : _source.MagicCriticalZero);

                if (CriticalReference == eCriticalReference.MAGIC) num2 = _source.MagicCriticalZero;
                if (CriticalReference == eCriticalReference.PHYSICAL) num2 = _source.PhysicalCriticalZero;
                if (CriticalReference == eCriticalReference.SUM) num2 = _source.PhysicalCriticalZero + _source.MagicCriticalZero;

                num3 = _source.Level;
            }
            else
            {
                if (parts == null) throw MissingPart(_source, _skill);
                num = (flag ? parts.GetAtkZero() : parts.GetMagicStrZero());
                num2 = (flag ? parts.GetPhysicalCriticalZero() : parts.GetMagicCriticalZero());

                if (CriticalReference == eCriticalReference.MAGIC) num2 = parts.GetMagicCriticalZero();
                if (CriticalReference == eCriticalReference.PHYSICAL) num2 = parts.GetPhysicalCriticalZero();
                if (CriticalReference == eCriticalReference.SUM)
                    num2 = parts.GetPhysicalCriticalZero() + parts.GetMagicCriticalZero();

                num3 = parts.GetLevel();
            }

            if (CriticalReference == eCriticalReference.MAGIC || CriticalReference == eCriticalReference.PHYSICAL ||
                CriticalReference == eCriticalReference.SUM)
                num2 += AdditionalCritical;

            if (UseCopyAtkParam)
                num = CopyAtk;

            double skillMultiplier = _source.GetSkillDamageRateMultiplier(_skill);
            LongWithEx num4 = calcTotalDamage(_source, _target, _num, _valueDictionary, num, skillMultiplier);
            LongWithEx num5 = calcDamage(_source, _target, _num, _valueDictionary, num, skillMultiplier);
            double num6 = 0f;
            double damageUpPrecent = (_isPhysicalForTarget ? _source.PhysicalDamageUpPercentOrMin : _source.MagicDamageUpPercentOrMin) / 100f;
            num6 = (!_isPhysicalForTarget) ? (_target.Owner.MagicReceiveDamagePercentOrMin / 100.0) : (_target.Owner.PhysicalReceiveDamagePercentOrMin / 100.0);
            num4 = BattleUtil.DoubleToLong(num4 * num6 * damageUpPrecent);
            num5 = BattleUtil.DoubleToLong(num5 * num6 * damageUpPrecent);
            if (_target.Owner.AccumulativeDamageDataDictionary.TryGetValue(_source, out var value))
            {
                value.DamagedCount++;
            }

            if (_source.IsOther != _target.Owner.IsOther)
            {
                foreach (var val in _source.AccumulativeDamageSourceDataDictionary.Values)
                {
                    if (!_target.Owner.AccumulativeDamageDataForAllEnemyDictionary.TryGetValue(
                            val, out var val2))
                    {
                        val2 = _target.Owner.AccumulativeDamageDataForAllEnemyDictionary[val] =
                            val.CreateAccumulativeDamageData();
                    }

                    ++val2.DamagedCount;
                }
            }
            double criticalDamageRate = getCriticalDamageRate(_valueDictionary);
            double num7 = (flag ? (_source.PhysicalCriticalDamageRateOrMin / 100.0) : (_source.MagicCriticalDamageRateOrMin / 100.0));
            double num8 = _target.Owner.ReceiveCriticalDamageRateOrMin / 100.0;
            criticalDamageRate *= Math.Max(0.5, num7 * num8);

            DamageData damageData = new DamageData
            {
                TotalDamageForLogBarrier = num4,
                Damage = num5,
                Target = _target,
                Source = _source,
                DamageType = (_isPhysicalForTarget ? DamageData.eDamageType.ATK : DamageData.eDamageType.MGC),
                CriticalRate = _isCritical || everyCritical ? 1f : BattleUtil.GetCriticalRate(num2, num3, _target.GetLevel()),
                CriticalRateForLogBarrier = everyCritical ? 1f : BattleUtil.GetCriticalRate(num2, num3, _target.GetLevel()),
                DamegeEffectType = base.ActionExecTimeList[_num].DamageNumType,
                DamegeNumScale = base.ActionExecTimeList[_num].DamageNumScale,
                DefPenetrate = (_isPhysicalForTarget ? _source.PhysicalPenetrateZero : _source.MagicPenetrateZero),
                LifeSteal = _source.IsPartsBoss ? parts.GetLifeStealZero() : _source.LifeStealZero,
                CriticalDamageRate = criticalDamageRate,
                TargetIncludeMyTeam = TargetAssignment != eTargetAssignment.OTHER_SIDE || IsEnvironmentAbnormalState,
                ActionType = _actionType,
                IsAlwaysChargeEnegry = IsAlwaysChargeEnegry
            };
            var limits = _isPhysicalForTarget ? LimitDamageDictionaryAtk : LimitDamageDictionaryMgc;
            if (limits.ContainsKey(_target))
                setupLimitDamageData(damageData, limits, _target);
            return damageData;
        }

        private void setupLimitDamageData(DamageData _damageData,
            Dictionary<BasePartsData, LimitAmount> _limitDamageDictionary, BasePartsData _target)
        {
#if DONT_USE_EX
            _damageData.LimitDamageFunc = delegate (double _damage)
            {
                long remaining = _limitDamageDictionary[_target];
                if (remaining == 0)
                    return 0d;
                if (remaining > 0 && remaining < _damage)
                {
                    _limitDamageDictionary[_target] = 0;
                    return remaining;
                }
                _limitDamageDictionary[_target] -= BattleUtil.DoubleToLong(_damage);
                return _damage;
            };
#else
            // 只在实际命中时推进一次余额，回放使用命中前的表达式。
            DoubleWithEx Limit(DoubleWithEx damage)
            {
                var remaining = _limitDamageDictionary[_target];
                var reached = damage.HitsLimit((DoubleWithEx)remaining);
                _limitDamageDictionary[_target] = LongWithEx.SelectCritical(reached, 0L,
                    remaining - BattleUtil.DoubleToLong(damage));
                return reached.SelectCritical((DoubleWithEx)remaining, damage);
            }
            _damageData.LimitDamageWithEx = Limit;
#endif
        }

        private LongWithEx calcTotalDamage(UnitCtrl _source, BasePartsData _target, int _num, ValueDictionary _valueDictionary, LongWithEx _atk, double skillMultiplier)
        {
            var num = _valueDictionary[eValueNumber.VALUE_1] + (DoubleWithEx)_atk * _valueDictionary[eValueNumber.VALUE_3];
            num *= _target.Owner.GetDebuffDamageUpValue();
            num *= skillMultiplier;
            if (!_target.Owner.AccumulativeDamageDataDictionary.TryGetValue(_source, out var value))
            {
                if (_target.Owner.IsOther == _source.IsOther ||
                    _source.AccumulativeDamageSourceDataDictionary.Count == 0)
                    return BattleUtil.DoubleToLong(num);
            }
            LongWithEx num3 = 0;
            for (int i = 0; i < base.ActionExecTimeList.Count; i++)
            {
                // 各来源的加成都以未加成的段伤为基数。
                LongWithEx baseDamage = BattleUtil.DoubleToLong(num * base.ActionExecTimeList[i].Weight / base.ActionWeightSum);
                LongWithEx num4 = baseDamage;

                if (value != null)
                {
                    int num2 = value.DamagedCount - _num;
                    num4 += value.CalcAdditionalDamage(num2 + i, baseDamage);
                }

                if (_target.Owner.IsOther != _source.IsOther)
                {
                    foreach (var val in _source.AccumulativeDamageSourceDataDictionary.Values)
                    {
                        if (!_target.Owner.AccumulativeDamageDataForAllEnemyDictionary.TryGetValue(val, out var val2))
                        {
                            val2 = _target.Owner.AccumulativeDamageDataForAllEnemyDictionary[val] =
                                val.CreateAccumulativeDamageData();
                        }

                        num4 += val2.CalcAdditionalDamage(val2.DamagedCount - _num + i, baseDamage);
                    }
                }
                num3 += num4;
            }
            return num3;
        }

        private LongWithEx calcDamage(UnitCtrl _source, BasePartsData _target, int _num, ValueDictionary _valueDictionary, LongWithEx _atk, double skillMultiplier)
        {
            LongWithEx baseDamage = BattleUtil.DoubleToLong((_valueDictionary[eValueNumber.VALUE_1] + (DoubleWithEx)_atk * _valueDictionary[eValueNumber.VALUE_3]) * skillMultiplier * base.ActionExecTimeList[_num].Weight / base.ActionWeightSum);
            LongWithEx num = baseDamage;
            if (_target.Owner.AccumulativeDamageDataDictionary.TryGetValue(_source, out var value))
            {
                num += value.CalcAdditionalDamage(value.DamagedCount, baseDamage);
            }

            if (_target.Owner.IsOther != _source.IsOther)
            {
                foreach (var val in _source.AccumulativeDamageSourceDataDictionary.Values)
                {
                    if (_target.Owner.AccumulativeDamageDataForAllEnemyDictionary.TryGetValue(val, out var val2))
                        num += val2.CalcAdditionalDamage(val2.DamagedCount, baseDamage);
                }
            }

            return num;
        }

        protected virtual double getCriticalDamageRate(ValueDictionary _valueDictionary) => 1f;

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }

        protected bool judgeIsPhysical(eAttackType _attackType) => _attackType == eAttackType.INEVITABLE_PHYSICAL || _attackType == eAttackType.PHYSICAL;

        public enum eAttackType
        {
            PHYSICAL = 1,
            MAGIC = 2,
            INEVITABLE_PHYSICAL = 3,
        }
    }
}
