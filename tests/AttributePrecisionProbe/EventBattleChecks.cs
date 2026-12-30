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

    private static void CheckFormation(TempData stage, GuildManager guild)
    {
        var row = stage.EventStage.Formation;
        var cached = Newtonsoft.Json.JsonConvert.DeserializeObject<talentFormationData>(
            Newtonsoft.Json.JsonConvert.SerializeObject(row))!;
        stage.EventStage.Formation = cached;
        Check(cached.formation_bonus_values[1].GetType() == typeof(List<int>), "formation cache stores Int32 values");
        foreach (int count in new[] { 0, -1 })
        {
            try
            {
                stage.EventStage.GetTalentBonusPermyriad(2, count);
                throw new Exception("nonpositive count bypassed the client list index");
            }
            catch (ArgumentOutOfRangeException) { }
        }

        var savedGame = MyGameCtrl.Instance;
        try
        {
            MyGameCtrl.Instance = new MyGameCtrl { tempData = stage };
            stage.playerList = new() { new PCRCaculator.UnitData { unitId = 123 } };
            var detail = new UnitDetailData { talent_id = new() { 2 } };
            MainManager.Instance.UnitRarityDic[123] = new UnitRarityData { detailData = detail };
            guild.CalcTalentFormationBonus(true);
            var bonuses = guild.UnitTalentFormationBonusDictionary;
            Check(bonuses.Count == 1 && bonuses[2] == int.MinValue, "sign extend only the selected Int32");
            detail.talent_id = new() { 2, 2, 2, 2, 2, 2 };
            guild.CalcTalentFormationBonus(true);
            Check(bonuses.Count == 1 && bonuses[2] == int.MaxValue, "signed count cap at five");
            detail.talent_id.Clear();
            guild.CalcTalentFormationBonus(true);
            Check(bonuses.Count == 0, "no zero-count or previous party entries");
        }
        finally { MyGameCtrl.Instance = savedGame; }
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
                    new() { [1] = new talent_formation_bonus { talent_bonus_1 = int.MinValue, talent_bonus_5 = int.MaxValue } })
            };
            var stage = Prepare(hunt);
            Check(stage.waveGroupId == 123, "Hunt wave group");
            var guild = new GuildManager();
            CheckFormation(stage, guild);
            Check(!guild.IsGuildBossId(hunt) && guild.IsGuildBossId(401010101), "look up Hunt before the clan prefix");
            var system = typeof(MyGameCtrl).GetMethod("GetBattleSystemId", Static)!;
            Check((int)system.Invoke(null, new object[] { stage })! == 139, "Hunt system");
            Check(stage.extra_effect_cnt == 0, "no fallback to an unrelated clan effect");
        }
        finally { MainManager.Instance = saved; }
    }
}
