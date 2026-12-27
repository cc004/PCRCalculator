using System.Collections;

namespace Elements.Battle
{
  public interface BattleManager_Time
  {
    // float DeltaTime_60fps { get; }

    void AppendCoroutine(IEnumerator PGEADNDHDIL, ePauseType MHPJECIHDDL, UnitCtrl GEDLBPMPOKB);

    void StartCoroutineIgnoreFps(IEnumerator PGEADNDHDIL);
  }
}
