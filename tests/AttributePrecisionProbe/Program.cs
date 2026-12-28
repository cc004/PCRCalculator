using PCRCaculator;
using PCRCaculator.Guild;
using System.Security.Cryptography;
using System.Text;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

var actionLevel = (ActionParameter)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ActionParameter));
actionLevel.SetLevel(16_777_217);
Check((int)typeof(ActionParameter).GetField("_level", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(actionLevel)!
    == 16_777_217, "SetLevel preserves the integer across virtual dispatch");

var baseData = new BaseData(99_999_999, 10000.49, 10000.50, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
Check(baseData.RealHp == 99_999_999 && baseData.dataint[0] == 9_999_999_900L, "initial HP");
baseData = BaseData.Round(baseData);
Check(baseData.dataint[1] == 1_000_000 && baseData.dataint[2] == 1_000_100, "stat midpoint");

baseData.realhp = 99_999_999;
var enemyParameter = new MasterEnemyParameter.EnemyParameter(hp: 5_000_000_000L);
Check(enemyParameter.hp == 5_000_000_000L, "enemy master HP fits Int64");
var talent = new TalentLevelInfo();
talent.SetTotalPoint(5_000_000_001L);
Check(talent.total_point == 5_000_000_001L, "talent total keeps all integer bits");

var panelUnit = new UnitCtrl();
long cap(long value, long buff)
{
    panelUnit.Atk = value;
    panelUnit.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.ATK] = buff;
    return panelUnit.AtkZero;
}
Check(cap(1_900_000_000, 300_000_000) == 2_000_000_000, "upper bound");
Check(cap(2_100_000_000, -200_000_000) == 1_900_000_000, "clamp after adjustments");
Check(cap(-10, 30) == 30, "nonnegative base");
var sword = new EquipmentData(103012, "龙纹剑", 3, new BaseData { Hp = 115 }, new BaseData { Hp = 38.4f });
var armor = new EquipmentData(103311, "armor", 3, new BaseData { Hp = 245 }, new BaseData { Hp = 81.7f });
Check(sword.GetEquipmentData(1).RealHp == 154, "round HP growth up before adding equipment");
Check((sword.GetEquipmentData(3) + armor.GetEquipmentData(3)).RealHp == 722, "round each item separately");
Check(sword.GetEquipmentData(4).RealHp == 231 && sword.GetEquipmentData(0).RealHp == 115, "level bounds");
var fractional = new EquipmentData(0, "fixture", 3, new BaseData { Atk = 1.25f }, new BaseData { Atk = 0.2f });
Check(fractional.GetEquipmentData(3).Atk == 2.25f, "only round the enhancement");

var rarity = new UnitRarityData { rankData = new UnitRankData { datas = new() { new BaseData() } } };
var initial = new BaseData();
initial.dataint[0] = 1025;
rarity.raritydatas.Add(initial);
var bonus = new BaseData();
bonus.dataint[0] = 25;
var growth = new double[17];
growth[1] = 1.004;
growth[5] = growth[6] = growth[7] = 1;
rarity.ratitydatas_rate.Add(growth);
var calc = typeof(UnitRarityData).GetMethod("CalcBaseParameters", BindingFlags.NonPublic | BindingFlags.Instance)!
    .CreateDelegate<Func<int, int, int, BaseData, BaseData>>(rarity);
var panel = calc(1, 198, 2, bonus);
Check(panel.RealHp == 11 && calc(1, 198, 2, null).RealHp == 10, "promotion bonus before rounding");
Check(panel.Atk == 201 && panel.Physical_critical == 200 && panel.Magic_critical == 198 && panel.Dodge == 198,
    "unrounded growth and rank parameter range");

var statOwner = new UnitCtrl();
var rateBattle = new BattleManager();
typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(statOwner, rateBattle);
var maxRate = typeof(BattleManager).GetProperty(nameof(BattleManager.EnergyRecoveryRateMax))!;
statOwner.EnergyRecoveryRate = 16_777_217;
Check(statOwner.EnergyRecoveryRateZero == 16_777_217, "TP recovery rate stays integral");
statOwner.EnergyRecoveryRate = -10;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.ENERGY_RECOVER_RATE] = 30;
Check(statOwner.EnergyRecoveryRateZero == 30, "TP recovery rate clamps the base before buffs");
statOwner.EnergyRecoveryRate = 1_900_000_000;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.ENERGY_RECOVER_RATE] = 300_000_000;
Check(statOwner.EnergyRecoveryRateZero == 2_000_000_000, "TP recovery rate caps the sum");
statOwner.EnergyRecoveryRate = 240;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.ENERGY_RECOVER_RATE] = 60;
maxRate.SetValue(rateBattle, 250);
var ratePart = new BasePartsData { Owner = statOwner };
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(ratePart, 10,
    BuffDebuffAction.eChangeParameterType.CURRENT_VALUE_PERCENTAGE, UnitCtrl.BuffParamKind.ENERGY_RECOVER_RATE, false) == 25,
    "current TP rate percentage reads the battle cap");
