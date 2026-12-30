using Elements;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.Guild;
using PCRCaculator.SQL;
using System.Reflection;

static class EventBattleChecks
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    private static readonly BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    private static TempData Prepare(int enemyId)
    {
        var data = new TempData { isGuildBattle = true, guildEnemy = new() { new EnemyData { enemy_id = enemyId } } };
        typeof(MyGameCtrl).GetMethod("AppendExtraEffectEnemies", Static)!.Invoke(null, new object[] { data });
        return data;
    }

    public static void Run()
    {
        var saved = MainManager.Instance;
        try
        {
            var main = MainManager.Instance = new MainManager();
            var events = main.databaseCache.EventBattles;
            const int hunt = 410010101;
            events.Stages[hunt] = new EventBattleStage
            {
                SystemId = eSystemId.HUNT, Category = eBattleCategory.HUNT_QUEST, WaveGroupId = 123,
                Formation = new talentFormationData(new talent_formation_overwrite { formation_bonus_id_2 = 1 },
                    new() { [1] = new talent_formation_bonus { talent_bonus_1 = -1, talent_bonus_5 = 5000 } })
            };
            var stage = Prepare(hunt);
            Check(stage.waveGroupId == 123 && stage.EventStage.GetTalentBonusPermyriad(2, 1) == -1 &&
                stage.EventStage.GetTalentBonusPermyriad(2, 6) == 5000, "Hunt signed bonus and count cap");
            var guild = new GuildManager();
            Check(!guild.IsGuildBossId(hunt) && guild.IsGuildBossId(401010101), "look up Hunt before the clan prefix");
            var system = typeof(MyGameCtrl).GetMethod("GetBattleSystemId", Static)!;
            Check((int)system.Invoke(null, new object[] { stage })! == 139, "Hunt system");
            Check(stage.extra_effect_cnt == 0, "no fallback to an unrelated clan effect");
        }
        finally { MainManager.Instance = saved; }
    }
}
