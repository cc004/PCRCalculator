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
        charge.ExecAction(recipient, new BasePartsData { Owner = recipient }, 0, null, new Skill(), 0, null,
            new ValueDictionary { [eValueNumber.VALUE_1] = 3.125, [eValueNumber.VALUE_3] = Math.BitDecrement(3d),
                [eValueNumber.VALUE_4] = 5, [eValueNumber.VALUE_5] = 60 });
        var onDamage = recipient.ChargeEnergyByReceiveDamageDictionary.Values.Single();
        for (int i = 0; i < 4; ++i) onDamage();
        Check((double)recipient.Energy == 9.375d, "exactly three charge-on-hit stacks");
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
