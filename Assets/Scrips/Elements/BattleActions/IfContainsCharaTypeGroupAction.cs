using System.Collections.Generic;
using PCRCaculator;

namespace Elements
{
    public class IfContainsCharaTypeGroupAction : ActionParameter
    {
        private readonly List<int> targetActionIds = new List<int>();
        private HashSet<int> groupTypes;

        public override void ExecActionOnStart(Skill _skill, UnitCtrl _source, UnitActionController _sourceActionController)
        {
            base.ExecActionOnStart(_skill, _source, _sourceActionController);

            MainManager.Instance.databaseCache.charaTypeGroups.TryGetValue(ActionDetail1, out groupTypes);
            targetActionIds.Clear();
            if (this.ActionChildrenIndexes != null && _skill != null && _skill.ActionParameters != null)
            {
                foreach (var idx in this.ActionChildrenIndexes)
                {
                    if (idx >= 0 && idx < _skill.ActionParameters.Count)
                    {
                        var ap = _skill.ActionParameters[idx];
                        if (ap != null)
                            targetActionIds.Add(ap.ActionId);
                    }
                }
            }
        }

        public override void ExecAction(UnitCtrl source, BasePartsData target, int num,
            UnitActionController controller, Skill skill, float startTime,
            Dictionary<int, bool> enabledChildAction, ValueDictionary values)
        {
            base.ExecAction(source, target, num, controller, skill, startTime, enabledChildAction, values);
            if (groupTypes != null &&
                MainManager.Instance.databaseCache.unitCharaTypes.TryGetValue(target.Owner.OriginalUnitId, out var types))
            {
                foreach (int type in types)
                {
                    if (type != 0 && groupTypes.Contains(type))
                        return;
                }
            }

            foreach (int actionId in targetActionIds)
                enabledChildAction[actionId] = false;
        }
    }
}
