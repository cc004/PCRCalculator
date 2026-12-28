using System.Collections;
using Elements.Battle;

namespace Elements
{
  public class UbAbnormalData : ISingletonField
  {
#if ENABLE_THREADING
      private BattleManager staticBattleManager;
#else
        //private static Yggdrasil<UbAbnormalData> staticSingletonTree;
      private static BattleManager staticBattleManager;
#endif

    public UnitCtrl.eAbnormalState AbnormalState { get; set; }

    public float EffectTime { get; set; }

    public double Value { get; set; }

    public float Timer { get; set; }

    public SkillEffectCtrl Effect { get; set; }

    private BattleManager battleManager => staticBattleManager;

    public static void StaticRelease()
    {
     // UbAbnormalData.staticSingletonTree = (Yggdrasil<UbAbnormalData>) null;
      //UbAbnormalData.staticBattleManager = (NJMKHBJJPFF) null;
    }

    public UbAbnormalData()
    {
      //if (UbAbnormalData.staticSingletonTree != null)
      //  return;
      //UbAbnormalData.staticSingletonTree = this.CreateSingletonTree<UbAbnormalData>();
      staticBattleManager = BattleManager.Instance;
    }

        public UnitCtrl Source { get; set; }

        public void Exec(UnitCtrl _target)
        {
            if (this.Timer > 0f)
            {
                this.Timer = 0f;
                if (this.Source.IsOther != _target.IsOther && UnitCtrl.IsUnableAbnormalState(this.AbnormalState) && _target.OnSetCrowndControlForLoopTriggerListCall())
                {
                  return;
                }
                SealData unableStateGuardData = _target.ComponentAbnormal.UnableStateGuardDataForExtraEffect;
                if (unableStateGuardData == null || unableStateGuardData.GetCurrentCount() == 0)
                    unableStateGuardData = _target.ComponentAbnormal.UnableStateGuardData;
                if (this.Source.IsOther != _target.IsOther && UnitCtrl.IsUnableAbnormalState(this.AbnormalState) && unableStateGuardData != null && unableStateGuardData.GetCurrentCount() > 0 && !_target.IsNoDamageMotion() && !_target.IsAbnormalState(UnitCtrl.eAbnormalState.NO_ABNORMAL))
                {
                    if (unableStateGuardData.DisplayCount)
                    {
                        unableStateGuardData.RemoveSeal(1, true);
                    }
                    return;
                }
                _target.SetAbnormalState(_target, this.AbnormalState, this.EffectTime, null, null, this.Value, 0f, false, false, 1f, true);
            }
        }

    public void StartTimer(UnitCtrl _target) => battleManager.AppendCoroutine(TimerUpdate(_target), ePauseType.SYSTEM, _target);

    public IEnumerator TimerUpdate(UnitCtrl _target)
    {
      do
      {
        yield return null;
        Timer -= BattleManager.DeltaTime_60fps;
      }
      while (Timer >= 0.0 && !_target.IsDead);
      //this.Effect.SetTimeToDie(true);
    }
  }
}
