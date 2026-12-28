using System.Collections.Generic;

namespace Elements
{
    public class DamageCutAction : ActionParameter
    {
        private static readonly Dictionary<eDamageCutType, UnitCtrl.eAbnormalState> abnormalStateDic = new Dictionary<eDamageCutType, UnitCtrl.eAbnormalState>
    {
      {
        eDamageCutType.ATK,
        UnitCtrl.eAbnormalState.CUT_ATK_DAMAGE
      },
      {
        eDamageCutType.MGC,
        UnitCtrl.eAbnormalState.CUT_MGC_DAMAGE
      },
      {
        eDamageCutType.ALL,
        UnitCtrl.eAbnormalState.CUT_ALL_DAMAGE
      },
      {
        eDamageCutType.ATK_REDUCTION,
        UnitCtrl.eAbnormalState.REDUCTION_ATK_DAMAGE
      },
      {
        eDamageCutType.MGC_REDUCTION,
        UnitCtrl.eAbnormalState.REDUCTION_MGC_DAMAGE
      },
      {
        eDamageCutType.ALL_REDUCTION,
        UnitCtrl.eAbnormalState.REDUCTION_ALL_DAMAGE
      },
    };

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
          ValueDictionary _valueDictionary, System.Action<string> action)
        {
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            AppendIsAlreadyExeced(_target.Owner, _num);
            int reduction = BattleUtil.DoubleToInt(_valueDictionary[eValueNumber.VALUE_1]);
            _target.Owner.SetAbnormalState(_source, abnormalStateDic[(eDamageCutType)ActionDetail1], (float)_valueDictionary[eValueNumber.VALUE_3], this, _skill, reduction);
            action($"{reduction}%{((eDamageCutType)ActionDetail1).ToString()}减伤");
        }

        public override void SetLevel(float _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
            
        }

        private enum eDamageCutType
        {
            ATK = 1,
            MGC = 2,
            ALL = 3,
            ATK_REDUCTION = 4,
            MGC_REDUCTION = 5,
            ALL_REDUCTION = 6,
        }
    }
}
