using System.Collections;
using System.Collections.Generic;

namespace Elements
{
  public class AbnormalStateCategoryData
  {
    public UnitCtrl.eAbnormalState CurrentAbnormalState;
    public bool enable;
    public bool DisableBySwitch { get; set; }
    public UnitCtrl.eAbnormalState SwitchingAbnormalState { get; set; }
    public DoubleWithEx MainValue;
#if !DONT_USE_EX
    // Remaining capacity on rolls where the shield outlives the observed break.
    internal DoubleWithEx ReplayBarrier;
    internal float ReplayBarrierTime;
#endif
    public const float SLIP_DAMAGE_INTERVAL_TIME = 1f;
    public float Time;
    public float Duration;
    public List<AbnormalStateEffectGameObject> Effects = new List<AbnormalStateEffectGameObject>();
    public int ActionId;
    public int SourceFieldIndex { get; set; } = -1;
    public double EnergyChargeMultiple = 1f;
    public bool ShowsIcon = true;
    public eActionType ActionType { get; set; }
    public double SubValue { get; set; }


    public double EnergyReduceRate { get; set; }

    public bool IsEnergyReduceMode { get; set; }

    public bool IsDamageRelease { get; set; }

    public bool IsReleasedByDamage { get; set; }

    public bool IsEnvironmentAbnormalState { get; set; }

    public long AbsorberValue { get; set; }

    public Skill Skill { get; set; }

    public UnitCtrl Source { get; set; }
    public int ActionDetail1 { get; set; }
    public int ActionDetail2 { get; set; }
    public IEnumerator UpdateCoroutine { get; set; }
    public int StackNum { get; set; }

  }
}
