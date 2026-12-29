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
double[] Raw(params (eParamType type, double value)[] entries)
{
    var values = new double[17];
    foreach (var (type, value) in entries) values[(int)type - 1] = value;
    return values;
}
var sword = new EquipmentData(103012, "龙纹剑", 3, new BaseData { Hp = 115 }, Raw((eParamType.HP, 38.4)));
var armor = new EquipmentData(103311, "armor", 3, new BaseData { Hp = 245 }, Raw((eParamType.HP, 81.7)));
Check(sword.GetEquipmentData(1).RealHp == 154, "round HP growth up before adding equipment");
Check((sword.GetEquipmentData(3) + armor.GetEquipmentData(3)).RealHp == 722, "round each item separately");
Check(sword.GetEquipmentData(4).RealHp == 231 && sword.GetEquipmentData(0).RealHp == 115, "level bounds");
var fractional = new EquipmentData(0, "fixture", 3, new BaseData { Atk = 1.25f },
    Raw((eParamType.ATK, 0.2), (eParamType.DEF, 0.334)));
Check(fractional.GetEquipmentData(3).Atk == 2.25f, "only round the enhancement");
Check(fractional.GetEquipmentData(3).Def == 2f, "enhancement growth keeps the master value beyond hundredths");

{
    var rates = new PCRCaculator.SQL.unique_equip_enhance_rate[]
    {
        new()
        {
            min_lv = 5, max_lv = -1, hp = 1, legacyGrowth = Raw((eParamType.HP, 2.3)),
            baseData = new PCRCaculator.SQL.unique_equipment_data { hp = 100 }
        }
    };
    rates = Newtonsoft.Json.JsonConvert.DeserializeObject<PCRCaculator.SQL.unique_equip_enhance_rate[]>(
        Newtonsoft.Json.JsonConvert.SerializeObject(rates))!;
    Check(rates.CalcUniqueValue(3).RealHp == 105 && rates.CalcUniqueValue(0).RealHp == 98,
        "below every segment, use the legacy table offset by one level");
    Check(rates.CalcUniqueValue(4).RealHp == 100 && rates.CalcUniqueValue(6).RealHp == 102,
        "a segment already applies one level before its first level");
}

{
    var legacy = new PCRCaculator.SQL.unique_equipment_enhance_rate { equipment_id = 1, def = 0.334 };
    var combine = typeof(PCRCaculator.SQL.SQLData).GetMethod("Combine", BindingFlags.NonPublic | BindingFlags.Instance)!;
    var rates = ((IEnumerable<PCRCaculator.SQL.unique_equip_enhance_rate>)combine.Invoke(
        PCRCaculator.SQL.SQLData.OpenDB(null), new object[] { Array.Empty<PCRCaculator.SQL.unique_equip_enhance_rate>(), new[] { legacy } })!).ToArray();
    rates[0].baseData = new PCRCaculator.SQL.unique_equipment_data { def = 100 };
    Check(rates.CalcUniqueValue(4).Def == 102, "legacy-only rate uses level minus one and its raw value");
    rates = Newtonsoft.Json.JsonConvert.DeserializeObject<PCRCaculator.SQL.unique_equip_enhance_rate[]>(
        Newtonsoft.Json.JsonConvert.SerializeObject(rates))!;
    Check(rates.CalcUniqueValue(4).Def == 102, "legacy-only rate survives cache round trip");
}

