using System.Diagnostics;

namespace Elements.Battle
{
  public class BattleLogIntreface
  {
      private BattleLogIntreface()
      {
      }

      public static BattleLogIntreface Instance = new BattleLogIntreface();

      [Conditional("False")]
      public void AppendBattleLog(
          eBattleLogType LIFIGNMLOLF,
          int HLIKLPNIOKJ,
          long KGNFLOPBOMB,
          long KDCBJHCMAOH,
          int FNGPHAODBAM,
          int OJHBHHCOAGK,
          int PFLDDMLAICG = 1,
          int PNJFIOPGCIC = 1,
          UnitCtrl JELADBAMFKH = null,
          UnitCtrl LIMEKPEENOB = null)
      {
      }
  }
}
