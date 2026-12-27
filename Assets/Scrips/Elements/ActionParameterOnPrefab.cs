using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elements
{
  [Serializable]
  public class ActionParameterOnPrefab
  {
    public bool Visible;
    public eActionType ActionType = eActionType.ATTACK;
    public List<ActionParameterOnPrefabDetail> Details = new List<ActionParameterOnPrefabDetail>();
    public AnimationCurve KnockAnimationCurve = new AnimationCurve();
    public AnimationCurve KnockDownAnimationCurve = new AnimationCurve();
    public eEffectType EffectType;
  }
}
