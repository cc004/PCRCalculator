using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elements
{
    public class ProtectAction : ActionParameter 
    {
        public override void ExecActionOnStart(Skill _skill, UnitCtrl _source, UnitActionController _sourceActionController) 
        { 
            base.ExecActionOnStart(_skill, _source, _sourceActionController);
        }

        public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController, Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary, Action<string> callBack = null) 
        { 
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary, callBack);

            if (UnityEngine.Object.Equals(_source, _target.Owner))
                return;

            var protector = _source;
            var previous = protector.ProtectionSourceData;
            if (previous != null && previous.Enable)
                previous.Disable();

            GameObject effectPrefab = null;
            GameObject effectPrefabLeft = null;
            if (ActionEffectList != null && ActionEffectList.Count > 0)
            {
                effectPrefab = ActionEffectList[0].Prefab;
                effectPrefabLeft = ActionEffectList[0].PrefabLeft;
            }

            var data = new ProtectionData
            {
                Target = _target.Owner,
                Timer = (float)(double)_valueDictionary[eValueNumber.VALUE_3],
                Counter = BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]) != 0
                    ? BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]) : -1,
                IconType = (eStateIconType)ActionDetail1,
                Enable = true,
                ProtectionParts = _source.GetFirstParts(false, 0f),
                EffectPrefab = effectPrefab,
                EffectPrefabLeft = effectPrefabLeft,
                EffectMaxCount = BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_5]),
                EffectDuration = (float)(double)_valueDictionary[eValueNumber.VALUE_6],
                Source = _source
            };
            protector.ProtectionSourceData = data;
            _target.Owner.EnchantProtection(data);
        }

        public override void SetLevel(int _level)
        { 
            base.SetLevel(_level);

            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }
    }
}