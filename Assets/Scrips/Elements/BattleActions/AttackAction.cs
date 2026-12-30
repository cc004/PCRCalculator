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
#if DONT_USE_EX
        public Dictionary<BasePartsData, long> TotalDamageDictionaryForFollowUpDamage { get; private set; } = new();
#else
        public Dictionary<BasePartsData, LongWithEx> TotalDamageDictionaryForFollowUpDamage { get; private set; } = new();
#endif
        public override void ReadyAction(UnitCtrl _source, UnitActionController _sourceActionController, Skill _skill)
        {
            base.ReadyAction(_source, _sourceActionController, _skill);
            TotalDamageDictionaryForFollowUpDamage.Clear();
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
                EnergyChargeMultiple = 1d - ActionDetail3 / 100d;
            _target.IncrementUbAttackHitCount();
            eAttackType actionDetail1 = (eAttackType)ActionDetail1;
            if (_num == 0)
            {
                var owner = _target.Owner;
                if (owner.IsAbnormalState(UnitCtrl.eAbnormalState.DAMAGE_LIMIT_ATK))
                {
                    base.LimitDamageDictionaryAtk[_target] = BattleUtil.DoubleToLong(owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ATK));
                }
                if (owner.IsAbnormalState(UnitCtrl.eAbnormalState.DAMAGE_LIMIT_MGC))
                {
                    // CN 11.7.2 stores the magic limit in the ATK dictionary on the first hit.
                    base.LimitDamageDictionaryAtk[_target] = BattleUtil.DoubleToLong(owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_MGC));
                }
                if (owner.IsAbnormalState(UnitCtrl.eAbnormalState.DAMAGE_LIMIT_ALL))
                {
                    if (base.LimitDamageDictionaryAtk.ContainsKey(_target))
                    {
                        base.LimitDamageDictionaryAtk[_target] = BattleUtil.DoubleToLong(Math.Min(owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL), base.LimitDamageDictionaryAtk[_target]));
                    }
                    else
                    {
                        base.LimitDamageDictionaryAtk.Add(_target, BattleUtil.DoubleToLong(owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL)));
                    }
                    if (base.LimitDamageDictionaryMgc.ContainsKey(_target))
                    {
                        base.LimitDamageDictionaryMgc[_target] = BattleUtil.DoubleToLong(Math.Min(owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL), base.LimitDamageDictionaryMgc[_target]));
                    }
                    else
                    {
                        // The native missing-MGC branch calls Add on ATK, even if the key exists.
                        base.LimitDamageDictionaryAtk.Add(_target, BattleUtil.DoubleToLong(owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.DAMAGE_LIMIT_ALL)));
                    }
                }
            }

            if (!HitOnceDic.ContainsKey(_target))
            {
                HitOnceDic.Add(_target, false);
                HitOnceKeyList.Add(_target);
            }
            bool flag = judgeMiss(_target, _source, _num, _skill, actionDetail1);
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
                    var criticalData = new CriticalData();
                    float criticalRate = damageData.CriticalRateForLogBarrier;
                    var data = new RandomData(_source, _target.Owner, ActionId, 1, criticalRate, damageData.CriticalDamageRate);
                    float roll = BattleManager.DrawRoll(ref data);
                    criticalData.ExpectedDamageForEnergyCalc = criticalData.ExpectedDamage = BattleUtil.DoubleToLong(
                        damageData.TotalDamageForLogBarrier * ActionExecTimeList[index].Weight / ActionWeightSum);
                    criticalData.ExpectedDamageNotCritical = criticalData.ExpectedDamage;
                    bool rolledCritical = BattleUtil.LessThanOrApproximately(roll, criticalRate)
                        && !BattleUtil.Approximately(damageData.CriticalDamageRate, 0d)
                        && !BattleUtil.Approximately(criticalRate, 0f);
                    bool guaranteedCritical = BattleUtil.GuaranteedCriticalSegment(x, index);
                    criticalData.IsCritical = rolledCritical || guaranteedCritical;
                    if (guaranteedCritical)
                    {
                        data.targetResult = 1d;
                        criticalData.critVar = 1d;
                    }
                    else if (BattleUtil.HasCriticalMultiplier(damageData.CriticalDamageRate))
                    {
                        criticalData.IsCritical = rule?.ForcesCritical ?? global ?? rolledCritical;
                        criticalData.critVar = BattleUtil.CriticalVariable(criticalRate, criticalData.IsCritical,
                            rule != null || global.HasValue, data.id);
                    }
                    else
                        criticalData.critVar = 0d;

                    if (BattleManager.OnCallRandom != null)
                    {
                        AttackRoll.Record(criticalData, data.id, index + 1);
                        int? matchFrame = index == _num || (timed && index > _num) ? frame : (int?)null;
                        if (guaranteedCritical) data.criticalDecision.Origin = CriticalDecision.Source.Guaranteed;
                        else if (!BattleUtil.HasCriticalMultiplier(damageData.CriticalDamageRate))
                            data.criticalDecision.Origin = CriticalDecision.Source.NoMultiplier;
                        else data.criticalDecision = CriticalDecision.Capture(matchFrame, global.HasValue, rule, ruleNumber);
                        BattleManager.RecordCritical(data, criticalData.IsCritical, index + 1);
                    }
