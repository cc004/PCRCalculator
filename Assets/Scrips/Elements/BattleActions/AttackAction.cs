// Decompiled with JetBrains decompiler
// Type: Elements.AttackAction
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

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
        private readonly Dictionary<BasePartsData, long> damageDealt = new Dictionary<BasePartsData, long>();

        public override void ReadyAction(UnitCtrl source, UnitActionController controller, Skill skill)
        {
            base.ReadyAction(source, controller, skill);
            damageDealt.Clear();
        }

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
                EnergyChargeMultiple = 1.0 - ActionDetail3 / 100.0;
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
            bool _isCritical = x < 0 || x == _num + 1;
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
                    double criticalRate = damageData.CriticalRate;
                    bool guaranteedCritical = x < 0 || x == index + 1;
                    if (guaranteedCritical)
                    {
                        criticalRate = 1f;
                    }

                    CriticalData criticalData = new CriticalData();
                    var data = new RandomData(_source, _target.Owner, ActionId, 1, criticalRate,
                        damageData.CriticalDamageRate);
                    double num2 = BattleManager.Random(0.0f, 1f,
                        ref data);


                    if (MyGameCtrl.Instance.tempData.isGuildBattle && (MyGameCtrl.Instance.tempData.randomData.ForceNoCritical_player && _target.Owner.IsOther || MyGameCtrl.Instance.tempData.randomData.ForceNoCritical_enemy && !_target.Owner.IsOther))
                        num2 = 1;
                    if (MyGameCtrl.Instance.tempData.isGuildBattle && MyGameCtrl.Instance.tempData.randomData.ForceCritical_player && _target.Owner.IsOther)
                        num2 = 0;
                    //start add
                    if (MyGameCtrl.Instance.tempData.isGuildBattle && MyGameCtrl.Instance.tempData.randomData.TryJudgeRandomSpecialSetting(damageData.Source, _target.Owner, _skill, eActionType.ATTACK, BattleHeaderController.CurrentFrameCount, out float fix))
                    {
                        num2 = fix;
                    }

                    criticalData.ExpectedDamageForEnergyCalc = criticalData.ExpectedDamage = BattleUtil.DoubleToLong(damageData.TotalDamageForLogBarrier * ActionExecTimeList[index].Weight / ActionWeightSum);

                    //if (num2 <= criticalRate && damageData.CriticalDamageRate != 0.0)
                    if (guaranteedCritical)
                    {
                        criticalData.critVar = 1.0;
                        criticalData.IsCritical = true;
                    }
                    else if (damageData.CriticalDamageRate != 0.0 && damageData.CriticalRateForLogBarrier != 0f)
                    {
                        if (num2 <= criticalRate)
                            criticalData.IsCritical = true;
                        criticalData.critVar = DoubleWithEx.Binomial(criticalRate, criticalData.IsCritical,
#if !DONT_USE_EX
                            $"rnd:{data.id}:{(int)(criticalRate * 1000)}",
#else
                            null,
#endif
                            data.id);
                    }
                    else
                        criticalData.critVar = 0.0;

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
                                //criticalData.ExpectedDamageNotCritical = (criticalData.ExpectedDamageNotCritical * (1f - num3 / (defZero + 100f))).Floor();

                                if (!isDamagedEnergyCalculationChanged)
                                {
                                    criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * (1.0 - (DoubleWithEx)num3 / (defZero + 100.0)));
                                }

                                break;
                            case DamageData.eDamageType.MGC:
                                var magicDefZero = damageData.Target.GetMagicDefZero();
                                var num4 = (magicDefZero - damageData.DefPenetrate).Max(0);
                                criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * (1.0 - (DoubleWithEx)num4 / (magicDefZero + 100.0)));
                                //criticalData.ExpectedDamageNotCritical = (criticalData.ExpectedDamageNotCritical * (1f - num4 / (magicDefZero + 100f))).Floor();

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
                _target.Owner.RecoverDodgeTP(damageData.DamageType, (int)damageData.Damage, damageData.ActionType, false, (int)base.CriticalDataDictionary[_target][_num].ExpectedDamageNotCritical, (int)damageData.TotalDamageForLogBarrier, damageData.Source, damageData.IgnoreDef, damageData.Target, damageData.DefPenetrate, null, _skill, EnergyChargeMultiple);
                return;
            }

            _target.Owner.lastBarrier = null;
            long dealt = _target.Owner.SetDamage(damageData, true, ActionId, OnDamageHit, _skill: _skill, _onDefeat: OnDefeatEnemy, _damageWeight: ActionExecTimeList[_num].Weight, _damageWeightSum: ActionWeightSum, _energyChargeMultiple: EnergyChargeMultiple, callBack: action, _usedChargeEnergyByReceiveDamage: UsedChargeEnergyByReceiveDamage);
            if (dealt != 0)
                HitOnceDic[_target] = true;
            HitOnceProbDic[_target] = _target.Owner.lastBarrier;

            damageDealt.TryGetValue(_target, out long previous);
            damageDealt[_target] = previous + damageData.DamageBeforeShield;
            if (_num == ActionExecTimeList.Count - 1 && damageDealt[_target] > 0)
            {
                var effects = damageData.DamageType == DamageData.eDamageType.ATK ? _source.PhysicalFollowUp : _source.MagicFollowUp;
                double extra = 0;
                foreach (var effect in effects)
                    extra += effect.Calculate(damageDealt[_target]);
                if (extra > 0)
                {
                    var followUp = new DamageData
                    {
                        Damage = BattleUtil.DoubleToLong(extra), DamageType = damageData.DamageType,
                        Source = _source, SourceForDamageNumEffect = _source, Target = _target,
                        ActionType = eActionType.FOLLOW_UP_DAMAGE, IgnoreDef = true, LifeSteal = damageData.LifeSteal
                    };
                    _target.Owner.SetDamage(followUp, false, ActionId, _skill: _skill, _energyAdd: false,
                        _onDefeat: OnDefeatEnemy, _energyChargeMultiple: EnergyChargeMultiple,
                        _usedChargeEnergyByReceiveDamage: UsedChargeEnergyByReceiveDamage);
                }
            }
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
