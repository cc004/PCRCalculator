using System.Reflection;
using Elements;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.Guild;
using State = Elements.UnitCtrl.eAbnormalState;
using Category = Elements.UnitCtrl.eAbnormalStateCategory;

static class DodgeAndUpperLimitCheck
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const long InitialHp = 100_000_000;

    public static void Run()
    {
        var oldGame = MyGameCtrl.Instance;
        var oldGuild = GuildManager.Instance;
        var oldMain = MainManager.Instance;
        var oldBattle = BattleManager.Instance;
        var log = typeof(UnitCtrl).GetField("staticBattleLog", BindingFlags.Static | BindingFlags.NonPublic)!;
        var oldLog = log.GetValue(null);
        var oldRandom = UnityEngine.Random.state;
        int oldCounter = BattleManager.randomCounter;
        try
        {
            log.SetValue(null, BattleLogIntreface.Instance);
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
            MainManager.Instance = new MainManager();
            GuildManager.Instance = new GuildManager();
            typeof(MainManager).GetField("playerSetting", Private)!.SetValue(
                MainManager.Instance, new PlayerSetting { tpCalculationChanged = true });
            UnityEngine.Random.InitState(8128);
            CheckEveryAttackCritical();
            CheckAttackDodge();
            CheckPreRollPrecision();
            CheckUpperLimit();
            CheckDodgeEnergyDefense();
            CheckPartyEnhance();
            CheckRatioAndReference();
            CheckTriggeredCounter();
            CheckFollowUpDamage();
            CheckConditionalFollowUp();
            CheckConditionalFollowUp(inhibitHeal: true);
            CheckConditionalFollowUp(inhibitHeal: true, decreaseHeal: true);
            CheckLimitDamageReread();
            CheckBarrierConditions();
            CheckBarrierReplay();
            CheckHpValueReplay();
            CheckVariableEnergy();
            CheckHpFloor();
            CheckLifeStealSplit();
            CheckDamageReplay();
            CheckFieldPercent();
            CheckConvertedTicks();
            CheckFieldReplay(false);
            CheckFieldReplay(true);
        }
        finally
        {
            BattleManager.randomCounter = oldCounter;
            UnityEngine.Random.state = oldRandom;
            log.SetValue(null, oldLog);
            BattleManager.Instance = oldBattle;
            MainManager.Instance = oldMain;
            GuildManager.Instance = oldGuild;
            MyGameCtrl.Instance = oldGame;
        }
    }

    private static void CheckPreRollPrecision()
    {
        var battle = NewBattle(1d);
        var source = NewUnit(battle);
        source.TalentIds = new() { 1 };
        CriticalData Roll(long damage, double rate, bool guaranteed, long defense = 0, long penetration = 0)
        {
            var part = new DodgePart(NewUnit(battle), defense) { talentWeaknessPercent = new() { [1] = 100 } };
            var cast = NewCast(new ProbeAttack(), battle, eActionType.ATTACK, 1d);
            var skill = new Skill { ActionParameters = new() { cast }, AweValue = 1d };
            cast.Input = new DamageData
            {
                Source = source, Target = part, ActionType = eActionType.ATTACK, DamageType = DamageData.eDamageType.ATK,
                Damage = damage, TotalDamageForLogBarrier = damage, CriticalDamageRate = rate,
                CriticalRateForLogBarrier = .5f, IgnoreDef = defense == 0, DefPenetrate = penetration
            };
            cast.ExecAction(source, part, 0, null, skill, 0, null,
                new ValueDictionary { [eValueNumber.VALUE_5] = guaranteed ? -1 : 0 }, null);
            return cast.CriticalDataDictionary[part][0];
        }

        var critical = Roll(5000, .0001, true);
        Check((long)critical.ExpectedDamage == 1 && (long)critical.ExpectedDamageForEnergyCalc == 1 &&
              (long)critical.ExpectedDamageNotCritical == 5000, "double damage before applying the critical multiplier");
        var wide = Roll(1L << 53, .5, true, (1L << 53) + 1, 1);
        Check((long)wide.ExpectedDamage == 101 && (long)wide.ExpectedDamageForEnergyCalc == 101 &&
              (long)wide.ExpectedDamageNotCritical == 101, "convert both operands before defense penetration");
        var roll = Roll(5000, .0001, false);
        Check((long)roll.ExpectedDamage == (roll.IsCritical ? 1 : 5000), "natural critical uses the same rounding");
        if (typeof(DoubleWithEx).IsValueType) return;
        var fractional = Roll(5000, .000175, false);
        var samples = new HashSet<long>();
        for (int seed = 1; seed <= 32; seed++)
        {
            DoubleWithEx.SetState(seed);
            long expected = roll.critVar.Emulate(seed) != 0d ? 1 : 5000;
            samples.Add(expected);
            long truncated = fractional.critVar.Emulate(seed) != 0d ? 1 : 5000;
            Check(fractional.ExpectedDamage.Emulate(seed) == truncated &&
                  fractional.ExpectedDamageForEnergyCalc.Emulate(seed) == truncated,
                "replay rounds the critical branch before selecting the outcome");
            Check(roll.ExpectedDamage.Emulate(seed) == expected && roll.ExpectedDamageForEnergyCalc.Emulate(seed) == expected,
                "the same sampled critical drives damage and TP");
        }
        Check(samples.Count == 2, "exercise both pre-roll outcomes");
    }

    private static void CheckFollowUpDamage()
    {
        var battle = NewBattle(0);
        var source = NewUnit(battle);
        var target = NewUnit(battle);
        var part = new DodgePart(target, 0) { DodgeRate = 0f };
        var cast = NewCast(new ProbeAttack(), battle, eActionType.ATTACK, 1d, 1d);
        var skill = new Skill { ActionParameters = new() { cast }, AweValue = 1 };
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { target });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        source.PhysicalFollowUpDamageDataList.Add(new() { FollowUpDamageRate = .5, FollowUpDamageLimit = 20.75 });
        source.PhysicalFollowUpDamageDataList.Add(new() { FollowUpDamageRate = .1 });
        source.MagicFollowUpDamageDataList.Add(new() { FollowUpDamageRate = 1 });
        for (int i = 0; i < 2; i++)
        {
            cast.Input = new DamageData { Source = source, Target = part, ActionType = eActionType.ATTACK,
                DamageType = DamageData.eDamageType.ATK, Damage = 102, TotalDamageForLogBarrier = 204, IgnoreDef = true };
            cast.ExecAction(source, part, i, null, skill, 0, null, new ValueDictionary { [eValueNumber.VALUE_5] = 0d }, null);
            Check((long)cast.TotalDamageDictionaryForFollowUpDamage[part] == 102L * (i + 1), "only normal hits accumulate");
            Check(part.UbFollowUpDamage.Count == i, "one follow-up after the last hit");
        }
        Check(part.UbFollowUpDamage[0] == 41 && InitialHp - target.Hp == 245, "cap each effect then truncate their sum");
        Check((long)part.TotalDamage == 204 && (long)skill.TotalDamage == 245,
            "UB target total excludes follow-up while skill total includes it");
        part.ResetTotalDamage();
        Check(part.UbFollowUpDamage.Count == 0, "blackout reset releases queued follow-ups");
    }

    private static void CheckConditionalFollowUp(bool inhibitHeal = false, bool decreaseHeal = false)
    {
        const long startHp = InitialHp - 500;
        var outcomes = new HashSet<long>();
        for (int run = 1; run <= 32 && outcomes.Count < 3; ++run)
        {
            UnityEngine.Random.InitState(run);
            BattleManager.randomCounter = 0;
            var battle = NewBattle(0);
            var source = NewUnit(battle);
            var target = NewUnit(battle);
            var part = new DodgePart(target, 0) { DodgeRate = 0f };
            var cast = NewCast(new ProbeAttack(), battle, eActionType.ATTACK, 1d, 1d);
            var skill = new Skill { ActionParameters = new() { cast }, AweValue = 1d };
            typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { target, source });
            typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
            States(target)[(int)State.REDUCTION_ATK_DAMAGE] = true;
            target.SetCategoryDataSafe(Category.REDUCTION_ATK_DAMAGE, new() { MainValue = 250, Source = source });
            source.DummyPartsData = new DodgePart(source, 0);
            target.DummyPartsData = part;
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(source, (LongWithEx)startHp);
            var conversion = new Skill { ActionParameters = new(), AweValue = 1d, TotalDamage = 0L };
            if (inhibitHeal)
            {
                States(source)[(int)State.INHIBIT_HEAL] = true;
                source.SetCategoryDataSafe(Category.INHIBIT_HEAL, new() { MainValue = 1d, Source = target, Skill = conversion });
            }
            if (decreaseHeal)
            {
                States(source)[(int)State.DECREASE_HEAL] = true;
                source.SetCategoryDataSafe(Category.DECREASE_HEAL, new() { MainValue = 1d, Source = target });
            }
            int actualHits = 0, convertedHits = 0, tpChanges = 0;
            source.OnDamage += (_, _, _) => convertedHits++;
            source.SemanOnTPChanged += (_, _) => tpChanges++;
            LongWithEx guildTotal = 0L;
            target.OnDamage += (_, _, _) => actualHits++;
            target.OnDamage2 += (_, _, _, _, amount) => guildTotal += amount;
            source.PhysicalFollowUpDamageDataList.Add(new() { FollowUpDamageRate = .5, FollowUpDamageLimit = 20.75 });
            source.PhysicalFollowUpDamageDataList.Add(new() { FollowUpDamageRate = .1 });
            cast.Input = new DamageData
            {
                Source = source, Target = part, ActionType = eActionType.ATTACK, DamageType = DamageData.eDamageType.ATK,
                LifeSteal = 100, Damage = 100, TotalDamageForLogBarrier = 200, CriticalDamageRate = 1d,
                CriticalRateForLogBarrier = .5f, CriticalRate = .5f, IgnoreDef = true
            };
            for (int i = 0; i < 2; ++i)
                cast.ExecAction(source, part, i, null, skill, 0, null, new ValueDictionary { [eValueNumber.VALUE_5] = 0d }, null);
            long total = cast.TotalDamageDictionaryForFollowUpDamage[part];
            long expected = total + BattleUtil.DoubleToLong(Math.Min(total * .5d, 20.75d) + total * .1d);
            Check((long)skill.TotalDamage == expected && InitialHp - (long)target.Hp == expected, "scalar follow-up result");
            Check((double)target.Energy == total / 10d, "no follow-up damage TP on the observed run");
            Check(actualHits == (total > 0 ? 3 : 2), "no simulated-only hit notifications");
            // The first hit cannot exhaust 250 reduction. Only a nonzero second hit and its follow-up steal HP.
            int conversions = inhibitHeal && total > 0 ? 2 : 0;
            Check(convertedHits == conversions && tpChanges == conversions, "only actual life steal can dispatch converted damage and TP");
            Check(BattleManager.randomCounter == 6 + (total > 0 ? 1 : 0) + conversions, "no rolls for absent damage");
            CheckSource(total, expected - total, source.Hp, source.Energy, conversion.TotalDamage);
            outcomes.Add(total);
            Check(part.UbFollowUpDamage.Count == (total > 0 ? 1 : 0), "only queue an actual follow-up");
            if (typeof(DoubleWithEx).IsValueType) continue;
            var rolls = cast.CriticalDataDictionary[part];
            for (int seed = 101; seed <= 164; ++seed)
            {
                DoubleWithEx.SetState(seed);
                int crits = rolls.Count(hit => hit.critVar.Emulate(seed) != 0d);
                long attack = Math.Max(0, 200 + 100 * crits - 250);
                long extra = BattleUtil.DoubleToLong(Math.Min(attack * .5d, 20.75d) + attack * .1d);
                Check(((LongWithEx)cast.TotalDamageDictionaryForFollowUpDamage[part]).Emulate(seed) == attack, "per-hit reduction");
                Check(InitialHp - target.Hp.Emulate(seed) == attack + extra && skill.TotalDamage.Emulate(seed) == attack + extra,
                    $"follow-up after reduction, actual attack {total}, replay {attack}, extra {extra}, damage {InitialHp - target.Hp.Emulate(seed)}");
                CheckSource(attack, extra, source.Hp.Emulate(seed), source.Energy.Emulate(seed), conversion.TotalDamage.Emulate(seed));
                Check(guildTotal.Emulate(seed) == attack + extra, "guild damage retains the conditional follow-up");
                Check(target.Energy.Emulate(seed) == attack / 10d, "follow-up does not grant damage TP");
            }
        }
        Check(outcomes.SetEquals(new long[] { 0, 50, 150 }), "exercise every representative hit total");

        void CheckSource(long attack, long extra, long hp, double energy, long damage)
        {
            long recovery = attack / 2 + extra / 2;
            // The client tests for zero before applying decrease-heal. A real conversion still hits for at least one.
            long converted = inhibitHeal ? recovery : 0;
            if (decreaseHeal && attack > 0) converted = 2;
            Check(hp == startHp + (inhibitHeal ? -converted : recovery), "life steal and conversion HP per roll");
            Check(damage == converted, "converted damage per roll");
            Check(energy == (inhibitHeal && !decreaseHeal ? recovery / 10d : 0d), "converted TP per roll");
        }
    }

    private static void CheckTriggeredCounter()
    {
        var battle = NewBattle(0);
        var source = NewUnit(battle);
        var target = NewUnit(battle);
        var part = new DodgePart(target, 0) { DodgeRate = 0f };
        var cast = NewCast(new ProbeAttack(), battle, eActionType.ATTACK, 1d);
        cast.ActionId = 105601104;
        var counter = new EnchantStrikeBackAction { ActionId = 105601103, ActionDetail3 = cast.ActionId };
        var skill = new Skill { SkillId = 1056011, ActionParameters = new() { counter, cast }, AweValue = 1 };
        counter.ExecActionOnStart(skill, source, null);
        Check(cast.IgnoreTriggerCausedByTrigger, "counter marks its follow-up action");
        var guard = new StrikeBackData { StrikeBackType = StrikeBackData.eStrikeBackType.BOTH_GUARD };
        target.StrikeBackDictionary[default] = new StrikeBackDataSet { DataList = new() { guard } };
        var data = new DamageData { Source = source, Target = part, ActionType = eActionType.ATTACK,
            DamageType = DamageData.eDamageType.ATK, Damage = 200, TotalDamageForLogBarrier = 200, IgnoreDef = true };
        var find = typeof(UnitCtrl).GetMethod("searchStrikeBack", Private)!;
        Check(find.Invoke(target, new object[] { data }) != null, "ordinary attack can be countered");
        data.ActionType = eActionType.DESTROY;
        Check(find.Invoke(target, new object[] { data }) == null, "destroy cannot be countered");
        data.ActionType = eActionType.ATTACK;
        cast.Input = data;
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { target });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        cast.ExecAction(source, part, 0, null, skill, 0, null,
            new ValueDictionary { [eValueNumber.VALUE_5] = 0d }, null);
        Check(data.IgnoreStrikeBackAndAllUnitDamageCutTrigger && find.Invoke(target, new object[] { data }) == null &&
            !guard.Execed && InitialHp - target.Hp == 200, "a counter hit must not start another counter");
    }

    private static void CheckRatioAndReference()
    {
        var battle = NewBattle(0);
        var source = NewUnit(battle);
        source.BossPartsListForBattle = new();
        source.IsOther = false;
        var target = NewUnit(battle);
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { target });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Level))!.SetValue(target, 100);
        var part = new DodgePart(target, 0);
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.MaxHp))!.SetValue(target, 40_407_330L);
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.StartMaxHP))!.SetValue(target, 40_407_330L);
        var ratio = new RatioDamageAction { ActionType = eActionType.RATIO_DAMAGE,
            ActionExecTimeList = new() { new ActionExecTime { Weight = 1 } }, ActionWeightSum = 1,
            HitOnceProbDic = new(), UsedChargeEnergyByReceiveDamage = new() };
        ratio.Initialize();
        var skill = new Skill { ActionParameters = new() { ratio }, AweValue = 1 };
        ratio.ExecActionOnStart(skill, source, null);
        var values = new ValueDictionary { [eValueNumber.VALUE_1] = 10d, [eValueNumber.VALUE_3] = 0d };
        foreach (int reference in new[] { 1, 3 })
        {
            ratio.ActionDetail1 = reference;
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(target, (LongWithEx)40_407_330L);
            ratio.ExecAction(source, part, 0, null, skill, 0f, null, values, null);
            Check(40_407_330L - target.Hp == 4_040_733, "ratio damage keeps the exact HP reference");
        }

        var attack = NewCast(new AttackAction(), battle, eActionType.ATTACK, 1d);
        source.Atk = 0;
        attack.ActionId = 12;
        skill.ActionParameters = new() { attack };
        var change = new ChangeCriticalReferenceAction { ActionDetail1 = 12,
            ActionDetail2 = (int)AttackActionBase.eCriticalReference.SUM,
            Value = new() { [eValueNumber.VALUE_1] = 23.999999999999996d } };
        change.ExecActionOnStart(skill, source, null);
        Check(attack.AdditionalCritical == 24, "critical reference rounds the bonus before applying it");
        values[eValueNumber.VALUE_2] = 0;
        values[eValueNumber.VALUE_4] = 0;
        values[eValueNumber.VALUE_5] = 0;
        values[eValueNumber.VALUE_6] = 1;
        values[eValueNumber.VALUE_7] = 3_000_000_000d;
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Level))!.SetValue(source, 100);
        var create = typeof(AttackAction).GetMethod("createDamageData", Private)!;
        var damage = (DamageData)create.Invoke(attack, new object[] { source, part, 0, values,
            AttackActionBase.eAttackType.PHYSICAL, false, skill, eActionType.ATTACK, true })!;
        Check(damage.CriticalRate == BattleUtil.GetCriticalRate(24, 100, part.GetLevel()) && damage.DefPenetrate == 3_000_000_000L,
            "changed critical reference and 64-bit penetration");

        // A guaranteed segment must not make the other pre-rolled segments critical.
        DamageData Physical(bool guaranteed) => (DamageData)create.Invoke(attack, new object[] {
            source, part, 0, values, AttackActionBase.eAttackType.PHYSICAL, guaranteed, skill, eActionType.ATTACK, true })!;
        attack.TargetAssignment = eTargetAssignment.OTHER_SIDE;
        part.LevelReads = 0;
        Physical(false);
        Check(part.LevelReads == 2, "natural segment and shared critical rate query the level independently");
        part.LevelReads = 0;
        var single = Physical(true);
        Check(part.LevelReads == 1, "guaranteed segment still queries the shared rate");
        Check(single.CriticalRate == 1f && single.CriticalRateForLogBarrier == damage.CriticalRate &&
            single.CriticalRateForLogBarrier < 1f, "guaranteed segment preserves the shared roll rate");
        source.everyAttackCriticalData = new()
        {
            [EveryAttackCriticalAction.eEveryAtkCriticalType.PHYSICAL] = new EveryAttackCriticalData { Enable = true }
        };
        part.LevelReads = 0;
        var every = Physical(false);
        Check(part.LevelReads == 0, "all segments guaranteed skip both critical rate queries");
        Check(every.CriticalRate == 1f && every.CriticalRateForLogBarrier == 1f,
            "every-attack critical applies before rolling the segments");
        attack.TargetAssignment = eTargetAssignment.OWNER_SITE;
        var friendly = Physical(false);
        Check(friendly.CriticalRate == damage.CriticalRate && friendly.CriticalRateForLogBarrier == damage.CriticalRate,
            "every-attack critical does not apply to owner-side actions");
    }

    private static void CheckEveryAttackCritical()
    {
        var battle = NewBattle(1d);
        var owner = NewUnit(battle);
        owner.PlayingNoCutinMotion = true;
        var part = new BasePartsData { Owner = owner };
        var events = new List<bool>();
        owner.OnChangeState = (_, icon, enabled) => { if ((int)icon == 257) events.Add(enabled); };
        var type = SkillDefine.SkillActionTypeDictionary[(eActionType)104];
        Check(type == typeof(EveryAttackCriticalAction), "138900103 registers action 104");
        var action = (ActionParameter)Activator.CreateInstance(type)!;
        action.MasterData = new MasterSkillAction.SkillAction(new PCRCaculator.SkillAction
        {
            details = new[] { 3, 257, 0 }, values = new[] { 1d, .1d, 0d, 0d, 0d, 0d, 0d }
        });
        action.Value = new();
        action.ActionDetail1 = 3;
        action.ActionDetail2 = 257;
        action.SetLevel(17);
        Check((double)action.Value[eValueNumber.VALUE_1] == 1d + .1d * 17, "timer growth stays Double");
        void Apply() => action.ExecAction(owner, part, 0, owner.unitActionController, new Skill(), 0f, new(), action.Value);
        Apply();
        var key = EveryAttackCriticalAction.eEveryAtkCriticalType.BOTH;
        var first = owner.everyAttackCriticalData[key];
        Check(first.Timer == (float)(1d + .1d * 17) && owner.JudgeEveryAttackCritical(true, false) &&
            owner.JudgeEveryAttackCritical(false, false) && !owner.JudgeEveryAttackCritical(true, true),
            "both damage types, enemy targets only");
        Apply();
        battle.CoroutineManager._Update();
        Check(!first.Enable && events.SequenceEqual(new[] { true }) &&
            owner.everyAttackCriticalData[key].Timer == (float)(1d + .1d * 17) - BattleManager.DeltaTime_60fps,
            "superseded timer exits without removing the refreshed icon");
        owner.IdleOnly = true;
        battle.CoroutineManager._Update();
        Check(!owner.JudgeEveryAttackCritical(false, false) && events.SequenceEqual(new[] { true, false }),
            "idle-only ends the active timer");
        owner.IdleOnly = false;
        action.Value[eValueNumber.VALUE_1] = 18d;
        Apply();
        owner.IsDead = true;
        battle.CoroutineManager._Update();
        Check(!owner.JudgeEveryAttackCritical(true, false) && events.SequenceEqual(new[] { true, false, true, false }),
            "death ends the timer and removes the icon once");
    }

    private static void CheckAttackDodge()
    {
        var battle = NewBattle(1d);
        var source = NewUnit(battle);
        source.TalentIds = new() { 1 };
        var part = new DodgePart(NewUnit(battle), 170) { talentWeaknessPercent = new() { [1] = 137 } };
        var unit = part.Owner;
        var cast = NewCast(new ProbeAttack(), battle, eActionType.ATTACK, 1d, 2d);
        var values = new ValueDictionary { [eValueNumber.VALUE_5] = -1 };
        var skill = new Skill { ActionParameters = new() { cast }, AweValue = 1d };
        cast.Input = new DamageData
        {
            Source = source, Target = part, ActionType = eActionType.ATTACK,
            DamageType = DamageData.eDamageType.ATK, Damage = 700, TotalDamageForLogBarrier = 1007,
            CriticalDamageRate = 1.5d
        };

        // 335 and 671 split damage first truncate after DEF to 124 and 248,
        // then truncate after talent weakness to 169 and 339.
        cast.ExecAction(source, part, 0, null, skill, 0, null, values, null);
        Check((long)cast.CriticalDataDictionary[part][0].ExpectedDamageNotCritical == 169
            && (long)cast.CriticalDataDictionary[part][1].ExpectedDamageNotCritical == 339,
            "ordinary dodge keeps a noncritical damage snapshot through separate DEF and talent conversions");
        Check(unit.Energy == 16.9d && unit.Hp == InitialHp, "ordinary dodge TP without a shield");

        // Activate three consecutive shields after the first segment misses.
        // The critical total is 1,529. Each shield uses the previous shield's result.
        SetLogShield(unit, State.LOG_ATK_BARRIR, Category.LOG_ATK_BARRIR, 200, 500);
        SetLogShield(unit, State.LOG_ALL_BARRIR, Category.LOG_ALL_BARRIR, 200, 400);
        battle.allLogBarrierEffectValue = 300;
        battle.allLogBarrierStartValue = 300;
        cast.ExecAction(source, part, 1, null, skill, 0, null, values, null);
        Check(unit.Energy == 28.588d && unit.Hp == InitialHp, "ordinary dodge applies consecutive shields to the cached total");

        var order = typeof(BattleManager).GetProperty(nameof(BattleManager.NewAllLogBarrierEnabled))!;
        order.SetValue(battle, false);
        var legacy = NewUnit(battle);
        SetLogShield(legacy, State.LOG_ATK_BARRIR, Category.LOG_ATK_BARRIR, 200, 500);
        SetLogShield(legacy, State.LOG_ALL_BARRIR, Category.LOG_ALL_BARRIR, 200, 400);
        legacy.RecoverDodgeTP(DamageData.eDamageType.ATK, 700, eActionType.ATTACK, false, 339, 1529,
            false, source, false, new DodgePart(legacy, 170), 0, null, skill, 1d, false, cast);
        Check(legacy.Energy == 12.737d, "legacy global-first shields leave 574.524 of the original 1529");
        order.SetValue(battle, true);

        var convert = new ConvertDamageOverTimeData
        {
            Enable = true, DamageCutValue = .25d, NumberOfDamage = 1, Target = unit
        };
        unit.ConvertDamageOverTimeData = convert;
        unit.DamageCutForSpecialNullificationData = new DamageCutForSpecialNullificationData(
            DamageCutForSpecialNullificationData.eDamageCutType.ALL, .2d, 60, unit, eStateIconType.NONE,
            DamageCutForSpecialNullificationData.eReleaseType.TIMER, null, skill);
        battle.allLogBarrierStartValue = long.MaxValue;
        States(unit)[(int)State.LOG_ATK_BARRIR] = false;
        States(unit)[(int)State.LOG_ALL_BARRIR] = false;

        const eStateIconType sealIcon = eStateIconType.NONE;
        battle.ExecAllUnitSealDamageCut(new AllUnitSealDamageCutData
        {
            Source = unit, IconType = sealIcon, DamageCutRate = .5d, StartCount = 2, Duration = 60
        }, true);
        var seal = unit.SealDictionary[sealIcon];
        cast.TargetAssignment = eTargetAssignment.OTHER_SIDE;
        cast.ExecAction(source, part, 0, null, skill, 0, null, values, null);
        Check(unit.Energy == 33.658d && seal.GetCurrentCount() == 1 && convert.DamageList.Count == 0,
            "dodge applies seal, special nullification and damage conversion to TP without creating damage over time");
        cast.IgnoreTriggerCausedByTrigger = true;
        cast.ExecAction(source, part, 0, null, skill, 0, null, values, null);
        Check(unit.Energy == 43.798d && seal.GetCurrentCount() == 1, "trigger-caused ordinary dodge skips the seal");

        cast.ActionDetail1 = (int)AttackActionBase.eAttackType.MAGIC;
        skill.CountBlind = true;
        skill.CountBlindType = AttackActionBase.eAttackType.MAGIC;
        cast.Input.DamageType = DamageData.eDamageType.MGC;
        States(unit)[(int)State.MAGIC_DODGE] = true;
        cast.ExecAction(source, part, 0, null, skill, 0, null, values, null);
        Check(unit.Energy == 43.798d, "magic dodge state cancels TP for magic damage");

        typeof(BattleManager).GetProperty(nameof(BattleManager.DodgeTPRecoverRatio))!.SetValue(battle, 1e-20);
        cast.CriticalDataDictionary.Clear();
        cast.TotalDamageDictionary.Clear();
        int counter = BattleManager.randomCounter;
        cast.ExecAction(source, part, 0, null, skill, 0, null, values, null);
        Check(cast.CriticalDataDictionary.Count == 0 && BattleManager.randomCounter == counter + 1,
            "effectively zero dodge TP stops before the ordinary critical pre-roll");
    }

    private static void CheckPartyEnhance()
    {
        var battle = NewBattle(1d);
        var main = MainManager.Instance;
        main.ConnectRankBoostDic[401] = new() { system_id = 401, coefficient = 50 };
        main.ConnectRankChartDic[2] = new() { rank = 2, bonus_level = 2 };
        main.ConnectRankBonusList.Add(new() { bonus_level = 1, bonus_type = 1, value_1 = 3 });
        main.ConnectRankBonusList.Add(new() { bonus_level = 2, bonus_type = 2, value_1 = 3333, value_2 = 11 });
        main.ConnectRankBonusList.Add(new() { bonus_level = 2, bonus_type = 3, value_1 = 100 });
        Elements.UnitData Member(int rank) => new(100101, default, 1, 1, 1, 1, 1, default,
            new(), new(), new(), new(), 0, 0) { ConnectRank = rank };
        var member = Member(2);
        var units = new List<Elements.UnitData> { member, member, Member(0) };
        var normal = new PartyEnhanceParameter(units, ConnectRankTempData.Instance, 401, _ => false);
        Check(normal.ConnectRankBuffParameterDictionary[eParamType.TALENT_BONUS] == 6, "ineligible members retain base bonuses");
        var source = NewUnit(battle);
        source.UnitParameter = new() { UniqueData = member };
        var ally = NewUnit(battle);
        ally.UnitParameter = new() { UniqueData = member };
        battle.UnitList = new() { source, ally };
        typeof(BattleManager).GetMethod("calcAndApplyUnitPartyEnhanceParameter", Private)!.Invoke(battle, null);
        foreach (var unit in battle.UnitList)
        {
            typeof(UnitCtrl).GetMethod("applyPartyEnhance", Private)!.Invoke(unit, new object[] { true });
            Check(unit.AdditionalTalentBonusPermyriad == 8, "truncate the boosted bonus separately per member");
            var container = unit.TranscendDamageParameterContainer;
            Check((double)container.CalcTranscendDamage(7d, 0d) == 0d, "zero total");
            Check((double)container.CalcTranscendDamage(7d, 93d) == 2d * (16d * 7d / 93d), "group identical capped parameters");
            Check((double)container.CalcTranscendDamage(7d, 23d) == 2d * (4999d / 10000d * 23d * 7d / 23d),
                "rate, total, segment, division, count in that order");
        }
        source.AdditionalWholeDamageCutPermyriad = source.AdditionalWholeDamageUpPermyriad = 123;
        source.IsOther = false;
        ally.IsOther = false;
        ally.UnitParameter.UniqueData = Member(0);
        battle.UnitList.Reverse();
        foreach (string field in new[] { nameof(BattleManager.PassiveDic_1), nameof(BattleManager.PassiveDic_3) })
            typeof(BattleManager).GetProperty(field)!.SetValue(battle, new List<Dictionary<eParamType, PassiveActionValue>> { new() });
        foreach (var unit in battle.UnitList)
        {
            typeof(UnitCtrl).GetProperty("OwnerPassiveAction")!.SetValue(unit, new Dictionary<eParamType, PassiveActionValue>());
            var pattern = UnitUtility.GetDefaultActionPatternId(unit.UnitIdForActionPattern);
            typeof(UnitCtrl).GetProperty("attackPatternDictionary", Private)!.SetValue(unit,
                new Dictionary<int, List<int>> { [pattern] = new() });
            typeof(UnitActionController).GetProperty("skillDictionary")!.SetValue(unit.unitActionController, new Dictionary<int, Skill>());
        }
        typeof(BattleManager).GetMethod("PrepareNextUnitWave", Private)!.Invoke(battle, null);
        foreach (var unit in battle.UnitList)
        {
            Check(unit.AdditionalTalentBonusPermyriad == 12, "wave adds the new team bonus to the passive dictionary once");
            Check(unit.AdditionalWholeDamageCutPermyriad == 0 && unit.AdditionalWholeDamageUpPermyriad == 0, "reset whole damage before passives");
            Check((double)unit.TranscendDamageParameterContainer.CalcTranscendDamage(7d, 93d) == 16d * 7d / 93d,
                "wave replaces the transcend list and clears the previous application count");
        }
        main.UnitRoleDataDic[member.Id] = new() { unit_role_id = 4 };
        main.ConnectRankStatusDic[4] = new() { new() { rank_from = 1, rank_to = 2, param_type_1 = 2, value_1 = 3 } };
        source.UnitParameter.MasterData = new(AtkType: 2);
        var summon = NewUnit(battle);
        summon.SetPartyEnhance(null);
        summon.SetConnectRankStatus(source.UnitParameter, 401, id => id != member.Id);
        var buffs = (Dictionary<eParamType, long>)typeof(UnitCtrl).GetField("connectRankBuffParameter", Private)!.GetValue(summon)!;
        Check(buffs[eParamType.MAGIC_ATK] == 6, "summon uses unboosted owner rank and attack type");
        summon.SetConnectRankStatus(source.UnitParameter, 401, id => id == member.Id);
        Check(buffs[eParamType.MAGIC_ATK] == 9, "eligible owner applies the system coefficient");

        var wide = new TranscendDamageCalcurateParameter(new TranscendDamageParameter(10000, 5_000_000_000L));
        Check((double)wide.CalcTranscendDamage(8_000_000_000d, 8_000_000_000d) == 5_000_000_000d, "64-bit damage limit");
        typeof(TranscendDamageCalcurateParameter).GetField("transcendDamageApplyCount", Private)!.SetValue(wide, 4_294_967_297L);
        Check((double)wide.CalcTranscendDamage(1d, 1d) == 4_294_967_297d, "convert the full 64-bit application count");
    }

    private static void CheckDodgeEnergyDefense()
    {
        var battle = NewBattle(.5d);
        var source = NewUnit(battle);
        source.TalentIds = new() { 1 };
        foreach (var type in new[] { DamageData.eDamageType.ATK, DamageData.eDamageType.MGC })
        {
            var unit = NewUnit(battle);
            var part = new DodgePart(unit, 100) { EnergyDefense = 300, talentWeaknessPercent = new() { [1] = 100 } };
            var action = NewCast(new ProbeUpperLimit(), battle, eActionType.UPPER_LIMIT_ATTACK, 1d);
            var skill = new Skill { ActionParameters = new() { action }, AweValue = 1d };
            unit.RecoverDodgeTP(type, 1200, action.ActionType, false, 0, 0, false, source,
                false, part, 0, null, skill, 1d, false, action);
            Check((double)unit.Energy == 15d, $"{type} dodge TP uses energy defense");
            unit.AdditionalWholeDamageCutPermyriad = 2000;
            unit.RecoverDodgeTP(type, 1200, action.ActionType, false, 0, 0, false, source,
                false, part, 0, null, skill, 1d, false, action);
            Check((double)unit.Energy == 27d, $"{type} dodge TP also includes whole damage cut");
        }
    }

    private static void CheckUpperLimit()
    {
        void Execute(long raw, double weight, double sum, int threshold1, int threshold2,
            double divisor1, double divisor2, double cap, long expected, bool ignoreDef = false,
            bool includeTeam = false, int weakness = 100, double sealCut = 0d, bool critical = false)
        {
            foreach (bool miss in new[] { false, true })
            {
                var battle = NewBattle(.5d);
                var source = NewUnit(battle);
                source.TalentIds = new() { 1 };
                var part = new DodgePart(NewUnit(battle), 100) { DodgeRate = miss ? 1f : 0f };
                part.talentWeaknessPercent = new() { [1] = weakness };
                var unit = part.Owner;
                typeof(UnitCtrl).GetProperty("SkillStackValDmg", Private | BindingFlags.IgnoreCase)!.SetValue(unit, .0001d);
                typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { unit });
                typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
                var cast = NewCast(new ProbeUpperLimit(), battle, eActionType.UPPER_LIMIT_ATTACK, weight);
                cast.ActionWeightSum = sum;
                cast.ActionDetail2 = threshold1;
                cast.ActionDetail3 = threshold2;
                cast.TargetAssignment = eTargetAssignment.OTHER_SIDE;
                cast.IgnoreTriggerCausedByTrigger = true;
                if (sealCut != 0d)
                    battle.ExecAllUnitSealDamageCut(new AllUnitSealDamageCutData
                    {
                        Source = unit, IconType = eStateIconType.NONE, DamageCutRate = sealCut,
                        StartCount = 1, Duration = 60
                    }, true);
                cast.Input = new DamageData
                {
                    Source = source, Target = part, ActionType = eActionType.UPPER_LIMIT_ATTACK,
                    DamageType = DamageData.eDamageType.ATK, Damage = raw, IgnoreDef = ignoreDef,
                    LogBarrierExpectedDamageForEnergyCalc = 0, TotalDamageForLogBarrier = 0,
                    TargetIncludeMyTeam = includeTeam, CriticalRate = critical ? 1f : 0f,
                    CriticalDamageRate = critical ? 1.5d : 1d
                };
                var skill = new Skill { ActionParameters = new() { cast }, AweValue = 1d };
                var values = new ValueDictionary
                {
                    [eValueNumber.VALUE_5] = divisor1, [eValueNumber.VALUE_6] = divisor2,
                    [eValueNumber.VALUE_7] = cap
                };
                cast.ExecAction(source, part, 0, null, skill, 0, null, values, _ => { });
                long damage = InitialHp - unit.Hp;
                double tp = unit.Energy;
                long cappedDamage = critical && !miss ? expected * 3 : expected;
                double gain = cappedDamage * .0001d * (miss ? .5d : 1d);
                double expectedTp = BattleUtil.DoubleToLong(Math.Clamp(gain, 0d, 1000d) * 1000d) / 1000d;
                Check(damage == (miss ? 0 : cappedDamage) && tp == expectedTp,
                    $"upper-limit raw {raw}, weight {weight:R}, miss {miss}: damage {damage}, TP {tp:R}");
                if (sealCut != 0d)
                    Check(unit.SealDictionary[eStateIconType.NONE].GetCurrentCount() == 0,
                        "upper-limit attack also consumes the seal after a miss");
            }
        }

        Execute(4_000_000, 1, 1000, 1000, 2000, 2, 1, 3_000_000_000, 3_000_000, ignoreDef: true);
        Execute(4_000_000, 1, 1000, 10, 20, 2, 1, 6_000_000_000, 3_999_999, ignoreDef: true);
        Execute(300, Math.BitIncrement(3d), 10, 998, 1000, .25d, 1, 10_000, 301, ignoreDef: true);
        Execute(300, 1, 1, 100, 400, Math.BitIncrement(2d), 1, 10_000, 200, ignoreDef: true);
        Execute(300, 1, 1, 500, 600, 1, 1, Math.BitDecrement(200d), 200, ignoreDef: true);
        Execute(300, Math.BitDecrement(.5d), 1, 1000, 2000, 1, 1, 200, 100, ignoreDef: true);
        Execute(200, 1, 1, 500, 600, 1, 1, 1000, 125, weakness: 125);
        Execute(200, 1, 1, 500, 600, 1, 1, 1000, 250, ignoreDef: true, weakness: 125);
        Execute(200, 1, 1, 500, 600, 1, 1, 1000, 200, ignoreDef: true, includeTeam: true, weakness: 125);
        Execute(200, 1, 1, 500, 600, 1, 1, 1000, 150, ignoreDef: true, sealCut: .25);
        Execute(200, 1, 1, 500, 600, 1, 1, 100, 100, ignoreDef: true, critical: true);

        var levelData = new PCRCaculator.SkillAction
        {
            details = new[] { 1, 1000, 2000 },
            values = new[] { 16_777_216.1640625d, .0078125d, 1.000732421875d, .000244140625d, 1d, 1d, 1000d }
        };
        var action = new UpperLimitAttackAction
        {
            MasterData = new MasterSkillAction.SkillAction(levelData), Value = new()
        };
        var levelSkill = new Skill { ActionParameters = new() { action } };
        levelSkill.SetLevel(123);
        var prepared = action.PrepareActionValue(null);
        Check((double)prepared[eValueNumber.VALUE_1] == 16_777_217.125d &&
            (double)prepared[eValueNumber.VALUE_3] == 1.03076171875d,
            "upper-limit level values retain double precision through the real skill value reader");
    }

    private static void CheckBarrierReplay()
    {
        foreach (var (state, category, type, drain) in new[]
        {
            (State.GUARD_ATK, Category.DAMAGE_RESISTANCE_ATK, DamageData.eDamageType.ATK, false),
            (State.GUARD_MGC, Category.DAMAGE_RESISTANCE_MGK, DamageData.eDamageType.MGC, false),
            (State.GUARD_BOTH, Category.DAMAGE_RESISTANCE_BOTH, DamageData.eDamageType.ATK, false),
            (State.DRAIN_ATK, Category.DAMAGE_RESISTANCE_ATK, DamageData.eDamageType.ATK, true),
            (State.DRAIN_MGC, Category.DAMAGE_RESISTANCE_MGK, DamageData.eDamageType.MGC, true),
            (State.DRAIN_BOTH, Category.DAMAGE_RESISTANCE_BOTH, DamageData.eDamageType.MGC, true)
        })
        foreach (bool broken in new[] { false, true })
        {
            var battle = NewBattle(0);
            var source = NewUnit(battle);
            var target = NewUnit(battle);
            var part = new DodgePart(target, 0);
            target.DummyPartsData = part;
            typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl>());
            typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(target, (LongWithEx)(InitialHp - 500L));
            typeof(BattleManager).GetProperty("FieldDataDictionary", Private)!.SetValue(battle, new Dictionary<int, List<AbnormalStateDataBase>>());
            States(target)[(int)state] = true;
            target.SetCategoryDataSafe(category, new() { MainValue = 150.5d, Source = source, enable = true, Time = 5f, CurrentAbnormalState = state });
            DoubleWithEx roll = typeof(DoubleWithEx).IsValueType ? (broken ? 1d : 0d) :
                DoubleWithEx.Binomial(.5d, broken, "rnd:0:499", 0);
            var skill = new Skill { ActionParameters = new(), AweValue = 1d };
            target.SetDamage(new DamageData
            {
                Source = source, Target = part, ActionType = eActionType.RATIO_DAMAGE, DamageType = type,
                Damage = BattleUtil.DoubleToLong(100d + 100d * roll), IgnoreDef = true, IgnoreLogBarrier = true
            }, false, 0, _skill: skill, _noMotion: true);
            Check((long)skill.TotalDamage == (broken ? 49 : 0), "representative barrier damage");
            for (int seed = 301; seed <= 332; ++seed)
            {
                DoubleWithEx.SetState(seed);
                bool breaks = roll.Emulate(seed) != 0d;
                long dealt = breaks ? 49 : 0;
                long healed = drain ? (breaks ? 150 : 100) : 0;
                Check(skill.TotalDamage.Emulate(seed) == dealt, $"{state} replay damage on either side of the shield");
                Check(target.Hp.Emulate(seed) == InitialHp - 500 + healed - dealt, $"{state} replay HP");
                Check(target.Energy.Emulate(seed) == (breaks ? 20d : 10d), "damage TP is calculated before shielding");
            }
            target.SetDamage(new DamageData
            {
                Source = source, Target = part, ActionType = eActionType.RATIO_DAMAGE, DamageType = type,
                Damage = 60L, IgnoreDef = true, IgnoreLogBarrier = true
            }, false, 0, _skill: skill, _noMotion: true);
            for (int seed = 501; seed <= 532; ++seed)
            {
                DoubleWithEx.SetState(seed);
                long damage = roll.Emulate(seed) != 0d ? 49 + 60 : 9;
                Check(skill.TotalDamage.Emulate(seed) == damage && target.Hp.Emulate(seed) == InitialHp - 500 + (drain ? 150 : 0) - damage,
                    $"{state} carries the alternate capacity to the next hit");
            }
        }
    }

    private static void CheckVariableEnergy()
    {
        if (typeof(DoubleWithEx).IsValueType) return;
        foreach (bool actual in new[] { true, false })
        {
            var battle = NewBattle(0);
            var unit = NewUnit(battle);
            var part = new DodgePart(unit, 0);
            var roll = DoubleWithEx.Binomial(.5d, actual, "rnd:0:499", 0);
            var charge = new ChargeEnergyAction
            {
                Value = new() { [eValueNumber.VALUE_1] = 120d },
                DivideValue = new() { [eValueNumber.VALUE_1] = roll * 3d },
                SkipAppendIsAlreadyExeced = true, ActionDetail1 = 1
            };
            charge.ExecAction(unit, part, 0, null, new Skill(), 0, null, charge.PrepareActionValue(unit), null);
            var initial = unit.Energy;
            var second = DoubleWithEx.Binomial(.5d, actual, "rnd:1:499", 1);
            charge.DivideValue[eValueNumber.VALUE_1] = (roll + second) / 2d;
            var scaled = charge.PrepareActionValue(unit)[eValueNumber.VALUE_1];
            States(unit)[(int)State.ENERGY_DAMAGE_REDUCE] = true;
            unit.SetCategoryDataSafe(Category.ENERGY_DAMAGE_REDUCE, new() { MainValue = .75d });
            States(unit)[(int)State.ENERGY_DAMAGE_REDUCE_LIMIT] = true;
            unit.SetCategoryDataSafe(Category.ENERGY_DAMAGE_REDUCE_LIMIT, new() { MainValue = 7.5d });
            new ChargeEnergyFieldData
            {
                Source = unit, TargetList = new() { part, part }, Value = 5d - 17d * roll
            }.OnRepeat();
            var field = unit.Energy;
            States(unit)[(int)State.ALL_FEAR] = true;
            unit.ChargeEnergy(eSetEnergyType.BY_CHANGE_ENERGY, 8d * roll - 4d, _multipleValue: 1.25d);
            for (int seed = 601; seed <= 632; ++seed)
            {
                DoubleWithEx.SetState(seed);
                bool high = roll.Emulate(seed) != 0d;
                Check(initial.Emulate(seed) == (high ? 40d : 120d), "per-roll zero divisor fallback");
                Check(scaled.Emulate(seed) == (roll.Emulate(seed) == second.Emulate(seed) ? 120d : 240d), "fractional divisor between zero and one");
                Check(field.Emulate(seed) == (high ? 32.5d : 125d), "field TP reduces negative values, then caps, once per owner");
                Check(unit.Energy.Emulate(seed) == (high ? 32.5d : 120d), "fear only suppresses gains");
            }
        }
    }

    private static void CheckHpValueReplay()
    {
        if (typeof(DoubleWithEx).IsValueType) return;
        var unit = NewUnit(NewBattle(0));
        var part = new DodgePart(unit, 0);
        const long max = 9_007_199_254_740_993L;
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.MaxHp))!.SetValue(unit, max);
        var roll = DoubleWithEx.Binomial(.5d, false, "rnd:0:499", 0);
        var missing = BattleUtil.DoubleToLong(1d + 20000d * roll);
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(unit, (LongWithEx)max - missing);
        foreach (var action in new GiveValueAction[] { new GiveValueDivideAction(), new GiveValueMultipleAction() })
        foreach (var kind in new[] { GiveValueAction.eAdditiveValueType.DAMAGE, GiveValueAction.eAdditiveValueType.HP, GiveValueAction.eAdditiveValueType.DAMAGE_RATE })
        {
            var values = new ValueDictionary { [eValueNumber.VALUE_1] = (int)kind, [eValueNumber.VALUE_2] = max / 3d };
            var result = new ValueDictionary();
            typeof(GiveValueAction).GetMethod("createValue", Private)!.Invoke(action,
                new object[] { unit, null, values, result, eValueNumber.VALUE_1, part });
            for (int seed = 401; seed <= 432; ++seed)
            {
                DoubleWithEx.SetState(seed);
                long delta = missing.Emulate(seed);
                long numerator = kind == GiveValueAction.eAdditiveValueType.HP ? max - delta : delta;
                double expected = (double)numerator / (double)max * (max / 3d);
                if (kind == GiveValueAction.eAdditiveValueType.DAMAGE_RATE) expected = BattleUtil.DoubleToPerMile(expected);
                Check(result[eValueNumber.VALUE_1].Emulate(seed) == expected, $"{kind} retains Int64 subtraction before division");
            }
        }
    }

    private static void CheckBarrierConditions()
    {
        var battle = NewBattle(0);
        var unit = NewUnit(battle);
        var target = new DodgePart(unit, 0);
        var controller = unit.unitActionController;
        typeof(UnitActionController).GetField("staticBattleManager", Private | BindingFlags.Static)!.SetValue(controller, battle);
        unit.SetCategoryDataSafe(Category.DAMAGE_RESISTANCE_ATK, new() { enable = true });
        unit.SetCategoryDataSafe(Category.DAMAGE_RESISTANCE_MGK, new());
        unit.SetCategoryDataSafe(Category.DAMAGE_RESISTANCE_BOTH, new() { enable = true });
        States(unit)[(int)State.DRAIN_ATK] = true;
        States(unit)[(int)State.GUARD_BOTH] = true;
        void Branch(int detail, double threshold, bool expected)
        {
            var values = new ValueDictionary
            {
                [eValueNumber.VALUE_1] = 1d, [eValueNumber.VALUE_2] = 2d, [eValueNumber.VALUE_3] = threshold
            };
            var left = new IfForChildlenAction { ActionId = 11 };
            var right = new IfForChildlenAction { ActionId = 12 };
            var skill = new Skill { ActionParameters = new() { left, right } };
            var all = new IfForAllAction { ActionDetail1 = detail, ActionDetail2 = 11, ActionDetail3 = 12, Value = values };
            all.ExecAction(unit, target, 0, controller, skill, 0f, new(), values);
            Check(right.CancelByIfForAll == expected && left.CancelByIfForAll != expected, $"all barrier branch {detail}");
            var child = new IfForChildlenAction { ActionDetail1 = detail, ActionDetail2 = 11, ActionDetail3 = 12, Value = values };
            var enabled = new Dictionary<int, bool>();
            child.ExecAction(unit, target, 0, controller, skill, 0f, enabled, values, _ => { });
            Check(enabled[11] == expected && enabled[12] != expected, $"child barrier branch {detail}");
        }
        Branch(750, 2, true);
        Branch(750, Math.BitIncrement(2d), false);
        foreach (int detail in new[] { 761, 762, 763, 764, 765, 766 })
            Branch(detail, 0d, detail == 761 || detail == 763 || detail == 765);
    }

    private static void CheckLimitDamageReread()
    {
        var battle = NewBattle(1d);
        var target = NewUnit(battle);
        target.DummyPartsData = new DodgePart(target, 0);
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { target });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        var hit = new DamageData
        {
            Source = target, Target = target.DummyPartsData, ActionType = eActionType.RATIO_DAMAGE,
            Damage = 100, IgnoreDef = true, IgnoreLogBarrier = true
        };
        int first = 0, replacement = 0;
        hit.LimitDamageFunc = hp =>
        {
            ++first;
            hit.LimitDamageFunc = tp => { ++replacement; return 30d; };
            return 80d;
        };
        target.SetDamage(hit, false, 0, _skill: new Skill());
        Check(first == 1 && replacement == 1, "the HP callback can replace the damage TP callback");
        Check(InitialHp - target.Hp == 80 && (double)target.Energy == 3d, "HP and TP use separate limits");
    }

    private static void CheckHpFloor()
    {
        var battle = NewBattle(1d);
        var source = NewUnit(battle);
        var target = NewUnit(battle);
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { source, target });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        source.DummyPartsData = new BasePartsData { Owner = source };
        target.DummyPartsData = new DodgePart(target, 0);
        const long floor = 1L << 53;
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.MaxHp))!.SetValue(target, floor + 2L);
        States(target)[(int)State.HP_LOWER_LIMIT] = true;
        target.SetCategoryDataSafe(Category.HP_LOWER_LIMIT, new AbnormalStateCategoryData { MainValue = floor });
        foreach (long start in new[] { floor - 1L, floor, floor + 1L, floor + 2L })
        {
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(target, (LongWithEx)start);
            var hit = new DamageData
            {
                Source = source, Target = target.DummyPartsData, ActionType = eActionType.RATIO_DAMAGE,
                Damage = 1, IgnoreDef = true, IgnoreLogBarrier = true
            };
            long damage = target.SetDamage(hit, false, 0, _energyAdd: false);
            long expected = start > floor ? 1L : 0L;
            Check((long)target.Hp == start - expected && damage == expected, "native HP lower limit at the Double boundary");
        }
    }

    private static void CheckLifeStealSplit()
    {
        var battle = NewBattle(1d);
        var source = NewUnit(battle);
        var target = NewUnit(battle);
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { source, target });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(source, (LongWithEx)(InitialHp - 100));
        source.DummyPartsData = new BasePartsData { Owner = source };
        target.DummyPartsData = new DodgePart(target, 0);
        var skill = new Skill { LifeSteal = 1 };
        var hit = new DamageData
        {
            Source = source, Target = target.DummyPartsData, ActionType = eActionType.RATIO_DAMAGE,
            Damage = 100, LifeSteal = 1, IgnoreDef = true, IgnoreLogBarrier = true
        };
        target.SetDamage(hit, false, 0, _skill: skill, _energyAdd: false);
        // 100 * 2 / 102 truncates to 1. Each half rounds away from zero independently.
        Check((long)source.Hp == InitialHp - 98 && (long)skill.AccumulatedLifeSteal == 1,
            "only the base share enters attenuation after splitting the integer recovery");

        hit.ActionType = eActionType.FOLLOW_UP_DAMAGE;
        hit.Target.TotalDamage = 100_000_001L;
        target.SetDamage(hit, false, 0, _skill: skill, _energyAdd: false);
        Check((long)source.Hp == InitialHp - 96 && (long)skill.AccumulatedLifeSteal == 2,
            "follow-up uses skill life steal and keeps split attenuation");
        Check((long)hit.Target.TotalDamage == BattleDefine.MAX_TOTAL_DAMAGE, "UB cap still applies on follow-up");
    }

    private static void CheckDamageReplay()
    {
        if (typeof(DoubleWithEx).IsValueType) return;
        var battle = NewBattle(1d);
        var source = NewUnit(battle);
        var target = NewUnit(battle);
        source.TalentIds = new() { 1 };
        var part = new DodgePart(target, 0) { DodgeRate = 0f, talentWeaknessPercent = new() { [1] = 100 } };
        target.DummyPartsData = part;
        source.DummyPartsData = new BasePartsData { Owner = source };
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { source, target });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        var cast = NewCast(new ProbeAttack(), battle, eActionType.ATTACK, 1d, 1d);
        cast.IgnoreTriggerCausedByTrigger = true;
        var skill = new Skill { ActionParameters = new() { cast }, AweValue = 1d };
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(source, (LongWithEx)(InitialHp - 1000));
        target.EnergyRecoveryRate = 30;
        States(target)[(int)State.REDUCTION_ATK_DAMAGE] = true;
        target.SetCategoryDataSafe(Category.REDUCTION_ATK_DAMAGE, new() { MainValue = 150, Source = source });
        cast.Input = new DamageData
        {
            Source = source, Target = part, ActionType = eActionType.ATTACK, DamageType = DamageData.eDamageType.ATK,
            Damage = 100, TotalDamageForLogBarrier = 200, CriticalDamageRate = 1d,
            CriticalRateForLogBarrier = .5f, CriticalRate = .5f, IgnoreDef = true,
            IgnoreStrikeBackAndAllUnitDamageCutTrigger = true, LifeSteal = 73
        };
        for (int i = 0; i < 2; ++i)
            cast.ExecAction(source, part, i, null, skill, 0, null, new ValueDictionary { [eValueNumber.VALUE_5] = 0 }, null);
        var rolls = cast.CriticalDataDictionary[part];
        var energy = target.Energy;
        States(target)[(int)State.ENERGY_DAMAGE_REDUCE_LIMIT] = true;
        target.SetCategoryDataSafe(Category.ENERGY_DAMAGE_REDUCE_LIMIT, new() { MainValue = 8, Source = source });
        var change = new ChargeEnergyAction { ActionDetail1 = 3, SkipAppendIsAlreadyExeced = true };
        change.ExecAction(source, part, 0, null, skill, 0, null, new ValueDictionary { [eValueNumber.VALUE_1] = 50d }, _ => { });
        var samples = new HashSet<long>();
        for (int seed = 101; seed <= 164; ++seed)
        {
            DoubleWithEx.SetState(seed);
            // Both hits share 150 damage reduction. TP has its own copy of the same budget.
            long damage = 50 + 100 * rolls.Count(hit => hit.critVar.Emulate(seed) != 0d);
            samples.Add(damage);
            Check(target.Hp.Emulate(seed) == InitialHp - damage, "replay remaining reduction on the second hit");
            long first = rolls[0].critVar.Emulate(seed) != 0d ? 50 : 0;
            long healed = first * 73 / 173 + (damage - first) * 73 / 173;
            Check(source.Hp.Emulate(seed) == InitialHp - 1000 + healed, "truncate life steal once per hit");
            double tp = damage / 10d * 1.3d;
            Check(energy.Emulate(seed) == tp && target.Energy.Emulate(seed) == tp - Math.Min(8d, tp / 2d),
                "replay damage TP through recovery rate and a capped percentage change");
        }
        Check(samples.SetEquals(new long[] { 50, 150, 250 }), "replay both critical rolls");
    }

    private static void CheckFieldPercent()
    {
        var battle = NewBattle(1d);
        var source = NewUnit(battle);
        source.DummyPartsData = new BasePartsData { Owner = source };
        source.TalentIds = new() { 1 };
        foreach (var type in new[] { DamageData.eDamageType.ATK, DamageData.eDamageType.MGC, DamageData.eDamageType.NONE })
        {
            var target = NewUnit(battle);
            target.DummyPartsData = new DodgePart(target, 0) { DodgeRate = 0f, talentWeaknessPercent = new() { [1] = 100 } };
            typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
            typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { source, target });
            var field = new AttackFieldData
            {
                Source = source, Value = 200d, DamageType = type, TargetList = new() { target.DummyPartsData },
                Skill = new Skill { ActionParameters = new(), AweValue = 1d }
            };
            field.OnRepeat();
            Check(InitialHp - (long)target.Hp == (type == DamageData.eDamageType.NONE ? 2L : 200L),
                $"field damage uses one shared percentage conversion for {type}");
        }
    }

    private static void CheckConvertedTicks()
    {
        var battle = NewBattle(1d);
        var source = NewUnit(battle);
        var target = NewUnit(battle);
        target.DummyPartsData = new DodgePart(target, 0) { DodgeRate = 0f, talentWeaknessPercent = new() { [1] = 100 } };
        source.DummyPartsData = new BasePartsData { Owner = source };
        source.TalentIds = new() { 1 };
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { source, target });
        var dot = new ConvertDamageOverTimeData
        {
            Target = target, Source = source, NumberOfDamage = 1, OwnerAction = new ConvertDamageOverTimeAction(),
            DamageCutValue = .5d, Enable = true
        };
        target.ConvertDamageOverTimeData = dot;
        foreach (int existing in new[] { 0, 7 })
        foreach (bool actual in new[] { false, true })
        {
            typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(target, (LongWithEx)InitialHp);
            if (existing != 0) dot.AddDamage(existing);
            DoubleWithEx roll = typeof(DoubleWithEx).IsValueType ? (actual ? 1d : 0d) :
                DoubleWithEx.Binomial(.5d, actual, "rnd:0:499", 0);
            var field = new AttackFieldData
            {
                Source = source, Value = 1d + roll, DamageType = DamageData.eDamageType.ATK,
                TargetList = new() { target.DummyPartsData }, Skill = new Skill { ActionParameters = new(), AweValue = 1d }
            };
            field.OnRepeat();
            if (dot.DamageList.Count > 0)
            {
                var ticks = (System.Collections.IEnumerator)typeof(ConvertDamageOverTimeData)
                    .GetMethod("updateDamage", Private)!.Invoke(dot, null)!;
                ticks.MoveNext();
            }
            for (int seed = 201; seed <= 232; seed++)
            {
                DoubleWithEx.SetState(seed);
                long expected = existing + 1 + (long)roll.Emulate(seed);
                Check(InitialHp - target.Hp.Emulate(seed) == expected, "skip only the missing damage tick");
            }
        }
    }

    private static void CheckFieldReplay(bool withParty)
    {
        if (typeof(DoubleWithEx).IsValueType) return;
        var battle = NewBattle(1d);
        battle.allLogBarrierStartValue = 150;
        battle.allLogBarrierEffectValue = 100;
        var source = NewUnit(battle);
        source.TalentIds = new() { 1 };
        source.TranscendDamageListForSkillAction.Add(new() { TranscendRate = 1, TranscendLimit = 1000 });
        if (withParty)
        {
            source.ApplyTranscendDamageParameter(new(4999, 16));
            source.ApplyTranscendDamageParameter(new(4999, 16));
        }
        var target = NewUnit(battle);
        var part = new DodgePart(target, 0) { DodgeRate = 0f, talentWeaknessPercent = new() { [1] = 100 } };
        target.DummyPartsData = part;
        States(target)[(int)State.CUT_ATK_DAMAGE] = true;
        target.SetCategoryDataSafe(Category.CUT_ATK_DAMAGE, new() { MainValue = 50, Source = source });
        var roll = DoubleWithEx.Binomial(.5d, false, "rnd:0:499", 0);
        var field = new AttackFieldData
        {
            Source = source, Value = 100d + 100d * roll, DamageType = DamageData.eDamageType.ATK,
            TargetList = new() { part }, Skill = new Skill { ActionParameters = new(), AweValue = 1d }
        };
        field.OnRepeat();
        var samples = new HashSet<long>();
        for (int seed = 201; seed <= 232; ++seed)
        {
            DoubleWithEx.SetState(seed);
            bool above = roll.Emulate(seed) != 0d;
            long damage = InitialHp - target.Hp.Emulate(seed);
            samples.Add(damage);
            Check(damage == (above ? (withParty ? 206L : 190L) : 50L), "field transcend eligibility follows the pre-cut roll");
            Check(Math.Abs(target.Energy.Emulate(seed) - (above ? (withParty ? 20.654d : 19.054d) : 5d)) < 1e-9, "field damage TP follows the roll");
        }
        Check(samples.Count == 2, "field replay exercised both sides of the log barrier");
    }

    private static BattleManager NewBattle(double dodgeTpRatio)
    {
        var battle = new BattleManager { skipping = true, allLogBarrierStartValue = long.MaxValue };
        typeof(BattleManager).GetProperty(nameof(BattleManager.DodgeTPRecoverRatio))!.SetValue(battle, dodgeTpRatio);
        var coroutines = new CoroutineManager();
        coroutines.Init(new List<UnitCtrl>());
        typeof(BattleManager).GetProperty(nameof(BattleManager.CoroutineManager))!.SetValue(battle, coroutines);
        BattleManager.Instance = battle;
        return battle;
    }

    private static UnitCtrl NewUnit(BattleManager battle)
    {
        var unit = new UnitCtrl { IsOther = true };
        new UnityEngine.GameObject().AddComponent(unit);
        unit.Awake();
        unit.unitActionController = new UnitActionController { Owner = unit };
        typeof(UnitCtrl).GetField("staticBattleManager", Private)!.SetValue(unit, battle);
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.MaxHp))!.SetValue(unit, InitialHp);
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(unit, (LongWithEx)InitialHp);
        typeof(UnitCtrl).GetProperty("SkillStackValDmg", Private | BindingFlags.IgnoreCase)!.SetValue(unit, .1d);
        return unit;
    }

    private static T NewCast<T>(T cast, BattleManager battle, eActionType type, params double[] weights) where T : AttackActionBase
    {
        cast.Initialize();
        cast.HitOnceProbDic = new();
        cast.UsedChargeEnergyByReceiveDamage = new();
        cast.ActionDetail1 = (int)AttackActionBase.eAttackType.PHYSICAL;
        cast.ActionExecTimeList = weights.Select(weight => new ActionExecTime { Weight = weight }).ToList();
        cast.ActionWeightSum = weights.Sum();
        cast.ExecTime = new float[weights.Length];
        cast.ActionType = type;
        typeof(ActionParameter).GetField("staticBattleManager", Private)!.SetValue(cast, battle);
        return cast;
    }

    private static bool[] States(UnitCtrl unit) =>
        (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", Private)!.GetValue(unit)!;

    private static void SetLogShield(UnitCtrl unit, State state, Category category, double effect, double start)
    {
        States(unit)[(int)state] = true;
        unit.SetCategoryDataSafe(category, new AbnormalStateCategoryData { MainValue = effect, SubValue = start });
    }

    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    private sealed class DodgePart : BasePartsData
    {
        private readonly long defense;
        public float DodgeRate { get; set; } = 1f;

        public DodgePart(UnitCtrl owner, long defense)
        {
            Owner = owner;
            this.defense = defense;
        }

        public override LongWithEx GetDefZero() => defense;
        public long? EnergyDefense;
        public override LongWithEx GetMagicDefZero() => defense;
        public override LongWithEx GetDefZeroForDamagedEnergy() => EnergyDefense ?? defense;
        public override LongWithEx GetMagicDefZeroForDamagedEnergy() => EnergyDefense ?? defense;
        public override float GetDodgeRate(long accuracy) => DodgeRate;
        public int LevelReads;
        public override int GetLevel()
        {
            LevelReads++;
            return 123;
        }
        public override void SetMissAtk(UnitCtrl source, eMissLogType kind, eDamageEffectType effect, float scale) { }
    }

    private sealed class ProbeUpperLimit : UpperLimitAttackAction
    {
        public DamageData Input;
        protected override DamageData createDamageData(UnitCtrl source, BasePartsData target, int index,
            ValueDictionary values, eAttackType type, bool critical, Skill skill, eActionType actionType, bool physical)
            => Input;
    }

}
