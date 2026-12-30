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
            CheckStoryRaidUnits(raid, main);
            CheckStartTiming(battle, raid);
            CheckMiroku();
        }
        finally { MainManager.Instance = saved; }

    }

    private static void CheckStoryRaidUnits(TempData raid, MainManager main)
    {
        const int id = 101001;
        var effects = main.databaseCache.EventBattles.SreEffects;
        effects[100] = new() { bonus_1 = 30, bonus_2 = 31, bonus_3 = 32, bonus_4 = 33, bonus_5 = 34 };
        effects[200] = new() { bonus_1 = 15, bonus_2 = 15, bonus_3 = 15, bonus_4 = 15, bonus_5 = 15 };
        raid.EventStage.EffectiveUnits = new() { [id] = new() { effect_id = 100, support_effect_id = 200 } };
        var stats = main.UnitRarityDic[id] = new UnitRarityData
        {
            unitId = id, skillData = new(), detailData = new(), rankData = new()
        };
        var original = new PCRCaculator.UnitData
        {
            unitId = id, rarity = 1, rank = 7, level = 100, skillLevel = new[] { 91, 92, 93, 94 },
            connectRank = 3, connectRankLimit = 7
        };
        var party = new TempData { EventStage = raid.EventStage, isGuildBattle = true, guildEnemy = new(), playerList = new() { original } };
        party.CreateAllUnitParameters();
        var unit = party.PlayerParameters.Single().UniqueData;
        Check(unit.UnitLevel == 100 && unit.ConnectRank == 3 && unit.ConnectRankLimit == 7 &&
              unit.UnionBurst[0].SkillLevel == 122 && unit.MainSkill[0].SkillLevel == 124 &&
              unit.MainSkill[1].SkillLevel == 126 && unit.ExSkill[0].SkillLevel == 128 &&
              unit.UnionBurst[1].SkillLevel == 0, "individual story raid skill bonuses");
        var req = new BattleSimulationRequest { SreSupportUnitId = id };
        party.SreSupportUnitId = req.DeepClone().SreSupportUnitId;
        party.CreateAllUnitParameters();
        Check(party.PlayerParameters.Single().UniqueData.UnionBurst[0].SkillLevel == 106 &&
              original.level == 100 && original.skillLevel[0] == 91, "support uses its own bonus without stacking");
        party.EventStage = new EventBattleStage();
        party.CreateAllUnitParameters();
        Check(party.PlayerParameters.Single().UniqueData.UnionBurst[0].SkillLevel == 91, "another boss has no bonus");

        main.UnitStoryEffectDic[id] = new();
        stats.rankData.rankEquipments.Add(new int[6]);
        stats.raritydatas.Add(new double[17]);
        var growth = new double[17];
        growth[(int)eParamType.HP - 1] = 2.25;
        stats.ratitydatas_rate.Add(growth);
        original.rank = 1;
        original.equipLevel = Enumerable.Repeat(-1, 6).ToArray();
        long Panel(int bonus) => ((BaseData)typeof(UnitRarityData).GetMethod("GetBattleBaseData",
            BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(stats, new object[] { original, bonus, false, false })!).RealHp;
        // Rank 1 also contributes one step of HP growth before rounding.
        Check(Panel(effects[100].bonus_1) == 295 && Panel(effects[200].bonus_1) == 261 &&
            Panel(0) == 227 && stats.GetBaseDataForEnergyCalc(original).RealHp == 227,
            "only the base panel uses the raised level");
    }

    private static void CheckMiroku()
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var battle = new BattleManager { skipping = true, UnitList = new(), EnemyList = new() };
        battle.battleTimeScale = new BattleSpeedManager(battle);
        var boss = new UnitCtrl { IsBoss = true };
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(boss, battle);
        battle.EnemyList.Add(boss);
        void Setup(int percent, long hp)
        {
            var mode = new miroku_special_battle { trigger_hp = percent, action_start_second = 5d, purpose_type = 1 };
            var data = new TempData { EventStage = new EventBattleStage { Miroku = mode } };
            typeof(BattleManager).GetMethod("InitializeAbsorber", hidden)!.Invoke(battle, new object[] { data });
            typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(boss, hp);
            typeof(UnitCtrl).GetMethod("InitializeSpecialBattlePurposeHp", hidden)!.Invoke(boss, null);
        }
        void Hit(long hp)
        {
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(boss, (LongWithEx)hp);
            typeof(UnitCtrl).GetMethod("CheckSpecialBattleModeChange", hidden)!.Invoke(boss, null);
        }

        Setup(83, 40_000_000);
        Check(battle.IsSpecialBattle && (float)typeof(BattleManager).GetMethod("GetActionStartTime", hidden)!
            .Invoke(battle, null)! == 5f && boss.SpecialBattlePurposeHp == 33_200_000, "phase one timing and threshold");
        Setup(66, 4_000_000_001);
        Check(boss.SpecialBattlePurposeHp == BattleUtil.DoubleToLong((double)(4_000_000_001L * 66) / 100.0),
            "phase two widens before multiplying");
        Setup(0, 40_000_000);
        Hit(1);
        Check(boss.SpecialBattlePurposeHp == 0 && !battle.battleFinished, "phase three disables the threshold");
        Setup(66, 40_000_000);
        Hit(26_400_000);
        Check(!battle.battleFinished, "equality cannot end phase two");
        Hit(26_399_999);
        Check(battle.battleFinished && battle.battleResult == eBattleResult.WIN && boss.IdleOnly &&
            battle.GameState == eBattleGameState.NEXT_WAVE_PROCESS && (long)boss.Hp == 26_399_999,
            "first hit below threshold ends the selected phase without clamping HP");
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
