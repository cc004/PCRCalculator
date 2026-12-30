using System;
using System.Collections.Generic;

namespace Elements
{
    public class AbnormalStateForceHitAction : ActionParameter
    {
        private static readonly eValueNumber[] ForceHitIdValues =
        {
            eValueNumber.VALUE_4,
            eValueNumber.VALUE_5,
            eValueNumber.VALUE_6,
            eValueNumber.VALUE_7
        };

        public override void ExecAction(
            UnitCtrl _source,
            BasePartsData _target,
            int _num,
            UnitActionController _sourceActionController,
            Skill _skill,
            float _starttime,
            Dictionary<int, bool> _enabledChildAction,
            ValueDictionary _valueDictionary,
            Action<string> callBack = null)
        {
            base.ExecAction(
                _source,
                _target,
                _num,
                _sourceActionController,
                _skill,
                _starttime,
                _enabledChildAction,
                _valueDictionary);

            var records = _target.Owner.AbnormalStateForceHitData;
            var values = new List<int>();
            foreach (eValueNumber number in ForceHitIdValues)
                values.Add(BattleUtil.DoubleToInt(_valueDictionary[number]));
            var record = new ForceHitData((eActionType)ActionDetail1, values,
                BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]));
            for (int i = 0; i < records.Count; ++i)
            {
                if (records[i].IsEqualWithOtherData(record))
                {
                    records[i] = record;
                    return;
                }
            }
            records.Add(record);
        }
    }
}
