
using System;
using System.Collections.Generic;
using Elements.Battle;
using PCRCaculator.Guild;

namespace Elements
{
  public class SlipDamageAction : ActionParameter
  {
    public static readonly Dictionary<eSlipDamageType, UnitCtrl.eAbnormalState> abnormalStateDic = new Dictionary<eSlipDamageType, UnitCtrl.eAbnormalState>(new eSlipDamageType_DictComparer())
    {
      {
        eSlipDamageType.POISONE,
        UnitCtrl.eAbnormalState.POISON
      },
      {
        eSlipDamageType.BURN,
        UnitCtrl.eAbnormalState.BURN
      },
      {
        eSlipDamageType.CURSE,
        UnitCtrl.eAbnormalState.CURSE
      },
      {
        eSlipDamageType.NO_EFFECT,
        UnitCtrl.eAbnormalState.NO_EFFECT_SLIP_DAMAGE
      },
      {
        eSlipDamageType.VENOM,
        UnitCtrl.eAbnormalState.VENOM
      },
      {
        eSlipDamageType.HEX,
        UnitCtrl.eAbnormalState.HEX
      },
      {
        eSlipDamageType.COMPENSATION,
        UnitCtrl.eAbnormalState.COMPENSATION
      },
      {
          eSlipDamageType.POISON2,
          UnitCtrl.eAbnormalState.POISON2
      },
      {
          eSlipDamageType.CURSE2,
          UnitCtrl.eAbnormalState.CURSE2
      },
      {
          eSlipDamageType.BLACK_FRAME,
          UnitCtrl.eAbnormalState.BLACK_FRAME
      },
      // {
      //     eSlipDamageType.WORLD_LIGHTNING,
      //     UnitCtrl.eAbnormalState.WORLD_LIGHTNING
      // },
      {
          eSlipDamageType.RATIO,
          UnitCtrl.eAbnormalState.RATIO_SLIP
      },
      {
          eSlipDamageType.STACKABLE,
          UnitCtrl.eAbnormalState.STACKABLE_SLIP
      }
    };
    private enum eCancelTriggerType
    {
      NONE = 0,
      MAX_HP = 2
    }
    public override void ExecActionOnStart(
      Skill _skill,
      UnitCtrl _source,
      UnitActionController _sourceActionController) => base.ExecActionOnStart(_skill, _source, _sourceActionController);

