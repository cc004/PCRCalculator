using UnityEngine;

namespace Elements.Battle
{
    public interface BattleEffectPoolInterface
    {
        SkillEffectCtrl GetEffect(GameObject MDOJNMEMHLN, UnitCtrl DCMBKLBBCHD = null);
        SkillEffectCtrl GetEffect(GameObject MDOJNMEMHLN,FirearmCtrlData prefabData, UnitCtrl DCMBKLBBCHD = null);

        //DamageEffectCtrlBase LoadNumberEffect(GameObject MDOJNMEMHLN);
    }
}
