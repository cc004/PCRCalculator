using PCRCaculator.SQL;
using PCRCaculator;
using PCRApi.CN;
using SQLite4Unity3d;
using System.Runtime.InteropServices;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

void CheckInvertedHeal()
{
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    var oldGame = MyGameCtrl.Instance;
    var oldMain = MainManager.Instance;
    var oldBattle = BattleManager.Instance;
    try
    {
        MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
        MainManager.Instance = new MainManager();
        typeof(MainManager).GetField("playerSetting", hidden)!.SetValue(MainManager.Instance, new PlayerSetting());
        var unit = new UnitCtrl();
        new UnityEngine.GameObject().AddComponent(unit);
        unit.Awake();
        var battle = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { unit });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
        typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 10000L);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);
        unit.DummyPartsData = new BasePartsData { Owner = unit };
        typeof(UnitCtrl).GetProperty("SkillStackValDmg", hidden)!.SetValue(unit, .01d);
        foreach (double multiplier in new[] { -.25d, 0d, .25d })
        {
            double before = unit.Energy;
            unit.SetDamage(new DamageData { Source = unit, Target = unit.DummyPartsData,
                ActionType = eActionType.RATIO_DAMAGE, Damage = 100, IgnoreDef = true, IgnoreLogBarrier = true },
                false, 0, _skill: new Skill(), _energyChargeMultiple: multiplier);
            Check((double)unit.Energy == before + (multiplier > 0 ? .25d : 0d), $"damage TP multiplier {multiplier}");
        }

        foreach (var (type, tracked) in new[] { (eActionType.RATIO_DAMAGE, true), (eActionType.ATTACK_FIELD, false),
            (eActionType.SLIP_DAMAGE, false), (eActionType.INHIBIT_HEAL, false), (eActionType.DAMAGE_BY_ATTACK, false) })
        {
            var shared = new Skill();
            unit.SetDamage(new DamageData { Source = unit, Target = unit.DummyPartsData, ActionType = type, Damage = 100,
                IgnoreDef = true, IgnoreLogBarrier = true }, false, 0, _skill: shared);
            Check(shared.AccumulatedTpRecovery.ContainsKey(unit) == tracked, $"{type}: damage TP counted per skill is {tracked}");
        }
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);
        unit.SetEnergy(0, Elements.eSetEnergyType.BY_SET_DAMAGE);

        var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", hidden)!.GetValue(unit)!;
        {
            var turns = new CoroutineManager();
            turns.Init(new());
            typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
            BattleManager.Instance = battle;
            battle.UnitList = new();
    battle.EnemyList = new();
    EnvironmentSlipCheck.Run(battle);
            var marker = new UnitCtrl { IsOther = true };
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(marker, battle);
            marker.AttackSealDataDictionary[1] = new(eStateIconType.NONE, 9, true, AttackSealData.eExecConditionType.DAMAGE_ONCE, 90f, 90f);
            void Mark(Skill skill) => unit.SetDamage(new DamageData { Source = marker, Target = unit.DummyPartsData,
                ActionType = eActionType.RATIO_DAMAGE, Damage = 100, IgnoreDef = true, IgnoreLogBarrier = true }, false, 0, _skill: skill);
            Mark(null);
            Check(!unit.SealDictionary.ContainsKey(eStateIconType.NONE), "damage without a skill adds no once-per-skill seal");
            var marking = new Skill { AlreadyAddAttackSelfSeal = true };
            Mark(marking);
            Mark(marking);
            Check(unit.SealDictionary[eStateIconType.NONE].GetCurrentCount() == 1 && marking.AlreadyAddAttackSealForAllEnemy,
                "one seal per skill, independent of the caster's own seal");
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);

            {
                var target = new UnitCtrl();
                typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(target, battle);
                var events = new List<(int, bool)>();
                target.OnChangeState = (_, icon, enable) => events.Add(((int)icon, enable));
                var convert = new ConvertDamageOverTimeAction { SkipAppendIsAlreadyExeced = true };
                var values = new ValueDictionary
                {
                    [eValueNumber.VALUE_1] = 30d, [eValueNumber.VALUE_2] = 180d, [eValueNumber.VALUE_3] = 9d
                };
                foreach (int icon in new[] { 0, 204 })
                {
                    convert.ActionDetail1 = icon;
                    convert.ExecAction(unit, new BasePartsData { Owner = target }, 0, null, new Skill(), 0f, null, values, null);
                }
                convert.ActionDetail1 = 1;
                target.ConvertDamageOverTimeData.Disable(false);
                Check(events.SequenceEqual(new[] { (0, true), (0, false), (204, true), (204, false) }),
                    "damage conversion disables the icon captured on each application");
            }

            long beforeCounter = unit.Hp;
            new StrikeBackData { Source = marker, Damage = -100 }.Exec(unit, marker, 0, () => { });
            Check(beforeCounter - unit.Hp == 1, "a negative counter still lands and is floored at one damage");

            var ratio = (RatioDamageAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(RatioDamageAction));
            ratio.Initialize();
            int ratioDefeats = 0;
            ratio.OnDefeatEnemy = () => ++ratioDefeats;
            ratio.ActionDetail1 = 1;
            ratio.ActionDetail2 = (int)DamageData.eDamageType.ATK;
            ratio.ActionExecTimeList = new() { new() { Weight = 1d } };
            ratio.ActionWeightSum = 1d;
            ratio.SkipAppendIsAlreadyExeced = true;
            ratio.HitOnceProbDic = new();
            typeof(RatioDamageAction).GetField("targetCurrentHps", hidden)!.SetValue(ratio, new Dictionary<BasePartsData, LongWithEx>());
            unit.unitActionController = new UnitActionController { Owner = unit };
            foreach (bool ignore in new[] { true, false })
            {
                var guard = new StrikeBackData { StrikeBackType = StrikeBackData.eStrikeBackType.BOTH_GUARD, Source = unit };
                unit.StrikeBackDictionary[default] = new() { DataList = new() { guard } };
                ratio.IgnoreTriggerCausedByTrigger = ignore;
                long before = unit.Hp;
                ratio.ExecAction(unit, unit.DummyPartsData, 0, null, new Skill { ActionParameters = new() { ratio } }, 0, null,
                    new ValueDictionary { [eValueNumber.VALUE_1] = 1, [eValueNumber.VALUE_3] = 0 }, _ => { });
                Check(guard.Execed != ignore && (before - unit.Hp == 100) == ignore,
                    "ratio damage triggered by another trigger skips counters");
                unit.StrikeBackDictionary.Clear();
            }
            Check(ratioDefeats == 0, "nonlethal ratio damage does not report a defeat");
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)1L);
            // Stop at the defeat notification. The fixture has no Spine death animation.
            var notified = new InvalidOperationException();
            ratio.OnDefeatEnemy += () => throw notified;
            try
            {
                ratio.ExecAction(unit, unit.DummyPartsData, 0, null, new Skill { ActionParameters = new() { ratio } }, 0, null,
                    new ValueDictionary { [eValueNumber.VALUE_1] = 1, [eValueNumber.VALUE_3] = 0 }, _ => { });
            }
            catch (InvalidOperationException ex) when (ReferenceEquals(ex, notified)) { }
            Check(ratioDefeats == 1 && (long)unit.Hp == 0, "lethal ratio damage reports defeat after the HP write");
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);

            unit.SetEnergy(0, Elements.eSetEnergyType.BY_SET_DAMAGE);
        }

        void Hit(double rate, bool disabled, long expected)
        {
            flags[(int)UnitCtrl.eAbnormalState.DISABLE_HEAL] = disabled;
            unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.INHIBIT_HEAL,
                new() { MainValue = rate, Source = unit });
            long before = unit.Hp;
            int calls = 0;
            unit.SetRecovery(100, 20, UnitCtrl.eInhibitHealType.MAGIC, unit, action: _ => calls++);
            Check(before - unit.Hp == expected && calls == (expected == 0 ? 0 : 1),
                $"inverted heal {rate:R}, disabled {disabled}: HP {before - unit.Hp}, callbacks {calls}");
        }

        var force = new DamageData
        {
            Source = unit, Target = unit.DummyPartsData, ActionType = eActionType.FORCE_HP_CHANGE,
            DamageType = DamageData.eDamageType.NONE, Damage = 1, IgnoreDef = true,
            CriticalRate = -1, LimitDamageFunc = _ => 1e-17
        };
        unit.SetDamage(force, true, 0, _energyAdd: false);
        Check((long)unit.Hp == 10000, "a near-zero forced HP change must not apply minimum damage");
        force.LimitDamageFunc = _ => 1e-12;
        unit.SetDamage(force, true, 0, _energyAdd: false);
        Check((long)unit.Hp == 9999, "a positive forced HP change outside the tolerance applies one damage");
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);

        // Separate the attack snapshot for HP from the one used for damage TP.
        typeof(UnitCtrl).GetProperty("SkillStackValDmg", hidden)!.SetValue(unit, .01d);
        var snapshot = new DamageData
        {
            Source = unit, Target = unit.DummyPartsData, ActionType = eActionType.ATTACK,
            Damage = 100, LogBarrierExpectedDamage = 100, LogBarrierExpectedDamageForEnergyCalc = 200,
            TotalDamageForLogBarrier = 100, IgnoreLogBarrier = true, IgnoreStrikeBackAndAllUnitDamageCutTrigger = true
        };
        var attack = new AttackAction();
        unit.SetDamage(snapshot, true, 0, _skill: new Skill { AweValue = .75d, ActionParameters = new() { attack } });
        Check((long)unit.Hp == 9925 && (double)unit.Energy == 1.5d, "awe scales both damage snapshots");

        var newGlobal = typeof(BattleManager).GetProperty("NewAllLogBarrierEnabled")!;
        battle.allLogBarrierStartValue = 0;
        battle.allLogBarrierEffectValue = 100;
        unit.TranscendDamageListForSkillAction.Add(new() { TranscendRate = 1, TranscendLimit = 1000 });
        void BarrierHit(long damage, double tp)
        {
            long before = unit.Hp;
            double energy = unit.Energy;
            unit.SetDamage(snapshot, true, 0, _skill: new Skill { AweValue = 1d, ActionParameters = new() { attack } });
            Check(before - unit.Hp == damage && Math.Abs((double)unit.Energy - energy - tp) < 1e-12,
                $"barrier HP {before - unit.Hp}, TP {(double)unit.Energy - energy:R}");
        }
        newGlobal.SetValue(battle, false);
        BarrierHit(100, 2d); // IgnoreLogBarrier also applies before the global barrier order switch.
        snapshot.IgnoreLogBarrier = false;
        BarrierHit(69, 1.386d);
        snapshot.IgnoreDef = true;
        unit.OnDamageForUIShake = () => snapshot.ActionType = eActionType.RATIO_DAMAGE;
        BarrierHit(100, 2d); // The action is checked again after the damage callback.
        unit.OnDamageForUIShake = null;
        snapshot.ActionType = eActionType.ATTACK;
        snapshot.TotalDamageForLogBarrier = 1L << 32;
        BarrierHit(1, 0d); // The Int64 snapshot brings HP down to minimum damage and TP to zero.
        snapshot.TotalDamageForLogBarrier = 100;
        newGlobal.SetValue(battle, true);
        BarrierHit(138, 2.079d);

        var weakness = typeof(UnitCtrl).GetMethod("calcTalentWeaknessPercent", hidden)!
            .CreateDelegate<Func<eActionType, bool, UnitCtrl, BasePartsData, bool, double>>(unit);
        var caster = new UnitCtrl { TalentIds = new() { 1 } };
        var part = new BasePartsData { talentWeaknessPercent = new() { [1] = 150 } };
        Check(weakness(eActionType.ATTACK_FIELD, false, caster, part, false) == 150d, "knight enhancement enabled");
        battle.IsReleasedKnightEnhance = false;
        Check(weakness(eActionType.ATTACK_FIELD, false, caster, part, false) == 100d, "knight enhancement disabled");
        battle.IsReleasedKnightEnhance = true;

        unit.TranscendDamageListForSkillAction.Clear();
        snapshot.ActionType = eActionType.ATTACK_FIELD;
        snapshot.DamageType = DamageData.eDamageType.ATK;
        snapshot.IgnoreDef = true;
        flags[(int)UnitCtrl.eAbnormalState.CUT_ATK_DAMAGE] = true;
        unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.CUT_ATK_DAMAGE, new() { MainValue = 50 });
        BarrierHit(34, .346d); // 50 damage, but the shield still reads 100.
        snapshot.ActionType = eActionType.FOLLOW_UP_DAMAGE;
        snapshot.IgnoreLogBarrier = true;
        flags[(int)UnitCtrl.eAbnormalState.CUT_ALL_DAMAGE] = true;
        unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.CUT_ALL_DAMAGE, new() { MainValue = 25 });
        BarrierHit(100, 1d);
        snapshot.DamageType = DamageData.eDamageType.MGC;
        flags[(int)UnitCtrl.eAbnormalState.CUT_MGC_DAMAGE] = true;
        unit.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.CUT_MGC_DAMAGE, new() { MainValue = 50 });
        BarrierHit(100, 1d);
        unit.AdditionalWholeDamageCutPermyriad = 2500;
        BarrierHit(75, .75d); // The independent whole-damage rate still applies.
        unit.AdditionalWholeDamageCutPermyriad = 0;
        flags[(int)UnitCtrl.eAbnormalState.CUT_MGC_DAMAGE] = false;
        flags[(int)UnitCtrl.eAbnormalState.CUT_ALL_DAMAGE] = false;
        flags[(int)UnitCtrl.eAbnormalState.CUT_ATK_DAMAGE] = false;
        battle.allLogBarrierStartValue = 10000000;

        flags[(int)UnitCtrl.eAbnormalState.INHIBIT_HEAL] = true;
        Hit(0, true, 0);
        Hit(1e-17, true, 0);
        Hit(.5, true, 1);
        Hit(.001, true, 1);
        Hit(.5, false, 60);
        flags[(int)UnitCtrl.eAbnormalState.INHIBIT_HEAL] = false;
        var ubSource = new UnitCtrl { IsOther = true };
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(ubSource, battle);
        void HitWithUb(Skill skill) => unit.SetDamage(new DamageData { Source = ubSource, Target = unit.DummyPartsData,
            ActionType = eActionType.RATIO_DAMAGE, Damage = 100, IgnoreDef = true, IgnoreLogBarrier = true }, false, 0, _skill: skill);
        ubSource.UnionBurstSkillId = 7;
        unit.DummyPartsData.TotalDamage = 99_999_800;
        foreach (long total in new[] { 99_999_900L, 99_999_999L, 99_999_999L })
        {
            HitWithUb(new Skill { SkillId = 7 });
            Check((long)unit.DummyPartsData.TotalDamage == total, $"union burst damage per part stops at 99,999,999, expected {total}");
        }
        var drained = typeof(UnitCtrl).GetField("unionburstLifeStealNum", hidden)!;
        drained.SetValue(unit, 99_999_900L);
        foreach (long total in new[] { 99_999_960L, 99_999_999L })
        {
            unit.SetRecovery(60, 0, UnitCtrl.eInhibitHealType.NO_EFFECT, unit, _isUnionBurstLifeSteal: true);
            Check((long)drained.GetValue(unit)! == total, $"union burst drain stops at 99,999,999, expected {total}");
        }
        var coroutines = new CoroutineManager();
        coroutines.Init(new());
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, coroutines);
        battle.UnitList = new();
        battle.EnemyList = new();
        unit.CutInFrameSet = new CutInFrameData();
    battle.OnBlackOutEnd(unit);
    Check((long)drained.GetValue(unit)! == 99_999_999L, "skipping leaves the UB display counter untouched");
    battle.skipping = false;
    battle.BlackOutUnitList.Add(unit);
    unit.MaxHpAfterPassive = 10_000L;
    float lastLife = -1f;
    unit.OnLifeAmmountChange = amount => lastLife = amount;
        long hpBeforeDisplay = (long)unit.Hp;
        battle.OnBlackOutEnd(unit);
    Check(lastLife == (float)hpBeforeDisplay / (float)unit.MaxHpAfterPassive, "refresh HP at display time");
        Check((long)drained.GetValue(unit)! == 0 && (long)unit.Hp == hpBeforeDisplay, "UB end drains only the displayed total");
        battle.BlackOutUnitList.Add(unit);
        unit.SetRecovery(17, 0, UnitCtrl.eInhibitHealType.NO_EFFECT, unit, _isUnionBurstLifeSteal: true);
        Check((long)drained.GetValue(unit)! == 17, "next UB starts a new drain total");
        battle.OnBlackOutEnd(unit);
    Check((long)drained.GetValue(unit)! == 0, "second UB also clears its total");
    }
    finally
    {
        BattleManager.Instance = oldBattle;
        MainManager.Instance = oldMain;
        MyGameCtrl.Instance = oldGame;
    }
}
CheckInvertedHeal();
CheckUnableStateGuard();