{
    var oldManager = MainManager.Instance;
    var manager = MainManager.Instance = new MainManager();
    var unit = new PCRCaculator.UnitData { unitId = 102801 };
    var stats = new UnitRarityData { unitId = unit.unitId, rankData = new UnitRankData() };
    manager.UnitStoryEffectDic[unit.unitId] = new();
    stats.rankData.rankEquipments.Add(new[] { 1, 2, 0, 0, 0, 0 });
    stats.raritydatas.Add(new double[17]);
    stats.ratitydatas_rate.Add(new double[17]);
    var row = new PCRCaculator.SQL.equipment_data { def = 10.499 };
    var item = new EquipmentData(1, "base", 3, row.GetBaseData(), new double[17]) { rawBase = row.GetRawValues() };
    manager.EquipmentDic[1] = Newtonsoft.Json.JsonConvert.DeserializeObject<EquipmentData>(
        Newtonsoft.Json.JsonConvert.SerializeObject(item))!;
    unit.equipLevel[0] = 0;
    Check(stats.GetBaseData(unit).Def == 10 && stats.GetBaseDataForEnergyCalc(unit).Def == 10 &&
        stats.GetBonusData(unit).Def == 10, "ordinary base stats keep precision in all three equipment paths");
    manager.EquipmentDic[2] = new EquipmentData(2, "second", 3, new BaseData(), new double[17])
        { rawBase = Raw((eParamType.DEF, 0.002)) };
    unit.equipLevel[1] = 0;
    Check(stats.GetBaseData(unit).Def == 11 && stats.GetBaseDataForEnergyCalc(unit).Def == 11,
        "round ordinary base stats only after summing slots");
    MainManager.Instance = oldManager;
}

var rarity = new UnitRarityData { rankData = new UnitRankData { datas = new() { Raw((eParamType.DEF, 0.25)) } } };
rarity.raritydatas.Add(Raw((eParamType.HP, 10.25), (eParamType.DEF, 10.246), (eParamType.MAGIC_DEF, 10.246)));
var bonus = Raw((eParamType.HP, 0.25), (eParamType.MAGIC_DEF, 0.25));
var growth = new double[17];
growth[1] = 1.004;
growth[5] = growth[6] = growth[7] = 1;
rarity.ratitydatas_rate.Add(growth);
var calc = typeof(UnitRarityData).GetMethod("CalcBaseParameters", BindingFlags.NonPublic | BindingFlags.Instance)!
    .CreateDelegate<Func<int, int, int, double[], BaseData>>(rarity);
var panel = calc(1, 198, 2, bonus);
Check(panel.RealHp == 11 && calc(1, 198, 2, null).RealHp == 10, "promotion bonus before rounding");
Check(panel.Atk == 201 && panel.Physical_critical == 200 && panel.Magic_critical == 198 && panel.Dodge == 198,
    "unrounded growth and rank parameter range");
Check(panel.Def == 10 && panel.Magic_def == 10, "initial, promotion and bonus values are summed before any rounding");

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

{
    var oldManager = MainManager.Instance;
    var manager = MainManager.Instance = new MainManager();
    for (int i = 1; i <= 3; i++) manager.UnitRarityDic[i] = new UnitRarityData();
    manager.LabyrinthRelicDic[1] = new() { effect_group_id = 1 };
    manager.LabyrinthRelicEffectGroupDic[1] = new() { effect_id_1 = 1 };
    var effect = manager.LabyrinthRelicEffectDic[1] = new()
        { effect_type = 14, effect_value_1 = 2, effect_value_2 = 100, effect_value_4 = 5 };
    var request = new BattleSimulationRequest();
    var team = new List<PCRCaculator.UnitData> { new() };
    var resolveOwned = typeof(BattleSimulationRequest).GetMethod("GetLabyrinthOwnedUnits",
        BindingFlags.NonPublic | BindingFlags.Instance)!;
    long Attack(int source)
    {
        effect.effect_value_3 = source;
        var owned = (List<PCRCaculator.UnitData>)resolveOwned.Invoke(request, new object[] { team })!;
        return LabyrinthRelicTempData.Instance.CreatePassiveParameterDictionary(new[] { 1 }, owned, 0)[eParamType.ATK];
    }
    Check(Attack(1) == 100, "no roster or counts falls back to the party");
    request.LabyrinthOwnedUnitsCount = 3;
    request.LabyrinthOwnedUnitRoleCounts = new() { [3] = 2 };
    request.LabyrinthOwnedUnitTalentCounts = new() { [2] = 1 };
    Check(Attack(1) == 300 && Attack(13) == 200 && Attack(22) == 100, "use all owned units for relics");
    request.LabyrinthOwnedUnitIds = new() { 1, 1, 2, 0 };
    Check(Attack(1) == 200, "distinct positive IDs take priority");
    MainManager.Instance = oldManager;
}

