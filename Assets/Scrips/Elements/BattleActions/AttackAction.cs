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
            var battle = MyGameCtrl.Instance.tempData;
            var settings = battle.isGuildBattle ? battle.randomData : null;
            ResolveAttackHit(damageData, _skill, _num, x, settings, BattleHeaderController.CurrentFrameCount,
                MainManager.Instance.PlayerSetting.tpCalculationChanged, _starttime);
            if (_isCritical) damageData.CriticalRate = 1f;
            if (flag)
            {
                _target.Owner.RecoverDodgeTP(damageData.DamageType, (int)damageData.Damage, damageData.ActionType, false, (int)base.CriticalDataDictionary[_target][_num].ExpectedDamageNotCritical, (int)damageData.TotalDamageForLogBarrier, damageData.Source, damageData.IgnoreDef, damageData.Target, damageData.DefPenetrate, null, _skill, EnergyChargeMultiple);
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

        internal void ResolveAttackHit(DamageData damageData, Skill skill, int hitIndex, double selector,
            GuildRandomData settings, int frame, bool separateEnergyDef, float actionTime)
        {
            var target = damageData.Target;
            if (!CriticalDataDictionary.TryGetValue(target, out var segments))
            {
                bool enemy = target.Owner.IsOther;
                bool? global = null;
                if (settings != null)
                {
                    if (enemy ? settings.ForceNoCritical_player : settings.ForceNoCritical_enemy) global = false;
                    if (enemy && settings.ForceCritical_player) global = true;
                }

                int count = ActionExecTimeList.Count;
                bool timed = hitIndex + 1 < count &&
                    settings?.NeedsAttackClock(damageData.Source, target.Owner, skill, frame) == true;
                var clock = timed ? new BattleManager.AttackClock(battleManager, frame, actionTime) : default;
                int firstNumber = 0;
                var first = settings?.AttackRule(damageData.Source, target.Owner, skill, frame, true, out firstNumber);
                int earlierNumber = firstNumber;
                var earlier = hitIndex > 0 && first?.fixTimeExec == true
                    ? settings.AttackRule(damageData.Source, target.Owner, skill, null, true, out earlierNumber) : first;
                LongWithEx total = 0;
                segments = new CriticalData[count];
                for (int index = 0; index < count; ++index)
                {
                    // Missed earlier indices still contribute to the original
                    // target total, but have no eligible impact frame to bind.
                    var rule = index < hitIndex ? earlier : first;
                    int ruleNumber = index < hitIndex ? earlierNumber : firstNumber;
                    if (timed && index > hitIndex)
                    {
                        float scheduled = ExecTime != null && index < ExecTime.Length
                            ? ExecTime[index] : ActionExecTimeList[index].Time;
                        frame = clock.Next(scheduled);
                        rule = settings.AttackRule(damageData.Source, target.Owner, skill, frame, true, out ruleNumber);
                    }
                    bool guaranteed = BattleUtil.GuaranteedCriticalSegment(selector, index);
                    float rate = guaranteed ? 1f : damageData.CriticalRate;
                    var data = new RandomData(damageData.Source, target.Owner, ActionId, 1, rate, damageData.CriticalDamageRate);
                    float roll = BattleManager.DrawRoll(ref data);
                    var amount = BattleUtil.DoubleToLong(damageData.TotalDamageForLogBarrier * ActionExecTimeList[index].Weight / ActionWeightSum);
                    var segment = PreRoll(damageData, amount, separateEnergyDef, guaranteed, rate, roll, data.id,
                        global, rule?.ForcesCritical);
                    if (BattleManager.OnCallRandom != null)
                    {
                        // Earlier misses have no matching frame. Without a time window we never
                        // project later frames just to fill the diagnostic column.
                        int? matchFrame = index == hitIndex || (timed && index > hitIndex) ? frame : (int?)null;
                        if (guaranteed) data.criticalDecision.Origin = CriticalDecision.Source.Guaranteed;
                        else if (!BattleUtil.HasCriticalMultiplier(damageData.CriticalDamageRate))
                            data.criticalDecision.Origin = CriticalDecision.Source.NoMultiplier;
                        else data.criticalDecision = CriticalDecision.Capture(matchFrame, global.HasValue, rule, ruleNumber);
                        BattleManager.RecordCritical(data, segment.IsCritical, index + 1);
                    }
                    total += segment.ExpectedDamage;
                    segments[index] = segment;
                }
                CriticalDataDictionary.Add(target, segments);
                TotalDamageDictionary.Add(target, total);
            }

            damageData.AttackSegment = hitIndex + 1;
            ApplyHit(damageData, segments[hitIndex], TotalDamageDictionary[target]);
        }

        private static CriticalData PreRoll(DamageData damage, LongWithEx amount, bool separateEnergyDef,
            bool guaranteed, float rate, float roll, int randomId, bool? global, bool? forced)
        {
            var target = damage.Target;
            // Snapshot the first hit's modifiers. Each outcome must round after critical,
            // defence and talent separately, including the independent damage used for TP.
            DoubleWithEx defense = 1d, energyDefense = 1d;
            if (!damage.IgnoreDef)
            {
                var type = damage.DamageType;
                if (target.Owner.ReduceDamageByHigherDefData?.Enable == true)
                {
                    var physical = target.GetDefZero();
                    var magic = target.GetMagicDefZero();
                    if (physical != magic)
                        type = physical > magic ? DamageData.eDamageType.ATK : DamageData.eDamageType.MGC;
                }
                if (type == DamageData.eDamageType.ATK || type == DamageData.eDamageType.MGC)
                {
                    bool physical = type == DamageData.eDamageType.ATK;
                    var def = physical ? target.GetDefZero() : target.GetMagicDefZero();
                    defense = 1d - (DoubleWithEx)(def - damage.DefPenetrate).Max(0) / (def + 100d);
                    energyDefense = defense;
                    if (separateEnergyDef)
                    {
                        var energyDef = physical ? target.GetDefZeroForDamagedEnergy() : target.GetMagicDefZeroForDamagedEnergy();
                        energyDefense = 1d - (DoubleWithEx)(energyDef - damage.DefPenetrate).Max(0) / (energyDef + 100d);
                    }
                }
            }
            double talent = target.Owner.CalcTalentDamageRate(damage.ActionType, damage.Source, target,
                damage.TargetIncludeMyTeam, damage.IgnoreTalentBonusForRatioSlip, out bool resisted);

            CriticalData Compute(bool critical, DoubleWithEx variable)
            {
                var hit = BattleUtil.DoubleToLong((DoubleWithEx)amount * (1d + variable * (2d * damage.CriticalDamageRate - 1d)));
                var actual = damage.IgnoreDef ? hit : BattleUtil.DoubleToLong((DoubleWithEx)hit * defense);
                var energy = separateEnergyDef && !damage.IgnoreDef
                    ? BattleUtil.DoubleToLong((DoubleWithEx)hit * energyDefense) : actual;
                return new CriticalData
                {
                    PreRollId = randomId,
                    IsCritical = critical, critVar = variable, CriticalRate = damage.CriticalDamageRate,
                    ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)actual * talent),
                    ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)energy * talent),
                    ExpectedIsNoDamageByResist = resisted
                };
            }

            if (guaranteed || !BattleUtil.HasCriticalMultiplier(damage.CriticalDamageRate))
                return Compute(guaranteed, guaranteed ? 1d : 0d);
            bool critical = forced ?? global ?? BattleUtil.IsCritical(roll, rate);
            return Compute(critical, BattleUtil.CriticalVariable(rate, critical, forced.HasValue || global.HasValue, randomId));
        }

        private static void ApplyHit(DamageData damage, CriticalData hit, LongWithEx total)
        {
            damage.critVar = hit.critVar;
            damage.IsLogBarrierCritical = hit.IsCritical;
            damage.AttackRollId = hit.PreRollId;
            damage.LogBarrierExpectedDamage = hit.ExpectedDamage;
            damage.LogBarrierExpectedDamageForEnergyCalc = hit.ExpectedDamageForEnergyCalc;
            damage.LogBarrierExpectedIsNoDamageByResist = hit.ExpectedIsNoDamageByResist;
            // CN 11.7.2 reads the first roll's target total on every hit, even
            // without a state barrier. No hit is substituted at settlement.
            damage.TotalDamageForLogBarrier = total;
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