void CheckParameterFields()
{
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    var oldGame = MyGameCtrl.Instance;
    var oldBattle = BattleManager.Instance;
    var oldMain = MainManager.Instance;
    try
    {
        MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
        MainManager.Instance = new MainManager();
        typeof(MainManager).GetField("playerSetting", hidden)!.SetValue(MainManager.Instance, new PlayerSetting());
        var unit = new UnitCtrl();
        new UnityEngine.GameObject().AddComponent(unit);
        unit.Awake();
        var battle = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl> { unit });
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
        typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 10000L);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);
        unit.DummyPartsData = new BasePartsData { Owner = unit };
        var turns = new CoroutineManager();
        turns.Init(new());
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
        BattleManager.Instance = battle;
        var marker = new UnitCtrl { IsOther = true };
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(marker, battle);
        unit.Atk = 1000;
        var weaken = new ChangeParameterFieldData
        {
            Source = marker, BuffParamKind = UnitCtrl.BuffParamKind.ATK, Value = 100,
            ValueType = BuffDebuffAction.eChangeParameterType.FIXED, TargetList = new(), AlreadyExecedTargetCount = new()
        };
        var resist = (Dictionary<int, Dictionary<UnitCtrl.BuffParamKind, int>>)typeof(BasePartsData)
            .GetField("debuffResistIdDictionary", hidden)!.GetValue(unit.DummyPartsData)!;
        resist[0] = new() { [UnitCtrl.BuffParamKind.ATK] = 0 };
        weaken.OnEnter(unit.DummyPartsData);
        Check((long)unit.Atk == 900, "enter the debuff field");
        resist[0][UnitCtrl.BuffParamKind.ATK] = 30;
        Check((long)BuffDebuffAction.CalculateBuffDebuffParam(unit.DummyPartsData, 100,
            BuffDebuffAction.eChangeParameterType.FIXED, UnitCtrl.BuffParamKind.ATK, true) == -70, "the target gained resistance meanwhile");
        weaken.OnExit(unit.DummyPartsData);
        Check((long)unit.Atk == 1000, "leaving a field removes the amount applied on entry");

