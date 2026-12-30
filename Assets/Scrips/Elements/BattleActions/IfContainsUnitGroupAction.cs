using System;
using System.Collections.Generic;
using PCRCaculator;

namespace Elements
{
    public class IfContainsUnitGroupAction : ActionParameter
    {
        private List<int> targetActionIds { get; set; } = new List<int>();
        private List<int> targetUnitIds { get; set; } = new List<int>();

        public override void ExecActionOnStart(Skill _skill, UnitCtrl _source, UnitActionController _sourceActionController)
        {
            base.ExecActionOnStart(_skill, _source, _sourceActionController);
            foreach (var index in ActionChildrenIndexes)
                targetActionIds.Add(_skill.ActionParameters[index].ActionId);

            if (ActionDetail1 != 0)
                foreach (var group in MainManager.Instance.GetListWithGroupId(ActionDetail1))
                    targetUnitIds.Add(group.unit_id);
            if (ActionDetail2 != 0)
                foreach (var group in MainManager.Instance.GetListWithGroupId(ActionDetail2))
                    targetUnitIds.Add(group.unit_id);
        }

        public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController,
            Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary, Action<string> callBack = null)
        {
            ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
        }

        public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController,
            Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary)
        {
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);

            if (!targetUnitIds.Contains(_target.Owner.OriginalUnitId))
                foreach (var actionId in targetActionIds)
                    _enabledChildAction[actionId] = false;
        }

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
        }
    }
}