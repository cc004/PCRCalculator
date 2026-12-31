using System.Reflection;
using Elements;
using Elements.Utility;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

void CheckEnergyOnHit()
{
    var savedBattle = BattleManager.Instance;
    var savedMain = PCRCaculator.MainManager.Instance;
    try
    {
        var battle = new BattleManager { skipping = true };
        BattleManager.Instance = battle;
        PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
        typeof(PCRCaculator.MainManager).GetField("playerSetting", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(PCRCaculator.MainManager.Instance, new PCRCaculator.PlayerSetting());
        var turns = new CoroutineManager();
        turns.Init(new());
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
        var recipient = new UnitCtrl { IsOther = true };
        new UnityEngine.GameObject().AddComponent(recipient);
        recipient.Awake();
        typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(recipient, battle);
        var charge = (ChargeEnergyByDamage)System.Runtime.CompilerServices.RuntimeHelpers
            .GetUninitializedObject(typeof(ChargeEnergyByDamage));
        charge.SkipAppendIsAlreadyExeced = true;
        charge.ActionDetail1 = 1;
        DoubleWithEx roll = typeof(DoubleWithEx).IsValueType ? 0d : DoubleWithEx.Binomial(.5d, false, "rnd:0:499", 0);
        charge.ExecAction(recipient, new BasePartsData { Owner = recipient }, 0, null, new Skill(), 0, null,
            new ValueDictionary { [eValueNumber.VALUE_1] = 3.125d + roll * .25d, [eValueNumber.VALUE_3] = Math.BitDecrement(3d),
                [eValueNumber.VALUE_4] = 5, [eValueNumber.VALUE_5] = 60 });
        var onDamage = recipient.ChargeEnergyByReceiveDamageDictionary.Values.Single();
        for (int i = 0; i < 4; ++i) onDamage();
        Check((double)recipient.Energy == 9.375d, "exactly three charge-on-hit stacks");
        for (int seed = 201; seed <= 232; seed++)
        {
            DoubleWithEx.SetState(seed);
            Check(recipient.Energy.Emulate(seed) == 9.375d + roll.Emulate(seed) * .75d, "charge-on-hit retains its input");
        }
        var visibility = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var advance = typeof(UnitCtrl).GetMethod("UpdateEnergyHealCombo", visibility)!.CreateDelegate<Action<float>>(recipient);
        var combo = typeof(UnitCtrl).GetField("energyHealComboCount", visibility)!;
        advance(1f);
        for (int i = 1; i <= 7; i++)
        {
            advance(1f + .45f);
            Check((int)combo.GetValue(recipient)! == i % 7, "energy effect combo wraps at seven");
        }
        advance(1.5f);
        advance(MathF.BitIncrement(1.5f + .45f));
        Check((int)combo.GetValue(recipient)! == 0, "energy effect resets strictly after the Single deadline");
        var settings = PCRCaculator.MainManager.Instance.PlayerSetting;
        settings.BattleSettingDamageNumSizeType = BattleDefine.eDamageNumSizeType.PERCENT_50;
        settings.BattleSettingHealNumSizeType = BattleDefine.eDamageNumSizeType.PERCENT_75;
        settings.BattleSettingDamageNumEnableTypeUb = BattleDefine.eDamageNumEnableType.HEAL_ONLY;
        Check(BattleEffectUtility.GetDamageNumEffectSize(false, eBattleCategory.CLAN_BATTLE) == 50 &&
              BattleEffectUtility.GetHealNumEffectSize(false, eBattleCategory.CLAN_BATTLE) == 75,
            "TP loss and gain use independent percentages");
        Check(BattleEffectUtility.GetDamageNumEffectSize(true, eBattleCategory.CLAN_BATTLE) == 0 &&
              BattleEffectUtility.GetHealNumEffectSize(true, eBattleCategory.CLAN_BATTLE) == 75,
            "UB can hide only damage numbers");
        settings.BattleSettingDamageNumEnableTypeNormal = BattleDefine.eDamageNumEnableType.DAMAGE_ONLY;
        Check(BattleEffectUtility.GetHealNumEffectSize(false, eBattleCategory.CLAN_BATTLE) == 0 &&
              BattleEffectUtility.GetHealNumEffectSize(false, eBattleCategory.STORY) == 100,
            "story bypasses hidden healing numbers");
        battle.skipping = false;
        double energyAtDisplay = 0;
        recipient.ChargeEnergy(eSetEnergyType.BY_CHANGE_ENERGY, 1.25d, _source: recipient,
            _useRecoveryRate: false, action: _ => energyAtDisplay = (double)recipient.Energy);
        Check(energyAtDisplay == 10.625d, "TP is committed before the number effect");
    }
    finally
    {
        BattleManager.Instance = savedBattle;
        PCRCaculator.MainManager.Instance = savedMain;
    }
}
CheckEnergyOnHit();

var clamp = typeof(BattleUtil).GetMethod("ClampEnergy", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<double, double, double>>();
Check(!BattleUtil.Approximately(1001d, 1000d) && BattleUtil.LessThanOrApproximately(1000d, 1001d), "target vs readiness");
var received = typeof(BattleUtil).GetMethod("DamageEnergy", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<DoubleWithEx, double, DoubleWithEx>>();
Check((double)received(1.0029d, .5d) == .50145d, "unrounded damage gain");
Check((double)received(0d, double.PositiveInfinity) == 0d, "virtual enemy with no damage");
if (!typeof(DoubleWithEx).IsValueType)
{
    var hit = DoubleWithEx.Binomial(.5d, false, "rnd:0:499", 0);
    var amount = received(hit, double.PositiveInfinity);
    for (int seed = 401; seed <= 432; seed++)
    {
        DoubleWithEx.SetState(seed);
        Check(amount.Emulate(seed) == (hit.Emulate(seed) == 0d ? 0d : int.MaxValue / 1000d), "virtual damage TP tests each roll");
    }
}
double virtualGain = received(1d, double.PositiveInfinity);
Check(double.IsFinite(virtualGain) && clamp(virtualGain, 1000d) == 1000d &&
    virtualGain * 0d == 0d, "virtual enemy with a disabled or ordinary gain");

var beforeAction = BattleManager.Instance;
try
{
    var target = new UnitCtrl();
    var battle = BattleManager.Instance = new BattleManager { skipping = true };
    var turns = new CoroutineManager();
    turns.Init(new());
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
    typeof(BattleManager).GetProperty("GameState")!.SetValue(battle, eBattleGameState.PLAY);
    typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, battle);
    target.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.MAGIC_DODGE, new());
    var dodge = new NoDamageAction { ActionDetail1 = 8, ActionType = eActionType.NO_DAMAGE, SkipAppendIsAlreadyExeced = true };
    dodge.Initialize();
    dodge.ActionEffectList = new();
    dodge.ExecAction(target, new BasePartsData { Owner = target }, 0, null, new Skill(), 0, null,
        new ValueDictionary { [eValueNumber.VALUE_1] = 10, [eValueNumber.VALUE_3] = 0 }, _ => { });
    Check(target.IsAbnormalState(UnitCtrl.eAbnormalState.MAGIC_DODGE) &&
        !target.IsAbnormalState(UnitCtrl.eAbnormalState.PHYSICS_DODGE), "apply magic dodge through action 21/8");
}
finally { BattleManager.Instance = beforeAction; }

Check(clamp(998.998d + received(1.002d, 1d), 1000d) == 1000d, "full after damage");
Check(clamp(998.998d + 1002 / 1000f, 1000d) == 999.999d, "float counterexample");
Check(clamp(received(1.0009d, 1d) * 1.5d, 1000d) == 1.501d, "multiply before truncation");
Check(BattleUtil.LessThanOrApproximately(1000d, 999.9999999999997) && !BattleUtil.LessThanOrApproximately(1000d, 999.999), "UB comparison");
Check(clamp(999.5d, 1000d) == 999.5d, "real deficit");

{
    var routines = new CoroutineManager();
    routines.Init(new());
    var areaBattle = new BattleManager { skipping = true };
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(areaBattle, routines);
    var owner = new UnitCtrl { PlayingNoCutinMotion = true };
    typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.Instance | BindingFlags.NonPublic)!
        .SetValue(owner, areaBattle);
    var timer = new ContinuousAttackNearByAction.ContinuousAttackNearByData
    {
        Enable = true, ReleaseType = ContinuousAttackNearByAction.eReleaseType.TIMER,
        Timer = owner.DeltaTimeForPause
    };
    owner.StartCountinuousAttackNearByAttack(timer);
    routines._Update();
    routines._Update();
    Check(timer.Timer == 0f && timer.Enable, "nearby attack survives exact zero");
    routines._Update();
    Check(!timer.Enable, "nearby attack expires below zero");

    var action = (ContinuousAttackNearByAction)System.Runtime.CompilerServices.RuntimeHelpers
        .GetUninitializedObject(typeof(ContinuousAttackNearByAction));
    typeof(ActionParameter).GetField("staticBattleManager", BindingFlags.Instance | BindingFlags.NonPublic)!
        .SetValue(action, areaBattle);
    action.ActionDetail1 = (int)ContinuousAttackNearByAction.eReleaseType.ENERGY;
    action.ExecAction(owner, new BasePartsData { Owner = owner }, 0, null, new Skill(), 0, null, new ValueDictionary
    {
        [eValueNumber.VALUE_1] = 0, [eValueNumber.VALUE_2] = 0,
        [eValueNumber.VALUE_4] = 0, [eValueNumber.VALUE_6] = 0
    });
    Check(owner.GetIsReduceEnergy(), "nearby energy attack starts on the target owner");
    owner.IsDead = true;
    routines._Update();
    Check(!owner.GetIsReduceEnergy(), "death releases energy drain");
}

