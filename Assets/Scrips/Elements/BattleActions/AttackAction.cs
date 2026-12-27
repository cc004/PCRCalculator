using System;
using System.Collections.Generic;
using System.Diagnostics;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.Guild;
using UnityEngine;

namespace Elements
{
    public class AttackAction : AttackActionBase
    {
        private const int DAMAGE_BASE = 100;
        private enum eDecideTargetAtkType
        {
            SELECT_ATTACK_TYPE,
            TARGET_LOWER_DEF_TYPE
        }
        public override void ExecAction(
          UnitCtrl _source,
          BasePartsData _target,
          int _num,
          UnitActionController _sourceActionController,
          Skill _skill,
          float _starttime,
          Dictionary<int, bool> _enabledChildAction,
          ValueDictionary _valueDictionary,
          Action<string> action = null)
        {
            /*if (BattleHeaderController.CurrentFrameCount == 4846 && _source.UnitId == 107101)
            {
                Debugger.Break();
            }*/
            if (ActionDetail3 != 0)
                EnergyChargeMultiple = 1d - ActionDetail3 / 100d;
            _target.IncrementUbAttackHitCount();
            eAttackType actionDetail1 = (eAttackType)ActionDetail1;
            if (_num == 0)
            {
                if (_target.Owner.IsAbnormalState(UnitCtrl.eAbnormalState.DAMAGE_LIMIT_ATK))
                {
                    base.LimitDamageDictionaryAtk[_target] = (long)_target.Owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ATK);
                }
                if (_target.Owner.IsAbnormalState(UnitCtrl.eAbnormalState.DAMAGE_LIMIT_MGC))
                {
                    base.LimitDamageDictionaryMgc[_target] = (long)_target.Owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_MGC);
                }
                if (_target.Owner.IsAbnormalState(UnitCtrl.eAbnormalState.DAMAGE_LIMIT_ALL))
                {
                    if (base.LimitDamageDictionaryAtk.ContainsKey(_target))
                    {
                        base.LimitDamageDictionaryAtk[_target] = (long)Math.Min(_target.Owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL), base.LimitDamageDictionaryAtk[_target]);
                    }
                    else
                    {
                        base.LimitDamageDictionaryAtk.Add(_target, (long)_target.Owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL));
                    }
                    if (base.LimitDamageDictionaryMgc.ContainsKey(_target))
                    {
                        base.LimitDamageDictionaryMgc[_target] = (long)Math.Min(_target.Owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL), base.LimitDamageDictionaryMgc[_target]);
                    }
                    else
                    {
                        base.LimitDamageDictionaryMgc.Add(_target, (long)_target.Owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL));
                    }
                }
            }

            if (!HitOnceDic.ContainsKey(_target))
            {
                HitOnceDic.Add(_target, false);
                HitOnceKeyList.Add(_target);
            }
            bool flag = judgeMiss(_target, _source, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, actionDetail1);
            if (flag && BattleUtil.Approximately(battleManager.DodgeTPRecoverRatio, 0d))
            {
                //add scripts
                string describe = "MISS";
                action?.Invoke(describe);
                //end add
                return;
            }

            var x = (double)_valueDictionary[eValueNumber.VALUE_5];
            bool _isCritical = x < 0 || BattleUtil.Approximately(x, _num + 1d);
            bool isPhysicalForTarget = judgeIsPhysical(actionDetail1);
            eDecideTargetAtkType actionDetail2 = (eDecideTargetAtkType)base.ActionDetail2;
            if (actionDetail2 == eDecideTargetAtkType.TARGET_LOWER_DEF_TYPE)
            {
                var defZero = _target.GetDefZero();
                var magicDefZero = _target.GetMagicDefZero();
                if (defZero != magicDefZero)
                {
                    isPhysicalForTarget = defZero < magicDefZero;
                }
            }
            DamageData damageData = createDamageData(_source, _target, _num, _valueDictionary, actionDetail1, _isCritical, _skill, eActionType.ATTACK, isPhysicalForTarget);
            if (!TotalDamageDictionary.TryGetValue(_target, out var total))
            {
                bool isDamagedEnergyCalculationChanged = MainManager.Instance.PlayerSetting.tpCalculationChanged;
                // MZQ presets bind at the first eligible hit. The client rolls once per target part.
                var battle = MyGameCtrl.Instance.tempData;
                var settings = battle.isGuildBattle ? battle.randomData : null;
                int frame = BattleHeaderController.CurrentFrameCount;
                bool? global = null;
                if (settings != null)
                {
                    if (_target.Owner.IsOther ? settings.ForceNoCritical_player : settings.ForceNoCritical_enemy) global = false;
                    if (_target.Owner.IsOther && settings.ForceCritical_player) global = true;
                }
                bool timed = _num + 1 < ActionExecTimeList.Count &&
                    settings?.NeedsAttackClock(_source, _target.Owner, _skill, frame) == true;
                var clock = timed ? new BattleManager.AttackClock(battleManager, frame, _starttime) : default;
                int firstNumber = 0;
                var first = settings?.AttackRule(_source, _target.Owner, _skill, frame, true, out firstNumber);
                int earlierNumber = firstNumber;
                var earlier = _num > 0 && first?.fixTimeExec == true
                    ? settings.AttackRule(_source, _target.Owner, _skill, null, true, out earlierNumber) : first;

                total = 0;
                var criticalDataList = new List<CriticalData>(ActionExecTimeList.Count);
                for (int index = 0; index < ActionExecTimeList.Count; ++index)
                {
                    // Earlier misses participate in the cached total but have no frame to match.
                    var rule = index < _num ? earlier : first;
                    int ruleNumber = index < _num ? earlierNumber : firstNumber;
                    if (timed && index > _num)
                    {
                        frame = clock.Next(ExecTime != null && index < ExecTime.Length
                            ? ExecTime[index] : ActionExecTimeList[index].Time);
                        rule = settings.AttackRule(_source, _target.Owner, _skill, frame, true, out ruleNumber);
                    }
                    bool guaranteedCritical = BattleUtil.GuaranteedCriticalSegment(x, index);
                    float criticalRate = guaranteedCritical ? 1f : damageData.CriticalRateForLogBarrier;
                    var data = new RandomData(_source, _target.Owner, ActionId, 1, criticalRate, damageData.CriticalDamageRate);
                    float num2 = BattleManager.DrawRoll(ref data);
                    var criticalData = new CriticalData();
                    criticalData.PreRollId = data.id;
                    criticalData.ExpectedDamageForEnergyCalc = criticalData.ExpectedDamage = BattleUtil.DoubleToLong(
                        damageData.TotalDamageForLogBarrier * ActionExecTimeList[index].Weight / ActionWeightSum);
                    criticalData.ExpectedDamageNotCritical = criticalData.ExpectedDamage;
                    if (guaranteedCritical)
                    {
                        criticalData.critVar = 1d;
                        criticalData.IsCritical = true;
                    }
                    else if (BattleUtil.HasCriticalMultiplier(damageData.CriticalDamageRate))
                    {
                        criticalData.IsCritical = rule?.ForcesCritical ?? global ?? BattleUtil.IsCritical(num2, criticalRate);
                        criticalData.critVar = BattleUtil.CriticalVariable(criticalRate, criticalData.IsCritical,
                            rule != null || global.HasValue, data.id);
                    }
                    else
                    {
                        criticalData.critVar = 0d;
                        criticalData.IsCritical = false;
                    }

                    if (BattleManager.OnCallRandom != null)
                    {
                        int? matchFrame = index == _num || (timed && index > _num) ? frame : (int?)null;
                        if (guaranteedCritical) data.criticalDecision.Origin = CriticalDecision.Source.Guaranteed;
                        else if (!BattleUtil.HasCriticalMultiplier(damageData.CriticalDamageRate))
                            data.criticalDecision.Origin = CriticalDecision.Source.NoMultiplier;
                        else data.criticalDecision = CriticalDecision.Capture(matchFrame, global.HasValue, rule, ruleNumber);
                        BattleManager.RecordCritical(data, criticalData.IsCritical, index + 1);
                    }
                    criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * (1 + criticalData.critVar * (2.0 * damageData.CriticalDamageRate - 1)));

                    criticalData.ExpectedDamageForEnergyCalc = criticalData.ExpectedDamage;

                    if (!damageData.IgnoreDef)
                    {
                        var damageType = damageData.DamageType;
                        if (damageData.Target.Owner.ReduceDamageByHigherDefData != null && damageData.Target.Owner.ReduceDamageByHigherDefData.Enable)
                        {
                            var def = damageData.Target.GetDefZero();
                            var magicDef = damageData.Target.GetMagicDefZero();
                            if (def != magicDef)
                            {
                                damageType = def > magicDef ? DamageData.eDamageType.ATK : DamageData.eDamageType.MGC;
                            }
                        }
                        switch (damageType)
                        {
                            case DamageData.eDamageType.ATK:
                                var defZero = damageData.Target.GetDefZero();
                                var num3 = (defZero - damageData.DefPenetrate).Max(0);
                                var defenseRate = 1.0 - (DoubleWithEx)num3 / (defZero + 100.0);
                                criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * defenseRate);
                                criticalData.ExpectedDamageNotCritical = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageNotCritical * defenseRate);

                                if (!isDamagedEnergyCalculationChanged)
                                {
                                    criticalData.ExpectedDamageForEnergyCalc = criticalData.ExpectedDamage;
                                }

                                break;
                            case DamageData.eDamageType.MGC:
                                var magicDefZero = damageData.Target.GetMagicDefZero();
                                var num4 = (magicDefZero - damageData.DefPenetrate).Max(0);
                                var magicDefenseRate = 1.0 - (DoubleWithEx)num4 / (magicDefZero + 100.0);
                                criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * magicDefenseRate);
                                criticalData.ExpectedDamageNotCritical = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageNotCritical * magicDefenseRate);

                                if (!isDamagedEnergyCalculationChanged)
                                {
                                    criticalData.ExpectedDamageForEnergyCalc = criticalData.ExpectedDamage;
                                }

                                break;
                        }

                        if (isDamagedEnergyCalculationChanged)
                        {
                            switch (damageType)
                            {
                                case DamageData.eDamageType.ATK:
                                    var defZero = damageData.Target.GetDefZeroForDamagedEnergy();
                                    var num3 = (defZero - damageData.DefPenetrate).Max(0);
                                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * (1.0 - (DoubleWithEx)num3 / (defZero + 100.0)));

                                    break;
                                case DamageData.eDamageType.MGC:
                                    var magicDefZero = damageData.Target.GetMagicDefZeroForDamagedEnergy();
                                    var num4 = (magicDefZero - damageData.DefPenetrate).Max(0);

                                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * (1.0 - (DoubleWithEx)num4 / (magicDefZero + 100.0)));

                                    break;
                            }
                        }
                    }

                    var unit = damageData.Source;
                    if (damageData.ActionType == eActionType.ENCHANT_STRIKE_BACK)
                        unit = damageData.StrikeBackSource;
                    var talentDamageRate = _target.Owner.CalcTalentDamageRate(
                        damageData.ActionType,
                        unit,
                        damageData.Target,
                        damageData.TargetIncludeMyTeam,
                        damageData.IgnoreTalentBonusForRatioSlip,
                        out bool isNoDamageByResist
                    );
                    criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * talentDamageRate);
                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * talentDamageRate);
                    criticalData.ExpectedDamageNotCritical = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageNotCritical * talentDamageRate);
                    criticalData.ExpectedIsNoDamageByResist = isNoDamageByResist;
                    criticalData.CriticalRate = damageData.CriticalDamageRate;
                    total += criticalData.ExpectedDamage;
                    criticalDataList.Add(criticalData);
                }
                CriticalDataDictionary.Add(_target, criticalDataList);
                TotalDamageDictionary.Add(_target, total);
            }

            var hit = CriticalDataDictionary[_target][_num];
            damageData.AttackSegment = _num + 1;
            damageData.AttackRollId = hit.PreRollId;
            damageData.critVar = hit.critVar;
            damageData.IsLogBarrierCritical = hit.IsCritical;
            damageData.LogBarrierExpectedDamage = hit.ExpectedDamage;
            damageData.LogBarrierExpectedDamageForEnergyCalc = hit.ExpectedDamageForEnergyCalc;
            damageData.LogBarrierExpectedIsNoDamageByResist = hit.ExpectedIsNoDamageByResist;
            damageData.TotalDamageForLogBarrier = total;
            if (flag)
            {
                _target.Owner.RecoverDodgeTP(damageData.DamageType, (long)damageData.Damage,
                    damageData.ActionType, damageData.TargetIncludeMyTeam, (long)hit.ExpectedDamageNotCritical,
                    (long)damageData.TotalDamageForLogBarrier, damageData.LogBarrierExpectedIsNoDamageByResist,
                    damageData.Source, damageData.IgnoreDef, damageData.Target, damageData.DefPenetrate, null, _skill, EnergyChargeMultiple,
                    IgnoreTriggerCausedByTrigger, this);
                return;
            }

            damageData.IgnoreStrikeBackAndAllUnitDamageCutTrigger = IgnoreTriggerCausedByTrigger;
            _target.Owner.lastBarrier = null;
            if (_target.Owner.SetDamage(damageData, true, ActionId, OnDamageHit, _skill: _skill, _onDefeat: OnDefeatEnemy, _damageWeight: ActionExecTimeList[_num].Weight, _damageWeightSum: ActionWeightSum, _energyChargeMultiple: EnergyChargeMultiple, callBack: action, _usedChargeEnergyByReceiveDamage: UsedChargeEnergyByReceiveDamage) != 0L)
                HitOnceDic[_target] = true;
            HitOnceProbDic[_target] = _target.Owner.lastBarrier;
            //if (_skill.AnimId != eSpineCharacterAnimeId.ATTACK)
            //    return;
            //_target.ShowHitEffect(_source.ToadDatas.Count > 0 ? _skill.WeaponType : _source.WeaponSeType, _skill, _source.IsLeftDir);
        }

        protected override double getCriticalDamageRate(ValueDictionary _valueDictionary) => BattleUtil.Approximately((double)_valueDictionary[eValueNumber.VALUE_6], 0d) ? 1d : _valueDictionary[eValueNumber.VALUE_6];

        public override void SetLevel(float _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }
        protected override DamageData createDamageData(UnitCtrl _source, BasePartsData _target, int _num, ValueDictionary _valueDictionary, AttackActionBase.eAttackType _actionDetail1, bool _isCritical, Skill _skill, eActionType _actionTypeForSource, bool _isPhysicalForTarget)
        {
            DamageData damageData = base.createDamageData(_source, _target, _num, _valueDictionary, _actionDetail1, _isCritical, _skill, _actionTypeForSource, _isPhysicalForTarget);
            long num = BattleUtil.DoubleToLong((double)_valueDictionary[eValueNumber.VALUE_7]);
            if (num > 0)
            {
                damageData.DefPenetrate += num;
            }
            return damageData;
        }
    }
}