    public override void ExecAction(
      UnitCtrl _source,
      BasePartsData _target,
      int _num,
      UnitActionController _sourceActionController,
      Skill _skill,
      float _starttime,
      Dictionary<int, bool> _enabledChildAction,
      ValueDictionary _valueDictionary,
      Action<string> callback)
    {
      base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
      if (ActionDetail3 != 0)
        EnergyChargeMultiple = 1d - ActionDetail3 / 100d;
      float pp = BattleUtil.CalcDodgeByLevelDiffUseParam(_skill.Level, _source, _target, IsExEquipSkillAction, 1.0f);
      var randomData = new RandomData(_source, _target.Owner, ActionId, 15, pp);
      float num = BattleManager.Random(0.0f, 1f, ref randomData);
      var battle = MyGameCtrl.Instance.tempData;
      bool hit = PassesHitRoll(battle.isGuildBattle ? battle.randomData : null, _source, _target.Owner,
          _skill, ActionType, BattleHeaderController.CurrentFrameCount, num, pp);
      bool flag = false;
      UnitCtrl targetOwner = _target.Owner;
      UnitCtrl.eAbnormalState eAbnormalState = abnormalStateDic[(eSlipDamageType)base.ActionDetail1];
      eCancelTriggerType actionDetail = (eCancelTriggerType)base.ActionDetail2;
      if (actionDetail == eCancelTriggerType.MAX_HP && eAbnormalState != UnitCtrl.eAbnormalState.STACKABLE_SLIP)
      {
        flag = BattleUtil.LessThanOrApproximately(_valueDictionary[eValueNumber.VALUE_7] / 100f, (double)targetOwner.Hp / targetOwner.MaxHp);
      }
      if (!flag && (hit || targetOwner.IsForceHit(ActionType, ActionDetail1)))
      {
        AppendIsAlreadyExeced(_target.Owner, _num);
        //_target.Owner.SetAbnormalState(_source, abnormalStateDic[(eSlipDamageType)ActionDetail1], AbnormalStateFieldAction == null ? (float)_valueDictionary[eValueNumber.VALUE_3] : 90f, this, _skill, (int)_valueDictionary[eValueNumber.VALUE_1], _valueDictionary[eValueNumber.VALUE_5], _reduceEnergyRate: 0.0f);
        targetOwner.IsReleaseSlipDamageDic[eAbnormalState] = null;
        actionDetail = (eCancelTriggerType)base.ActionDetail2;
        if (actionDetail == eCancelTriggerType.MAX_HP && eAbnormalState != UnitCtrl.eAbnormalState.STACKABLE_SLIP)
        {
          targetOwner.IsReleaseSlipDamageDic[eAbnormalState] = () => BattleUtil.LessThanOrApproximately(_valueDictionary[eValueNumber.VALUE_7] / 100f, (double)(long)targetOwner.Hp / (long)targetOwner.MaxHp);
        }
        float slipDamageExtendValue = _target.Owner.GetSlipDamageExtendValue();
        int stackMax = eAbnormalState == UnitCtrl.eAbnormalState.STACKABLE_SLIP ? BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_7]) : 0;
        targetOwner.SetAbnormalState(_source, eAbnormalState, (base.AbnormalStateFieldAction == null) ? (float)_valueDictionary[eValueNumber.VALUE_3] * slipDamageExtendValue : 90f, this, _skill, (int)_valueDictionary[eValueNumber.VALUE_1], _valueDictionary[eValueNumber.VALUE_5], _reduceEnergy: false, _isDamageRelease: false, _reduceEnergyRate: 0f, _showsIcon: _valueDictionary[eValueNumber.VALUE_6] == 0f, _isEnvironmentAbnormalState: IsEnvironmentAbnormalState, _stackMax: stackMax);


        callback?.Invoke("DOT伤害，参数1：" + (int)_valueDictionary[eValueNumber.VALUE_1] + "，参数2：" + (int)_valueDictionary[eValueNumber.VALUE_5]);
      }
      else
      {
        ActionExecedData actionExecedData = AlreadyExecedData[_target.Owner][_num];
        if (actionExecedData.ExecedPartsNumber != actionExecedData.TargetPartsNumber)
          return;
        if (actionExecedData.TargetPartsNumber == 1)
          _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_SLIP_DAMAGE, _parts: _target);
        else
          _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_SLIP_DAMAGE);
        callback?.Invoke($"MISS！{(flag ? $"目标血量高于{_valueDictionary[eValueNumber.VALUE_7] / 100f}" : "")}");
      }
    }

    internal static bool PassesHitRoll(GuildRandomData settings, UnitCtrl source, UnitCtrl target,
        Skill skill, eActionType type, int frame, float roll, float chance)
    {
      // Chance can exceed one. A forced miss is a decision, not a roll of 1.
      if (settings != null && settings.TryJudgeRandomSpecialSetting(source, target, skill, type, frame, out float fix))
        return fix == 1f;
      return roll < chance;
    }

    public override void SetLevel(float _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
      Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
      Value[eValueNumber.VALUE_5] = MasterData.action_value_5;
    }

    public enum eSlipDamageType
    {
      NO_EFFECT,
      POISONE,
      BURN,
      CURSE,
      VENOM,
      HEX,
      COMPENSATION,
      POISON2,
      CURSE2,
      BLACK_FRAME,
      WORLD_LIGHTNING,

      RATIO,
      STACKABLE,
    }

    private class eSlipDamageType_DictComparer : IEqualityComparer<eSlipDamageType>
    {
      public bool Equals(eSlipDamageType _x, eSlipDamageType _y) => _x == _y;

      public int GetHashCode(eSlipDamageType _obj) => (int)_obj;
    }
  }
}