void CheckInfinityHp(BattleManager battle, UnitCtrl caster, UnitCtrl boss)
{
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    var request = new BattleSimulationRequest
    {
        TrialBattleInfinityHpActiveQuestIds = new[] { 90110001 }, TrialClanBattleInfinityHpModeKey = 90110001,
        SekaiCurrentBossHp = 0
    };
    var copy = request.DeepClone();
    request.TrialBattleInfinityHpActiveQuestIds[0] = 0;
    var data = new TempData
    {
        EventStage = new() { TrialQuestId = 90110001, Category = eBattleCategory.TRIAL_BATTLE },
        TrialBattleInfinityHpActiveQuestIds = copy.TrialBattleInfinityHpActiveQuestIds,
        TrialClanBattleInfinityHpModeKey = copy.TrialClanBattleInfinityHpModeKey,
        SekaiCurrentBossHp = copy.SekaiCurrentBossHp
    };
    typeof(BattleManager).GetField("tempData", hidden)!.SetValue(battle, data);
    MyGameCtrl.Instance.tempData = data;
    // Probability events resolve the attacker's current skill when a non-boss takes damage.
    var skill = new Skill { SkillId = 2, SkillName = "Ratio damage" };
    caster.CurrentSkillId = skill.SkillId;
    caster.unitActionController = new UnitActionController { Owner = caster };
    typeof(UnitActionController).GetProperty(nameof(UnitActionController.skillDictionary))!
        .SetValue(caster.unitActionController, new Dictionary<int, Skill> { [skill.SkillId] = skill });
    void SetMode(eBattleCategory mode) => typeof(BattleManager).GetProperty("BattleCategory")!.SetValue(battle, mode);
    void Hit(UnitCtrl target, bool ignoreHp)
    {
        long old = (long)target.Hp;
        long delivered = 0;
        long amount = target.SetDamage(new DamageData
        {
            Source = caster, Target = target.DummyPartsData, ActionType = eActionType.RATIO_DAMAGE,
            Damage = 100, IgnoreDef = true, IgnoreLogBarrier = true
        }, false, 0, _skill: skill, _onDamageHit: damage => delivered = (long)damage);
        Check(delivered == 100 && amount == 100 && (long)target.Hp == (ignoreHp ? old : old - 100),
            $"damage vs HP for {battle.BattleCategory}, boss={target.IsBoss}, amount={amount}, hp={target.Hp}");
    }

    SetMode(eBattleCategory.TRIAL_BATTLE);
    Hit(boss, true);
    Hit(caster, false);
    data.EventStage.TrialQuestId++;
    Hit(boss, false);
    SetMode(eBattleCategory.TRIAL_CLAN_BATTLE);
    Hit(boss, true);
    data.TrialClanBattleInfinityHpModeKey++;
    Hit(boss, false);
    SetMode(eBattleCategory.CLAN_BATTLE);
    Check(!battle.IsBossInfinityHpBattle(), "regular battle never uses trial switches");
    Hit(boss, false);

    SetMode(eBattleCategory.GLOBAL_RAID);
    data.EventStage = new() { Category = eBattleCategory.GLOBAL_RAID, WaveGroupId = 800100201 };
    var opening = typeof(TempData).GetMethod("GetOpeningHp", hidden)!
        .CreateDelegate<Func<int, int, PCRCaculator.BaseData, (long, long, bool)>>(data);
    const long max = 2_500_000_000_000L;
    var panel = new PCRCaculator.BaseData { realhp = max };
    Check(opening(800100201, 307100, panel) == (1L, max, false), "defeated global boss starts alive at one");
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(boss, (LongWithEx)1L);
    Hit(boss, true);
    data.SekaiCurrentBossHp = null;
    Check(!battle.IsBossInfinityHpMode(), "missing raid progress must not imply defeat");
    data.SekaiCurrentBossHp = 4_294_967_296L;
    Check(opening(800100201, 307100, panel) == (4_294_967_296L, max, false), "global HP uses the full signed value");
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(boss, (LongWithEx)4_294_967_296L);
    Hit(boss, false);
}

