using System;
using System.Collections.Generic;
using Cute;

namespace Elements
{
	public class UnableStateGuardAction : UnableStateGuardActionBase { }

	public class UnableStateGuardForExtraEffectAction : UnableStateGuardActionBase
	{
		protected override eStateIconType getIconType() => eStateIconType.UNABLE_STATE_GUARD_EXTRA_EFFECT;
		protected override SealData getSealData(UnitComponentAbnormal _componentAbnormal) => _componentAbnormal.UnableStateGuardDataForExtraEffect;

		protected override void createSeal(UnitComponentAbnormal _componentAbnormal, int _maxCount, bool _isReleaseTimeLimitOnly)
		{
			_componentAbnormal.UnableStateGuardDataForExtraEffect = new SealData { Max = _maxCount, DisplayCount = !_isReleaseTimeLimitOnly };
		}
	}

	public class UnableStateGuardActionBase : ActionParameter
	{
		protected virtual eStateIconType getIconType() => eStateIconType.UNABLE_STATE_GUARD;
		protected virtual SealData getSealData(UnitComponentAbnormal _componentAbnormal) => _componentAbnormal.UnableStateGuardData;

		protected virtual void createSeal(UnitComponentAbnormal _componentAbnormal, int _maxCount, bool _isReleaseTimeLimitOnly)
		{
			_componentAbnormal.UnableStateGuardData = new SealData { Max = _maxCount, DisplayCount = !_isReleaseTimeLimitOnly };
		}

		public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController, Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary)
		{
			base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
			UnitCtrl owner = _target.Owner;
			bool timeOnly = (int)_valueDictionary[eValueNumber.VALUE_1] == RELEASE_TIME_LIMIT_ONLY_VALUE;
			int count = timeOnly ? RELEASE_TIME_LIMIT_ONLY_MAX_COUNT : (int)_valueDictionary[eValueNumber.VALUE_1];
			var component = owner.ComponentAbnormal;
			if (getSealData(component) != null)
			{
				var seal = getSealData(component);
				seal.RemoveSeal(seal.Count, true);
				seal.Max = count;
				seal.DisplayCount = !timeOnly;
			}
			else
			{
				createSeal(component, count, timeOnly);
			}
			owner.OnChangeState.Call(owner, getIconType(), true);
			getSealData(component).AddSeal((float)_valueDictionary[eValueNumber.VALUE_3], owner, getIconType(), count);
		}

		// Token: 0x06004160 RID: 16736 RVA: 0x0011427C File Offset: 0x0011427C
		public override void SetLevel(float _level)
		{
			base.SetLevel(_level);
			base.Value[eValueNumber.VALUE_1] = base.MasterData.action_value_1 + base.MasterData.action_value_2 * (double)_level;
			base.Value[eValueNumber.VALUE_3] = base.MasterData.action_value_3 + base.MasterData.action_value_4 * (double)_level;
		}

		// Token: 0x04002E90 RID: 11920
		private const int RELEASE_TIME_LIMIT_ONLY_VALUE = -1;

		// Token: 0x04002E91 RID: 11921
		private const int RELEASE_TIME_LIMIT_ONLY_MAX_COUNT = 1;
	}
}