#if !DONT_USE_EX
                    if (!criticalData.critVar.IsConstant)
                    {
                        var damage = (DoubleWithEx)criticalData.ExpectedDamage;
                        var energy = (DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc;
                        criticalData.ExpectedDamage = LongWithEx.SelectCritical(criticalData.critVar,
                            BattleUtil.DoubleToLong((damage + damage) * damageData.CriticalDamageRate), criticalData.ExpectedDamage);
                        criticalData.ExpectedDamageForEnergyCalc = LongWithEx.SelectCritical(criticalData.critVar,
                            BattleUtil.DoubleToLong((energy + energy) * damageData.CriticalDamageRate), criticalData.ExpectedDamageForEnergyCalc);
                    }
                    else
#endif
                    if (criticalData.IsCritical)
                    {
                        var damage = (DoubleWithEx)criticalData.ExpectedDamage;
                        criticalData.ExpectedDamage = BattleUtil.DoubleToLong((damage + damage) * damageData.CriticalDamageRate);
                        var energy = (DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc;
                        criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((energy + energy) * damageData.CriticalDamageRate);
                    }

                    if (!damageData.IgnoreDef && damageData.DamageType != DamageData.eDamageType.NONE)
                    {
                        var def = damageData.Target.GetDefZero();
                        var magicDef = damageData.Target.GetMagicDefZero();
                        var damageType = damageData.DamageType;
                        var higherDef = damageData.Target.Owner.ReduceDamageByHigherDefData;
                        if (higherDef != null && (double)def != (double)magicDef && higherDef.Enable)
                            damageType = (double)def > (double)magicDef ? DamageData.eDamageType.ATK : DamageData.eDamageType.MGC;
                        if (damageType == DamageData.eDamageType.ATK || damageType == DamageData.eDamageType.MGC)
                        {
                            DoubleWithEx defense, energyDefense;
                            if (damageType == DamageData.eDamageType.ATK)
                            {
                                defense = (DoubleWithEx)damageData.Target.GetDefZero();
                                energyDefense = isDamagedEnergyCalculationChanged
                                    ? (DoubleWithEx)damageData.Target.GetDefZeroForDamagedEnergy() : defense;
                            }
                            else
                            {
                                defense = (DoubleWithEx)damageData.Target.GetMagicDefZero();
                                energyDefense = isDamagedEnergyCalculationChanged
                                    ? (DoubleWithEx)damageData.Target.GetMagicDefZeroForDamagedEnergy() : defense;
                            }
                            var reduced = (defense - (double)damageData.DefPenetrate).Max(0d);
                            var energyReduced = (energyDefense - (double)damageData.DefPenetrate).Max(0d);
                            var defenseRate = 1d - reduced / (defense + 100d);
                            criticalData.ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamage * defenseRate);
                            criticalData.ExpectedDamageNotCritical = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageNotCritical * defenseRate);
                            var energyRate = 1d - energyReduced / (energyDefense + 100d);
                            criticalData.ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)criticalData.ExpectedDamageForEnergyCalc * energyRate);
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
            damageData.critVar = hit.critVar;
            damageData.IsLogBarrierCritical = hit.IsCritical;
            damageData.LogBarrierExpectedDamage = hit.ExpectedDamage;
            damageData.LogBarrierExpectedDamageForEnergyCalc = hit.ExpectedDamageForEnergyCalc;
            damageData.LogBarrierExpectedIsNoDamageByResist = hit.ExpectedIsNoDamageByResist;
            damageData.TotalDamageForLogBarrier = total;
            if (flag)
            {
                _target.Owner.RecoverDodgeTP(damageData.DamageType, damageData.Damage,
                    damageData.ActionType, damageData.TargetIncludeMyTeam, hit.ExpectedDamageNotCritical,
                    damageData.TotalDamageForLogBarrier, damageData.LogBarrierExpectedIsNoDamageByResist,
                    damageData.Source, damageData.IgnoreDef, damageData.Target, damageData.DefPenetrate, null, _skill, EnergyChargeMultiple,
                    IgnoreTriggerCausedByTrigger, this);
                return;
            }

            damageData.IgnoreStrikeBackAndAllUnitDamageCutTrigger = IgnoreTriggerCausedByTrigger;
            if (BattleManager.OnCallRandom != null) AttackRoll.Link(hit, damageData);
            _target.Owner.lastBarrier = null;
            if (_target.Owner.SetDamage(damageData, true, ActionId, OnDamageHit, _skill: _skill, _onDefeat: OnDefeatEnemy, _damageWeight: ActionExecTimeList[_num].Weight, _damageWeightSum: ActionWeightSum, _energyChargeMultiple: EnergyChargeMultiple, callBack: action, _usedChargeEnergyByReceiveDamage: UsedChargeEnergyByReceiveDamage) != 0L)
                HitOnceDic[_target] = true;
            HitOnceProbDic[_target] = _target.Owner.lastBarrier;

            if (ExecTime.Length - 1 != _num)
                return;
            var effects = isPhysicalForTarget ? _source.PhysicalFollowUpDamageDataList : _source.MagicFollowUpDamageDataList;
            if (effects.Count == 0 || !TotalDamageDictionaryForFollowUpDamage.TryGetValue(_target, out var accumulated))
                return;
