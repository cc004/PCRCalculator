using System.Reflection;
using Elements;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.Guild;

internal static class RequestEnhancementCheck
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
    }

    public static void Run()
    {
        // Simulate a listener sharing the UI thread. Keep this fixture away from
        // the other probes' singletons and never load or save a real formation.
        Exception error = null;
        var thread = new Thread(() =>
        {
            try { CheckRequest(); }
            catch (Exception ex) { error = ex; }
        });
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Request isolation failed", error);
    }

    private static void CheckRequest()
    {
        var main = MainManager.Instance = new MainManager();
        var game = MyGameCtrl.Instance = new MyGameCtrl();
        var battle = BattleManager.Instance = new BattleManager();
        typeof(MyGameCtrl).GetField("mainManager", Private)!.SetValue(game, main);
        typeof(BattleManager).GetProperty("BattleCategory")!.SetValue(battle, eBattleCategory.ARENA);
        GuildManager.Instance = new GuildManager();
        var settings = new GuildSettingData();
        typeof(GuildManager).GetField("staticsettingData", BindingFlags.Static | BindingFlags.NonPublic)!
            .SetValue(null, settings);
        var group = settings.GetCurrentPlayerGroup();
        group.talentSkill[638] = 5;
        group.teamSkill[108] = 1;
        group.roleMastery[10101] = (5, 1);
        var talent = TalentSkillTreeManager.Instance = new TalentSkillTreeManager { skillLevels = new() { [638] = 5 } };
        var team = TeamSkillTreeManager.Instance = new TeamSkillTreeManager { skillLevels = new() { [108] = 1 } };
        RoleMasteryManager.Instance = new RoleMasteryManager { roleMastery = group.roleMastery };
        typeof(MainManager).GetField("playerSetting", Private)!.SetValue(main, new PlayerSetting());
        RoleMasteryManager.Instance.SaveRoleMastery(true);
        group.roleMastery[10101] = (3, 0);
        Check(main.PlayerSetting.roleMastery[10101] == (5, 1), "editing a slot must preserve the saved global preset");
        group.roleMastery[10101] = (5, 1);
        main.TeamEnhanceData.talentLevelParameter[1] = 87;
        group.arenaEnemyTeamEnhance = new TeamEnhanceConfiguration { talentLevel = new() { [1] = 32 } };
        var enemy = main.ArenaEnemyTeamEnhanceData;

        TeamEnhanceParameter Start(BattleSimulationRequest req)
        {
            // This missing unit fails after the request's enhancements are prepared.
            req.PlayerList = new() { new PCRCaculator.UnitData { unitId = 100101 } };
            try { game.StartByServer(req); throw new Exception("expected missing unit"); }
            catch (KeyNotFoundException) { }
            Check(group.talentSkill[638] == 5 && group.teamSkill[108] == 1 && group.roleMastery[10101] == (5, 1),
                "initialization failure must not overwrite the selected team");
            Check(talent.skillLevels[638] == 5 && team.skillLevels[108] == 1 &&
                main.TeamEnhanceData.GetTalentLevel(1) == 87 && ReferenceEquals(enemy, main.ArenaEnemyTeamEnhanceData)
                && enemy.GetTalentLevel(1) == 32, "UI and arena presets stay intact");
            return (TeamEnhanceParameter)typeof(MyGameCtrl).GetProperty("PlayerTeamEnhanceForCurrentBattle", Private)!
                .GetValue(game)!;
        }

        var first = Start(new BattleSimulationRequest { IsGuildBattle = false, TalentSkillLevels = new() { [1] = 9 },
            EnemyTalentSkillLevels = new() { [1] = 6 }, RoleMastery = new() { [10102] = (3, 1) } });
        Check(first.GetTalentLevel(1) == 9 && game.EnemyTeamEnhanceForCurrentBattle.GetTalentLevel(1) == 6,
            "use request values on both sides");
        var next = Start(new BattleSimulationRequest { IsGuildBattle = false });
        Check(!ReferenceEquals(first, next) && first.GetTalentLevel(1) == 9 && next.GetTalentLevel(1) == 0 &&
            ReferenceEquals(next, game.EnemyTeamEnhanceForCurrentBattle), "omitted fields never read the UI or previous battle");
        Start(new BattleSimulationRequest { IsGuildBattle = false, TalentSkillLevels = new() { [1] = 7 },
            EnemyTalentSkillLevels = new(), TalentSkillNodeLevels = new(), MasterSkillNodeLevels = new() });
        Check(game.EnemyTeamEnhanceForCurrentBattle.GetTalentLevel(1) == 0, "explicit empty opponent overrides player");
        Start(new BattleSimulationRequest());
        Check(game.EnemyTeamEnhanceForCurrentBattle == null, "guild bosses have no player enhancement");
    }
}
