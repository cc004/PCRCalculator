// Decompiled with JetBrains decompiler
// Type: Elements.ContinuousAttackAction
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

using System;
using System.Collections;
using System.Collections.Generic;

namespace Elements
{
  public class ContinuousAttackAction : ActionParameter
  {
    private int pendingDispatches;
    private double continuousDeltaHp;

    internal IEnumerator TrackDispatch(IEnumerator dispatch)
    {
      ++pendingDispatches;
      return waitForDispatch(dispatch);
    }

    private IEnumerator waitForDispatch(IEnumerator dispatch)
    {
      try
      {
        while (dispatch.MoveNext())
          yield return dispatch.Current;
      }
      finally
      {
        --pendingDispatches;
      }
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
      var child = ActionDetail2 == 0 ? null : _skill.ActionParameters.Find(action => action.ActionId == ActionDetail2);
      long? activeId = ActionDetail1 == (int)eContinuouAttackType.NONE
        ? _sourceActionController.RegisterTargetedAction(this, _target)
        : (long?)null;
      ++ContinuousTargetCount;
      _sourceActionController.AppendCoroutine(updateContinuousAttack(_target, _skill, _source, _sourceActionController, child, activeId),
        ePauseType.SYSTEM, _skill.BlackOutTime > 0f ? _source : null);
    }

    private IEnumerator updateContinuousAttack(
      BasePartsData target,
      Skill skill,
      UnitCtrl source,
      UnitActionController controller,
      ActionParameter child,
      long? activeId)
    {
      var type = (eContinuouAttackType)ActionDetail1;
      double duration = Value[eValueNumber.VALUE_3];
      double interval = Value[eValueNumber.VALUE_1];
      float time = (float)interval;
      float lastAttackTime = 0f;
      if (type == eContinuouAttackType.HP_RESUCE)
        continuousDeltaHp = duration > 0 ? source.MaxHp / duration : 0;

      if (child != null)
      {
        if (child.OnActionEnd != null)
          OnActionEnd = child.OnActionEnd;
        if (OnDamageHit != null)
          child.OnDamageHit = OnDamageHit;
      }

      try
      {
        while (!skill.Cancel && !CancelByIfForAll && (long)source.Hp > 0L)
        {
          time += source.DeltaTimeForPause;
          if (time - lastAttackTime > interval)
          {
            if ((long)target.Owner.Hp <= 0L)
              break;
            if (child != null)
            {
              // A new tick gets fresh hit bookkeeping for this target.
              if (!child.AlreadyExecedData.TryGetValue(target.Owner, out var hits) || !hits.TryGetValue(0, out var hit))
                child.AppendTargetNum(target.Owner, 0);
              else
              {
                hit.AlreadyExeced = false;
                hit.ExecedPartsNumber = 0;
                hit.TargetPartsNumber = 1;
              }
              controller.ExecAction(child, skill, target, 0, 0f);
            }
            lastAttackTime = time;
          }
          if (type == eContinuouAttackType.HP_RESUCE ? continuousDeltaHp == 0 : time > duration)
            break;
          yield return null;
        }
      }
      finally
      {
        --ContinuousTargetCount;
        if (ContinuousTargetCount == 0)
          continuousDeltaHp = 0;
        clearLoopEffects(skill, target.Owner);
        try
        {
          if (type == eContinuouAttackType.NONE &&
            (ContinuousTargetCount == 0 || time > duration) &&
            OnActionEnd != null && !controller.ContinuousActionEndDone)
          {
            controller.ContinuousActionEndDone = true;
            OnActionEnd();
          }
        }
        finally
        {
          if (activeId.HasValue)
          {
            target.Owner.ActionsTargetOnMe?.Remove(activeId.Value);
            battleManager.CallbackActionEnd(activeId.Value);
          }
        }
      }
    }

    private static void clearLoopEffects(Skill skill, UnitCtrl target = null)
    {
      for (int index = skill.LoopEffectObjs.Count - 1; index >= 0; --index)
      {
        var effect = skill.LoopEffectObjs[index];
        if (target != null && effect != null && effect.SortTarget != target)
          continue;
        if (effect != null)
          effect.SetTimeToDie(true);
        skill.LoopEffectObjs.RemoveAt(index);
      }
    }

    public IEnumerator UpdateMotionRoopForContinuousDamage(
      Skill skill,
      UnitCtrl source,
      UnitActionController controller,
      bool hasLoopMotion = true)
    {
      bool createdEffects = false;
      while (!skill.Cancel && !CancelByIfForAll && (long)source.Hp > 0L &&
        (pendingDispatches > 0 || ContinuousTargetCount > 0))
      {
        float deltaTime = source.DeltaTimeForPause;
        if (continuousDeltaHp > 0 && deltaTime > 0)
        {
          source.SetDamage(new DamageData
          {
            Target = null,
            Damage = (long)BattleUtil.DoubleToLong(Math.Max(continuousDeltaHp * deltaTime, 1.0)),
            DamageType = DamageData.eDamageType.NONE,
            ActionType = eActionType.CONTINUOUS_ATTACK
          }, false, ActionId, _hasEffect: false, _energyAdd: false, _energyChargeMultiple: EnergyChargeMultiple);
          if ((long)source.Hp <= 0L)
            break;
        }

        if (hasLoopMotion && source.GetCurrentSpineCtrl()?.IsPlayAnimeBattle == false)
        {
          if (!createdEffects)
          {
            controller.CreateNormalPrefabWithTargetMotion(skill, 1, false);
            createdEffects = true;
          }
          source.PlayAnime(skill.AnimId, skill.SkillNum, 1, _isLoop: false);
        }
        yield return null;
      }

      clearLoopEffects(skill);
      continuousDeltaHp = 0;
      if (hasLoopMotion && !skill.Cancel && !CancelByIfForAll && (long)source.Hp > 0L &&
        source.CurrentSkillId == skill.SkillId &&
        (source.CurrentState == UnitCtrl.ActionState.SKILL || source.CurrentState == UnitCtrl.ActionState.SKILL_1 ||
         source.CurrentState == UnitCtrl.ActionState.ATK))
        source.SetState(UnitCtrl.ActionState.IDLE);
    }

    public override void SetLevel(float _level)
    {
      base.SetLevel(_level);
      Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
      Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
    }

    public enum eContinuouAttackType
    {
      HP_RESUCE = 1,
      ENERGY_REDUCE = 2,
      NONE = 3,
    }
  }
}