#if DONT_USE_EX
            if (accumulated <= 0L)
                return;
            double followUp = 0.0;
            foreach (var effect in effects)
                followUp += effect.CalcFollowUpDamage((double)accumulated);
            if (followUp > 0.0)
#else
            // Apply each cap before summing. A positive fraction still generates a hit.
            var followUpBase = (DoubleWithEx)accumulated.Max(0L);
            DoubleWithEx followUp = 0.0;
            foreach (var effect in effects)
            {
                var amount = followUpBase * effect.FollowUpDamageRate;
                followUp += effect.FollowUpDamageLimit <= 0d ? amount : amount.Min(effect.FollowUpDamageLimit);
            }
            var active = followUp.Above(0d);
            if (!active.StrictlyEquals(0d))
#endif
            {
                int blackOutCount = battleManager.GetBlackOutUnitLength();
                var extra = new DamageData
                {
                    Damage = BattleUtil.DoubleToLong(followUp),
#if !DONT_USE_EX
                    FollowUpActive = active,
#endif
                    DamageType = damageData.DamageType,
                    Source = _source,
                    ActionType = eActionType.FOLLOW_UP_DAMAGE,
                    SourceForDamageNumEffect = _source,
                    Target = _target,
                    IgnoreDef = true,
                    LifeSteal = damageData.LifeSteal
                };
                long dealt = _target.Owner.SetDamage(extra, false, ActionId, null, blackOutCount == 0 && (double)followUp > 0d,
                    _skill, false, OnDefeatEnemy, false, 1.0, 1.0, null, EnergyChargeMultiple, UsedChargeEnergyByReceiveDamage);
                if (blackOutCount != 0 && (double)followUp > 0d)
                    _target.UbFollowUpDamage.Add(dealt);
            }
            //if (_skill.AnimId != eSpineCharacterAnimeId.ATTACK)
            //    return;
            //_target.ShowHitEffect(_source.ToadDatas.Count > 0 ? _skill.WeaponType : _source.WeaponSeType, _skill, _source.IsLeftDir);
        }

        protected override double getCriticalDamageRate(ValueDictionary _valueDictionary) => BattleUtil.Approximately((double)_valueDictionary[eValueNumber.VALUE_6], 0d) ? 1d : _valueDictionary[eValueNumber.VALUE_6];

        public override void SetLevel(int _level)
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
