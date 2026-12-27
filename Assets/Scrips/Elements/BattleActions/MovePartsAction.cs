using System.Collections.Generic;

namespace Elements
{
  public class MovePartsAction : ActionParameter
  {
    private BasePartsData parts;

    public override void ExecActionOnStart(
      Skill _skill,
      UnitCtrl _source,
      UnitActionController _sourceActionController)
    {
      base.ExecActionOnStart(_skill, _source, _sourceActionController);
      parts = _source.BossPartsListForBattle.Find(e => e.Index == (double) Value[eValueNumber.VALUE_4]);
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
      if (_num % 2 == 0)
      {
        parts.PositionX += (float)_valueDictionary[eValueNumber.VALUE_1];
        //parts.BodyWidthValue = 0.0f;
        parts.Owner.PartsMotionPrefix = (int) _valueDictionary[eValueNumber.VALUE_5];
        battleManager.QueueUpdateSkillTarget();
        OnActionEnd = () =>
        {
            parts.Owner.PartsMotionPrefix = 0;
            parts.PositionX = parts.InitialPositionX;
            OnActionEnd = null;
            battleManager.QueueUpdateSkillTarget();
        };
      }
      else
      {
        parts.Owner.PartsMotionPrefix = 0;
        //parts.BodyWidthValue = 300f;
        parts.PositionX = parts.InitialPositionX;
        OnActionEnd = null;
        battleManager.QueueUpdateSkillTarget();
            }
    }
  }
}
