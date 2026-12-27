// Decompiled with JetBrains decompiler
// Type: Elements.AttackActionBase
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

using Cute;
using Elements.Battle;
using PCRCaculator.Guild;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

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
            if (!_source.IsPartsBoss) return;

            // A zero-level skill can fall back to the unit's normal attack.
            // That attack has no numbered part and reads the owner's stats.
            if (_skill.SkillId == 1 && _skill.ParameterTarget == 0)
            {
                parts = _source.GetFirstParts(true);
                return;
            }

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

        protected bool judgeMiss(
          BasePartsData _target,
          UnitCtrl _source,
          int _num,
          UnitActionController _sourceActionController,
          Skill _skill,
          float _starttime,
          Dictionary<int, bool> _enabledChildAction,
          eAttackType _actionDetail1)
        {
            //start add
            if (MyGameCtrl.Instance.tempData.isGuildBattle && (MyGameCtrl.Instance.tempData.randomData.ForceIgnoreDodge_player && !_source.IsOther || MyGameCtrl.Instance.tempData.randomData.ForceIgnoreDodge_enemy && _source.IsOther))
                return false;
            //end add
            var _accuracy = _source.IsPartsBoss ? parts.GetAccuracyZero() : (int)_source.AccuracyZero;

            var randomData = new RandomData(_source, _target.Owner, ActionId, 2, _target.GetDodgeRate(_accuracy));
            float num = BattleManager.Random(0.0f, 1f, ref randomData);
            //start add
            if(MyGameCtrl.Instance.tempData.isGuildBattle && MyGameCtrl.Instance.tempData.randomData.TryJudgeRandomSpecialSetting(_source,_target.Owner,_skill,ActionType,BattleHeaderController.CurrentFrameCount,out float fix))
            {
                num = fix;
            }
            //end add
            if (_skill.CountBlind && _skill.CountBlindType == _actionDetail1)
            {
                if (num < (double)_target.GetDodgeRate(_accuracy) && _actionDetail1 == eAttackType.PHYSICAL)
                    _target.Owner.OnDodge.Call();
                _target.SetMissAtk(_source, eMissLogType.DODGE_ATTACK_DARK, ActionExecTimeList[_num].DamageNumType, ActionExecTimeList[_num].DamageNumScale);
                return true;
            }
            if (_source.IsAbnormalState(UnitCtrl.eAbnormalState.COUNT_BLIND))
            {
                _skill.CountBlindType = (eAttackType)_source.GetAbnormalStateSubValue(UnitCtrl.eAbnormalStateCategory.COUNT_BLIND);
                if (_skill.CountBlindType == _actionDetail1)
                {
                    if (num < (double)_target.GetDodgeRate(_accuracy) && _actionDetail1 == eAttackType.PHYSICAL)
                        _target.Owner.OnDodge.Call();
                    _skill.CountBlind = true;
                    _source.DecreaseCountBlind();
                    _target.SetMissAtk(_source, eMissLogType.DODGE_ATTACK_DARK, ActionExecTimeList[_num].DamageNumType, ActionExecTimeList[_num].DamageNumScale);
                    return true;
                }
            }
            if (num < (double)_target.GetDodgeRate(_accuracy) && _actionDetail1 == eAttackType.PHYSICAL)
            {
                _target.SetMissAtk(_source, eMissLogType.DODGE_ATTACK, ActionExecTimeList[_num].DamageNumType, ActionExecTimeList[_num].DamageNumScale);
                _target.Owner.OnDodge.Call();
                return true;
            }
            return judgeDarkMiss(UnitCtrl.eAbnormalState.PHYSICS_DARK, _actionDetail1, _target, _source, _num) || judgeDarkMiss(UnitCtrl.eAbnormalState.MAGIC_DARK, _actionDetail1, _target, _source, _num);
        }
        private bool judgeDarkMiss(  UnitCtrl.eAbnormalState _abnormalState,  eAttackType _attackType,  BasePartsData _target,UnitCtrl _source,  int _num)
        {
            if (!_source.IsAbnormalState(_abnormalState))
                return false;
            bool flag = _abnormalState == UnitCtrl.eAbnormalState.PHYSICS_DARK;
            eAttackType eAttackType = flag ? eAttackType.PHYSICAL : eAttackType.MAGIC;
            if (_attackType != eAttackType)
                return false;
            UnitCtrl.eAbnormalStateCategory _abnormalStateCategory = flag ? UnitCtrl.eAbnormalStateCategory.PHYSICAL_DARK : UnitCtrl.eAbnormalStateCategory.MAGIC_DARK;
            double pp = 1.0 - _source.GetAbnormalStateMainValue(_abnormalStateCategory) / 100.0;
            var randomData = new RandomData(_source, _target.Owner, ActionId, 3, (float)pp);
            if (BattleManager.Random(0.0f, 1f, ref randomData) >= 1.0 - _source.GetAbnormalStateMainValue(_abnormalStateCategory) / 100.0)
                return false;
            ActionExecTime actionExecTime = ActionExecTimeList[_num];
            _target.SetMissAtk(_source, eMissLogType.DODGE_ATTACK_DARK, actionExecTime.DamageNumType, actionExecTime.DamageNumScale);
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
            LongWithEx num = 0;
            long num2 = AdditionalCritical;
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
                num = (flag ? parts.GetAtkZero() : parts.GetMagicStrZero());
                num2 = (flag ? parts.GetPhysicalCriticalZero() : parts.GetMagicCriticalZero());

                if (CriticalReference == eCriticalReference.MAGIC) num2 = parts.GetMagicCriticalZero();
                if (CriticalReference == eCriticalReference.PHYSICAL) num2 = parts.GetPhysicalCriticalZero();
                if (CriticalReference == eCriticalReference.SUM)
                    num2 = parts.GetPhysicalCriticalZero() + parts.GetMagicCriticalZero();

                num3 = parts.GetLevel();
            }

            if (UseCopyAtkParam)
                num = CopyAtk;

            LongWithEx num4 = calcTotalDamage(_source, _target, _num, _valueDictionary, num);
            LongWithEx num5 = calcDamage(_source, _target, _num, _valueDictionary, num);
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
                CriticalRate = BattleUtil.GetCriticalRate(num2, num3, _target.GetLevel()),
                CriticalRateForLogBarrier = BattleUtil.GetCriticalRate(num2, num3, _target.GetLevel()),
                DamegeEffectType = base.ActionExecTimeList[_num].DamageNumType,
                DamegeNumScale = base.ActionExecTimeList[_num].DamageNumScale,
                DefPenetrate = (_isPhysicalForTarget ? _source.PhysicalPenetrateZero : _source.MagicPenetrateZero),
                LifeSteal = (_source.IsPartsBoss ? parts.GetLifeStealZero() : ((int)_source.LifeStealZero)),
                CriticalDamageRate = criticalDamageRate,
                TargetIncludeMyTeam = TargetAssignment != eTargetAssignment.OTHER_SIDE || IsEnvironmentAbnormalState,
                ActionType = _actionType,
                IsAlwaysChargeEnegry = IsAlwaysChargeEnegry
            };
            if (_isPhysicalForTarget)
            {
                if (base.LimitDamageDictionaryAtk.ContainsKey(_target))
                {
                    damageData.LimitDamageFunc = delegate (double _damage)
                    {
                        long num10 = base.LimitDamageDictionaryAtk[_target];
                        if (num10 == 0L)
                        {
                            return 0f;
                        }
                        if (num10 > 0 && (double)num10 < _damage)
                        {
                            base.LimitDamageDictionaryAtk[_target] = 0L;
                            return num10;
                        }
                        base.LimitDamageDictionaryAtk[_target] -= (long)_damage;
                        return _damage;
                    };
                }
            }
            else if (base.LimitDamageDictionaryMgc.ContainsKey(_target))
            {
                damageData.LimitDamageFunc = delegate (double _damage)
                {
                    long num9 = base.LimitDamageDictionaryMgc[_target];
                    if (num9 == 0L)
                    {
                        return 0f;
                    }
                    if (num9 > 0 && (double)num9 < _damage)
                    {
                        base.LimitDamageDictionaryMgc[_target] = 0L;
                        return num9;
                    }
                    base.LimitDamageDictionaryMgc[_target] -= (long)_damage;
                    return _damage;
                };
            }
            return damageData;
        }
        private LongWithEx calcTotalDamage(UnitCtrl _source, BasePartsData _target, int _num, ValueDictionary _valueDictionary, LongWithEx _atk)
        {
            var num = _valueDictionary[eValueNumber.VALUE_1] + (DoubleWithEx)_atk * _valueDictionary[eValueNumber.VALUE_3];
            num *= _target.Owner.GetDebuffDamageUpValue();
            if (!_target.Owner.AccumulativeDamageDataDictionary.TryGetValue(_source, out var value))
            {
                if (_target.Owner.IsOther == _source.IsOther ||
                    _source.AccumulativeDamageSourceDataDictionary.Count == 0)
                    return BattleUtil.DoubleToLong(num);
            }
            LongWithEx num3 = 0;
            for (int i = 0; i < base.ActionExecTimeList.Count; i++)
            {
                LongWithEx num4 = BattleUtil.DoubleToLong(num * base.ActionExecTimeList[i].Weight / base.ActionWeightSum);

                if (value != null)
                {
                    int num2 = value.DamagedCount - _num;
                    num4 += value.CalcAdditionalDamage(num2 + i, num4);
                }

                if (_target.Owner.IsOther != _source.IsOther)
                {
                    foreach (var val in _source.AccumulativeDamageSourceDataDictionary.Values)
                    {
                        if (_target.Owner.AccumulativeDamageDataForAllEnemyDictionary.TryGetValue(val, out var val2))
                            num4 += val2.CalcAdditionalDamage(val2.DamagedCount, num4);
                    }
                }
                num3 += num4;
            }
            return num3;
        }

        private LongWithEx calcDamage(UnitCtrl _source, BasePartsData _target, int _num, ValueDictionary _valueDictionary, LongWithEx _atk)
        {
            LongWithEx num = BattleUtil.DoubleToLong((_valueDictionary[eValueNumber.VALUE_1] + (DoubleWithEx)_atk * _valueDictionary[eValueNumber.VALUE_3]) * base.ActionExecTimeList[_num].Weight / base.ActionWeightSum);
            if (_target.Owner.AccumulativeDamageDataDictionary.TryGetValue(_source, out var value))
            {
                num += value.CalcAdditionalDamage(value.DamagedCount, num);
            }

            if (_target.Owner.IsOther != _source.IsOther)
            {
                foreach (var val in _source.AccumulativeDamageSourceDataDictionary.Values)
                {
                    if (_target.Owner.AccumulativeDamageDataForAllEnemyDictionary.TryGetValue(val, out var val2))
                        num += val2.CalcAdditionalDamage(val2.DamagedCount, num);
                }
            }

            return num;
        }

        protected virtual double getCriticalDamageRate(ValueDictionary _valueDictionary) => 1f;

        public override void SetLevel(float _level)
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