#if ENABLE_THREADING && !REDUCE_ANALYSE
        var sourceNames = new List<string>();
        unit.NoSkipOnAbnormalStateChange += (_, change, _) =>
        {
            if (change.BUFF_Type is UnitCtrl.BuffParamKind.ATK or UnitCtrl.BuffParamKind.DEF)
                sourceNames.Add(change.SourceName);
        };
#endif
        var anonymous = new Dictionary<BasePartsData, LongWithEx> { [unit.DummyPartsData] = 5 };
        unit.EnableBuffParam(UnitCtrl.BuffParamKind.ATK, anonymous, true, null, true, false, _showsIcon: false);
        Check((long)unit.Atk == 1005, "an omitted source does not prevent a stat change in analysis builds");
        unit.EnableBuffParam(UnitCtrl.BuffParamKind.ATK, anonymous, false, null, true, false, _showsIcon: false);
        Check((long)unit.Atk == 1000, "an anonymous stat change can be removed");

        var stats = MyGameCtrl.Instance.BattleStats;
        stats.LogLevel = BattleStatisticsLogLevel.BuffFlow | BattleStatisticsLogLevel.BossDef;
        stats.Reset();
        typeof(UnitCtrl).GetProperty("UnitId")!.SetValue(marker, 312345);
        unit.IsOther = true;
        unit.Def = 500;
        var ordinary = unit.DummyPartsData;
        var logged = new SourceLogPart { Owner = unit };
        ((Dictionary<int, Dictionary<UnitCtrl.BuffParamKind, int>>)typeof(BasePartsData)
            .GetField("debuffResistIdDictionary", hidden)!.GetValue(logged)!)[0] = new();
        unit.DummyPartsData = logged;
        var corrode = new ChangeParameterFieldData
        {
            Source = marker, BuffParamKind = UnitCtrl.BuffParamKind.DEF, Value = 100,
            ValueType = BuffDebuffAction.eChangeParameterType.FIXED, TargetList = new(), AlreadyExecedTargetCount = new()
        };
        marker.UnitName = "FieldCaster";
#if ENABLE_THREADING && !REDUCE_ANALYSE
        var descriptions = new List<string>();
        unit.NoSkipOnBaseValueChanged = (id, kind, value, frame, text) => descriptions.Add(text);
#endif
        corrode.OnEnter(logged);
        corrode.OnExit(logged);
#if ENABLE_THREADING && !REDUCE_ANALYSE
        Check(sourceNames.SequenceEqual(new[] { "???", "???", "FieldCaster", "FieldCaster" }),
            "stat changes and reversals use a placeholder only when the source is missing");
        Check(descriptions.Count == 2 && descriptions.All(text => text.StartsWith("FieldCaster")),
            "both field events retain the caster in the defense graph");
#endif
        Check(logged.Sources.Count == 2 && logged.Sources.All(from => from == null), "parameter fields log no source unit");
        var body = new PartsData { Owner = unit };
        ((Dictionary<int, Dictionary<UnitCtrl.BuffParamKind, int>>)typeof(BasePartsData)
            .GetField("debuffResistIdDictionary", hidden)!.GetValue(body)!)[0] = new();
        unit.BossPartsList.Add(body);
        unit.BossPartsListForBattle = new() { body, new PartsData { Owner = unit } };
        foreach (var kind in new[] { UnitCtrl.BuffParamKind.MAX_HP, UnitCtrl.BuffParamKind.BUFF_ENHANCE })
        {
            var field = new ChangeParameterFieldData
            {
                Source = marker, BuffParamKind = kind, Value = 1, IsBuff = true,
                ValueType = BuffDebuffAction.eChangeParameterType.FIXED, TargetList = new(), AlreadyExecedTargetCount = new()
            };
            field.OnEnter(body);
            var applied = (System.Collections.IDictionary)typeof(ChangeParameterFieldData)
                .GetField("appliedValues", hidden)!.GetValue(field)!;
            Check(applied.Count == 1 && applied.Contains(unit.DummyPartsData), $"boss body key for {kind}");
            field.OnExit(body);
        }
        unit.BossPartsList.Clear();
        Check(stats.BossDefEvents.Count == 2 && stats.BossDefEvents.All(change => change.SourceUnitId == marker.UnitId) &&
            stats.BuffDebuffEvents.Count > 0 && stats.BuffDebuffEvents.All(change => change.SourceUnitId == marker.UnitId),
            "calculator statistics still name the field owner");
        unit.DummyPartsData = ordinary;
        unit.MagicDef = 500;
        var curves = new List<string>();
        unit.NoSkipOnBaseValueChanged += (_, _, _, _, text) => curves.Add(text);
        var active = new PartsData { Owner = unit, Index = 1 };
        var removed = new PartsData { Owner = unit, Index = 2 };
        unit.BossPartsListForBattle = new() { active, removed };
        unit.BossPartsList.AddRange(unit.BossPartsListForBattle);
        foreach (var part in unit.BossPartsListForBattle)
        {
            typeof(PartsData).GetProperty("MagicDef")!.SetValue(part, (LongWithEx)500L);
            ((Dictionary<int, Dictionary<UnitCtrl.BuffParamKind, int>>)typeof(BasePartsData)
                .GetField("debuffResistIdDictionary", hidden)!.GetValue(part)!)[0] = new();
        }
        curves.Clear();
        corrode.BuffParamKind = UnitCtrl.BuffParamKind.MAGIC_DEF;
        corrode.OnEnter(active);
        corrode.OnEnter(removed);
        corrode.OnExit(removed);
        unit.BossPartsListForBattle.Remove(removed);
        corrode.OnExit(active);
        Check((long)active.MagicDef == 500 && (long)removed.MagicDef == 400,
            "field removal looks up entry values for the current parts only");
        Check(curves.Count == 3 && curves.All(text => text.StartsWith("FieldCaster的技能")),
            "multipart magic defense curve names the caster on entry and exit");

        corrode.BuffParamKind = UnitCtrl.BuffParamKind.PHYSICAL_DAMAGE_UP_PERCENT;
        corrode.IsBuff = true;
        corrode.TriggerCall = false;
        int triggers = 0;
        unit.OnSetBuffForEnchantTrigger = () => triggers++;
        corrode.OnEnter(active);
        Check(unit.AdditionalPhysicalDamageUpPercent == 100 && triggers == 0, "body-only field honors TriggerCall");
        corrode.OnExit(active);
        Check(unit.AdditionalPhysicalDamageUpPercent == 0, "body-only field reverses on the dummy part");
        unit.BossPartsList.Clear();
        unit.BossPartsListForBattle.Clear();
        unit.OnSetBuffForEnchantTrigger = null;
    }
    finally
    {
        BattleManager.Instance = oldBattle;
        MainManager.Instance = oldMain;
        MyGameCtrl.Instance = oldGame;
    }
}
CheckParameterFields();

