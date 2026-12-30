using System.Reflection;
using Elements;
using Elements.Battle;
using PCRApi.CN;
using PCRCaculator;
using PCRCaculator.SQL;
using SQLite4Unity3d;

internal static class IdleOnlyUnionBurstCheck
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private sealed class Source : IDataBaseManager
    {
        public string DataVer => "special-battle-probe";
        public byte[] ResolveDatabase() => throw new NotSupportedException();
    }

    internal static void Run()
    {
        if (DatabaseCacheContract.CurrentSchemaVersion <= 24)
            throw new InvalidOperationException("ABSORBER-only caches must be rebuilt");

        var previous = MainManager.Instance;
        var path = Path.GetTempFileName();
        var db = SQLData.OpenDB(new Source());
        try
        {
            using (var sql = new SQLiteConnection(path))
            {
                sql.Execute("CREATE TABLE hatsune_special_battle(wave_group_id INTEGER, purpose_type INTEGER, purpose_count INTEGER)");
                sql.Execute("INSERT INTO hatsune_special_battle VALUES (610010004,2,0),(610010005,3,108)," +
                            "(610019004,4,200),(610042004,5,6500000),(600000006,6,0)");
            }
            typeof(SQLiteTool).GetField("path", Hidden)!.SetValue(db, path);
            typeof(SQLData).GetMethod("LoadSpecialBattlePurposes", Hidden)!.Invoke(db, null);
            MainManager.Instance = new MainManager();
            MainManager.Instance.databaseCache.HatsuneSpecialBattleDic = db.HatsuneSpecialBattleDic;
            CheckWaves();
        }
        finally
        {
            MainManager.Instance = previous;
            db.CloseDB();
            File.Delete(path);
        }
    }

    private static void CheckWaves()
    {
        var battle = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty(nameof(BattleManager.GameState))!.SetValue(battle, eBattleGameState.PLAY);
        typeof(BattleManager).GetProperty(nameof(BattleManager.BattleCategory))!.SetValue(battle, eBattleCategory.HATSUNE_SPECIAL_BATTLE);
        typeof(BattleManager).GetProperty("LKLFFOFDCHK", Hidden)!.SetValue(battle, true);
        var init = typeof(BattleManager).GetMethod("InitializeAbsorber", Hidden)!.CreateDelegate<Action<TempData>>(battle);

        foreach (bool enemy in new[] { false, true })
        {
            var unit = new UnitCtrl { IsOther = enemy, ToadDatas = new(), unitActionController = new(), UnionBurstSkillId = 1 };
            unit.SkillLevels[1] = 1;
            typeof(UnitCtrl).GetField("staticBattleManager", Hidden)!.SetValue(unit, battle);
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(unit, (LongWithEx)1L);
            var energy = typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Energy))!;
            typeof(UnitCtrl).GetProperty("skillTargetList", Hidden)!.SetValue(unit, new List<UnitCtrl> { new() { IsOther = !enemy } });

            void Check(int wave, eSpecialBattlePurpose purpose, bool blocksIdle)
            {
                // Supply stages even on non-absorber waves to catch unintended shield and point handling.
                init(new TempData { waveGroupId = wave, ShieldEffectList = new() { new() { StartValue = 100f, AbsorberValue = 50 } } });
                bool absorber = purpose == eSpecialBattlePurpose.ABSORBER;
                if (battle.GetPurpose() != purpose || (battle.SpBattleShieldEffect != null) != absorber ||
                    battle.AbsorberValue != (absorber ? 50 : 0) || battle.CurrentEnemyPoint != 0)
                    throw new InvalidOperationException($"Wrong purpose or shield on wave {wave}");
                battle.SubstructEnemyPoint(1);
                if (battle.CurrentEnemyPoint != (absorber ? 1 : 0))
                    throw new InvalidOperationException($"Unexpected point handling on wave {wave}");

                foreach (bool idleOnly in new[] { false, true })
                {
                    unit.IdleOnly = idleOnly;
                    bool ready = !idleOnly || !blocksIdle;
                    energy.SetValue(unit, (DoubleWithEx)1000d);
                    if (unit.CurrentState != UnitCtrl.ActionState.IDLE ||
                        unit.JudgeSkillReadyAndIsMyTurn() != ready || unit.JudgeSkillReadyAndIsMyTurnExceptEnergy() != ready)
                        throw new InvalidOperationException($"UB readiness for {purpose}, enemy={enemy}, IdleOnly={idleOnly}");
                    battle.IsPausingEffectSkippedInThisFrame = true;
                    if (unit.JudgeSkillReadyAndIsMyTurn() || unit.JudgeSkillReadyAndIsMyTurnExceptEnergy())
                        throw new InvalidOperationException("UB ready on the frame that skipped a pausing effect");
                    battle.IsPausingEffectSkippedInThisFrame = false;
                    if (unit.JudgeSkillReadyAndIsMyTurn() != ready || unit.JudgeSkillReadyAndIsMyTurnExceptEnergy() != ready)
                        throw new InvalidOperationException("UB readiness did not recover on the next frame");
                    energy.SetValue(unit, (DoubleWithEx)0d);
                    if (unit.JudgeSkillReadyAndIsMyTurn() || unit.JudgeSkillReadyAndIsMyTurnExceptEnergy() != ready)
                        throw new InvalidOperationException($"UB readiness at zero TP for {purpose}, enemy={enemy}, IdleOnly={idleOnly}");
                }
            }

            Check(610010004, eSpecialBattlePurpose.DEFEAT_OTHERS, false);
            Check(610010005, eSpecialBattlePurpose.GET_POINT, true);
            Check(610019004, eSpecialBattlePurpose.SHIELD, true);
            Check(610042004, eSpecialBattlePurpose.ABSORBER, true);
            Check(0, eSpecialBattlePurpose.INVALID_VALUE, false);
            Check(600000006, (eSpecialBattlePurpose)6, false);
        }
    }
}
