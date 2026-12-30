using System;
using System.Collections.Generic;
using Elements.Battle;
using PCRCaculator.Guild;

namespace Elements
{
  public class SilenceAction : ActionParameter
  {
    private const int IGNORE_DEBUFF_IMMUNE_VALUE = 1;

    public override void ExecActionOnStart(
      Skill _skill,
      UnitCtrl _source,
      UnitActionController _sourceActionController) => base.ExecActionOnStart(_skill, _source, _sourceActionController);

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
      base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
      bool forced = _target.Owner.TryUseForceHit(eActionType.SILENCE, ActionDetail1)
          || ((eSilenceType)ActionDetail1 == eSilenceType.UB && ActionDetail2 == 1);
      var randomData = new RandomData(_source, _target.Owner, ActionId, 14, 0);
      float roll = BattleManager.DrawRoll(ref randomData);
      float pp = forced ? 1f : BattleUtil.CalcHitRateByLevelDiffUseParam(_skill.Level, _source, _target,
          IsExEquipSkillAction, (float)_valueDictionary[eValueNumber.VALUE_3]);
      randomData.targetResult = pp;
      BattleManager.RecordHit(randomData, forced || roll < pp, forced ? "必中" : null);
      if (forced || roll < pp)
      {
        UnitCtrl.eAbnormalState _abnormalState = UnitCtrl.eAbnormalState.SILENCE;
        switch ((eSilenceType)ActionDetail1)
        {
          case eSilenceType.NORMAL:
            _abnormalState = UnitCtrl.eAbnormalState.SILENCE;
            break;
          case eSilenceType.UB:
            _abnormalState = UnitCtrl.eAbnormalState.UB_SILENCE;
            break;
          case eSilenceType.BERSERK:
            _abnormalState = UnitCtrl.eAbnormalState.BERSERK;
            break;
        }
        AppendIsAlreadyExeced(_target.Owner, _num);
        _target.Owner.SetAbnormalState(_source, _abnormalState, AbnormalStateFieldAction == null ? (float)_valueDictionary[eValueNumber.VALUE_1] : 90f, this, _skill, _isIgnoreDebuffImmune: IsIgnoreDebuffImmune());
      }
      else
      {
        ActionExecedData actionExecedData = AlreadyExecedData[_target.Owner][_num];
        if (actionExecedData.ExecedPartsNumber != actionExecedData.TargetPartsNumber)
          return;
        if (actionExecedData.TargetPartsNumber == 1)
          _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_SILENCE, _parts: _target);
        else
          _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_SILENCE);
      }
    }

    public override void SetLevel(int _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
      Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
    }

    public override bool IsIgnoreDebuffImmune() => BattleUtil.Approximately((double)Value[eValueNumber.VALUE_6], 1.0);

    private enum eSilenceType
    {
      NORMAL,
      UB,
      BERSERK,
    }
  }
}