void CheckUnableStateGuard()
{
    var previous = BattleManager.Instance;
    try
    {
        var battle = BattleManager.Instance = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, new CoroutineManager());
        var target = new UnitCtrl();
        typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(target, battle);
        var parts = new BasePartsData { Owner = target };
        var stun = new UbAbnormalData { Source = new UnitCtrl { IsOther = true }, AbnormalState = UnitCtrl.eAbnormalState.STUN };
        void Apply(eActionType type, int count)
        {
            var action = (ActionParameter)Activator.CreateInstance(SkillDefine.SkillActionTypeDictionary[type])!;
            var values = new ValueDictionary { [eValueNumber.VALUE_1] = count, [eValueNumber.VALUE_3] = 60 };
            action.ExecAction(target, parts, 0, null, null, 0, null, values);
        }
        Apply(eActionType.UNABLE_STATE_GUARD, 2);
        Apply(eActionType.UNABLE_STATE_GUARD_FOR_EXTRA_EFFECT, 1);
        stun.Timer = 1;
        stun.Exec(target);
        Check(target.ComponentAbnormal.UnableStateGuardDataForExtraEffect.Count == 0 && target.ComponentAbnormal.UnableStateGuardData.Count == 2, "environment guard first");
        stun.Timer = 1;
        stun.Exec(target);
        Check(target.ComponentAbnormal.UnableStateGuardData.Count == 1, "empty environment guard falls back");
        Apply(eActionType.UNABLE_STATE_GUARD_FOR_EXTRA_EFFECT, -1);
        stun.Timer = 1;
        stun.Exec(target);
        Check(target.ComponentAbnormal.UnableStateGuardDataForExtraEffect.Count == 1 && target.ComponentAbnormal.UnableStateGuardData.Count == 1, "time-only guard persists");
    }
    finally { BattleManager.Instance = previous; }
}

RecoveryAttenuation[] tiers =
{
    new() { limit_value = -1, correction_value = .25 },
    new() { limit_value = 100, correction_value = 1 },
    new() { limit_value = 200, correction_value = .5 }
};
MainManager.Instance = new MainManager();
var cache = MainManager.Instance.databaseCache;
cache.tpRecoveryAttenuation = cache.lifeStealAttenuation = tiers;
Check((double)BattleUtil.CalcAttenuationForEnergy(80, 160) == 80, "cross two recovery bands");
Check((double)BattleUtil.CalcAttenuationForEnergy(200, 40) == 10, "overflow band");
Check((double)BattleUtil.CalcAttenuationForEnergy(60, .000001) == .000001, "no intermediate truncation");
Check((long)BattleUtil.CalcAttenuationForLifeSteal(200, 41) == 11, "round drain once after attenuation");
Check(BattleUtil.CalcAttenuationForLifeSteal(80L, 20L) == 20L &&
      BattleUtil.CalcAttenuationForLifeSteal(80L, 120L) == 70L, "drain reaches the band limit exactly");
Check(BattleUtil.CalcAttenuationForLifeSteal(150L, long.MaxValue - 149L) == 1L << 62,
    "drain compares the signed Int64 sum before subtracting the limit");

// The signed endpoint wraps into the first band. Converting long.MaxValue to double gives 2^63.
var drainCpu = RuntimeInformation.ProcessArchitecture;
long nativeOverflow = drainCpu is Architecture.X64 or Architecture.X86 or Architecture.Arm
    ? long.MinValue : long.MaxValue;
Check(BattleUtil.CalcAttenuationForLifeSteal(20L, long.MaxValue) == nativeOverflow,
    "drain uses the native conversion after multiplication at the Int64 boundary");

tiers[0].limit_value = 0;
Check(BattleUtil.CalcAttenuationForLifeSteal(200L, 40L) == 10L &&
      BattleUtil.CalcAttenuationForLifeSteal(80L, 160L) == 80L, "row zero supplies the excess rate regardless of its limit");
Check(BattleUtil.CalcAttenuationForEnergy(double.NaN, 40d) == 10d, "unordered TP start skips each bounded tier");
Check(BattleUtil.CalcAttenuationForEnergy(200d, 40d) == 10d, "TP uses the same row convention");
if (!typeof(DoubleWithEx).IsValueType)
{
    const BindingFlags expression = BindingFlags.NonPublic | BindingFlags.Static;
    var tpReplay = typeof(BattleUtil).GetMethod("CalcAttenuationForEnergy", expression)!
        .CreateDelegate<Func<DoubleWithEx, DoubleWithEx, DoubleWithEx>>();
    var drainReplay = typeof(BattleUtil).GetMethod("CalcAttenuationForLifeSteal", expression)!
        .CreateDelegate<Func<LongWithEx, LongWithEx, LongWithEx>>();
    var draw = DoubleWithEx.Binomial(.5d, false, "rnd:0:499", 0);
    var gain = .002d + draw * 29d;
    var charge = tpReplay(80d, gain);
    var previous = BattleUtil.DoubleToLong(150d + draw * 2d);
    var drain = drainReplay(previous, long.MaxValue - 149L);
    for (int seed = 201; seed <= 232; ++seed)
    {
        DoubleWithEx.SetState(seed);
        double expected = BattleUtil.CalcAttenuationForEnergy(80d, gain.Emulate(seed));
        Check(BitConverter.DoubleToInt64Bits(charge.Emulate(seed)) == BitConverter.DoubleToInt64Bits(expected),
            "replay the original Double increment within a tier and across tiers");
        Check(drain.Emulate(seed) == BattleUtil.CalcAttenuationForLifeSteal(previous.Emulate(seed), long.MaxValue - 149L),
            "retain signed Int64 overflow and round once for each drain sample");
    }
}
tiers[0].limit_value = -1;

var skill = new Skill();
var battle = new BattleManager { skipping = true };

{
    var owner = Target();
    var start = owner.MoveSpeed;
    int triggers = 0;
    var changes = new List<eStateIconType>();
    owner.OnSetBuffForEnchantTrigger = () => ++triggers;
    owner.OnChangeState = (_, icon, _) => changes.Add(icon);
    var values = new Dictionary<BasePartsData, LongWithEx> { [owner.DummyPartsData] = 1L };
    var kind = UnitCtrl.BuffParamKind.MOVE_SPEED;
    owner.EnableBuffParam(kind, values, true, owner, true, false);
    Check(owner.MoveSpeed == start + 1 && !owner.IsBuffDebuff(kind, true) && triggers == 0 &&
          changes.Single() == eStateIconType.NONE, "an iconless buff changes the stat without counting or triggering");
    owner.EnableBuffParam(kind, values, false, owner, true, false);
    owner.EnableBuffParam(kind, values, true, owner, false, false);
    Check(owner.IsBuffDebuff(kind, false) && changes.Last() == eStateIconType.DEBUFF_MOVE_SPEED,
        "the debuff of the same stat has an icon and is counted");
    owner.EnableBuffParam(kind, values, false, owner, false, false);
    Check(!owner.IsBuffDebuff(kind, false) && owner.MoveSpeed == start, "removing the debuff restores the stat and count");
    var icon = typeof(UnitCtrl).GetMethod("findBuffDebuffIcon", BindingFlags.Instance | BindingFlags.NonPublic)!;
    Check((eStateIconType)icon.Invoke(owner, new object[] { UnitCtrl.BuffParamKind.DEF, false, true })! ==
        eStateIconType.ADDITIONAL_BUFF_PHYSICAL_DEF, "additional icon takes precedence");
    foreach (var (missing, extra) in new[] { (UnitCtrl.BuffParamKind.ATK, true), ((UnitCtrl.BuffParamKind)999, false) })
    {
        try
        {
            icon.Invoke(owner, new object[] { missing, true, extra });
            throw new InvalidOperationException("missing icon accepted");
        }
        catch (TargetInvocationException ex) when (ex.InnerException is KeyNotFoundException) { }
    }
}

{
    var target = Target();
    var seal = new SealData { Count = 0, Max = 1 };
    target.SealDictionary[eStateIconType.NONE] = seal;
    var effect = (EtherealizationAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(EtherealizationAction));
    effect.ActionDetail1 = (int)EtherealizationAction.eTargetAttackType.PHYSICAL;
    effect.ActionDetail2 = (int)eStateIconType.NONE;
    effect.SkipAppendIsAlreadyExeced = true;
    effect.ExecAction(target, target.DummyPartsData, 0, null, skill, 0, null, null, _ => { });
    Check(!target.IsEtherealization() && seal.IsEtherealization, "empty seal binds without enabling etherealization");
    Check(seal.OnAddAction != null && seal.OnRemoveAction != null, "keep both seal callbacks");
}

UnitCtrl Target()
{
    var unit = new UnitCtrl { IsOther = true };
    new UnityEngine.GameObject().AddComponent(unit);
    unit.Awake();
    unit.DummyPartsData = new BasePartsData { Owner = unit };
    typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(unit, battle);
    typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 10000L);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)1000L);
    return unit;
}
{
    var toad = new UnitCtrl();
    toad.AttackWhenSilence = false;
    toad.ToadDatas = new() { null };
    toad.unitActionController = new UnitActionController();
    // Observe the transition before the attack itself needs animation and skill data.
    var enteredAttack = new InvalidOperationException();
    toad.SemanOnChangeState = (_, state) =>
    {
        Check(state == UnitCtrl.ActionState.ATK, "toad forces a normal attack even with AttackWhenSilence off");
        throw enteredAttack;
    };
    var setSkill = typeof(UnitCtrl).GetMethod("setStateSkill", BindingFlags.NonPublic | BindingFlags.Instance)!
        .CreateDelegate<Action<int>>(toad);
    try
    {
        setSkill(2);
        throw new InvalidOperationException("missing toad attack transition");
    }
    catch (InvalidOperationException ex) when (ex == enteredAttack) { }
}
{
    var statusTarget = Target();
    var energyLimit = UnitCtrl.eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE_LIMIT;
    Check((int)UnitCtrl.eAbnormalStateCategory.NUM == 82 && UnitCtrl.eAbnormalStateCategory.END == energyLimit,
        "CN 12.6.1 includes the energy limit as the last category");
    statusTarget.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.NUM, new());
    statusTarget.SetCategoryDataSafe(energyLimit, new() { MainValue = 42 });
    Check(statusTarget.GetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.NUM) == null &&
          statusTarget.GetCategoryDataSafe(energyLimit).MainValue == 42, "energy limit is distinct from the sentinel");
}

