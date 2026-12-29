using System.Reflection;
using Elements;
using Elements.Battle;
using PCRCaculator.SQL;

internal static class IdleOnlyUnionBurstCheck
{
    internal static void Run()
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var battle = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty(nameof(BattleManager.GameState))!.SetValue(battle, eBattleGameState.PLAY);
        typeof(BattleManager).GetProperty(nameof(BattleManager.BattleCategory))!.SetValue(battle, eBattleCategory.HATSUNE_SPECIAL_BATTLE);
        typeof(BattleManager).GetProperty("LKLFFOFDCHK", hidden)!.SetValue(battle, true);
        var special = typeof(BattleManager).GetField("specialBattle", hidden)!;

        foreach (bool enemy in new[] { false, true })
        {
            var unit = new UnitCtrl { IsOther = enemy, ToadDatas = new(), unitActionController = new(), UnionBurstSkillId = 1 };
            unit.SkillLevels[1] = 1;
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(unit, (LongWithEx)1L);
            var energy = typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Energy))!;
            typeof(UnitCtrl).GetProperty("skillTargetList", hidden)!.SetValue(unit, new List<UnitCtrl> { new() { IsOther = !enemy } });

            void Check(eSpecialBattlePurpose purpose, bool blocksIdle)
            {
                special.SetValue(battle, purpose == eSpecialBattlePurpose.INVALID_VALUE
                    ? null : new hatsune_special_battle { purpose_type = (int)purpose });
                foreach (bool idleOnly in new[] { false, true })
                {
                    unit.IdleOnly = idleOnly;
                    bool ready = !idleOnly || !blocksIdle;
                    energy.SetValue(unit, (DoubleWithEx)1000d);
                    if (unit.CurrentState != UnitCtrl.ActionState.IDLE ||
                        unit.JudgeSkillReadyAndIsMyTurn() != ready || unit.JudgeSkillReadyAndIsMyTurnExceptEnergy() != ready)
                        throw new InvalidOperationException($"UB readiness for {purpose}, enemy={enemy}, IdleOnly={idleOnly}");
                    energy.SetValue(unit, (DoubleWithEx)0d);
                    if (unit.JudgeSkillReadyAndIsMyTurn() || unit.JudgeSkillReadyAndIsMyTurnExceptEnergy() != ready)
                        throw new InvalidOperationException($"UB readiness at zero TP for {purpose}, enemy={enemy}, IdleOnly={idleOnly}");
                }
            }

            Check(eSpecialBattlePurpose.INVALID_VALUE, false);
            Check(eSpecialBattlePurpose.DEFEAT_OTHERS, false);
            Check(eSpecialBattlePurpose.GET_POINT, true);
            Check(eSpecialBattlePurpose.SHIELD, true);
            Check(eSpecialBattlePurpose.ABSORBER, true);
            Check((eSpecialBattlePurpose)6, false);
        }
    }
}
