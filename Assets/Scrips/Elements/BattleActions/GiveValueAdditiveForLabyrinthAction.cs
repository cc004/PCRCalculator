using System;
using System.Collections.Generic;

namespace Elements
{
    public class GiveValueAdditiveForLabyrinthAction : GiveValueAction
    {
        private TempData tempDataForRelic;

        public override void Initialize()
        {
            base.Initialize();
            tempDataForRelic = MyGameCtrl.Instance.tempData;
        }

        protected override void setValue(ValueDictionary _value, ActionParameter _action)
        {
            base.setValue(_value, _action);
            _action.AdditionalValue = _value;
        }

        protected override void createValue(
            UnitCtrl _source,
            Skill _skill,
            ValueDictionary _valueDictionary,
            ValueDictionary _addValue,
            eValueNumber _evalue,
            BasePartsData _target)
        {
            int type = BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]);
            int count = tempDataForRelic.GetTargetValueForGiveValueAdditiveAction(type);
            _addValue[_evalue] = _valueDictionary[eValueNumber.VALUE_2] * (double)count;
            if (MasterData.action_value_2 >= 0d)
                createPositiveValue(_addValue, _evalue);
            else
                createNegativeValue(_addValue, _evalue);
        }

        private void createPositiveValue(ValueDictionary _addValue, eValueNumber _evalue)
        {
            if (Value[eValueNumber.VALUE_3] != 0d)
                _addValue[_evalue] = _addValue[_evalue].Min(Value[eValueNumber.VALUE_3]);
            _addValue[_evalue] = _addValue[_evalue].Max(0d);
        }

        private void createNegativeValue(ValueDictionary _addValue, eValueNumber _evalue)
        {
            if (Value[eValueNumber.VALUE_3] != 0d)
                _addValue[_evalue] = _addValue[_evalue].Max(Value[eValueNumber.VALUE_3]);
            _addValue[_evalue] = _addValue[_evalue].Min(0d);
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
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            action?.Invoke($"遗物计数类型{BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1])}追加到动作{ActionDetail1}。");
        }
    }
}
