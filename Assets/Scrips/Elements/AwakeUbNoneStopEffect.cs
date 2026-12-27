using UnityEngine;

namespace Elements
{
  //[RequireComponent(typeof (CriAtomSource))]
  [ExecuteAlways]
  public class AwakeUbNoneStopEffect : SkillEffectCtrl
  {
    [SerializeField]
    private eDisplayType displayType;
    [SerializeField]
    private float startHpPercentage;

    public override void SetTimeToDieByStartHp(float _hpPercent)
    {
      if (_hpPercent > (double) startHpPercentage)
      {
        if (displayType != eDisplayType.DISPLAY_LOW)
          return;
        SetTimeToDie(true);
      }
      else
      {
        if (displayType != eDisplayType.DISPLAY_HIGH)
          return;
        SetTimeToDie(true);
      }
    }

    public enum eDisplayType
    {
      ALWAYS,
      DISPLAY_HIGH,
      DISPLAY_LOW,
    }
  }
}