statOwner.ReceiveCriticalDamageRate = 16_777_217;
Check(statOwner.ReceiveCriticalDamageRateOrMin == 16_777_217, "received critical rate stays integral");
statOwner.ReceiveCriticalDamageRate = 30;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.RECEIVE_CRITICAL_DAMAGE_RATE] = 10;
Check(statOwner.ReceiveCriticalDamageRateOrMin == 60, "received critical rate floors the base before buffs");
statOwner.ReceiveCriticalDamageRate = 1_900_000_000;
statOwner.AdditionalBuffDictionary[UnitCtrl.BuffParamKind.RECEIVE_CRITICAL_DAMAGE_RATE] = 300_000_000;
Check(statOwner.ReceiveCriticalDamageRateOrMin == 2_000_000_000, "received critical rate caps the sum");

{
    var oldManager = MainManager.Instance;
    var manager = MainManager.Instance = new MainManager();
    manager.LabyrinthEnhanceNodeDic[1] = new() { effect_id = 1 };
    manager.LabyrinthEnhanceNodeDic[2] = new() { effect_id = 2 };
    manager.LabyrinthEnhanceDataDic[1] = new() { effect_type = 1, effect_value_1 = 2, effect_value_2 = int.MaxValue };
    manager.LabyrinthEnhanceDataDic[2] = new() { effect_type = 1, effect_value_1 = 2, effect_value_2 = 1 };
    var nodes = LabyrinthEnhanceTempData.Instance.CreateBuffParameterDictionary(new[] { 1, 2 });
    Check(nodes[eParamType.ATK] == int.MinValue, "aggregate maze nodes in Int32 before widening");
    manager.LabyrinthRelicDic[1] = new() { effect_group_id = 1 };
    manager.LabyrinthRelicEffectGroupDic[1] = new() { effect_id_1 = 1 };
    manager.LabyrinthRelicEffectDic[1] = new()
        { effect_type = 14, effect_value_1 = 2, effect_value_2 = int.MaxValue, effect_value_3 = 30, effect_value_4 = 2 };
    var relics = LabyrinthRelicTempData.Instance.CreatePassiveParameterDictionary(new[] { 1 }, null, 3);
    Check(relics[eParamType.ATK] == -2, "apply relic cap before Int32 multiplication");
    MainManager.Instance = oldManager;
}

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
    stats.raritydatas.Add(Raw((eParamType.ATK, 1001)));
    stats.ratitydatas_rate.Add(new double[17]);
    manager.UnitStoryEffectDic[owner.unitId] = new();
    var equip = new PCRCaculator.SQL.ex_equipment_data
    {
        rarity = 5, default_atk = 100, max_atk = 500, levelMax = 5, enhanceRecordCount = 5,
        status = { [eParamType.ATK] = new[] { 50, 100 } }
    };
    manager.UnitExEquips[owner.unitId] = new[] { new Dictionary<int, PCRCaculator.SQL.ex_equipment_data> { [1] = equip } };
    owner.exEquip[0] = 1;
    owner.exEquipLevel[0] = 5;
    owner.exEquipSubs[0] = new[] { 0, 0, 0, 1 };
    Check(stats.GetBaseData(owner).Atk == 1027, "five-star default plus substats before rounding");
    equip.rarity = 4;
    Check(stats.GetBaseData(owner).Atk == 1052, "ordinary EX growth ignores substats");
    equip.levelMax = 6;
    owner.exEquipLevel[0] = 3;
    Check(stats.GetBaseData(owner).Atk == 1036, "interpolate over the enhancement record count");
    var steal = new PCRCaculator.SQL.ex_equipment_data { rarity = 5, default_life_steal = int.MaxValue };
    manager.UnitExEquips[owner.unitId] = Enumerable.Repeat(
        new Dictionary<int, PCRCaculator.SQL.ex_equipment_data> { [1] = steal }, 3).ToArray();
    owner.exEquip[1] = 1;
    Check(stats.GetBaseData(owner).dataint[(int)eParamType.LIFE_STEAL - 1] == -200, "sum EX slots in Int32");
    owner.exEquip[1] = 0;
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
{
    var oldManager = MainManager.Instance;
    var manager = MainManager.Instance = new MainManager();
    var unit = new PCRCaculator.UnitData { unitId = 102801, rank = 7, rarity = 5 };
    var stats = new UnitRarityData
    {
        unitId = unit.unitId, rankData = new UnitRankData(),
        skillData = new PCRCaculator.UnitSkillData { EXskill = 11, EXskill_ev = 12 }
    };
    manager.UnitStoryEffectDic[unit.unitId] = new();
    for (int i = 0; i < 6; i++)
    {
        stats.rankData.datas.Add(new double[17]);
        stats.raritydatas.Add(Raw((eParamType.ATK, 10131)));
        stats.ratitydatas_rate.Add(new double[17]);
    }
    void Action(int id, int mode, double value, int sign, double growth = 0) =>
        manager.SkillActionDic[id] = new PCRCaculator.SkillAction
        {
            type = 90, details = new[] { 2, 0, 0 }, values = new[] { (double)mode, value, growth, sign, 0, 0, 0 }
        };
    manager.SkillDataDic[12] = new PCRCaculator.SkillData { skillactions = new[] { 1001 } };
    Action(1001, 1, 240, 1, 15);
    unit.skillLevel[3] = 0;
    Check(stats.GetEXSkillValue(unit).Atk == 0, "disabled EX");
    unit.skillLevel[3] = 150;
    Check(stats.GetEXSkillValue(unit).Atk == 2490, "evolved EX");
    Action(1002, 2, 10, 1);
    Action(1003, 1, 10, 2);
    Action(1004, 1, 60, 1);
    manager.SkillActionDic[1004].type = 1;
    Action(1005, 1, 50, 1);
    manager.SkillActionDic[1005].target_assigment = 1;
    manager.SkillDataDic[12].skillactions = new[] { 1001, 1002, 1003, 1004, 1005, 0 };
    Check(stats.GetBattleValuesApplyedEX(unit).Atk == 13625, "combine signed flat and percentage before ceiling");
    var owner = new UnitCtrl();
    typeof(UnitCtrl).GetProperty("OwnerPassiveAction")!.SetValue(owner, new Dictionary<eParamType, PassiveActionValue>());
    stats.detailData = new UnitDetailData();
    manager.UnitRarityDic[unit.unitId] = stats;
    var data = TempData.CreateUnitParameter(unit).UniqueData;
    UnitCtrl.InitializeExAndFreeSkill(data, ePassiveInitType.OWNER, 0, owner);
    var ex = owner.OwnerPassiveAction[eParamType.ATK];
    Check(ex.Value == 2480 && ex.Percentage == 10, "register EX in owner passives once");
    var battle = new BattleManager { skipping = true, CurrentWave = 0 };
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    foreach (var name in new[] { "PassiveDic_1", "PassiveDic_3" })
        typeof(BattleManager).GetProperty(name)!.SetValue(battle, new List<Dictionary<eParamType, PassiveActionValue>> { new() });
    typeof(UnitCtrl).GetField("staticBattleManager", flags)!.SetValue(owner, battle);
    typeof(UnitCtrl).GetProperty("StartAtk")!.SetValue(owner, 10131L);
    var apply = typeof(UnitCtrl).GetMethod("applyPassiveSkillValue", flags)!;
    owner.OwnerPassiveAction[eParamType.HP] = new PassiveActionValue { Value = 100 };
    typeof(UnitCtrl).GetProperty("StartMaxHP")!.SetValue(owner, 1000L);
    typeof(UnitCtrl).GetProperty("StartHpWithoutPassive")!.SetValue(owner, 500L);
    typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(owner, 1200L);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(owner, (LongWithEx)600L);
    apply.Invoke(owner, new object[] { true });
    Check(owner.MaxHp == 1100 && owner.Hp == 550 && owner.StartHpPercent == 0.5f,
        "HP passive uses both initial snapshots and sets the opening HP ratio");
    Check(owner.Atk == 13625, "battle applies the same EX value as the preview");
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(owner, (LongWithEx)301L);
    apply.Invoke(owner, new object[] { false });
    Check(owner.MaxHp == 1100 && owner.Hp == 301, "later waves preserve remaining HP");
    Check(owner.Atk == 13625, "a new wave does not compound EX");

    owner.unitActionController = new UnitActionController();
    owner.MagicStr = 0;
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(owner, (LongWithEx)400L);
    owner.ApplyPassiveSkill(true, true);
    Check(owner.StartHpWithoutPassive == 400 && owner.Hp == 440, "snapshot the actual opening HP before applying passives");
    owner.ApplyPassiveSkill(false, true);
    Check(owner.StartHpWithoutPassive == 400 && owner.Hp == 440, "later waves do not replace the opening snapshot");

    var settings = new PlayerSetting();
    typeof(MainManager).GetField("playerSetting", flags)!.SetValue(manager, settings);
    battle.PassiveDic_1[0][eParamType.HP] = new PassiveActionValue { Value = 100 };
    battle.PassiveDic_3[0][eParamType.ATK] = new PassiveActionValue { Value = -25 };
    foreach (var summonType in new[] { SummonAction.eSummonType.SUMMON, SummonAction.eSummonType.PHANTOM })
    foreach (bool useEx in new[] { true, false })
    {
        settings.exDivisionFixed = useEx;
        var summon = new UnitCtrl { SummonType = summonType, unitActionController = new UnitActionController(), MagicStr = 0, Atk = 10131 };
        typeof(UnitCtrl).GetField("staticBattleManager", flags)!.SetValue(summon, battle);
        typeof(UnitCtrl).GetProperty("OwnerPassiveAction")!.SetValue(summon, new Dictionary<eParamType, PassiveActionValue>());
        typeof(UnitCtrl).GetProperty("StartAtk")!.SetValue(summon, 10131L);
        typeof(UnitCtrl).GetProperty("StartMaxHP")!.SetValue(summon, 1000L);
        typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(summon, 1000L);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(summon, (LongWithEx)500L);
        UnitCtrl.InitializeExAndFreeSkill(data, ePassiveInitType.OWNER, 0, summon);
        summon.ApplyPassiveSkill(true, false);
        Check(summon.MaxHp == 1000 && summon.Hp == 500 && summon.Atk == 10131, "summon without equipment and bonuses");
        summon.ApplyPassiveSkill(true, true);
        Check(summon.StartHpWithoutPassive == 500 && summon.MaxHp == 1100 && summon.Hp == 550,
            "summons and phantoms apply team HP to the opening snapshots");
        Check(summon.Atk == (useEx ? 13600 : 10106), "summon EX applies once alongside the opposing passive");
    }

    Action(1006, 1, 70, 1);
    manager.SkillActionDic[1006].target_assigment = 2;
    Action(1007, 1, 90, 1);
    manager.SkillActionDic[1007].target_assigment = 2;
    manager.SkillActionDic[1007].details = new[] { (int)eParamType.HP, 0, 0 };
    manager.SkillDataDic[12].skillactions = new[] { 1001, 1005, 1006, 1007 };
    var previousBattle = BattleManager.Instance;
    BattleManager.Instance = battle;
    foreach (bool enemySide in new[] { false, true })
    {
        var caster = new List<UnitParameter> { TempData.CreateUnitParameter(unit) };
        typeof(BattleManager).GetField("tempData", flags)!.SetValue(battle, new TempData
        {
            PlayerParameters = enemySide ? new() : caster, EnemyParameters = enemySide ? caster : new()
        });
        typeof(BattleManager).GetMethod("initializePassiveSkill", flags)!.Invoke(battle, null);
        var sides = new[] { battle.PassiveDic_1, battle.PassiveDic_2, battle.PassiveDic_3, battle.PassiveDic_4 }
            .Select(dic => dic[0].TryGetValue(eParamType.ATK, out var passive) ? passive.Value : 0).ToArray();
        // PassiveDic: units by units, enemies by units, units by enemies, enemies by enemies.
        Check(sides.SequenceEqual(enemySide ? new[] { 0d, 0, 70, 50 } : new[] { 50d, 70, 0, 0 }),
            "team-wide passives reach the caster's side and the opponents");
        Check(!(enemySide ? battle.PassiveDic_3 : battle.PassiveDic_2)[0].ContainsKey(eParamType.HP),
            "an opposing HP passive is ignored");
    }
    BattleManager.Instance = previousBattle;
    unit.rank = 6;
    Check(stats.GetEXSkillValue(unit).Atk == 0, "EX rank requirement");
    MainManager.Instance = oldManager;
}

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
