using System.Collections.Generic;

namespace Elements
{
  public class HealFieldAction : ActionParameter
  {
    private const int REPEAT_NUMBER = 2;
    private BasePartsData parts;

    public override void Initialize()
    {
      base.Initialize();
      //Singleton<LCEGKJFKOPD>.Instance.LoadHealFieldEffect();
    }

    public override void ExecActionOnStart(
      Skill _skill,
      UnitCtrl _source,
      UnitActionController _sourceActionController)
    {
      base.ExecActionOnStart(_skill, _source, _sourceActionController);
      parts = _source.BossPartsListForBattle.Find(e => e.Index == _skill.ParameterTarget);
    }

    public override void ExecAction(
      UnitCtrl _source,
      BasePartsData _target,
      int _num,
      UnitActionController _sourceActionController,
      Skill _skill,
      float _starttime,
      Dictionary<int, bool> _enabledChildAction,
      ValueDictionary _valueDictionary)
    {
      base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
      long healEnhance = 0;
      if (!IsExEquipSkillAction)
      {
        healEnhance = _source.HealEnhanceZero;
      }
      double num = ActionDetail1 % 2 != 0 ? _valueDictionary[eValueNumber.VALUE_1] + _valueDictionary[eValueNumber.VALUE_3] * (_source.IsPartsBoss ? (DoubleWithEx)parts.GetAtkZero() : (DoubleWithEx)_source.AtkZero) : _valueDictionary[eValueNumber.VALUE_1] + _valueDictionary[eValueNumber.VALUE_3] * (_source.IsPartsBoss ? (DoubleWithEx)parts.GetMagicStrZero() : (DoubleWithEx)_source.MagicStrZero);
      num = num * (healEnhance + 10000.0) / 10000.0;
      HealFieldData healFieldData = new HealFieldData();
      healFieldData.FildType = eFieldType.HEAL;
      healFieldData.ExecType = ActionDetail1 > 2 ? eFieldExecType.REPEAT : eFieldExecType.NORMAL;
      healFieldData.StayTime = (float)_valueDictionary[eValueNumber.VALUE_5];
      healFieldData.CenterX = _target.GetLocalPosition().x + Position;
      healFieldData.Size = (float)_valueDictionary[eValueNumber.VALUE_7];
      healFieldData.FieldTargetType = _source.IsOther ? eFieldTargetType.ENEMY : eFieldTargetType.PLAYER;
      healFieldData.PauseTarget = _skill.BlackOutTime > 0.0 ? _source : null;
      healFieldData.ValueType = (HealFieldData.eValueType) ActionDetail2;
      healFieldData.EffectType = (HealFieldData.eEffectType) ActionDetail3;
      healFieldData.TargetList = new List<BasePartsData>();
            healFieldData.TargetSet = new HashSet<BasePartsData>();
      healFieldData.Value = num;
      healFieldData.Source = _source;
      healFieldData.IsMagic = ActionDetail1 % 2 == 0;
      healFieldData.Cache();
      battleManager.ExecField(healFieldData, ActionId);
    }

    public override void SetLevel(float _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
      Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
      Value[eValueNumber.VALUE_5] = MasterData.action_value_5 + MasterData.action_value_6 * _level;
    }
  }
}
