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
    private static TempData Prepare(int enemyId, params int[] relicIds)
    {
        var data = new TempData { isGuildBattle = true, InvasionRelicIds = relicIds, guildEnemy = new() { new EnemyData { enemy_id = enemyId } } };
        typeof(MyGameCtrl).GetMethod("AppendExtraEffectEnemies", Static)!.Invoke(null, new object[] { data });
        return data;
    }

    private sealed class StartProbe : ActionParameter
    {
        public static int Initialized;
        private int starts;

        public override void ExecActionOnStart(Skill skill, UnitCtrl source, UnitActionController controller)
        {
            Check(skill.Level == 0 && skill.SkillId == 902 && skill.skillAreaWidth == 0f &&
                skill.CastTime == 0f && skill.UnionBurstCoolDownTime == 0f, "relic starts with only the master skill ID");
            Check(ExecTime.SequenceEqual(new[] { .1f, .2f }) && ActionWeightSum == 2d &&
                ReferenceEquals(ActionExecTimeList[0], ActionExecTimeList[1]), "relic action times and repeated weight");
            ++starts;
        }

        public override void SetLevel(int level)
        {
            Check(starts == 1 && level == 17, "start action and relic level");
            if (++Initialized == 2)
                MainManager.Instance.databaseCache.EventBattles.InvasionRelics.Timings[902] =
                    new() { new() { exec_time = .25d } };
        }
    }

    private static void CheckRelicStart(LabyrinthRelicBattleSkillSpec spec, InvasionRelicData master)
    {
        const eActionType probe = (eActionType)9999;
        var main = MainManager.Instance;
        var row = main.SkillDataDic[502] = new PCRCaculator.SkillData
        {
            skillid = 902, areawidth = 1, casttime = 1.5d, boss_ub_cool_time = 2.5d
        };
        main.RelicActionExecTimeDic[7] = new() { new() { exec_time = .1d }, new() { exec_time = .2d } };
        row.skillactions[0] = 7;
        main.SkillActionDic[7] = new PCRCaculator.SkillAction
        {
            actionid = 7, type = (int)probe, target_range = 1, details = new int[3], values = new double[7]
        };
        var owner = new UnitCtrl();
        var controller = owner.unitActionController = new UnitActionController { Owner = owner };
        typeof(UnitActionController).GetProperty(nameof(UnitActionController.skillDictionary))!
            .SetValue(controller, new Dictionary<int, Skill>());
        var saved = BattleManager.Instance;
        SkillDefine.SkillActionTypeDictionary.Add(probe, typeof(StartProbe));
        try
        {
            BattleManager.Instance = new BattleManager();
            StartProbe.Initialized = 0;
            Check(LabyrinthRelicBattleSkillData.TryCreateGroup(owner, new[] { spec }, out var empty) &&
                empty.ExecSkillRemainCount == 0 && controller.skillDictionary.Count == 0 && StartProbe.Initialized == 1,
                "missing timings still initialize the relic and retain an empty queue");
            master.Timings[502] = new();
            Check(LabyrinthRelicBattleSkillData.TryCreateGroup(owner, new[] { spec }, out var timed) &&
                timed.ExecSkillRemainCount == 1, "lookup uses the created SkillId after SetLevel");
        }
        finally
        {
            BattleManager.Instance = saved;
            SkillDefine.SkillActionTypeDictionary.Remove(probe);
        }
    }

    private static void CheckInvasionRelics(InvasionRelicData master)
    {
        master.Relics[1] = new() { effect_group_id = 1, relic_mark_id = 5, relic_mark_count = 1 };
        master.Relics[2] = new() { effect_group_id = 2, relic_mark_id = 5, relic_mark_count = 3 };
        master.Groups[1] = new() { effect_id_1 = 11, effect_id_2 = 12, effect_id_3 = 13 };
        master.Groups[2] = new() { effect_id_1 = 11, effect_id_2 = 14, effect_id_3 = 15 };
        master.Groups[3] = new() { effect_id_1 = 16, effect_id_2 = 12 };
        master.Marks[5] = new() { new() { trigger_count = 4, effect_group_id = 3 },
            new() { trigger_count = 5, effect_group_id = 3 } };
        master.Effects[11] = new() { effect_type = 14, effect_value_1 = 109, effect_value_2 = int.MaxValue,
            effect_value_3 = 105, effect_value_4 = 2 };
        master.Effects[12] = new() { effect_type = 1, effect_value_1 = 501, effect_value_2 = 5000 };
        master.Effects[13] = new() { effect_type = 14, effect_value_1 = 1, effect_value_2 = 100,
            effect_value_3 = 105, effect_value_4 = 0 };
        master.Effects[14] = new() { effect_type = 14, effect_value_1 = 109, effect_value_2 = -10 };
        master.Effects[15] = new() { effect_type = 1, effect_value_1 = 502, effect_value_2 = 17 };
        master.Effects[16] = new() { effect_type = 1, effect_value_1 = 503 };
        master.Timings[501] = new() { new() { exec_time = .1d, repeat_count = 6, repeat_interval = .1d } };
        master.Timings[503] = new() { new() { exec_time = .1d } };
        master.ScheduleRelics[1001] = new() { 1, 2, 3, 4, 5, 6 };
        for (int id = 3; id <= 6; ++id) master.Relics[id] = new() { effect_group_id = 1 };
        master.Relics[30001] = new() { effect_group_id = 1 };
        master.ScheduleRelics[1004] = new() { 30001 };
        Check(master.SelectRelics(1001, new[] { 30001, 2, 2, 1, 3, 4, 5, 6 }).SequenceEqual(new[] { 2, 1, 3, 4, 5 }) &&
              master.SelectRelics(1004, new[] { 1, 30001 }).SequenceEqual(new[] { 30001 }) &&
              master.SelectRelicsForSchedule(999).Count == 0, "event picker filters presets by schedule and slot");
        Check(master.LoadoutError(1001, new[] { 1, 2, 3, 4, 5, 1 }) == null &&
              master.LoadoutError(1004, new[] { 30001 }) == null, "deduplicate before checking available slots");
        foreach (var invalid in new[] { new[] { 30001 }, new[] { 1, 2, 3, 4, 5, 6 }, new[] { 99 } })
        {
            try
            {
                Prepare(781001151, invalid);
                throw new Exception("invalid relics reached combat");
            }
            catch (TargetInvocationException e) when (e.InnerException is ArgumentException { ParamName: "InvasionRelicIds" }) { }
        }
        var request = new BattleSimulationRequest { InvasionRelicIds = new[] { 1, 2, 1 } };
        var clone = request.DeepClone();
        request.InvasionRelicIds[0] = 2;
        var stage = Prepare(781001151, clone.InvasionRelicIds);
        Check(clone.InvasionRelicIds[0] == 1 && stage.GetTargetValueForGiveValueAdditiveAction(105) == 4 &&
            stage.GetTargetValueForGiveValueAdditiveAction(100) == 0, "equipped set and action 127 mark offset");
        try
        {
            stage.GetTargetValueForGiveValueAdditiveAction(1);
            throw new Exception("Invasion cannot use the Labyrinth owned-unit counter");
        }
        catch (InvalidOperationException) { }
        var passive = stage.ContentEnhanceParameter.RelicPassiveParameter;
        Check(passive.Count == 2 && passive[(eParamType)109] == 2L * int.MaxValue - 10 && passive[eParamType.HP] == 0
            && stage.ContentEnhanceParameter.BuffParameterDictionary == null, "effect union, Int64 product and zero cap");
        var groups = stage.Invasion.ListUpRelicSkills();
        Check(groups.Count == 3 && groups[1].Single().SkillId == 502 &&
            groups[2].Select(s => s.SkillId).SequenceEqual(new[] { 503, 501 }), "empty timings and inclusive mark threshold");
        CheckRelicStart(groups[1].Single(), master);
        var skill = groups[0].Single();
        Check(skill.SkillLevel == 5000 && skill.ExecTimes.Count == 7 &&
            BitConverter.SingleToInt32Bits(skill.ExecTimes.Last()) == 0x3f333334, "cumulative Single, not 0.7d");
    }

    public static void Run()
    {
        var saved = MainManager.Instance;
        try
        {
            var main = MainManager.Instance = new MainManager();
            var events = main.databaseCache.EventBattles;
            var trialGroup = new GuildPlayerGroupData();
            trialGroup.SetClanTrial(401010101, true);
            Check(trialGroup.trialClanBattleInfinityHpModeKey == 401010101 &&
                trialGroup.trialBattleInfinityHpActiveQuestIds.Single() == 401010101, "infinite HP clan trial");
            trialGroup.SetClanTrial(401010102, false);
            Check(trialGroup.trialClanBattleInfinityHpModeKey == 401010102 &&
                trialGroup.trialBattleInfinityHpActiveQuestIds.Length == 0, "normal HP clan trial clears prior choice");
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
                InvasionScheduleId = 1001,
                InvasionDifficulty = new invasion_difficulty_enemy { difficulty = 1, enemy_id_1 = 91, exec_timing_1 = 1 }
            };
            var invasion = Prepare(781001151);
            CheckInvasionRelics(events.InvasionRelics);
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
