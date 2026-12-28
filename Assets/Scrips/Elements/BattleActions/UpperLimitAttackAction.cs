using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elements
{
    public class UpperLimitAttackAction : AttackActionBase
    {
        private const int CRITICAL_RATE_MAX = 1;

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
            ++_target.UbAttackHitCount;
            eAttackType actionDetail1 = (eAttackType)ActionDetail1;
            if (!HitOnceDic.ContainsKey(_target))
                HitOnceDic.Add(_target, false);
            bool flag = judgeMiss(_target, _source, _num, _skill, actionDetail1);
            if (flag && BattleUtil.Approximately(battleManager.DodgeTPRecoverRatio, 0d))
            {
                return;
            }
            DamageData damageData = createDamageData(_source, _target, _num, _valueDictionary, actionDetail1, _isCritical: false, _skill, eActionType.UPPER_LIMIT_ATTACK, judgeIsPhysical(actionDetail1));
#if DONT_USE_EX
            Func<long, double, long> upperLimitFunc = delegate (long _damage, double _criticalRate)
            {
                double num = base.ActionExecTimeList[_num].Weight / base.ActionWeightSum;
                _damage = BattleUtil.DoubleToLong(_damage / num / _criticalRate);
                long actionDetail2 = base.ActionDetail2;
                long actionDetail3 = base.ActionDetail3;
                if (_damage > actionDetail3)
                {
                    _damage = BattleUtil.DoubleToLong(actionDetail2 + (double)(actionDetail3 - actionDetail2) / (double)_valueDictionary[eValueNumber.VALUE_5] + (double)(_damage - actionDetail3) / (double)_valueDictionary[eValueNumber.VALUE_6]);
                }
                else if (_damage > actionDetail2)
                {
                    _damage = BattleUtil.DoubleToLong(actionDetail2 + (double)(_damage - actionDetail2) / (double)_valueDictionary[eValueNumber.VALUE_5]);
                }
                return BattleUtil.DoubleToLong(_criticalRate * Math.Min(_damage, BattleUtil.DoubleToLong((double)_valueDictionary[eValueNumber.VALUE_7])) * num);
            };
#else
            Func<LongWithEx, DoubleWithEx, LongWithEx> upperLimitFunc = (damage, criticalRate) =>
            {
                double weight = ActionExecTimeList[_num].Weight / ActionWeightSum;
                var raw = BattleUtil.DoubleToLong((DoubleWithEx)damage / weight / criticalRate);
                long first = ActionDetail2, second = ActionDetail3;
                var aboveFirst = raw.Select(x => x > first ? 1d : 0d, $"above:{first}");
                var aboveSecond = raw.Select(x => x > second ? 1d : 0d, $"above:{second}");
                var limited = raw;
                if (!aboveFirst.StrictlyEquals(0d) || !aboveSecond.StrictlyEquals(0d))
                {
                    var divisor = _valueDictionary[eValueNumber.VALUE_5];
                    var middle = (double)first + (DoubleWithEx)(raw - (LongWithEx)first) / divisor;
                    limited = LongWithEx.SelectCritical(aboveFirst, BattleUtil.DoubleToLong(middle), raw);
                    if (!aboveSecond.StrictlyEquals(0d))
                    {
                        var high = (double)first + (double)(second - first) / divisor
                            + (DoubleWithEx)(raw - (LongWithEx)second) / _valueDictionary[eValueNumber.VALUE_6];
                        limited = LongWithEx.SelectCritical(aboveSecond, BattleUtil.DoubleToLong(high), limited);
                    }
                }
                var limit = BattleUtil.DoubleToLong(_valueDictionary[eValueNumber.VALUE_7]);
                return BattleUtil.DoubleToLong(criticalRate * (DoubleWithEx)limited.MinWith(limit) * weight);
            };
#endif
            if (flag)
            {
                _target.Owner.RecoverDodgeTP(damageData.DamageType, damageData.Damage,
                    damageData.ActionType, damageData.TargetIncludeMyTeam, damageData.LogBarrierExpectedDamageForEnergyCalc,
                    damageData.TotalDamageForLogBarrier, damageData.LogBarrierExpectedIsNoDamageByResist,
                    damageData.Source, damageData.IgnoreDef, damageData.Target, damageData.DefPenetrate, upperLimitFunc, _skill, EnergyChargeMultiple,
                    false, this);
                return;
            }
            /*if (_target.Owner.SetDamage(damageData, true, ActionId, OnDamageHit, _skill: _skill, _onDefeat: OnDefeatEnemy, _damageWeight: ActionExecTimeList[_num].Weight, _damageWeightSum: ActionWeightSum, _upperLimitFunc: (_damage, _criticalRate) =>
                {
                    float num = ActionExecTimeList[_num].Weight / ActionWeightSum;
                    _damage = (int)(_damage / (double)num / _criticalRate);
                    int actionDetail2 = ActionDetail2;
                    int actionDetail3 = ActionDetail3;
                    if (_damage > actionDetail3)
                        _damage = (int)(actionDetail2 + (actionDetail3 - actionDetail2) / (double)_valueDictionary[eValueNumber.VALUE_5] + (_damage - actionDetail3) / (double)_valueDictionary[eValueNumber.VALUE_6]);
                    else if (_damage > actionDetail2)
                        _damage = (int)(actionDetail2 + (_damage - actionDetail2) / (double)_valueDictionary[eValueNumber.VALUE_5]);
                    return (int)(_criticalRate * (double)Mathf.Min(_damage, (int)_valueDictionary[eValueNumber.VALUE_7]) * num);
                }, _energyChargeMultiple: EnergyChargeMultiple) != 0L)
                HitOnceDic[_target] = true;*/
            _target.Owner.lastBarrier = null;
            if (_target.Owner.SetDamage(damageData, _byAttack: true, base.ActionId, base.OnDamageHit, _hasEffect: true, _skill, _energyAdd: true, base.OnDefeatEnemy, _noMotion: false, base.ActionExecTimeList[_num].Weight, base.ActionWeightSum, upperLimitFunc, EnergyChargeMultiple, base.UsedChargeEnergyByReceiveDamage) != 0L)
            {
                base.HitOnceDic[_target] = true;
            }
            HitOnceProbDic[_target] = _target.Owner.lastBarrier;

            //if (_skill.AnimId != eSpineCharacterAnimeId.ATTACK)
            //    return;
            //_target.ShowHitEffect(_source.WeaponSeType, _skill, _source.IsLeftDir);
        }

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }
    }
}
