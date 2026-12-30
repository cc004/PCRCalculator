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

            const int sub = 803100201;
            events.Stages[sub] = new EventBattleStage
            {
                SystemId = eSystemId.STORY_RAID_EVENT, Category = eBattleCategory.LEGION_BATTLE_SUB,
                WaveGroupId = 803100201, BurstEnemyIds = new[] { 90, 91 },
                BurstEffects = new()
                {
                    [5] = new() { enemy_id = 90, skill_id = 123, sre_battle_effect_id = 5 },
                    [6] = new() { enemy_id = 90, skill_id = 123, sre_battle_effect_id = 6 },
                    [7] = new() { enemy_id = 91, skill_id = 456, sre_battle_effect_id = 7 }
                }
            };
            var raid = Prepare(sub);
            Check(!guild.IsTalentQuestBossId(sub) && raid.extra_effect_cnt == 2 &&
                (int)system.Invoke(null, new object[] { raid })! == 123, "raid before talent quest prefix");
            raid.SreBurstDown = new StoryRaidEventBurstDownParameter[]
            {
                new() { BattleBonusId = 7, RemainTime = -2 }, new() { BattleBonusId = 5, RemainTime = -1 },
                new() { BattleBonusId = 5, RemainTime = 0 }
            };
            raid.SreBurstEnd = new[] { 6, 7, 5 };
            var battle = new BattleManager();
            typeof(BattleManager).GetField("tempData", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(battle, raid);
            Check(battle.GetExtraEffectEnemyData(BattleDefine.eExtraEffectExecTiming.EX_SKILL).Count == 0,
                "burst never replaces the EX timing");
            var bonus = battle.GetExtraEffectEnemyData(BattleDefine.eExtraEffectExecTiming.ENEMY_ACTION);
            Check(bonus.Count == 2 && bonus[0].Id == 90 && bonus[1].Id == 91 &&
                bonus[0].SkillIdAndBonusIdList.SequenceEqual(new[] { (123, 5), (123, 6) }) &&
                bonus[1].SkillIdAndBonusIdList.Single() == (456, 7), "group by actor and deduplicate ordered pairs");
            CheckStartTiming(battle, raid);
        }
        finally { MainManager.Instance = saved; }

    }

    private static void CheckStartTiming(BattleManager battle, TempData raid)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var previous = MyGameCtrl.Instance;
        try
        {
            MyGameCtrl.Instance = new MyGameCtrl { tempData = raid };
            battle.skipping = true;
            battle.UnitList = new();
            raid.SreBurstDown = Array.Empty<StoryRaidEventBurstDownParameter>();
            raid.SreBurstEnd = Array.Empty<int>();
            var timings = (Dictionary<BattleDefine.eExtraEffectExecTiming, bool>)typeof(BattleManager)
                .GetProperty("isExtraEffectCalled", hidden)!.GetValue(battle)!;
            var unit = new UnitCtrl { IsOther = true, ToadDatas = new(), MotionPrefix = -1 };
            new UnityEngine.GameObject().AddComponent(unit);
            unit.Awake();
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
            unit.UnitSpineCtrl = new BattleSpineController();
            new UnityEngine.GameObject().AddComponent(unit.UnitSpineCtrl);
            unit.UnitSpineCtrl.state = new Spine.AnimationState(new Spine.AnimationStateData(new Spine.SkeletonData()));
            unit.unitActionController = new UnitActionController { Owner = unit };
            typeof(UnitActionController).GetProperty("skillDictionary")!.SetValue(unit.unitActionController, new Dictionary<int, Skill>());
            foreach (var category in new[] { eBattleCategory.LEGION_BATTLE_SUB, eBattleCategory.INVASION_TRIPLE })
            {
                typeof(BattleManager).GetProperty("BattleCategory")!.SetValue(battle, category);
                raid.EventStage.Category = category;
                foreach (bool boss in new[] { false, true })
                foreach (bool done in new[] { false, true })
                foreach (bool ready in new[] { false, true })
                {
                    timings.Clear();
                    unit.IsBoss = boss;
                    unit.GameStartDone = done;
                    unit.IsStartActionForExtraEffect = ready;
                    unit.SetState(UnitCtrl.ActionState.SKILL, _skillId: 0);
                    bool expected = category == eBattleCategory.LEGION_BATTLE_SUB ? boss && done : ready;
                    Check(timings.ContainsKey(BattleDefine.eExtraEffectExecTiming.ALL_UNIT_ACTION) == expected &&
                        timings.ContainsKey(BattleDefine.eExtraEffectExecTiming.ENEMY_ACTION) == expected,
                        $"start timing for {category}, boss={boss}, done={done}, ready={ready}");
                }
            }
        }
        finally { MyGameCtrl.Instance = previous; }
    }
}
