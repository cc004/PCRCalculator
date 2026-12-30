using System.Collections.Generic;
using Elements.Battle;

namespace Elements
{
	public enum eSlipDamageType
	{
		NO_EFFECT,
		POISON,
		BURN,
		CURSE,
		VENOM,
		HEX,
		COMPENSATION,
		POISON2,
		CURSE2,
		BLACK_FRAME,
		WORLD_LIGHTNING,
		RATIO = 11,
		STACKABLE_SLIP = 12,
	}
	public class DamageByBehaviourAction : ActionParameter
	{
		public static readonly Dictionary<eSlipDamageType, UnitCtrl.eAbnormalState> abnormalStateDic = new Dictionary<eSlipDamageType, UnitCtrl.eAbnormalState>
		{
			{
				eSlipDamageType.POISON,
				UnitCtrl.eAbnormalState.POISON_BY_BEHAVIOUR
			},
			{
				eSlipDamageType.WORLD_LIGHTNING,
				UnitCtrl.eAbnormalState.WORLD_LIGHTNING
			}
		};

		private static readonly Dictionary<UnitCtrl.eAbnormalState, bool> abnormalStateDodgeByLevel = new Dictionary<UnitCtrl.eAbnormalState, bool>
		{
			{ UnitCtrl.eAbnormalState.POISON_BY_BEHAVIOUR, true },
			{ UnitCtrl.eAbnormalState.WORLD_LIGHTNING, false }
		};

		public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController, Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, ValueDictionary _valueDictionary)
		{
			base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
			if (ActionDetail3 != 0)
                EnergyChargeMultiple = 1d - ActionDetail3 / 100d;
			var randomData = new PCRCaculator.Guild.RandomData(_source, _target.Owner, ActionId, 79, 0);
			float roll = BattleManager.DrawRoll(ref randomData);
			var state = abnormalStateDic[(eSlipDamageType)ActionDetail1];
			float pp = BattleUtil.CalcHitRateByLevelDiffUseParam(_skill.Level, _source, _target, IsExEquipSkillAction, 1.0f);
			randomData.targetResult = pp;
			bool ignoreDodge = roll >= pp && !abnormalStateDodgeByLevel[state];
			bool hit = roll < pp || ignoreDodge;
			BattleManager.RecordHit(randomData, hit, ignoreDodge ? "忽略等级闪避" : null);
			if (hit)
			{
				AppendIsAlreadyExeced(_target.Owner, _num);
				_target.Owner.SetAbnormalState(_source, state, (base.AbnormalStateFieldAction == null) ? (float)_valueDictionary[eValueNumber.VALUE_3] : 90f, this, _skill, BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]), _valueDictionary[eValueNumber.VALUE_5], _reduceEnergy: false, _isDamageRelease: false, 0f, _isEnvironmentAbnormalState: IsEnvironmentAbnormalState);
				return;
			}
			ActionExecedData actionExecedData = base.AlreadyExecedData[_target.Owner][_num];
			if (actionExecedData.ExecedPartsNumber == actionExecedData.TargetPartsNumber)
			{
				if (actionExecedData.TargetPartsNumber == 1)
				{
					_target.Owner.SetMissAtk(_source, eMissLogType.DODGE_DAMAGE_BY_BEHAVIOUR, eDamageEffectType.NORMAL, _target);
				}
				else
				{
					_target.Owner.SetMissAtk(_source, eMissLogType.DODGE_DAMAGE_BY_BEHAVIOUR);
				}
			}
		}

		public override void SetLevel(int _level)
		{
			base.SetLevel(_level);
			base.Value[eValueNumber.VALUE_1] = (double)base.MasterData.action_value_1 + (double)base.MasterData.action_value_2 * (double)_level;
			base.Value[eValueNumber.VALUE_3] = (double)base.MasterData.action_value_3 + (double)base.MasterData.action_value_4 * (double)_level;
		}
	}
}
