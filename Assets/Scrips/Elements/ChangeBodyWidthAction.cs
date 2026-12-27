using System.Collections.Generic;

namespace Elements
{
  public class ChangeBodyWidthAction : ActionParameter
  {
		private enum eTargetType
		{
			SINGLE,
			PARTS
		}

		public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController, Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary)
		{
			switch (base.ActionDetail1)
			{
				case 1:
					_target.Owner.BossPartsListForBattle.Find((PartsData e) => e.Index == base.ActionDetail2).BodyWidthValue = (float)_valueDictionary[eValueNumber.VALUE_1];
					break;
				case 0:
					_target.Owner.BodyWidth = (float)_valueDictionary[eValueNumber.VALUE_1];
					break;
            }
            battleManager.QueueUpdateSkillTarget();
        }
		public override void SetLevel(float _level)
		{
		}
	}
}
