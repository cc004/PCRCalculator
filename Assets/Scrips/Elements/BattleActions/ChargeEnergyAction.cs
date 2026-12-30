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
      DoubleWithEx _energy = 0.0;
      switch (ActionDetail1)
      {
        case 1:
        case 4:
          _energy = _valueDictionary[eValueNumber.VALUE_1];
          break;
        case 2:
          _energy = -1d * _valueDictionary[eValueNumber.VALUE_1];
          break;
        case 3:
          _energy = (_target.Owner.Energy * _valueDictionary[eValueNumber.VALUE_1] / PERCENT_DIGIT) - _target.Owner.Energy;
          break;
      }

      _energy = ApplyEnergyDamageReduction(_target.Owner, _energy);
      _target.Owner.ChargeEnergy(eSetEnergyType.BY_CHANGE_ENERGY, _energy,
          _hasEffect: ActionDetail1 == 1 || ActionDetail1 == 4, _source: _source, _effectType: EffectType,
          action: action, _useRecoveryRate: ActionDetail1 != 4);
    }

    internal static DoubleWithEx ApplyEnergyDamageReduction(UnitCtrl owner, DoubleWithEx _energy)
    {
      if (owner.IsAbnormalState(UnitCtrl.eAbnormalState.ENERGY_DAMAGE_REDUCE))
      {
#if DONT_USE_EX
          if (_energy < 0d)
              _energy *= owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE);
#else
          var negative = _energy.Select(x => x < 0d ? 1d : 0d, "lt:0");
          if (!negative.StrictlyEquals(0d))
              _energy = negative.SelectCritical(_energy * owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE), _energy);
#endif
      }
      if (owner.IsAbnormalState(UnitCtrl.eAbnormalState.ENERGY_DAMAGE_REDUCE_LIMIT))
      {
#if DONT_USE_EX
          if (_energy < 0d)
              _energy = _energy.Max(-owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE_LIMIT));
#else
          var negative = _energy.Select(x => x < 0d ? 1d : 0d, "lt:0");
          if (!negative.StrictlyEquals(0d))
              _energy = negative.SelectCritical(_energy.Max(-owner.GetAbnormalStateMainValue(UnitCtrl.eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE_LIMIT)), _energy);
#endif
      }
      return _energy;
    }

    public override void SetLevel(int _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + Math.Ceiling(MasterData.action_value_2 * _level);
    }
  }
}
