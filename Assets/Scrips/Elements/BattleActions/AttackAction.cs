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
                MainManager.Instance.PlayerSetting.tpCalculationChanged);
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
            GuildRandomData settings, int frame, bool separateEnergyDef)
        {
            var target = damageData.Target;
            bool? forced = null;
            if (settings != null && settings.TryJudgeRandomSpecialSetting(damageData.Source, target.Owner,
                skill, eActionType.ATTACK, frame, out float fix))
                forced = fix == 0f;
            if (!CriticalDataDictionary.TryGetValue(target, out var segments))
            {
                bool enemy = target.Owner.IsOther;
                bool? global = null;
                if (settings != null)
                {
                    if (enemy ? settings.ForceNoCritical_player : settings.ForceNoCritical_enemy) global = false;
                    if (enemy && settings.ForceCritical_player) global = true;
                }

                // Only frame-scoped attack rules need alternate results for later hits.
                bool timed = ActionExecTimeList.Count > 1 && settings?.randomSpecialDatas?.Exists(rule =>
                    rule.fixTimeExec && rule.sourceSkillType == GuildRandomSpecialData.skillType.ATK) == true;
                LongWithEx total = 0;
                segments = new List<CriticalData>(ActionExecTimeList.Count);
                for (int index = 0; index < ActionExecTimeList.Count; ++index)
                {
                    bool guaranteed = BattleUtil.GuaranteedCriticalSegment(selector, index);
                    float rate = guaranteed ? 1f : damageData.CriticalRate;
                    var data = new RandomData(damageData.Source, target.Owner, ActionId, 1, rate, damageData.CriticalDamageRate);
                    float roll = BattleManager.Random(0f, 1f, ref data);
                    var amount = BattleUtil.DoubleToLong(damageData.TotalDamageForLogBarrier * ActionExecTimeList[index].Weight / ActionWeightSum);
                    var segment = PreRoll(damageData, amount, separateEnergyDef, guaranteed, rate, roll, data.id,
                        global, forced, timed);
                    total += segment.ExpectedDamage;
                    segments.Add(segment);
                }
                CriticalDataDictionary.Add(target, segments);
                TotalDamageDictionary.Add(target, total);
            }

            ApplyHit(damageData, segments, hitIndex, TotalDamageDictionary[target], forced);
        }

        private static CriticalData PreRoll(DamageData damage, LongWithEx amount, bool separateEnergyDef,
            bool guaranteed, float rate, float roll, int randomId, bool? global, bool? forced, bool timed)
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
                    IsCritical = critical, critVar = variable, CriticalRate = damage.CriticalDamageRate,
                    ExpectedDamage = BattleUtil.DoubleToLong((DoubleWithEx)actual * talent),
                    ExpectedDamageForEnergyCalc = BattleUtil.DoubleToLong((DoubleWithEx)energy * talent),
                    ExpectedIsNoDamageByResist = resisted
                };
            }

            if (guaranteed || !BattleUtil.HasCriticalMultiplier(damage.CriticalDamageRate))
            {
                var fixedHit = Compute(guaranteed, guaranteed ? 1d : 0d);
                if (timed) fixedHit.Choices = new CriticalData.FrameChoices(fixedHit, fixedHit, fixedHit);
                return fixedHit;
            }
            if (!timed && forced.HasValue) return Compute(forced.Value, forced.Value ? 1d : 0d);

            bool critical = global ?? BattleUtil.IsCritical(roll, rate);
            var rolled = Compute(critical, BattleUtil.CriticalVariable(rate, critical, global.HasValue, randomId));
            if (!timed) return rolled;

            // Keep the original whole-action roll for log barriers. Unshielded hits
            // choose their own frame's override without drawing another random number.
            var choices = new CriticalData.FrameChoices(rolled, Compute(false, 0d), Compute(true, 1d));
            var cached = choices.Select(forced);
            cached.Choices = choices;
            return cached;
        }

        private static void ApplyHit(DamageData damage, List<CriticalData> segments, int index, LongWithEx total, bool? forced)
        {
            var hit = segments[index];
            if (hit.Choices != null)
            {
                var owner = damage.Target.Owner;
                bool shield = owner.IsAbnormalState(UnitCtrl.eAbnormalState.LOG_ALL_BARRIR)
                    || damage.DamageType == DamageData.eDamageType.ATK && owner.IsAbnormalState(UnitCtrl.eAbnormalState.LOG_ATK_BARRIR)
                    || damage.DamageType == DamageData.eDamageType.MGC && owner.IsAbnormalState(UnitCtrl.eAbnormalState.LOG_MGC_BARRIR);
                var choices = hit.Choices;
                if (!shield) hit = choices.Select(forced);
                choices.SettledDamage = hit.ExpectedDamage;
                if (!shield)
                {
                    // Past hits retain their resolved values. Future hits still use
                    // their original rolls until their own frame is reached.
                    total = 0;
                    foreach (var segment in segments)
                        total += segment.Choices?.SettledDamage ?? segment.ExpectedDamage;
                }
            }
            damage.critVar = hit.critVar;
            damage.IsLogBarrierCritical = hit.IsCritical;
            damage.LogBarrierExpectedDamage = hit.ExpectedDamage;
            damage.LogBarrierExpectedDamageForEnergyCalc = hit.ExpectedDamageForEnergyCalc;
            damage.LogBarrierExpectedIsNoDamageByResist = hit.ExpectedIsNoDamageByResist;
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
