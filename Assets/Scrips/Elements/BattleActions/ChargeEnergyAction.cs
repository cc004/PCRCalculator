using System;
using System.Collections.Generic;

namespace Elements
{
  public class ChargeEnergyAction : ActionParameter
  {
    private const double PERCENT_DIGIT = 100d;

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
      ValueDictionary _valueDictionary,
      Action<string> action)
    {
      base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
      AppendIsAlreadyExeced(_target.Owner, _num);
      double _energy = 0.0;
      switch (ActionDetail1)
      {
        case 1:
        case 4:
          _energy = _valueDictionary[eValueNumber.VALUE_1];
          break;
        case 2:
          _energy = -_valueDictionary[eValueNumber.VALUE_1];
          break;
        case 3:
          _energy = ((double) _target.Owner.Energy * (double) _valueDictionary[eValueNumber.VALUE_1] / 100.0) - _target.Owner.Energy;
          break;
      }

            UnitCtrl owner = _target.Owner;
            if (owner.IsAbnormalState(UnitCtrl.eAbnormalState.ENERGY_DAMAGE_REDUCE) && _energy < 0f)
            {
                _energy *= owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE);
            }
            if (owner.IsAbnormalState(UnitCtrl.eAbnormalState.ENERGY_DAMAGE_REDUCE_LIMIT) && _energy < 0f)
            {
                _energy = Math.Max(_energy, -owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE_LIMIT));
            }
            _target.Owner.ChargeEnergy(eSetEnergyType.BY_CHANGE_ENERGY, _energy, _hasEffect: ActionDetail1 == 1 || ActionDetail1 == 4, _source: _source, _effectType: EffectType,action:action, _useRecoveryRate: ActionDetail1 != 4);
    }

    public override void SetLevel(float _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + Math.Ceiling(MasterData.action_value_2 * _level);
    }
  }
}
