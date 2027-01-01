using System.Reflection;
using Elements;
using Elements.Battle;

static class SpyReleaseCheck
{
    public static void Run(UnitCtrl unit)
    {
        var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(unit)!;
        int released = 0;
        unit.OnDamageListForSpyDisableByAttack[1] = _ => released++;
        void Hit(long damage, double shield, eActionType type, int expected, string label)
        {
            flags[(int)UnitCtrl.eAbnormalState.GUARD_BOTH] = shield > 0;
            unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.DAMAGE_RESISTANCE_BOTH,
                new() { MainValue = shield, CurrentAbnormalState = UnitCtrl.eAbnormalState.GUARD_BOTH });
            released = 0;
            unit.SetDamage(new DamageData { Source = unit, Target = unit.DummyPartsData, ActionType = type, Damage = damage,
                IgnoreDef = true, IgnoreLogBarrier = true, IgnoreStrikeBackAndAllUnitDamageCutTrigger = true },
                true, 0, _skill: new Skill(), _energyAdd: false, _noMotion: true);
            if (released != expected) throw new Exception($"{label}: spy released {released} times");
        }
        Hit(100, 1000, eActionType.RATIO_DAMAGE, 0, "fully absorbed");
        Hit(100, 0, eActionType.RATIO_DAMAGE, 1, "unshielded");
        Hit(0, 0, eActionType.RATIO_DAMAGE, 1, "raised to the one-damage minimum");
        Hit(100, 0, eActionType.SLIP_DAMAGE, 0, "slip damage");
        flags[(int)UnitCtrl.eAbnormalState.GUARD_BOTH] = false;
        unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.DAMAGE_RESISTANCE_BOTH, new());
        unit.OnDamageListForSpyDisableByAttack.Remove(1);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);
    }
}