var shielded = Target();
var caster = Target();
Check(caster.GetHealDownValue() == 1d, "heal source default");
var casterStates = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(caster)!;
casterStates[(int)UnitCtrl.eAbnormalState.HEAL_DOWN] = true;
caster.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.HEAL_DOWN, new() { MainValue = .5d });
var absorbMethod = typeof(UnitCtrl).GetMethod("setRecoveryAndGetOverRecovery", BindingFlags.NonPublic | BindingFlags.Instance)!;
long Absorb(long value, bool magic)
{
    object input = typeof(LongWithEx).IsValueType ? (object)value : (LongWithEx)value;
    var result = absorbMethod.Invoke(shielded, new[] { input, shielded, shielded.DummyPartsData, magic, caster });
    return result is long amount ? amount : (long)(LongWithEx)result!;
}
Check(Absorb(200L, false) == -8800L &&
      (long)shielded.Hp == 1100L, "signed overflow before caster heal reduction");
Check(Absorb(5_000_000_000L, true) == 4_999_991_100L,
      "barrier excess exceeds Int32");

var healed = Target();

{
    var cleared = Target();
    var source = new AccumulativeDamageSourceData(eAccumulativeDamageType.FIXED, 1, 1);
    cleared.AccumulativeDamageDataDictionary[healed] = new();
    cleared.AccumulativeDamageSourceDataDictionary[1] = source;
    cleared.AccumulativeDamageDataForAllEnemyDictionary[source] = new();
    cleared.AddAbnormalEffectTimeDataDictionary[UnitCtrl.eAbnormalState.SLOW] = new();
    cleared.AbnormalStateForceHitData.Add(new ForceHitData(eActionType.ATTACK, new() { 1 }, 0));
    var critical = new EveryAttackCriticalData { Enable = true, Timer = 10f };
    cleared.everyAttackCriticalData = new() { [EveryAttackCriticalAction.eEveryAtkCriticalType.BOTH] = critical };
    var overlaps = (Dictionary<UnitCtrl.eAbnormalState, List<int>>)typeof(UnitCtrl)
        .GetField("overlapAbnormalStateIndexList", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cleared)!;
    var speeds = new[] { UnitCtrl.eAbnormalState.HASTE, UnitCtrl.eAbnormalState.SLOW,
        UnitCtrl.eAbnormalState.HASTE_OVERLAP, UnitCtrl.eAbnormalState.SLOW_OVERLAP };
    var currentStates = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!
        .GetValue(cleared)!;
    foreach (var speed in speeds)
    {
        overlaps[speed].Add(1);
        currentStates[(int)speed] = true;
    }
    cleared.OnSetBuffForEnchantTrigger = cleared.OnGiveCriticalDamage = () => { };
    typeof(BattleManager).GetProperty("FieldDataDictionary", BindingFlags.NonPublic | BindingFlags.Instance)!
        .SetValue(battle, new Dictionary<int, List<AbnormalStateDataBase>>());
    var taunted = Target();
    var tauntedStates = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!
        .GetValue(taunted)!;
    tauntedStates[(int)UnitCtrl.eAbnormalState.TAUNT] = true;
    cleared.TauntTargetList.Add(taunted);
    var exSkills = (Dictionary<eExSkillCondition, List<ExSkillData>>)typeof(UnitCtrl)
        .GetField("conditionExSkillDictionary", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cleared)!;
    var exSkill = new ExSkillData();
    exSkill.ExSkillConditionData[eExSkillCondition.DAMAGED] = new() { IconType = eStateIconType.BUFF_ADD_LIFE_STEAL };
    exSkills[eExSkillCondition.DAMAGED] = new() { exSkill };
    int removed = 0;
    cleared.OnChangeState = (_, icon, enabled) =>
    {
        if (icon == eStateIconType.BUFF_ADD_LIFE_STEAL && !enabled && taunted.IsAbnormalState(UnitCtrl.eAbnormalState.TAUNT))
            ++removed;
    };
    cleared.CureAllAbnormalState();
    Check(removed == 1, "delete conditional EX icons before clearing taunt targets");
    Check(speeds.All(speed => currentStates[(int)speed]), "overlap routines own the final state transition");
    Check(speeds.All(speed => overlaps[speed].Count == 0), "clear every haste and slow entry");
    Check(cleared.OnSetBuffForEnchantTrigger == null && cleared.OnGiveCriticalDamage == null, "drop enchant triggers");
    Check(!taunted.IsAbnormalState(UnitCtrl.eAbnormalState.TAUNT) && cleared.TauntTargetList.Count == 0,
        "release units taunted by the cured unit");
    Check(cleared.AccumulativeDamageDataDictionary.Count == 0 &&
        cleared.AccumulativeDamageSourceDataDictionary.Count == 0 &&
        cleared.AccumulativeDamageDataForAllEnemyDictionary.Count == 0, "clear all accumulated damage sources");
    Check(cleared.AddAbnormalEffectTimeDataDictionary.Count == 0 && cleared.AbnormalStateForceHitData.Count == 0,
        "clear status duration and forced hits");
    Check(!critical.Enable && critical.Timer == 0, "stop guaranteed critical on the live entry");
}

var states = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!
    .GetValue(healed)!;
states[(int)UnitCtrl.eAbnormalState.DECREASE_HEAL] = true;
healed.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.DECREASE_HEAL, new() { MainValue = .25d });
healed.SetRecovery(1000, 200, UnitCtrl.eInhibitHealType.PHYSICS, healed, _healDownValue: .8d);
Check((long)healed.Hp == 1720, "source and target reduction once on both gains");
typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(healed, 6000000000L);
healed.SetRecovery(5000000000L, 1, UnitCtrl.eInhibitHealType.NO_EFFECT, healed);
Check((long)healed.Hp == 5000001721L, "wide recovery");

var forced = Target();
typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(forced, 6_000_000_000L);
var changeHp = (ForceHpChangeAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ForceHpChangeAction));
void ForceHp(double hp) => changeHp.ExecAction(forced, forced.DummyPartsData, 0, null, skill, 0, null,
    new ValueDictionary { [eValueNumber.VALUE_1] = hp });
var motion = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(forced)!;
motion[(int)UnitCtrl.eAbnormalState.NO_DAMAGE_MOTION2] = true;
ForceHp(5_000_000_000d);
Check((long)forced.Hp == 1000L, "secondary no-damage motion blocks force HP");
motion[(int)UnitCtrl.eAbnormalState.NO_DAMAGE_MOTION2] = false;
ForceHp(5_000_000_000d);
Check((long)forced.Hp == 5_000_000_000L, "wide force HP difference");
ForceHp(8_000_000_000d);
Check((long)forced.Hp == forced.MaxHp, "force HP cap");
typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, new CoroutineManager());
forced.Atk = 0;
var guard = (KnightGuardAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(KnightGuardAction));
guard.SkipAppendIsAlreadyExeced = true;
forced.Atk = 0;
guard.ExecAction(forced, forced.DummyPartsData, 0, null, skill, 0, null,
    new ValueDictionary { [eValueNumber.VALUE_1] = 1d, [eValueNumber.VALUE_2] = 5_000_000_001d,
        [eValueNumber.VALUE_4] = 0, [eValueNumber.VALUE_6] = 0 }, _ => { });
