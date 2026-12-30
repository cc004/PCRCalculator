using System;
using System.Collections.Generic;
using System.Linq;
using PCRCaculator;
using PCRCaculator.SQL;

namespace Elements
{
    public class IfContainsCharaTypeGroupAction : ActionParameter
    {
        private List<int> targetActionIds { get; set; } = new List<int>();
        private List<int> targetCharaIds { get; set; } = new List<int>();

        public override void ExecActionOnStart(Skill _skill, UnitCtrl _source, UnitActionController _sourceActionController)
        {
            base.ExecActionOnStart(_skill, _source, _sourceActionController);
            foreach (var index in ActionChildrenIndexes)
                targetActionIds.Add(_skill.ActionParameters[index].ActionId);

            targetCharaIds = MainManager.Instance.databaseCache.charaTypeGroups.TryGetValue(ActionDetail1, out var group)
                ? group.Select(row => row.chara_type).ToList()
                : new List<int>();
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

            if (!MainManager.Instance.databaseCache.charaIdentities.TryGetValue(_target.Owner.OriginalUnitId, out var identity)
                || !isTargetCharaTypeInGroup(identity))
                disableChildren(_enabledChildAction);
        }

        private bool isTargetCharaTypeInGroup(chara_identity _targetIdentity)
        {
            return _targetIdentity.CharaTypes.Any(charaType => targetCharaIds.Contains(charaType));
        }

        private void disableChildren(Dictionary<int, bool> _enabledChildAction)
        {
            foreach (var actionId in targetActionIds)
                _enabledChildAction[actionId] = false;
        }

        public override void SetLevel(int _level)
        {
            base.SetLevel(_level);
        }
    }
}
