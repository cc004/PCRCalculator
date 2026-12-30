using System;
using System.Collections;
using System.Collections.Generic;
using Cute;

namespace Elements
{
    public class FollowUpDamageAction : ActionParameter
    {
        private enum eDamageType { PHYSICAL = 1, MAGIC = 2 }

        public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num,
            UnitActionController _sourceActionController, Skill _skill, float _starttime,
            Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary,
            Action<string> callBack = null)
        {
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            AppendIsAlreadyExeced(_target.Owner, _num);
            bool physical = ActionDetail1 == (int)eDamageType.PHYSICAL;
            var data = new FollowUpDamageData
            {
                Owner = _target.Owner,
                FollowUpDamageLimit = _valueDictionary[eValueNumber.VALUE_2],
                FollowUpDamageRate = _valueDictionary[eValueNumber.VALUE_1] / 100.0,
                Timer = _valueDictionary[eValueNumber.VALUE_3],
                IsPhysicalFollowUpDamage = physical,
                IconType = physical ? eStateIconType.PHYSICAL_FOLLOW_UP : eStateIconType.MAGIC_FOLLOW_UP
            };
            data.StartTimer();
            var list = physical ? data.Owner.PhysicalFollowUpDamageDataList : data.Owner.MagicFollowUpDamageDataList;
            if (list.Count == 0)
                data.Owner.OnChangeState.Call(data.Owner, data.IconType, true);
            list.Add(data);
        }

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }
    }

    public class FollowUpDamageData
    {
        public bool IsPhysicalFollowUpDamage { get; set; }
        public double FollowUpDamageLimit { get; set; }
        public double FollowUpDamageRate { get; set; }
        public double Timer { get; set; }
        public UnitCtrl Owner { get; set; }
        public eStateIconType IconType { get; set; }

        public double CalcFollowUpDamage(double _totalDamage)
        {
            if (_totalDamage == 0.0)
                return 0.0;
            double damage = _totalDamage * FollowUpDamageRate;
            return FollowUpDamageLimit <= 0.0 ? damage : Math.Min(damage, FollowUpDamageLimit);
        }

        public void StartTimer()
        {
            Owner.AppendCoroutine(updateTimer(), ePauseType.SYSTEM);
        }

        private IEnumerator updateTimer()
        {
            var list = IsPhysicalFollowUpDamage ? Owner.PhysicalFollowUpDamageDataList : Owner.MagicFollowUpDamageDataList;
            do
            {
                yield return null;
                Timer -= Owner.DeltaTimeForPause;
            } while (Timer >= 0.0 && !Owner.IsDead && !Owner.IdleOnly);

            list.Remove(this);
            if (list.Count == 0)
                Owner.OnChangeState.Call(Owner, IconType, false);
        }
    }
}