void CheckAbsorber()
{
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    var before = BattleManager.Instance;
    var main = PCRCaculator.MainManager.Instance;
    var guild = PCRCaculator.Guild.GuildCalculator.Instance;
    var game = MyGameCtrl.Instance;
    try
    {
        PCRCaculator.Guild.GuildCalculator.Instance = new PCRCaculator.Guild.GuildCalculator();
        var data = new TempData
        {
            waveGroupId = 610042004,
            ShieldEffectList = new()
            {
                new() { StartValue = 100f, AbsorberValue = 50 },
                new() { StartValue = 50f, AbsorberValue = 17 }
            }
        };
        MyGameCtrl.Instance = new MyGameCtrl { tempData = data };
        var db = PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
        typeof(PCRCaculator.MainManager).GetField("playerSetting", hidden)!.SetValue(db, new PCRCaculator.PlayerSetting());
        db.databaseCache.HatsuneSpecialBattleDic = new()
        {
            [data.waveGroupId] = new() { wave_group_id = data.waveGroupId, purpose_type = 5, purpose_count = 100 }
        };
        var battle = BattleManager.Instance = new BattleManager { skipping = true };
        typeof(BattleManager).GetProperty("battleResult")!.SetValue(battle, eBattleResult.INVALID_VALUE);
        var routines = new CoroutineManager();
        routines.Init(new());
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl>());
        typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
        var init = typeof(BattleManager).GetMethod("InitializeAbsorber", hidden)!.CreateDelegate<Action<TempData>>(battle);
        init(data);
        Check(battle.GetPurpose() == eSpecialBattlePurpose.ABSORBER && battle.AbsorberValue == 50, "initial shield");
        const long hp = 30_000_000_000L;
        UnitCtrl CreateUnit(bool boss)
        {
            var u = new UnitCtrl { IsOther = boss, PlayingNoCutinMotion = true };
            new UnityEngine.GameObject().AddComponent(u);
            u.Awake();
            u.CurrentState = UnitCtrl.ActionState.ATK;
            u.IsBoss = boss;
            u.Atk = 0;
            u.DummyPartsData = new BasePartsData { Owner = u };
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(u, battle);
            typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(u, hp);
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(u, (LongWithEx)hp);
            return u;
        }
        var caster = CreateUnit(false);
        var boss = CreateUnit(true);
        init(new TempData { waveGroupId = data.waveGroupId });
        var prefab = new UnityEngine.GameObject();
        var shield = prefab.AddComponent<SpBattleShieldEffect>();
        typeof(SpBattleShieldEffect).GetField("shieldEffectList", hidden)!.SetValue(shield, data.ShieldEffectList);
        var right = new UnityEngine.GameObject();
        var rightShield = right.AddComponent<SpBattleShieldEffect>();
        typeof(SpBattleShieldEffect).GetField("shieldEffectList", hidden)!.SetValue(rightShield,
            new List<SpBattleShieldEffect.ShieldEffectData> { new() { StartValue = 100f, AbsorberValue = 17 } });
        boss.IsLeftDir = true;
        typeof(UnitCtrl).GetField("gameStartEffects", hidden)!.SetValue(boss,
            new List<PrefabWithTime>
            {
                new() { Prefab = prefab, PrefabLeft = prefab, EffectDifficlty = PrefabWithTime.eEffectDifficulty.HARD },
                new() { Prefab = new UnityEngine.GameObject(), PrefabLeft = prefab },
                new() { Prefab = prefab, PrefabLeft = prefab, Time = float.NaN },
                new() { Prefab = right, PrefabLeft = prefab, Time = boss.DeltaTimeForPause }
            });
        var start = (System.Collections.IEnumerator)typeof(UnitCtrl).GetMethod("CreateGameStartShield", hidden)!.Invoke(boss, null)!;
        Check(start.MoveNext() && battle.AbsorberValue == 0, "filter difficulty and default shield before checking facing and strict Single time");
        Check(start.MoveNext() && battle.AbsorberValue == 50 && battle.SpBattleShieldEffect != shield,
            "game start uses the facing prefab and a per-battle shield without request data");
        Check(!start.MoveNext(), "stop once the last shield has been created");
        battle.UnitList = new() { caster };
        battle.EnemyList = new() { boss };
        const long wide = 4_294_967_297L;
        var nearby = new ContinuousAttackNearByAction.ContinuousAttackNearByData
        {
            Enable = true, ReleaseType = ContinuousAttackNearByAction.eReleaseType.TIMER, Timer = 2f,
            BaseDamage = 103, AttackEfficiency = 0, Size = 50f, AbsorberValue = battle.AbsorberValue, Skill = new Skill()
        };
        caster.StartCountinuousAttackNearByAttack(nearby);
        for (int i = 0; i < 80 && battle.CurrentEnemyPoint == 0; ++i) routines._Update();
        Check(battle.CurrentEnemyPoint == 50 && battle.AbsorberValue == 17 && nearby.AbsorberValue == 0,
            $"action 31 uses its snapshot and switches shield at equality ({battle.CurrentEnemyPoint}, {battle.AbsorberValue})");
        Check(hp - (long)boss.Hp == 53, "action 31 applies only damage exceeding the snapshot");
        long received = 0;
        boss.SetDamage(new DamageData { Source = caster, Target = boss.DummyPartsData, Damage = wide + 17,
            OverrideDamageLimit = wide + 17, ActionType = eActionType.CONTINUOUS_ATTACK_NEARBY,
            DamageType = DamageData.eDamageType.NONE, IgnoreDef = true, IgnoreLogBarrier = true,
            ExecAbsorber = amount => { received = amount; return amount - 17; } }, false, 0, _skill: new Skill());
        Check(received == wide + 17 && hp - (long)boss.Hp == 53 + wide,
            $"Int64 input and output on the action 31 callback ({received}, {hp - (long)boss.Hp})");
        var skill = new Skill { AbsorberValue = wide };
        boss.SetDamage(new DamageData { Source = caster, Target = boss.DummyPartsData, Damage = wide + 3, OverrideDamageLimit = wide + 3,
            ActionType = eActionType.RATIO_DAMAGE, IgnoreDef = true, IgnoreLogBarrier = true }, false, 0, _skill: skill);
        Check(hp - (long)boss.Hp == 53 + wide + 3 && skill.AbsorberValue == 0, "subtract Int64 shield from Double damage");
        Check(battle.CurrentEnemyPoint == 100 && battle.AbsorberValue == 0, "points capped and depleted shield disabled");
        data.ShieldEffectList[1].StartValue = 60f;
        init(data);
        battle.SubstructEnemyPoint(40);
        Check(battle.AbsorberValue == 50, "ceil(60f / 100f * 100f) is 61 in Single");
        battle.SubstructEnemyPoint(1);
        Check(battle.AbsorberValue == 17, "59 percent crosses the 60 percent shield boundary");
        init(new TempData());
        Check(battle.GetPurpose() == eSpecialBattlePurpose.INVALID_VALUE && battle.AbsorberValue == 0 &&
              battle.CurrentEnemyPoint == 0, "ordinary wave drops the previous shield");
        CheckInfinityHp(battle, caster, boss);
    }
    finally
    {
        BattleManager.Instance = before;
        PCRCaculator.MainManager.Instance = main;
        PCRCaculator.Guild.GuildCalculator.Instance = guild;
        MyGameCtrl.Instance = game;
    }
}
CheckAbsorber();