statOwner.LimitEnergyRecoveryRateData = new() { Enable = true, Value = Math.BitDecrement(200d) };
Check(statOwner.EnergyRecoveryRateZero == 250 && statOwner.EnergyRecoveryRateZeroWithLimit == 200,
    "only energy gain applies the temporary limit with client rounding");
maxRate.SetValue(rateBattle, 0);
Check(statOwner.EnergyRecoveryRateZeroWithLimit == 0, "zero is a real limit");
maxRate.SetValue(rateBattle, -1);
Check(statOwner.EnergyRecoveryRateZero == 300, "minus one disables the battle limit");

foreach (var propertyName in new[]
{
    nameof(UnitCtrl.WaveHpRecovery), nameof(UnitCtrl.WaveEnergyRecovery),
    nameof(UnitCtrl.PhysicalPenetrate), nameof(UnitCtrl.MagicPenetrate), nameof(UnitCtrl.EnergyReduceRate)
})
{
    var raw = typeof(UnitCtrl).GetProperty(propertyName)!;
    var clamped = typeof(UnitCtrl).GetProperty(propertyName + "Zero")!;
    raw.SetValue(statOwner, -1L);
    Check((long)clamped.GetValue(statOwner)! == 0, propertyName + " lower bound");
    raw.SetValue(statOwner, 16_777_217L);
    Check((long)clamped.GetValue(statOwner)! == 16_777_217, propertyName + " stays integral");
    raw.SetValue(statOwner, 2_000_000_001L);
    Check((long)clamped.GetValue(statOwner)! == 2_000_000_000, propertyName + " upper bound");
}

statOwner.ReceiveCriticalDamageRate = 16_777_217;
Check(statOwner.ReceiveCriticalDamageRateOrMin == 16_777_217, "received critical rate stays integral");
statOwner.ReceiveCriticalDamageRate = 30;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.RECEIVE_CRITICAL_DAMAGE_RATE] = 10;
Check(statOwner.ReceiveCriticalDamageRateOrMin == 60, "received critical rate floors the base before buffs");
statOwner.ReceiveCriticalDamageRate = 1_900_000_000;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.RECEIVE_CRITICAL_DAMAGE_RATE] = 300_000_000;
Check(statOwner.ReceiveCriticalDamageRateOrMin == 2_000_000_000, "received critical rate caps the sum");

statOwner.AdditionalPhysicalAndMagicReceiveDamagePercent = 100;
statOwner.AdditionalPhysicalReceiveDamagePercent = 16_777_017;
statOwner.AdditionalMagicReceiveDamagePercent = 16_777_019;
Check(statOwner.PhysicalReceiveDamagePercentOrMin == 16_777_217d, "received physical percent uses double");
Check(statOwner.MagicReceiveDamagePercentOrMin == 16_777_219d, "received magic percent uses double");
statOwner.AdditionalPhysicalAndMagicReceiveDamagePercent = -200;
statOwner.AdditionalPhysicalReceiveDamagePercent = 50;
statOwner.AdditionalMagicReceiveDamagePercent = 60;
Check(statOwner.PhysicalReceiveDamagePercentOrMin == 0d, "received physical percent floors the sum");
Check(statOwner.MagicReceiveDamagePercentOrMin == 0d, "received magic percent floors the sum");

var startMoveSpeed = typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.StartMoveSpeed))!;
startMoveSpeed.SetValue(statOwner, 500f);
statOwner.MoveSpeed = 100;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.MOVE_SPEED] = -101;
Check(statOwner.MoveSpeedOrMin == 1f, "ordinary movement floors at one after buffs");
statOwner.IsBoss = true;
Check(statOwner.MoveSpeedOrMin == 0f, "boss movement floors at zero");
statOwner.IsBoss = false;
startMoveSpeed.SetValue(statOwner, 0f);
statOwner.MoveSpeed = 0;
Check(statOwner.MoveSpeedOrMin == 0f, "stationary unit floors at zero");
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.MOVE_SPEED] = 90;
Check(statOwner.MoveSpeedOrMin == 90f, "stationary unit retains positive buff");