var guards = (Dictionary<eStateIconType, List<KnightGuardData>>)typeof(UnitCtrl)
    .GetProperty("knightGuardDatas", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(forced)!;
Check(guards.Values.Single().Single().Value == 5_000_000_001L, "wide knight guard");

{
    var recipient = Target();
    var buffSource = Target();
    var state = UnitCtrl.eAbnormalState.TP_REGENERATION;
    var regenFlags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!
        .GetValue(recipient)!;
    regenFlags[(int)state] = true;
    recipient.SetCategoryDataSafe(UnitCtrl.GetAbnormalStateCategory(state), new() { MainValue = 150d, Source = buffSource });
    UnitCtrl recordedSource = null;
    recipient.NoSkipOnTPChanged = (_, _, _, _, source) => recordedSource = source;
    var regen = (System.Collections.IEnumerator)typeof(UnitCtrl)
        .GetMethod("UpdateTpRegeneration", BindingFlags.NonPublic | BindingFlags.Instance)!
        .Invoke(recipient, new object[] { state })!;
    battle.skipping = false;
    Check(regen.MoveNext(), "wait before the first regeneration tick");
    for (int i = 1; i < 60; ++i) Check(regen.MoveNext() && recordedSource == null, "no early regeneration");
    Check(regen.MoveNext() && (double)recipient.Energy == 150d && ReferenceEquals(recordedSource, recipient),
        "TP regeneration is attributed to the recipient even when a teammate applied it");
    battle.skipping = true;
}

var a = Target();
var b = Target();
void Charge(UnitCtrl target, double value, bool slip = false) =>
    target.ChargeEnergy(eSetEnergyType.BY_SET_DAMAGE, value, slip, skill, _source: target, _useRecoveryRate: false);
void Drain(long value) => a.SetRecovery(value, 0, UnitCtrl.eInhibitHealType.NO_EFFECT, a, true, skill);
{
    var subject = Target();
    var close = Target();
    var taunter = Target();
    close.IsOther = taunter.IsOther = false;
    close.transform.positionX = 100;
    taunter.transform.positionX = -500;
    battle.UnitList = new() { close, taunter };
    var nearestLeft = typeof(UnitCtrl).GetMethod("isNearestEnemyLeft", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Func<bool>>(subject);
    Check(!nearestLeft(), "face the nearer enemy before taunt");
    subject.TauntSource = taunter.DummyPartsData;
    var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", BindingFlags.NonPublic | BindingFlags.Instance)!
        .GetValue(subject)!;
    flags[(int)UnitCtrl.eAbnormalState.TAUNT] = true;
    Check(nearestLeft(), "taunt overrides a closer enemy on the other side");
}

foreach (var rules in new[] { Array.Empty<RecoveryAttenuation>(),
    new[] { new RecoveryAttenuation { limit_value = -1, correction_value = 1 } } })
{
    cache.tpRecoveryAttenuation = cache.lifeStealAttenuation = rules;
    skill.ReadySkill();
    Charge(a, 80);
    Charge(b, 30);
    Charge(a, 20, true);
    Drain(90);
    Check((double)skill.AccumulatedTpRecovery[a] == 80 && (double)skill.AccumulatedTpRecovery[b] == 30,
        "even identity tiers track direct damage per target, excluding slips");
    Check((long)skill.AccumulatedLifeSteal == 90, "ordinary drain tracked before attenuation");
}
{
    var recipient = Target();
    var enchant = (EnchantLifeStealAction)System.Runtime.CompilerServices.RuntimeHelpers
        .GetUninitializedObject(typeof(EnchantLifeStealAction));
    enchant.SkipAppendIsAlreadyExeced = true;
    enchant.ExecAction(recipient, recipient.DummyPartsData, 0, null, skill, 0, null,
        new ValueDictionary { [eValueNumber.VALUE_1] = Math.BitDecrement(10d), [eValueNumber.VALUE_3] = Math.BitDecrement(3d) });
    Check(recipient.LifeStealQueueList.Single().SequenceEqual(new[] { 9, 9, 9 }),
        "round the enchant use count, truncate its per-use amount");
}

cache.tpRecoveryAttenuation = cache.lifeStealAttenuation = tiers;
double tp = a.Energy;
long hp = a.Hp;
Charge(a, 40);
Drain(40);
Check((double)a.Energy == tp + 30 && (long)a.Hp == hp + 25, "late hits use counters at hit time");
Check((double)skill.AccumulatedTpRecovery[a] == 120 && (long)skill.AccumulatedLifeSteal == 130, "raw amounts");
skill.ReadySkill();
skill.UseAccumulatedDamage = false;
Charge(a, 5);
Drain(5);
Check(skill.AccumulatedTpRecovery.Count == 0 && (long)skill.AccumulatedLifeSteal == 0, "reset and disabled accumulation");

var revived = Target();
typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(revived, 6_000_000_000L);
revived.EnemyPointDone = true;
revived.UbIsDisableByChangePattern = true;
var revival = (RevivalAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(RevivalAction));
revival.ActionDetail1 = 1;
revival.ExecAction(a, revived.DummyPartsData, 0, null, skill, 0, null,
    new ValueDictionary { [eValueNumber.VALUE_2] = .5d });
Check((long)revived.Hp == 3_000_001_000L && !revived.EnemyPointDone, "wide revive HP");
Check(!revived.UbIsDisableByChangePattern && revived.RevivalFlagForEnvironment, "revival clears states and refreshes fields");

void CheckBuffExpiration(CoroutineManager turns)
{
    var previousGame = MyGameCtrl.Instance;
    var previousPause = battle.IsPausingEffectSkippedInThisFrame;
    try
    {
        MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
        var blackout = new List<UnitCtrl>();
        turns.Init(blackout);
        const UnitCtrl.BuffParamKind def = UnitCtrl.BuffParamKind.DEF;
        const UnitCtrl.BuffParamKind maxHp = UnitCtrl.BuffParamKind.MAX_HP;
        const float tick = BattleManager.DeltaTime_60fps;
        UnitCtrl Body()
        {
            var u = Target();
            u.MaxHpAfterPassive = u.MaxHp;
            u.Def = 500;
            u.DummyPartsData.SetDebuffResistId(0, true);
            return u;
        }
        void Apply(UnitCtrl u, UnitCtrl.BuffParamKind kind = def, float duration = 10f, bool clearable = true,
            int environment = -1, bool positive = false, bool additional = false)
        {
            u.SetBuffParam(kind, kind, new() { [u.DummyPartsData] = positive ? 100L : -100L }, duration,
                1, u, clearable, eEffectType.COMMON, positive, additional, true, _environmentId: environment);
        }

        var dead = Body();
        Apply(dead, clearable: false);
        blackout.Add(dead);
        // Use the damage path, which writes the HP field before the setter.
        dead.HasUnDeadTime = true; // Keep the state transition out of this coroutine test.
        dead.SetDamage(new DamageData { Source = dead, Target = dead.DummyPartsData,
            ActionType = eActionType.RATIO_DAMAGE, Damage = 1500, IgnoreDef = true, IgnoreLogBarrier = true },
            false, 0, _skill: new Skill(), _energyAdd: false, _noMotion: true);
        Check((long)dead.Hp == 0L, "lethal damage leaves the effect owner at zero HP");
        turns._Update();
        Check((long)dead.Def == 400, "blackout defers existing effects until the shared coroutine advances");
        var effectStates = new List<bool>();
        dead.OnChangeState = (_, _, active) => effectStates.Add(active);
        Apply(dead);
        Check((long)dead.Def == 400 && effectStates.SequenceEqual(new[] { true, false }),
            "a new effect at zero HP is enabled and removed on the first advance");
        blackout.Clear();
        turns._Update();
        Check((long)dead.Def == 500 && !dead.IsBuffDebuff(def, false), "death removes even non-dispellable effects on resume");

        var live = Body();
        Apply(live);
        live.SetCurrentHpZero();
        live.SetCurrentHp(1000L);
        turns._Update();
        Check((long)live.Def == 400, "HP recovery before resume is not a dispel");

        var idle = Body();
        Apply(idle);
        idle.IdleOnly = true;
        idle.IdleOnly = false;
        turns._Update();
        Check((long)idle.Def == 400, "temporary IdleOnly is not a dispel");
        idle.IdleOnly = true;
        turns._Update();
        Check((long)idle.Def == 500, "IdleOnly at resume ends the effect");

        var timed = Body();
        Apply(timed, duration: 2 * tick);
        timed.CancelStatusUpBuff();
        Check((long)timed.Def == 400, "immediate dispel does not advance an unrelated timer");
        turns._Update();
        Check((long)timed.Def == 500, "expiry includes exact equality on resume");

        var paused = Body();
        battle.IsPausingEffectSkippedInThisFrame = true;
        Apply(paused, duration: tick);
        Check((long)paused.Def == 400, "a paused timer stays at zero");
        Apply(paused, duration: 0);
        Check((long)paused.Def == 400, "zero duration expires even while paused");
        battle.IsPausingEffectSkippedInThisFrame = false;
        turns._Update();
        Check((long)paused.Def == 500, "one tick after unpausing reaches the deadline");

        var filtered = Body();
        Apply(filtered, positive: true);
        Apply(filtered, additional: true);
        Apply(filtered, clearable: false);
        Apply(filtered);
        filtered.CancelBuffDebuffType(21);
        Check((long)filtered.Def == 500 && (long)filtered.GetAdditionalBuffDictionary(def) == -100,
            "typed dispel distinguishes sign, additional and non-dispellable effects");
        Apply(filtered);
        filtered.CancelStatusUpBuff();
        Check((long)filtered.Def == 300, "later debuffs survive an earlier typed dispel");
        filtered.DespeleBuffDebuff(false, null);
        turns._Update();
        Check((long)filtered.Def == 400 && (long)filtered.GetAdditionalBuffDictionary(def) == 0,
            "global dispel preserves non-dispellable effects and does not undo an effect twice");

        var stacked = Body();
        Apply(stacked, maxHp, clearable: false);
        Apply(stacked, maxHp);
        stacked.CancelBuffDebuffType(1001);
        Check(stacked.MaxHp == 9900, "typed MAX_HP debuff uses its full key");

        var maxDeath = Body();
        Apply(maxDeath, maxHp, clearable: false);
        maxDeath.SetCurrentHpZero();
        turns._Update();
        Check(maxDeath.MaxHp == maxDeath.MaxHpAfterPassive, "HP-only exit restores the post-passive maximum");

        var stopped = Body();
        Apply(stopped, maxHp, environment: 7);
        Apply(stopped, maxHp);
        var maxHpEvents = new List<(eStateIconType, bool, long)>();
        stopped.OnChangeState = (unit, icon, active) => maxHpEvents.Add((icon, active, unit.MaxHp));
        stopped.DisableEnvironmentCoroutine(7);
        turns._Update();
        Check(maxHpEvents.SequenceEqual(new[] { (eStateIconType.DEBUFF_MAX_HP, false, 9800L) }),
            "environment exit reports MAX_HP removal once before restoring the maximum");
        Check(stopped.MaxHp == stopped.MaxHpAfterPassive, "environment-only exit uses the MAX_HP special path");

        var dispel = Body();
        Apply(dispel, maxHp);
        dispel.SetCurrentHpZero();
        dispel.DespeleBuffDebuff(false, null);
        Check(dispel.MaxHp == 10000 && !dispel.IsBuffDebuff(maxHp, false), "immediate dispel wins over simultaneous zero HP");

        var joint = Body();
        Apply(joint, maxHp, duration: 2 * tick);
        joint.SetCurrentHpZero();
        turns._Update();
        Check(joint.MaxHp == 10000 && !joint.IsBuffDebuff(maxHp, false), "timeout wins over simultaneous zero HP");

        var fields = Body();
        foreach (int amount in new[] { 20, 40 })
        {
            var field = new ChangeParameterFieldData
            {
                Source = fields, BuffParamKind = def, IsBuff = true, Value = amount,
                ValueType = BuffDebuffAction.eChangeParameterType.FIXED, TargetList = new(), AlreadyExecedTargetCount = new()
            };
            field.StartField();
            field.OnEnter(fields.DummyPartsData);
        }
        var removalDefenses = new List<long>();
        fields.OnChangeState = (unit, icon, active) =>
        {
            if (!active && icon == eStateIconType.BUFF_PHYSICAL_DEF)
                removalDefenses.Add((long)unit.Def);
        };
        fields.DespeleBuffDebuff(true, null);
        Check(removalDefenses.SequenceEqual(new[] { 560L, 520L }) && (long)fields.Def == 500,
            "dispel removes the newest field first and restores defense");
    }
    finally
    {
        turns.ClearAll();
        turns.Init(new());
        battle.IsPausingEffectSkippedInThisFrame = previousPause;
        MyGameCtrl.Instance = previousGame;
    }
}

Check(DatabaseCacheContract.CurrentSchemaVersion > 15, "reject caches containing defaulted rates");
var beforeAction = BattleManager.Instance;
try
{
    BattleManager.Instance = battle;
    var turns = new CoroutineManager();
    turns.Init(new());
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
    AutoRevivalCheck.Run(battle, Target);
    turns.ClearAll();
    SpeedSwitchCheck.Run(battle, turns, Target);
    turns.ClearAll();
    UbTriggerSealCheck.Run(turns, Target);
    foreach (bool enable in new[] { false, true })
    {
        var actor = Target();
        actor.UnionBurstSkillId = 7;
        actor.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.FLIGHT, new AbnormalStateCategoryData());
        var ctrl = actor.unitActionController = new UnitActionController
        {
            Owner = actor, SpecialSkillList = new(), SpecialSkillEvolutionList = new()
        };
        typeof(UnitCtrl).GetProperty("attackPatternDictionary", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(actor, new Dictionary<int, List<int>> { [1] = new() });
        var mode = new ModeChangeAction
        {
            ActionDetail1 = (int)ModeChangeAction.eModeChangeType.TIME, ActionDetail2 = 1, ActionEffectList = new(),
            MasterData = new(action_value_5: enable ? 0 : 1)
        };
        mode.Initialize();
        var values = new ValueDictionary
        {
            [eValueNumber.VALUE_3] = enable ? Math.BitDecrement(12d) : 1e-17,
            [eValueNumber.VALUE_4] = 0d,
            [eValueNumber.VALUE_5] = enable ? Math.BitDecrement(1d) : 0.75d,
            [eValueNumber.VALUE_6] = enable ? Math.BitDecrement(1d) : 0.75d
        };
        mode.ExecAction(actor, actor.DummyPartsData, 0, ctrl, new Skill { ActionParameters = new() }, 0, new(), values, _ => { });
        Check(actor.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT) == enable, "mode change must apply the runtime flight flag");
        actor.OnMotionPrefixChanged();
        Check(actor.UnionBurstSkillId == (enable ? 12 : 7) && actor.IsSubUnionBurstMode == enable,
            "mode change must compare the runtime UB ID to zero before converting it");
        Check((actor.OnActiveUnableStateForModeChange != null) == enable &&
            (actor.OnActiveCharmForModeChange != null) == enable && actor.OnMotionPrefixChanged == null,
            "mode change must convert the cancel flag using DoubleToInt");
    }
    turns.ClearAll();
    CheckBuffExpiration(turns);
    {
        var healType = typeof(LongWithEx).IsValueType ? typeof(long) : typeof(LongWithEx);
        Check(typeof(UnitCtrl).GetMethod("AddGuts")!.GetParameters()[2].ParameterType == healType &&
              typeof(GutsData).GetConstructors().Single().GetParameters()[2].ParameterType == healType &&
              typeof(GutsData).GetMethod("AddRemainCount")!.GetParameters()[1].ParameterType == healType,
              "guts passes the same heal type through creation and subsequent seals");
        var owner = Target();
        owner.AddGuts(eStateIconType.NONE, UnitCtrl.eInhibitHealType.NO_EFFECT, 5_000_000_000L,
            30f, 1, 2, null, null, null, owner);
        owner.AddGuts(eStateIconType.NONE, UnitCtrl.eInhibitHealType.NO_EFFECT, 5_000_000_001L,
            30f, 1, 2, null, null, null, owner);
        var guts = ((Dictionary<eStateIconType, GutsData>)typeof(UnitCtrl)
            .GetProperty("gutsDictionary", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!)[eStateIconType.NONE];
        var stored = (System.Collections.IDictionary)typeof(GutsData)
            .GetField("healValue", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(guts)!;
        Check(stored.Values.Cast<object>().Select(x => x is long l ? l : (long)(LongWithEx)x).Order()
            .SequenceEqual(new long[] { 5_000_000_000L, 5_000_000_001L }), "guts seals preserve Int64 heals");
        var remove = typeof(GutsData).GetMethod("ExecByRemovedSeal", BindingFlags.NonPublic | BindingFlags.Instance)!;
        try
        {
            remove.Invoke(guts, new object[] { -1, false });
            throw new InvalidOperationException("missing seal accepted");
        }
        catch (TargetInvocationException ex) when (ex.InnerException is KeyNotFoundException) { }
        Check(stored.Count == 2, "a missing seal must not consume another heal");
        var negative = new GutsData(eStateIconType.NONE, UnitCtrl.eInhibitHealType.NO_EFFECT,
            12L, 30f, -1, 2, null, null, null, owner, owner);
        Check(!negative.IsInfinityCount && !negative.IsEnable, "only zero creates a permanent seal");
        var permanent = new GutsData(eStateIconType.NONE, UnitCtrl.eInhibitHealType.NO_EFFECT,
            12L, 30f, 0, 2, null, null, null, owner, owner);
        Check(permanent.IsInfinityCount && permanent.IsEnable, "zero count adds one permanent seal");
    }

    {
        const int key = 11;
        var unit = Target();
        unit.Atk = 1000;
        var seal = new SealData { Max = 6, Count = 2 };
        SealBuffDebuffData Put(double duration)
        {
            var data = new SealBuffDebuffData
            {
                Source = unit, Target = unit, TargetParameter = UnitCtrl.BuffParamKind.ATK,
                ValuePerSealDictionary = new() { [unit.DummyPartsData] = -12L },
                ParentSealData = seal, Duration = duration
            };
            seal.SealBuffDebuffDataDictionary[key] = data;
            data.UpdateValue(seal.GetCurrentCount());
            data.StartTimer();
            return data;
        }

        Put(2d * BattleManager.DeltaTime_60fps);
        Check((long)unit.Atk == 976, "two stacks initially applied");
        battle.IsPausingEffectSkippedInThisFrame = true;
        turns._Update();
        battle.IsPausingEffectSkippedInThisFrame = false;
        turns._Update();
        turns._Update();
        Check((long)unit.Atk == 976, "last tick still applies");
        turns._Update();
        Check((long)unit.Atk == 1000 && !seal.SealBuffDebuffDataDictionary.ContainsKey(key),
            "seal parameter duration removes the stat and the parent entry");

        Put(Math.BitIncrement(2d * BattleManager.DeltaTime_60fps));
        turns._Update();
        turns._Update();
        turns._Update();
        Check((long)unit.Atk == 976, "keep the double duration just above two ticks");
        turns._Update();
        Check((long)unit.Atk == 1000, "release on the tick after crossing the duration");

        var stopped = Put(180d);
        stopped.DeleteValue();
        seal.RemoveSealBuffDebuff(_data: stopped);
        turns._Update();
        Check((long)unit.Atk == 1000 && seal.SealBuffDebuffDataDictionary.Count == 0,
            "a timer disabled before its first tick must not remove the entry twice");

        var old = Put(180d);
        turns._Update();
        old.DeleteValue();
        var next = Put(180d);
        turns._Update();
        Check((long)unit.Atk == 976 && ReferenceEquals(seal.SealBuffDebuffDataDictionary[key], next), "old timer cannot remove replacement");
        unit.IdleOnly = true;
        turns._Update();
        Check((long)unit.Atk == 1000 && !seal.SealBuffDebuffDataDictionary.ContainsKey(key), "idle removes active seal parameter");
        unit.IdleOnly = false;
        Put(180d);
        unit.IsDead = true;
        turns._Update();
        Check((long)unit.Atk == 1000 && !seal.SealBuffDebuffDataDictionary.ContainsKey(key), "death before first tick removes active seal parameter");
    }
    typeof(BattleManager).GetProperty("GameState")!.SetValue(battle, eBattleGameState.PLAY);
    var target = Target();
    target.IsBoss = true;
    target.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.DISABLE_HEAL, new());
    var inhibit = new InhibitHealAction { ActionDetail1 = 2, ActionType = eActionType.INHIBIT_HEAL, SkipAppendIsAlreadyExeced = true };
    inhibit.Initialize();
    inhibit.ActionEffectList = new();
    inhibit.ExecAction(target, target.DummyPartsData, 0, null, new Skill { Level = 1 }, 0, null,
        new ValueDictionary { [eValueNumber.VALUE_1] = 0, [eValueNumber.VALUE_2] = 10 });
    target.SetRecovery(100, 0, UnitCtrl.eInhibitHealType.NO_EFFECT, target);
    Check(target.IsAbnormalState(UnitCtrl.eAbnormalState.DISABLE_HEAL) && (long)target.Hp == 1000,
        "action 59/2 disables recovery");
}
finally { BattleManager.Instance = beforeAction; }

var folder = Directory.CreateTempSubdirectory();
try
{
    var path = Path.Combine(folder.FullName, "tiers.db");
    var db = SQLData.OpenDB(new TestSource());
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    typeof(SQLiteTool).GetField("path", hidden)!.SetValue(db, path);
    var load = typeof(SQLData).GetMethod("LoadRecoveryAttenuation", hidden)!.CreateDelegate<Action>(db);
    void ReadRules(params string[] commands)
    {
        using (var conn = new SQLiteConnection(path))
            foreach (string command in commands) conn.Execute(command);
        try { load(); }
        finally { db.CloseDB(); }
    }

    ReadRules();
    Check(db.TpRecoveryAttenuation.Length == 0 && db.LifeStealAttenuation.Length == 0, "missing tables");
    Check(db.DodgeTpRecovery.Count == 0, "missing dodge TP table");
    ReadRules("CREATE TABLE dodge_tp_recovery(system_id INTEGER, recovery_ratio REAL)",
        "INSERT INTO dodge_tp_recovery VALUES(401,0.1),(107,0.5),(125,0)");
    Check(db.DodgeTpRecovery[401] == .1f && db.DodgeTpRecovery[107] == .5f && db.DodgeTpRecovery[125] == 0f,
        "dodge TP ratio is narrowed only after reading the system row");
    ReadRules("CREATE TABLE tp_recovery_at(limit_value INTEGER)",
        "INSERT INTO tp_recovery_at VALUES(-1)",
        "CREATE TABLE hp_drain_at(correction_value REAL, limit_value INTEGER)",
        "INSERT INTO hp_drain_at VALUES(1,100),(0,-1)");
    Check(db.TpRecoveryAttenuation.Length == 0, "missing TP rate");
    cache.lifeStealAttenuation = db.LifeStealAttenuation;
    Check(db.LifeStealAttenuation.Length == 2 && db.LifeStealAttenuation[0].limit_value == -1 &&
        (long)BattleUtil.CalcAttenuationForLifeSteal(90, 30) == 10, "sorted tiers with explicit zero");

    var loadResist = typeof(SQLData).GetMethod("LoadResistVariationData", hidden)!.CreateDelegate<Action>(db);
    try { loadResist(); }
    finally { db.CloseDB(); }
    Check(db.ResistVariationData.Count == 0, "missing variation table");
    using (var conn = new SQLiteConnection(path))
    {
        conn.Execute("CREATE TABLE resist_variation_data(resist_variation_id INTEGER, value_1 INTEGER, value_2 INTEGER, value_3 INTEGER, value_4 INTEGER)");
        conn.Execute("INSERT INTO resist_variation_data VALUES(9051,10,20,30,40)");
    }
    try { loadResist(); }
    finally { db.CloseDB(); }
    var serialized = Newtonsoft.Json.JsonConvert.SerializeObject(db.ResistVariationData);
    cache.resistVariationData = Newtonsoft.Json.JsonConvert.DeserializeObject<PCRCaculator.Battle.MasterResistVariationData>(serialized)!;
    Check(cache.resistVariationData.Get(9051).DebuffDecrement.SequenceEqual(new[] { 10, 20, 30, 40 }),
        "cached resistance row rebuilds its four decrements");
    var enemy = new Elements.UnitData(1, default, 1, 1, 1, 1, 0, default, new(), new(), new(), new(), 7, 9051);
    var part = new BasePartsData();
    part.SetDebuffResistId(enemy.ResistVariationId, true);
    for (int i = 1; i <= 4; i++)
        Check(part.GetDebuffResistPercent((UnitCtrl.BuffParamKind)i) == 10 * i, "variation column " + i);
    part.SetDebuffResistId(0, false);
    Check(part.GetDebuffResistPercent((UnitCtrl.BuffParamKind)1) == 0, "no variation");

    ReadRules("DROP TABLE tp_recovery_at", "CREATE TABLE tp_recovery_at(correction_value REAL)",
        "INSERT INTO tp_recovery_at VALUES(1)", "DROP TABLE hp_drain_at",
        "CREATE TABLE hp_drain_at(limit_value INTEGER)", "INSERT INTO hp_drain_at VALUES(-1)");
    Check(db.TpRecoveryAttenuation.Length == 0 && db.LifeStealAttenuation.Length == 0, "missing limit / drain rate");
    Check(!db.NewAllLogBarrierEnabled, "old master without labyrinth settings");
    ReadRules("CREATE TABLE labyrinth_setting(setting_id INTEGER, value INTEGER)",
        "INSERT INTO labyrinth_setting VALUES(9,1)");
    Check(!db.NewAllLogBarrierEnabled, "other labyrinth settings do not change barrier order");
    ReadRules("INSERT INTO labyrinth_setting VALUES(10,0)");
    Check(db.NewAllLogBarrierEnabled, "presence of setting 10 selects the new order even when its value is zero");
    try
    {
        ReadRules("DROP TABLE tp_recovery_at", "CREATE VIEW tp_recovery_at AS SELECT * FROM tp_recovery_at");
        throw new InvalidOperationException("invalid view was treated as missing schema");
    }
    catch (InvalidDataException ex) when (ex.Message.Contains("tp_recovery_at")) { }
}
finally { folder.Delete(true); }

Console.WriteLine("PASS RecoveryPrecisionProbe");

sealed class SourceLogPart : BasePartsData
{
    public readonly List<UnitCtrl> Sources = new();
    public override void SetBuffDebuff(bool _enable, LongWithEx _value, UnitCtrl.BuffParamKind _kind,
        UnitCtrl _source, BattleLogIntreface _battleLog, bool _additional, UnitCtrl _displaySource = null)
    {
        if (_kind != UnitCtrl.BuffParamKind.NUM) Sources.Add(_source);
        base.SetBuffDebuff(_enable, _value, _kind, _source, _battleLog, _additional, _displaySource);
    }
}

sealed class TestSource : IDataBaseManager
{
    public string DataVer => "probe";
    public byte[] ResolveDatabase() => throw new NotSupportedException();
}
