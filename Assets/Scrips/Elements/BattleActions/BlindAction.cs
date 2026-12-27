using System.Collections.Generic;
using Elements.Battle;
using PCRCaculator.Guild;

namespace Elements
{
    public class BlindAction : ActionParameter
    {
        private const float PERCENTAGE_TO_RATE = 0.01f;
        public enum eBlindType
        {
            PHYSICAL,
            MAGIC
        }
        public static readonly Dictionary<eBlindType, UnitCtrl.eAbnormalState> AbnormalStateDic = new Dictionary<eBlindType, UnitCtrl.eAbnormalState>
        {
            {
                eBlindType.PHYSICAL,
                UnitCtrl.eAbnormalState.PHYSICS_DARK
            },
            {
                eBlindType.MAGIC,
                UnitCtrl.eAbnormalState.MAGIC_DARK
            }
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
          ValueDictionary _valueDictionary,
          System.Action<string> action)
        {
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            // double judgeNum = (double)(_valueDictionary[eValueNumber.VALUE_3] * 0.01f) * BattleUtil.GetDodgeByLevelDiff(_skill.Level, _target);
            float judgeNum = BattleUtil.CalcDodgeByLevelDiffUseParam(_skill.Level, _source, _target, IsExEquipSkillAction, (float)_valueDictionary[eValueNumber.VALUE_3] * 0.01f);
            var randomData = new RandomData(_source, _target.Owner, ActionId, 5, (float)judgeNum);
            float randomNum = BattleManager.DrawRoll(ref randomData);
            var battle = MyGameCtrl.Instance.tempData;
            bool? forced = battle.isGuildBattle ? battle.randomData?.ForcedHit(_source, _target.Owner, _skill,
                eActionType.BLIND, BattleHeaderController.CurrentFrameCount) : null;
            bool pass = forced ?? BattleUtil.LessThanOrApproximately(randomNum, judgeNum);
            bool byState = !pass && _target.Owner.IsForceHit(ActionType, ActionDetail2);
            BattleManager.RecordHit(randomData, pass || byState, byState ? "状态必中" : forced.HasValue ? "指定判定" : null);
            if (pass || byState)
            {
                AppendIsAlreadyExeced(_target.Owner, _num);
                _target.Owner.SetAbnormalState(_source, AbnormalStateDic[(eBlindType)base.ActionDetail2], (base.AbnormalStateFieldAction == null) ? (float)_valueDictionary[eValueNumber.VALUE_1] : 90f, this, _skill, base.ActionDetail1);
                action("致盲");
                //_target.Owner.SetAbnormalState(_source, UnitCtrl.eAbnormalState.PHYSICS_DARK, AbnormalStateFieldAction == null ? (float)_valueDictionary[eValueNumber.VALUE_1] : 90f, this, _skill, ActionDetail1);
            }
            else
            {
                ActionExecedData actionExecedData = AlreadyExecedData[_target.Owner][_num];
                if (actionExecedData.ExecedPartsNumber != actionExecedData.TargetPartsNumber)
                    return;
                if (actionExecedData.TargetPartsNumber == 1)
                    _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_DARK, _parts: _target);
                else
                    _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_DARK);
                action("MISS");
            }
        }

        public override void SetLevel(float _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
        }
    }
}
