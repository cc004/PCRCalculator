using System;
using System.Collections.Generic;

namespace Elements
{
    public class EveryAttackCriticalAction : ActionParameter
    {
        public enum eEveryAtkCriticalType
        {
            PHYSICAL = 1,
            MAGIC = 2,
            BOTH = 3
        }

        public override void ExecActionOnStart(Skill _skill, UnitCtrl _source, UnitActionController _sourceActionController)
        {
            base.ExecActionOnStart(_skill, _source, _sourceActionController);
        }

        public override void ReadyAction(UnitCtrl _source, UnitActionController _sourceActionController, Skill _skill)
        {
        }

        public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num,
            UnitActionController _sourceActionController, Skill _skill, float _starttime,
            Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary)
        {
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            _target.Owner.EnchantEveryAttackCritical((eEveryAtkCriticalType)ActionDetail1, new EveryAttackCriticalData
            {
                Timer = (float)(double)_valueDictionary[eValueNumber.VALUE_1],
                IconType = (eStateIconType)ActionDetail2,
                Enable = true
            });
        }

        public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num,
            UnitActionController _sourceActionController, Skill _skill, float _starttime,
            Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary, Action<string> callBack)
        {
            ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            callBack?.Invoke($"必定暴击，持续{_valueDictionary[eValueNumber.VALUE_1]}秒。");
        }

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
        }
    }
}
