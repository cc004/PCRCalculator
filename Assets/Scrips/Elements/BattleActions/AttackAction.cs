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
            if (flag && base.battleManager.DodgeTPRecoverRatio == 0)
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
            if (!TotalDamageDictionary.ContainsKey(_target))
            {
                bool isDamagedEnergyCalculationChanged = MainManager.Instance.PlayerSetting.tpCalculationChanged;

                LongWithEx num1 = 0;
                List<CriticalData> criticalDataList = new List<CriticalData>();
                for (int index = 0; index < ActionExecTimeList.Count; ++index)
                {
                    bool guaranteedCritical = BattleUtil.GuaranteedCriticalSegment(x, index);
                    float criticalRate = guaranteedCritical ? 1f : damageData.CriticalRate;

                    CriticalData criticalData = new CriticalData();
                    var data = new RandomData(_source, _target.Owner, ActionId, 1, criticalRate,
                        damageData.CriticalDamageRate);
                    float num2 = BattleManager.Random(0.0f, 1f,
                        ref data);
                    bool criticalRandomOverridden = false;

                    if (MyGameCtrl.Instance.tempData.isGuildBattle && (MyGameCtrl.Instance.tempData.randomData.ForceNoCritical_player && _target.Owner.IsOther || MyGameCtrl.Instance.tempData.randomData.ForceNoCritical_enemy && !_target.Owner.IsOther))
                    {
                        num2 = 1;
                        criticalRandomOverridden = true;
                    }
                    if (MyGameCtrl.Instance.tempData.isGuildBattle && MyGameCtrl.Instance.tempData.randomData.ForceCritical_player && _target.Owner.IsOther)
                    {
                        num2 = 0;
                        criticalRandomOverridden = true;
                    }
                    //start add
                    if (MyGameCtrl.Instance.tempData.isGuildBattle && MyGameCtrl.Instance.tempData.randomData.TryJudgeRandomSpecialSetting(damageData.Source, _target.Owner, _skill, eActionType.ATTACK, BattleHeaderController.CurrentFrameCount, out float fix))
                    {
                        num2 = fix;
                        criticalRandomOverridden = true;
                    }

                    criticalData.ExpectedDamageNotCritical = criticalData.ExpectedDamageForEnergyCalc = criticalData.ExpectedDamage = BattleUtil.DoubleToLong(damageData.TotalDamageForLogBarrier * ActionExecTimeList[index].Weight / ActionWeightSum);

                    if (guaranteedCritical)
                    {
                        criticalData.critVar = 1.0;
                        criticalData.IsCritical = true;
                    }
                    else if (BattleUtil.HasCriticalMultiplier(damageData.CriticalDamageRate))
                    {
                        criticalData.IsCritical = BattleUtil.IsCritical(num2, criticalRate, criticalRandomOverridden);
                        criticalData.critVar = BattleUtil.CriticalVariable(criticalRate, criticalData.IsCritical,
                            criticalRandomOverridden, data.id);
                    }
                    else
                    {
                        criticalData.critVar = 0.0;
                    }

                    criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * (1 + criticalData.critVar * (2.0 * damageData.CriticalDamageRate - 1)));

                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * (1 + criticalData.critVar * (2.0 * damageData.CriticalDamageRate - 1)));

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
                                criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * (1.0 - (DoubleWithEx)num3 / (defZero + 100.0)));
                                criticalData.ExpectedDamageNotCritical = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageNotCritical * (1.0 - (DoubleWithEx)num3 / (defZero + 100.0)));

                                if (!isDamagedEnergyCalculationChanged)
                                {
                                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * (1.0 - (DoubleWithEx)num3 / (defZero + 100.0)));
                                }

                                break;
                            case DamageData.eDamageType.MGC:
                                var magicDefZero = damageData.Target.GetMagicDefZero();
                                var num4 = (magicDefZero - damageData.DefPenetrate).Max(0);
                                criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * (1.0 - (DoubleWithEx)num4 / (magicDefZero + 100.0)));
                                criticalData.ExpectedDamageNotCritical = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageNotCritical * (1.0 - (DoubleWithEx)num4 / (magicDefZero + 100.0)));

                                if (!isDamagedEnergyCalculationChanged)
                                {
                                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * (1.0 - (DoubleWithEx)num4 / (magicDefZero + 100.0)));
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
                    criticalData.ExpectedDamageNotCritical = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageNotCritical * talentDamageRate);
                    criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * talentDamageRate);
                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * talentDamageRate);
                    criticalData.ExpectedIsNoDamageByResist = isNoDamageByResist;
                    criticalData.CriticalRate = damageData.CriticalDamageRate;
                    num1 += criticalData.ExpectedDamage;
                    criticalDataList.Add(criticalData);
                }
                CriticalDataDictionary.Add(_target, criticalDataList);
                TotalDamageDictionary.Add(_target, num1);
            }

            if (_isCritical) damageData.CriticalRate = 1f;

            damageData.critVar = CriticalDataDictionary[_target][_num].critVar;
            damageData.IsLogBarrierCritical = CriticalDataDictionary[_target][_num].IsCritical;
            damageData.LogBarrierExpectedDamage = CriticalDataDictionary[_target][_num].ExpectedDamage;
            damageData.LogBarrierExpectedDamageForEnergyCalc = CriticalDataDictionary[_target][_num].ExpectedDamageForEnergyCalc;
            damageData.LogBarrierExpectedIsNoDamageByResist = CriticalDataDictionary[_target][_num].ExpectedIsNoDamageByResist;
            damageData.TotalDamageForLogBarrier = TotalDamageDictionary[_target];
            if (flag)
            {
                _target.Owner.RecoverDodgeTP(damageData.DamageType, (long)damageData.Damage, damageData.ActionType,
                    damageData.TargetIncludeMyTeam, (long)CriticalDataDictionary[_target][_num].ExpectedDamageNotCritical,
                    (long)damageData.TotalDamageForLogBarrier, damageData.LogBarrierExpectedIsNoDamageByResist,
                    damageData.Source, damageData.IgnoreDef, damageData.Target, damageData.DefPenetrate, null,
                    _skill, EnergyChargeMultiple, damageData.IgnoreStrikeBackAndAllUnitDamageCutTrigger, this);
                return;
            }

            _target.Owner.lastBarrier = null;
            if (_target.Owner.SetDamage(damageData, true, ActionId, OnDamageHit, _skill: _skill, _onDefeat: OnDefeatEnemy, _damageWeight: ActionExecTimeList[_num].Weight, _damageWeightSum: ActionWeightSum, _energyChargeMultiple: EnergyChargeMultiple, callBack: action, _usedChargeEnergyByReceiveDamage: UsedChargeEnergyByReceiveDamage) != 0L)
                HitOnceDic[_target] = true;
            HitOnceProbDic[_target] = _target.Owner.lastBarrier;
            //if (_skill.AnimId != eSpineCharacterAnimeId.ATTACK)
            //    return;
            //_target.ShowHitEffect(_source.ToadDatas.Count > 0 ? _skill.WeaponType : _source.WeaponSeType, _skill, _source.IsLeftDir);
        }

        protected override double getCriticalDamageRate(ValueDictionary _valueDictionary) => _valueDictionary[eValueNumber.VALUE_6] == 0.0 ? 1f : _valueDictionary[eValueNumber.VALUE_6];

        public override void SetLevel(float _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }
        protected override DamageData createDamageData(UnitCtrl _source, BasePartsData _target, int _num, ValueDictionary _valueDictionary, AttackActionBase.eAttackType _actionDetail1, bool _isCritical, Skill _skill, eActionType _actionTypeForSource, bool _isPhysicalForTarget)
        {
            DamageData damageData = base.createDamageData(_source, _target, _num, _valueDictionary, _actionDetail1, _isCritical, _skill, _actionTypeForSource, _isPhysicalForTarget);
            int num = (int)_valueDictionary[eValueNumber.VALUE_7];
            if (num > 0)
            {
                damageData.DefPenetrate += num;
            }
            return damageData;
        }
    }
}
