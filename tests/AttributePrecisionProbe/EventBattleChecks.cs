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

            main.LabyrinthEnemyParameterDic[770999901] = new EnemyData { enemy_id = 770999901 };
            events.Enemies[90] = new EnemyData { enemy_id = 90 };
            events.Enemies[91] = new EnemyData { enemy_id = 91 };
            events.Stages[781001151] = new EventBattleStage
            {
                SystemId = eSystemId.INVASION, Category = eBattleCategory.INVASION_TRIPLE, WaveGroupId = 78100115,
                ExtraEffect = new extra_effect_data { enemy_id_1 = 90, exec_timing_1 = 4 },
                InvasionDifficulty = new invasion_difficulty_enemy { difficulty = 1, enemy_id_1 = 91, exec_timing_1 = 1 }
            };
            var invasion = Prepare(781001151);
            Check((int)system.Invoke(null, new object[] { invasion })! == 137, "Invasion rank boost key");
            Check(invasion.guildEnemy.Select(e => e.enemy_id).SequenceEqual(new[] { 781001151, 90, 91, 770999901 }) &&
                invasion.ExtraEffectEnemySlots.Select(e => e.ExecTiming).SequenceEqual(new[] { 4, 1 }),
                "wave, difficulty, then relic actor");
            main.ConnectRankStatusDic[1] = new() { new connect_rank_status
                { rank_from = 1, rank_to = 1, param_type_1 = 1, value_1 = 20, param_type_2 = 2, value_2 = 75 } };
            main.ConnectRankBoostDic[137] = new connect_rank_boost { coefficient = 300 };
            var ranks = ConnectRankTempData.Instance;
            ranks.ClearCache();
            var scaled = ranks.CreateScaledRankStatusDictionary(1, 1, 1, (int)invasion.EventStage.SystemId);
            Check(scaled[eParamType.HP] == 80 && scaled[eParamType.ATK] == 300 &&
                ranks.CreateScaledRankStatusDictionary(1, 1, 1, 139)[eParamType.ATK] == 75, "only Invasion scales rank");
            ranks.ClearCache();
            Check(!invasion.ShouldStartWithIdleMotion, "first party");
            invasion.InvasionPartyIndex = 1;
            Check(invasion.ShouldStartWithIdleMotion, "subsequent party");
            invasion.EventStage.Category = eBattleCategory.INVASION_SINGLE;
            Check(!invasion.ShouldStartWithIdleMotion, "single party");
        }
        finally { MainManager.Instance = saved; }
    }
}
