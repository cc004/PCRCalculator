using System.Collections.Generic;

namespace Elements
{
  public class GiveValueDivideAction : GiveValueAction
  {
    protected override void setValue(
      ValueDictionary _value,
      ActionParameter _action)
    {
      base.setValue(_value, _action);
      _action.DivideValue = _value;
    }

    public override void SetLevel(float _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_2] = (double)(MasterData.action_value_2 + MasterData.action_value_3 * _level);
    }

    protected override DoubleWithEx calcDamageValue(UnitCtrl _source, ValueDictionary _valueDictionary) => (double)((long)_source.MaxHp - (long)_source.Hp) / (double)(long)_source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];

    protected override DoubleWithEx calcHpValue(UnitCtrl _source, ValueDictionary _valueDictionary) => (double)(long)_source.Hp / (double)(long)_source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];

    protected override DoubleWithEx calcMaxHpValue(UnitCtrl _source, ValueDictionary _valueDictionary) => _source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];


  }
}
