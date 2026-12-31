using System.Collections.Generic;

namespace Elements
{
    public class GiveValueMultipleAction : GiveValueAction
    {
        protected override void setValue(
            ValueDictionary _value,
          ActionParameter _action)
        {
            base.setValue(_value, _action);
            _action.MultipleValue = _value;
        }

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_2] = MasterData.action_value_2 + MasterData.action_value_3 * _level;
        }

        protected override DoubleWithEx calcDamageValue(UnitCtrl _source, ValueDictionary _valueDictionary) => (DoubleWithEx)((LongWithEx)_source.MaxHp - _source.Hp) / (double)_source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];

        protected override DoubleWithEx calcHpValue(UnitCtrl _source, ValueDictionary _valueDictionary) => (DoubleWithEx)_source.Hp / (double)_source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];

        protected override DoubleWithEx calcMaxHpValue(UnitCtrl _source, ValueDictionary _valueDictionary) => _source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];


        /*protected override float calcDamageValue(UnitCtrl _source, Dictionary<eValueNumber, float> _valueDictionary)
        {
            return (float)((long)_source.MaxHp - (long)_source.Hp) / (float)(long)_source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];
        }

        protected override float calcHpValue(UnitCtrl _source, Dictionary<eValueNumber, float> _valueDictionary)
        {
            return (float)(long)_source.Hp / (float)(long)_source.MaxHp * _valueDictionary[eValueNumber.VALUE_2];
        }*/

    }
}