var ceil = typeof(BaseData).GetMethod("DivideRoundingUp", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<long, long, long>>();
Check(ceil(10100L * (100 + 100), 1_000_000) == 3, "same slot");
Check(2 * ceil(10100L * 100, 1_000_000) == 4, "separate slots");
Check(ceil(-199, 100) == -1, "negative ceiling");

var setup = new TempData { isGuildBattle = true };
var enhanced = new UnitCtrl();
const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
typeof(UnitCtrl).GetField("staticBattleManager", members)!.SetValue(enhanced, new BattleManager { skipping = true });
var enhance = typeof(UnitCtrl).GetMethod("ApplyEnhanceValue", members)!;
var labyrinth = Enum.ToObject(enhance.GetParameters()[4].ParameterType, 2);
typeof(UnitCtrl).GetProperty("StartMaxHP", members)!.SetValue(enhanced, 1001L);
typeof(UnitCtrl).GetProperty("StartHpWithoutPassive", members)!.SetValue(enhanced, 255L);
typeof(UnitCtrl).GetProperty("MaxHp", members)!.SetValue(enhanced, 1001L);
enhance.Invoke(enhanced, new object[] { eParamType.HP, 10000L, true, false, labyrinth });
Check(enhanced.MaxHp == 2002 && enhanced.Hp == 510, "recover the integer just above 509.99999999999994");
enhance.Invoke(enhanced, new object[] { eParamType.HP, 100L, true, false, labyrinth });
Check(enhanced.MaxHp == 2013 && enhanced.Hp == 512, "truncate genuinely fractional HP");

var resolve = typeof(TempData).GetMethod("GetOpeningHp", BindingFlags.NonPublic | BindingFlags.Instance)!
    .CreateDelegate<Func<int, int, BaseData, (long, long, bool)>>(setup);
setup.bossHpOverrides[1] = 0;
Check(resolve(1, 314801, baseData) == (0L, 99_999_999L, true), "explicit zero keeps the boss defeated");
setup.bossHpOverrides[1] = 110_000_000;
Check(resolve(1, 314801, baseData) == (110_000_000L, 110_000_000L, false), "custom maximum");
Check(baseData.RealHp == 99_999_999, "opening overrides leave stats unchanged");

var opening = typeof(GuildManager).GetMethod("DefaultOpeningHp", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<GuildPlayerGroupData, EnemyData, long>>();
var setWhole = typeof(BaseData).GetMethod("SetWholeParameter", BindingFlags.NonPublic | BindingFlags.Instance)!
    .CreateDelegate<Action<BaseData, eParamType, long>>();
var group = new GuildPlayerGroupData { isViolent = false };
setup.SettingData = new GuildSettingData();
setup.SettingData.guildPlayerGroupDatas.Add(group);
var enemy = new EnemyData { unit_id = 314801, baseData = baseData };
foreach (var hp in new[] { 0L, 5_625_000L, 16_777_217L, 99_999_993L, 99_999_999L, 999_999_999L })
{
    setWhole(baseData, eParamType.HP, hp);
    var json = Newtonsoft.Json.JsonConvert.SerializeObject(baseData);
    var restored = Newtonsoft.Json.JsonConvert.DeserializeObject<BaseData>(json)!;
    Check(!json.Contains("CurrentHp") && restored.realhp == 99_999_999 && restored.dataint[0] == hp * 100,
        "save and reload preserve both HP values in the existing fields");
    enemy.baseData = restored;
    var expected = hp == 0 ? baseData.RealHp : hp;
    Check(opening(group, enemy) == expected && resolve(2, 314801, restored).Item1 == expected,
        "default rehearsal restores zero and preserves exact nonzero HP");
}
// Older edits may contain fractional hundredths. Preserve truncation at the opening HP boundary.
enemy.baseData.dataint[0] = 1_677_721_799L;
Check(opening(group, enemy) == 16_777_217, "old current HP truncates independently of the maximum");
group.isViolent = true;
Check(opening(group, enemy) == 49_999_998L, "violent boss uses maximum");
enemy.unit_id = 209000;
Check(opening(group, enemy) == 99_999_999L, "non-boss uses maximum");

var parse = typeof(GuildBossDataEditdr).GetMethod("TryParseCurrentHp", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<ParseHp>();
const long limit = long.MaxValue / 100;
Check(parse("0", out _) && parse(limit.ToString(), out var value) && value == limit, "current HP boundaries");
setWhole(baseData, eParamType.HP, limit);
Check(baseData.dataint[0] == limit * 100 && !parse((limit + 1).ToString(), out _) && !parse("-1", out _)
    && !parse("9223372036854775808", out _) && !parse("", out _), "reject overflow and invalid HP before save");

// Keep the same source bytes across the conversion change. The old cache
// could contain 100,000,000 even when the raw enemy HP was 99,999,999.
{
    var oldManager = MainManager.Instance;
    var manager = MainManager.Instance = new MainManager();
    var owner = new PCRCaculator.UnitData { unitId = 100101 };
    var stats = new UnitRarityData { unitId = owner.unitId, rankData = new UnitRankData() };
    stats.raritydatas.Add(new BaseData { Atk = 1001 });
    stats.ratitydatas_rate.Add(new double[17]);
    manager.UnitStoryEffectDic[owner.unitId] = new();
    var equip = new PCRCaculator.SQL.ex_equipment_data
    {
        rarity = 5, default_atk = 100, max_atk = 500, levelMax = 5,
        status = { [eParamType.ATK] = new[] { 50, 100 } }
    };
    manager.UnitExEquips[owner.unitId] = new[] { new Dictionary<int, PCRCaculator.SQL.ex_equipment_data> { [1] = equip } };
    owner.exEquip[0] = 1;
    owner.exEquipLevel[0] = 5;
    owner.exEquipSubs[0] = new[] { 0, 0, 0, 1 };
    Check(stats.GetBaseData(owner).Atk == 1027, "five-star default plus substats before rounding");
    equip.rarity = 4;
    Check(stats.GetBaseData(owner).Atk == 1052, "ordinary EX growth ignores substats");
    MainManager.Instance = oldManager;
}

var file = Path.GetTempFileName();
try
{
    string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    byte[] raw = Encoding.UTF8.GetBytes("99999999");
    File.WriteAllBytes(file, raw);
    var sources = new[] { new DatabaseSourceDescriptor("cn", "probe", file) };
    var previous = Hash(Encoding.UTF8.GetBytes($"cn|probe|{raw.Length}|{Hash(raw)}\n"));
    Check(DatabaseCacheContract.TryComputeSourceFingerprint(sources, out var current, out _) && current != previous,
        "pre-conversion cache must miss");
    Check(DatabaseCacheContract.TryComputeSourceFingerprint(sources, out var repeat, out _) && repeat == current,
        "same conversion and database must reuse cache identity");
}
finally { File.Delete(file); }

EnhancementExpansionCheck.Run();
RequestEnhancementCheck.Run();
var mergePassive = typeof(UnitCtrl).GetMethod("addPassiveValue", BindingFlags.Instance | BindingFlags.NonPublic)!
    .CreateDelegate<Func<Dictionary<eParamType, PassiveActionValue>, Dictionary<eParamType, PassiveActionValue>,
        Dictionary<eParamType, PassiveActionValue>>>(statOwner);
var calculatePassive = typeof(UnitCtrl).GetMethod("calculatePassiveSkillValue", BindingFlags.Instance | BindingFlags.NonPublic)!
    .CreateDelegate<Func<double, KeyValuePair<eParamType, PassiveActionValue>, long>>(statOwner);
var initialPassive = new Dictionary<eParamType, PassiveActionValue> { [eParamType.ATK] = new() { Value = 16_777_216 } };
var combined = mergePassive(initialPassive, new() { [eParamType.ATK] = new() { Value = 1, Percentage = 1.5 } });
Check(combined[eParamType.ATK].Value == 16_777_217 && initialPassive[eParamType.ATK].Value == 16_777_216, "passive merge precision");
Check(calculatePassive(10, combined.Single()) == 16_777_228, "passive rounds up after both bonuses");
Check(calculatePassive(0, new(eParamType.ATK, new() { Value = -1.2 })) == -1, "negative passive ceiling");

Console.WriteLine("PASS AttributePrecisionProbe");

delegate bool ParseHp(string text, out long hp);
