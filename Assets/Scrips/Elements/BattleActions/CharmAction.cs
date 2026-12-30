using System.Collections.Generic;
using Elements.Battle;
using PCRCaculator.Guild;

namespace Elements
{
    public class CharmAction : ActionParameter
    {
        private const int IGNORE_PROTECT_AND_DEBUFF_IMMUNE_VALUE = 1;

        public override void ExecActionOnStart(
          Skill _skill,
          UnitCtrl _source,
          UnitActionController _sourceActionController)
        {
            base.ExecActionOnStart(_skill, _source, _sourceActionController);
            IgnoreProtect = IsIgnoreDebuffImmune();
        }

        public override void ExecAction(
          UnitCtrl _source,
          BasePartsData _target,
          int _num,
          UnitActionController _sourceActionController,
          Skill _skill,
          float _starttime,
          Dictionary<int, bool> _enabledChildAction,
          ValueDictionary _valueDictionary, System.Action<string> action)
        {
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            if (_target.Owner.ModeChangeUnableStateBarrier
                || _target.Owner.TriggerStealthUnableStateBarrier)
            {
                action($"目标处于MODECHANGE状态，技能无效!");
                return;
            }
            var randomData = new RandomData(_source, _target.Owner, ActionId, 7, 0);
            float roll = BattleManager.DrawRoll(ref randomData);
            bool forced = _target.Owner.TryUseForceHit(eActionType.CHARM, ActionDetail1);
            bool forceByValue = BattleUtil.Approximately((double)_valueDictionary[eValueNumber.VALUE_5], 1.0);
            float pp = BattleUtil.CalcHitRateByLevelDiffUseParam(_skill.Level, _source, _target,
                IsExEquipSkillAction, (float)_valueDictionary[eValueNumber.VALUE_3]);
            randomData.targetResult = pp;
            BattleManager.RecordHit(randomData, forceByValue || forced || roll < pp, forced && roll >= pp ? "状态必中" : null);
            if (forceByValue || forced || roll < pp)
            {
                AppendIsAlreadyExeced(_target.Owner, _num);
                UnitCtrl.eAbnormalState _abnormalState = UnitCtrl.eAbnormalState.CONVERT;
                switch (base.ActionDetail1)
                {
                    case (int)eEffectType.CONVERT:
                        _abnormalState = UnitCtrl.eAbnormalState.CONVERT;
                        break;
                    case (int)eEffectType.CONFUSION:
                        _abnormalState = UnitCtrl.eAbnormalState.CONFUSION;
                        break;
                    case (int)eEffectType.CONFUSION2:
                        _abnormalState = UnitCtrl.eAbnormalState.CONFUSION2;
                        break;
                    case (int)eEffectType.PUPPET:
                        _abnormalState = UnitCtrl.eAbnormalState.PUPPET;
                        break;
                }
                //_target.Owner.SetAbnormalState(_source, _abnormalState, AbnormalStateFieldAction == null ? (float)_valueDictionary[eValueNumber.VALUE_1] : 90f, this, _skill);
                _target.Owner.SetAbnormalState(_source, _abnormalState, (base.AbnormalStateFieldAction == null) ? (float)_valueDictionary[eValueNumber.VALUE_1] : 90f, this, _skill, 0f, 0f, _reduceEnergy: false, _isDamageRelease: false, 1f, (double)_valueDictionary[eValueNumber.VALUE_5] == 0.0, _isIgnoreDebuffImmune: IsIgnoreDebuffImmune());
                action("魅惑");
            }
            else
            {
                ActionExecedData actionExecedData = AlreadyExecedData[_target.Owner][_num];
                if (actionExecedData.ExecedPartsNumber != actionExecedData.TargetPartsNumber)
                    return;
                if (actionExecedData.TargetPartsNumber == 1)
                    _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_CHARM, _parts: _target);
                else
                    _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_CHARM);
                action("MISS");
            }
        }

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }

        public override bool IsIgnoreDebuffImmune()
        {
            return BattleUtil.Approximately((double)Value[eValueNumber.VALUE_6], IGNORE_PROTECT_AND_DEBUFF_IMMUNE_VALUE);
        }

        private enum eEffectType
        {
            CONVERT,
            CONFUSION,
            CONFUSION2,
            PUPPET
        }
    }
}
