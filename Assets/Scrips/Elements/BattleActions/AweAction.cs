// Decompiled with JetBrains decompiler
// Type: Elements.AweAction
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

using System.Collections.Generic;
using Elements.Battle;
using PCRCaculator.Guild;

namespace Elements
{
  public class AweAction : ActionParameter
  {
    public const int AWE_NOT_COUNT_VALUE = -1;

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
            float dodgeByLevelDiff = BattleUtil.GetDodgeByLevelDiff(_skill.Level, _target);

            var randomData = new RandomData(_source, _target.Owner, ActionId, 4, (float)dodgeByLevelDiff);
            float num = BattleManager.Random(0.0f, 1f, ref randomData);
      AweData _aweData = new AweData
      {
        LifeTime = (float)_valueDictionary[eValueNumber.VALUE_3],
        AweType = (eAweType) ActionDetail1,
        CountLimit = ActionDetail2 == 0 ? -1 : ActionDetail2,
        Value = _valueDictionary[eValueNumber.VALUE_1] / 100f
      };
      /*if (this.ActionEffectList.Count != 0)
      {
        NormalSkillEffect actionEffect = this.ActionEffectList[0];
        GameObject MDOJNMEMHLN = _target.Owner.IsLeftDir ? actionEffect.PrefabLeft : actionEffect.Prefab;
        SkillEffectCtrl skillEffectCtrl = _aweData.Effect = this.battleEffectPool.GetEffect(MDOJNMEMHLN);
        skillEffectCtrl.transform.parent = ExceptNGUIRoot.Transform;
        skillEffectCtrl.SortTarget = _target.Owner;
        skillEffectCtrl.InitializeSort();
        skillEffectCtrl.SetPossitionAppearanceType(actionEffect, _target, _target.Owner, _skill);
        skillEffectCtrl.ExecAppendCoroutine();
      }*/
      //double dodgeByLevelDiff = (double) BattleUtil.GetDodgeByLevelDiff(_skill.Level, _target);
      if (BattleUtil.LessThanOrApproximately(num, dodgeByLevelDiff))
      {
        AppendIsAlreadyExeced(_target.Owner, _num);
        _target.Owner.AddAweData(_aweData);
      }
      else
      {
        ActionExecedData actionExecedData = AlreadyExecedData[_target.Owner][_num];
        if (actionExecedData.ExecedPartsNumber != actionExecedData.TargetPartsNumber)
          return;
        if (actionExecedData.TargetPartsNumber == 1)
          _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_CHARM, _parts: _target);
        else
          _target.Owner.SetMissAtk(_source, eMissLogType.DODGE_CHARM);
      }
    }

    public override void SetLevel(float _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
      Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
    }

    public class AweData
    {
      public double Value;
      public float LifeTime;
      public int CountLimit = -1;
      public eAweType AweType = eAweType.UB_AND_SKILL;
      public SkillEffectCtrl Effect;
    }

    public enum eAweType
    {
      UB_ONLY,
      UB_AND_SKILL,
    }
  }
}
