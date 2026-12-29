using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Elements
{
    public class EnchantProtectAction : ActionParameter 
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

            var protector = _target.Owner;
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

            var subEffects = new List<AbnormalStateEffectPrefabData>();
            if (ActionSubEffectList != null)
            {
                foreach (var effect in ActionSubEffectList)
                    subEffects.Add(new AbnormalStateEffectPrefabData
                    {
                        LeftEffectPrefab = effect.PrefabLeft,
                        RightEffectPrefab = effect.Prefab,
                        TargetBone = effect.TargetBone,
                        TrackType = effect.TrackType
                    });
            }

            var data = new ProtectionData
            {
                Target = _source,
                Timer = (float)(double)_valueDictionary[eValueNumber.VALUE_3],
                Counter = BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]) != 0
                    ? BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]) : -1,
                IconType = (eStateIconType)ActionDetail1,
                Enable = true,
                ProtectionParts = _target.Owner.GetFirstParts(false, 0f),
                EffectPrefab = effectPrefab,
                EffectPrefabLeft = effectPrefabLeft,
                EffectPrefabForProtectionPartsList = subEffects,
                EffectMaxCount = BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_5]),
                EffectDuration = (float)(double)_valueDictionary[eValueNumber.VALUE_6],
                IsEnchantProtect = true,
                Source = _source
            };
            protector.ProtectionSourceData = data;
            _source.EnchantProtection(data);
        }

        public override void SetLevel(int _level)
        { 
            base.SetLevel(_level);

            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }
    }
}