// Check the actual setter used by both costs and gains, including a carry at the cap.
var unit = new UnitCtrl();
typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.Instance | BindingFlags.NonPublic)!
    .SetValue(unit, new BattleManager { skipping = true });
var energy = typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Energy))!;
void Set(double value) => energy.SetValue(unit, (DoubleWithEx)value);
Set(-.001d);
Check(unit.Energy == 0d, "clamp a drain before per-mille rounding");
Set(108.89999999999999d);
Check(unit.Energy == 108.9d, "per-mille near-integer carry");
Set(999.9994d);
Check(unit.Energy == 999.999d && !BattleUtil.LessThanOrApproximately(1000d, unit.Energy), "true deficit cannot fire UB");
Set(unit.Energy + .001d);
Check(unit.Energy == 1000d && BattleUtil.LessThanOrApproximately(1000d, unit.Energy), "last milli-TP makes UB ready");
Set(1000.01d);
Check(unit.Energy == 1000d, "clamp at maximum");
Check(clamp(100.9d, 70.2509d) == 70.25d, "clamp before truncation");

var manager = new BattleManager();
Check(manager.EnergyGainValieSkillFront == 90 && manager.EnergyGainValieSkillMiddle == 90 &&
      manager.EnergyGainValieSkillBack == 90 && manager.EnergyStackValueDefeat == 200, "default action and kill TP");
const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
typeof(BattleManager).GetField("energyGainValueSkillMiddle", hidden)!.SetValue(manager, 90.000001d);
typeof(BattleManager).GetField("energyStackValueDefeat", hidden)!.SetValue(manager, 200.000001d);
var stack = typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.SkillStackVal))!;
stack.SetValue(unit, manager.EnergyGainValieSkillMiddle);
Check(unit.SkillStackVal == 90.000001d && manager.EnergyStackValueDefeat == 200.000001d, "no Single narrowing on TP");

Console.WriteLine("PASS EnergyPrecisionProbe");
