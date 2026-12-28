using System.Collections.Generic;

namespace Elements
{
  public class ChangeEnergyRecoveryRatioByDamage : ActionParameter
  {
    public const double ENERGY_CHARGE_BASE_MULTIPLE = 1d;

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
      Queue<List<int>> intListQueue = new Queue<List<int>>();
      intListQueue.Enqueue(ActionChildrenIndexes);
      while (intListQueue.Count > 0)
      {
        List<int> intList = intListQueue.Dequeue();
        for (int index = 0; index < intList.Count; ++index)
        {
          _skill.ActionParameters[intList[index]].EnergyChargeMultiple = _valueDictionary[eValueNumber.VALUE_1];
          intListQueue.Enqueue(_skill.ActionParameters[intList[index]].ActionChildrenIndexes);
        }
      }
    }
  }
}
