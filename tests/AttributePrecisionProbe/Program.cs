using PCRCaculator;
using PCRCaculator.SQL;
using PCRCaculator.Guild;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
using System.Reflection;
using Elements;
using Elements.Battle;
using Evolution = Elements.SkillDefine.eSkillEvolutionType;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

EventBattleChecks.Run();
ExEquipmentRankChecks.Run();

{
    var powerPanel = new BaseData { Hp = 5 };
    var character = new PCRCaculator.UnitData { skillLevel = new[] { 1, 17, 3, 4 }, rarity = 5, uniqueEq2Lv = -1 };
    var skills = new UnitSkillData { UB = 1001001, UB_ev = 1001011, skill_1 = 1001002,
        skill_1_ev = 1001012, skill_1_rev = 1001022, skill_2 = 1001003, skill_2_ev = 1001013 };
    int Power() => powerPanel.GetPowerValue(character, skills.GetSkillList(character));
    Check(Power() == 401, "round a half point per character");
    character.uniqueEqLv = 1;
    Check(Power() == 535, "first skill evolution");
    character.uniqueEqPlus = true;
    Check(Power() == 686, "SP+ replaces first skill evolution");
    character.uniqueEq2Lv = 0;
    character.rarity = 6;
    Check(Power() == 2797, "SP+ with second skill and UB evolution");
    skills.skill_1_rev = 0;
    Check(Power() == 2646, "use the equipped skill when SP+ is unavailable");

    var original = MainManager.Instance;
    try
    {
        var main = MainManager.Instance = new MainManager();
        using var db = new SQLite4Unity3d.SQLiteConnection(":memory:");
        db.Execute("CREATE TABLE ex_equipment_data (ex_equipment_id INTEGER, passive_skill_power INTEGER)");
        db.Execute("INSERT INTO ex_equipment_data VALUES (11, 16777217), (33, 37)");
        var equipment = db.Table<ex_equipment_data>().ToArray().ToDictionary(row => row.ex_equipment_id);
        character.unitId = 100101;
        main.UnitExEquips[character.unitId] = new Dictionary<int, ex_equipment_data>[]
        {
            new() { [11] = equipment[11] }, new(), new() { [33] = equipment[33] }
        };
        character.exEquip = new[] { 11, 0, 33 };
        Check(Power() == 2646 + 16_777_217 + 37, "add each EX skill power as double outside the skill multiplier");
        character.exEquip[0] = 99;
        Check(Power() == 2646 + 37, "ignore unknown EX equipment without dropping other slots");
    }
    finally
    {
        MainManager.Instance = original;
    }
}

var masterySlot = new UnitRoleMasterySlotEnhanceData
{
    slot_level_info = new() { [5] = new SlotLevelInfo
    {
        enhance_level_info = new() { [5] = new EnhanceLevelInfo { role_param_type_1 = 2, enhance_value_1 = 3000 } }
    }}
};
Check(TalentLevelManager.TalentLevelLimit == 1375 && masterySlot.Enhancement(6, 0).enhance_value_1 == 3150 &&
      masterySlot.Enhancement(10, 5).enhance_value_1 == 4500 && masterySlot.Enhancement(10, 6) == null &&
      masterySlot.Enhancement(11, 0) == null, "JP 10071920 fixed training limits");
masterySlot.slot_level_info[10] = new SlotLevelInfo
{
    enhance_level_info = new() { [5] = new EnhanceLevelInfo { enhance_value_1 = 4567 } }
};
Check(masterySlot.Enhancement(10, 5).enhance_value_1 == 4567, "existing mastery rows take priority");

Check(BitConverter.DoubleToInt64Bits(BattleDefine.UNIT_MIN_SPEED) == 0x3fb99999a0000000L,
    "minimum speed widens the single-precision literal");
Check(BitConverter.SingleToInt32Bits(BattleDefine.DEFAULT_BLACK_OUT_COLOR.a) == 0x3f75f5f6 &&
      BattleDefine.UB_SKIP_BLACK_OUT_COLOR.a == 0f, "battle blackout alpha values");
Check(Enumerable.Range(1, 50).All(level => Enum.GetName((ePromotionLevel)level) == $"LEVEL_{level}"),
    "promotion IDs remain contiguous across the old rank cap");
Check((int)eBattleCategory.INVASION_TRIPLE == 65 && (int)eBattleCategory.MRE_BOSS == 66 &&
      (int)eBattleCategory.INVASION_TRIPLE_REHEARSAL == 67 && (int)eBattleCategory.HUNT_QUEST == 70 &&
      (int)eBattleCategory.EMPRESS_BOSS_BATTLE == 81, "battle categories preserve reserved IDs");
Check((int)SystemIdDefine.AreaType.HUNT == 41 && (int)eSystemId.HUNT == 139,
    "Hunt area and system IDs are distinct");
Check((int)eSpineCharacterAnimeId.SUMMON == 56 && (int)eSpineCharacterAnimeId.CINEMA == 277,
    "the new banner shifts summon and subsequent animation IDs");
Check(Enumerable.Range(1, 4).All(i => (int)InvasionDefine.SINGLE_BATTLE_PARTY_TYPE_DICTIONARY[i] == 140 + i),
    "single invasion maps all four party slots");
Check((int)eParamType.WHOLE_DAMAGE_UP == 112 && (int)eParamType.WHOLE_DAMAGE_CUT == 113 &&
      (int)eParamType.TRANSCEND_DAMAGE == 114, "party damage parameter IDs");

var actionLevel = (ActionParameter)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ActionParameter));
actionLevel.SetLevel(16_777_217);
Check((int)typeof(ActionParameter).GetField("_level", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(actionLevel)!
    == 16_777_217, "SetLevel preserves the integer across virtual dispatch");

foreach (var type in new[] { typeof(CopyAtkParamAction), typeof(LimitEnergyRecoveryRateAction) })
{
    var action = (ActionParameter)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type);
    action.MasterData = new MasterSkillAction.SkillAction(new PCRCaculator.SkillAction
    {
        details = new int[3], values = new[] { 0d, .25d, 0d, .125d, 0d, 0d, 0d }
    });
    action.Value = new ValueDictionary();
    action.SetLevel(16_777_217);
    Check((int)typeof(ActionParameter).GetField("_level", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(action)!
        == 16_777_217, $"{type.Name} forwards the integer level");
    if (action is LimitEnergyRecoveryRateAction)
        Check((double)action.Value[eValueNumber.VALUE_1] == 4194304.25d &&
            (double)action.Value[eValueNumber.VALUE_3] == 2097152.125d, "limit recovery keeps double growth");
}

var baseData = new BaseData(99_999_999, 10000.49, 10000.50, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
Check(baseData.RealHp == 99_999_999 && baseData.dataint[0] == 9_999_999_900L, "initial HP");
baseData = BaseData.Round(baseData);
Check(baseData.dataint[1] == 1_000_000 && baseData.dataint[2] == 1_000_100, "stat midpoint");

baseData.realhp = 99_999_999;
var enemyParameter = new MasterEnemyParameter.EnemyParameter(hp: 5_000_000_000L);
Check(enemyParameter.hp == 5_000_000_000L, "enemy master HP fits Int64");
{
    var original = MainManager.Instance;
    var path = Path.GetTempFileName();
    try
    {
        var main = MainManager.Instance = new MainManager();
        using var db = new SQLite4Unity3d.SQLiteConnection(path);
        db.Execute("CREATE TABLE connect_rank_bonus (bonus_level INTEGER, bonus_number INTEGER, bonus_type INTEGER, value_1 INTEGER, value_2 INTEGER)");
        db.Execute("INSERT INTO connect_rank_bonus VALUES (3,1,2,2,4), (1,1,0,5,5), (1,2,2,9007199254740993,4294967299), (0,1,2,99,99)");
        main.ConnectRankBonusList.AddRange(db.Table<connect_rank_bonus>().ToArray());
        var data = new ConnectRankTempData();
        const ConnectRankDefine.eBonusType type = ConnectRankDefine.eBonusType.TRANSCEND_DAMAGE;
        var first = data.CreateRankBonusDictionary(1)[type];
        var last = data.CreateRankBonusDictionary(3)[type];
        Check(last.PrimaryValue == 9_007_199_254_740_995L && last.SecondaryValue == 4_294_967_303L &&
            last.MaxBonusLevel == 3, "rank bonus SQLite columns accumulate as Int64");
        Check(first.PrimaryValue == 9_007_199_254_740_993L && data.CreateRankBonusDictionary(2)[type].MaxBonusLevel == 1,
            "adding a higher bonus does not mutate a cached lower level");
        Check(data.CreateRankBonusDictionary(1).Keys.Single() == type, "rows without a bonus type are skipped");

        main.ConnectRankBoostDic[401] = new() { coefficient = 50 };
        main.ConnectRankChartDic[3] = new() { bonus_level = 3 };
        var member = new Elements.UnitData(100101, default, 1, 1, 1, 1, 1, default,
            new(), new(), new(), new(), 0, 0) { ConnectRank = 3 };
        var party = new PartyEnhanceParameter(new() { member }, data, 401);
        var partyBonus = party.TranscendDamageParameterList.Single();
        Check(partyBonus.TranscendDamageRate == 13_510_798_882_111_492L && partyBonus.TranscendDamageLimit == 6_442_450_954L,
            "party scaling multiplies Int64 before signed division by 100");
        main.ConnectRankBonusList.Clear();
        data.ClearCache();
        Check(data.CreateRankBonusDictionary(3).Count == 0, "data reload invalidates rank bonus snapshots");
    }
    finally
    {
        MainManager.Instance = original;
        File.Delete(path);
    }
}

var talent = new TalentLevelInfo();
talent.SetTotalPoint(5_000_000_001L);
Check(talent.total_point == 5_000_000_001L, "talent total keeps all integer bits");

{
    var original = MainManager.Instance;
    try
    {
        var main = MainManager.Instance = new MainManager();
        var ranks = new ConnectRankTempData();
        const AttackActionBase.eAttackType physical = AttackActionBase.eAttackType.PHYSICAL;
        const AttackActionBase.eAttackType magic = AttackActionBase.eAttackType.MAGIC;
        main.ConnectRankChartDic[0] = new() { bonus_level = 5 };
        main.ConnectRankChartDic[-1] = new() { bonus_level = 7 };
        Check(ranks.GetConnectRankBonusLevel(0) == 0 && ranks.GetConnectRankBonusLevel(-1) == 7,
            "only rank zero bypasses the bonus chart");
        main.ConnectRankStatusDic[1] = new()
        {
            new() { rank_from = 3, rank_to = 5, param_type_1 = 2, value_1 = 4,
                param_type_2 = 3, value_2 = -1, param_type_3 = 4, value_3 = 0 },
            new() { rank_from = 1, rank_to = 2, param_type_1 = 2, value_1 = int.MaxValue }
        };
        Check(ranks.CreateRankStatusDictionary(1, -1, physical).Count == 0 &&
            ranks.CreateRankStatusDictionary(1, 0, physical).Single().Value == 0,
            "only rank zero inherits the first rank's keys");
        var last = ranks.CreateRankStatusDictionary(1, 5, physical);
        var first = ranks.CreateRankStatusDictionary(1, 2, physical);
        Check(last[eParamType.ATK] == 4_294_967_306L && first[eParamType.ATK] == 4_294_967_294L &&
            ranks.CreateRankStatusDictionary(1, 3, magic)[eParamType.MAGIC_ATK] == 4_294_967_298L,
            "segment snapshots preserve widened products and separate attack types");
        var diff = ranks.CreateRankStatusDiffDictionary(1, 2, 3, physical);
        Check(diff[eParamType.DEF] == (0L, -1L) && diff[eParamType.MAGIC_DEF] == (0L, 0L) &&
            ranks.CreateRankStatusDiffDictionary(1, 3, 2, physical).Count == 0,
            "new keys are unconditional and removed keys are not visited");

        main.ConnectRankStatusDic[2] = new()
        {
            new() { rank_from = 1, rank_to = int.MaxValue, param_type_1 = 1, value_1 = int.MaxValue,
                param_type_2 = 1, value_2 = int.MaxValue, param_type_3 = 1, value_3 = int.MaxValue }
        };
        const int rankBoundary = 1_431_655_766;
        var wrapped = ranks.CreateRankStatusDiffDictionary(2, rankBoundary, rankBoundary + 1, physical);
        Check(wrapped[eParamType.HP] == (long.MaxValue - 1, -9_223_372_030_412_324_869L) &&
            ranks.CreateRankStatusDiffDictionary(2, rankBoundary + 1, rankBoundary, physical).Count == 0,
            "compare the signed Int64 difference after wraparound");
    }
    finally
    {
        MainManager.Instance = original;
    }
}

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
var sword = new EquipmentData(103012, "龙纹剑", 3, new DbBaseData { hp = 115 }, new DbBaseData { hp = 38.4f });
var armor = new EquipmentData(103311, "armor", 3, new DbBaseData { hp = 245 }, new DbBaseData { hp = 81.7f });
Check(sword.GetEquipmentData(1).RealHp == 154, "round HP growth up before adding equipment");
Check((sword.GetEquipmentData(3) + armor.GetEquipmentData(3)).RealHp == 722, "round each item separately");
Check(sword.GetEquipmentData(4).RealHp == 231 && sword.GetEquipmentData(0).RealHp == 115, "level bounds");
var piece = new EquipmentData(1, "sum", 3, new DbBaseData { hp = .12 }, new DbBaseData { hp = 1 });
var addPiece = typeof(EquipmentData).GetMethod("AddEquipmentValues", BindingFlags.NonPublic | BindingFlags.Instance)!
    .CreateDelegate<Action<double[], int>>(piece);
var itemSum = new[] { .01d };
addPiece(itemSum, 1);
Check(itemSum[0] == 1.1300000000000001d, "add the complete item to the running Double total");
itemSum[0] = 0d;
addPiece(itemSum, 4);
Check(itemSum[0] == 4.12d, "use the actual slot level independently of preview bounds");
var fractional = new EquipmentData(0, "fixture", 3, new DbBaseData { atk = 1.25f, def = 10.499d }, new DbBaseData { atk = 0.2f, def = .334d });
Check(fractional.GetEquipmentData(3).Atk == 2.25f, "only round the enhancement");

double[] Raw(params (eParamType type, double value)[] entries)
{
    var values = new double[17];
    foreach (var (type, value) in entries) values[(int)type - 1] = value;
    return values;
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
Check(panel.Def == 10 && panel.Magic_def == 10, "initial, promotion and bonus values are summed before any rounding");
Check(panel.Atk == 201 && panel.Physical_critical == 200 && panel.Magic_critical == 198 && panel.Dodge == 198,
    "unrounded growth and rank parameter range");

var unique = new PCRCaculator.SQL.unique_equipment_data { hp = 25, magic_str = 96, physical_critical = 12 };
var rates = new[]
{
    new PCRCaculator.SQL.unique_equip_enhance_rate
    {
        baseData = unique, hp = 1.25, magic_str = 4.8, physical_critical = 0.6, min_lv = 2, max_lv = 260
    },
    new PCRCaculator.SQL.unique_equip_enhance_rate { baseData = unique, hp = 1.25, min_lv = 261, max_lv = -1 }
};
Check(rates.CalcUniqueValue(1).RealHp == 25 && rates.CalcUniqueValue(2).RealHp == 27, "unique HP growth");
var single = rates.CalcUniqueValue(166);
Check(single.Magic_str == 889 && single.Physical_critical == 112, "convert after Single multiplication");
Check(rates.CalcUniqueValue(261).RealHp == 350, "ceil after combining both growth segments");
unique.bonuses = new[] { new PCRCaculator.SQL.unique_equipment_bonus { min_lv = 290, hp = 1.5 } };
Check(rates.CalcUniqueValue(289).RealHp == 385 && rates.CalcUniqueValue(290).RealHp == 388, "bonus before ceil");
unique.bonuses = new[]
{
    new PCRCaculator.SQL.unique_equipment_bonus { min_lv = 1, hp = 5 },
    new PCRCaculator.SQL.unique_equipment_bonus { min_lv = 260, hp = 10 }
};
Check(rates.CalcUniqueValue(1).RealHp == 30, "the first segment grants its bonus at min_lv minus one");
Check(rates.CalcUniqueValue(260).RealHp == 359, "use the highest eligible bonus even at a segment boundary");
var addUnique = typeof(Extensions).GetMethod("AddUniqueValues", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Action<double[], unique_equip_enhance_rate[], int, bool>>();
var uniqueSum = new[] { .01d };
addUnique(uniqueSum, new[] { new unique_equip_enhance_rate
    { baseData = new() { hp = .12 }, min_lv = 2, max_lv = -1, hp = 1 } }, 2, false);
Check(uniqueSum[0] == 1.1300000000000001d, "add the complete unique item to the running Double total");
var fractionalUnique = new[] { new PCRCaculator.SQL.unique_equip_enhance_rate
{
    baseData = new() { hp = 100.499, atk = 100.5, def = 12_345_678 }, min_lv = 2, max_lv = -1
} };
var boundary = fractionalUnique.CalcUniqueValue(1);
Check(boundary.RealHp == 100 && boundary.Atk == 101 && boundary.dataint[(int)eParamType.DEF - 1] == 1_234_568_000L,
    $"unique base conversion: {boundary.RealHp}, {boundary.Atk}, {boundary.dataint[(int)eParamType.DEF - 1]}");
{
    var saved = MainManager.Instance;
    var equipmentManager = MainManager.Instance = new MainManager();
    var wearer = new PCRCaculator.UnitData { unitId = 200000, uniqueEqLv = 1, uniqueEq2Lv = 1 };
    equipmentManager.UnitStoryEffectDic[wearer.unitId] = new();
    equipmentManager.UniqueEquipmentDataDic[wearer.unitId] = fractionalUnique;
    equipmentManager.UniqueEquipment2DataDic[wearer.unitId] = new PCRCaculator.SQL.unique_equip_enhance_rate[]
    {
        new() { baseData = new() { hp = 0.002 }, min_lv = 2, max_lv = -1 }
    };
    Check(new UnitRarityData { unitId = wearer.unitId }.GetBonusData(wearer).RealHp == 101,
        "combine both unique slots before rounding");
    fractionalUnique[0].baseData.specialization = new() { hp = 10 };
    equipmentManager.UniqueEquipment2DataDic[wearer.unitId][0].baseData.specialization = new() { hp = 30 };
    wearer.uniqueEqPlus = wearer.uniqueEq2Plus = true;
    Check(new UnitRarityData { unitId = wearer.unitId }.GetBonusData(wearer).RealHp == 111,
        "only slot one contributes specialization");
    fractionalUnique[0].baseData.specialization = null;
    wearer = new PCRCaculator.UnitData { unitId = 100101, rank = 1, equipLevel = new[] { 0, -1, -1, -1, -1, -1 } };
    equipmentManager.UnitStoryEffectDic[wearer.unitId] = new();
    equipmentManager.EquipmentDic[1] = Newtonsoft.Json.JsonConvert.DeserializeObject<EquipmentData>(
        Newtonsoft.Json.JsonConvert.SerializeObject(fractional))!;
    var stats = new UnitRarityData { unitId = wearer.unitId, rankData = new UnitRankData() };
    stats.rankData.rankEquipments.Add(new[] { 1, 2, 3, 4, 5, 6 });
    Check(stats.GetBonusData(wearer).Def == 10, "base defense 10.499 does not round to 10.50 when loaded");
    wearer.equipLevel[0] = 3;
    Check(stats.GetBonusData(wearer).Def == 12, "ceil 0.334 times three before adding it to raw equipment defense");
    equipmentManager.EquipmentDic[2] = new EquipmentData(2, "second", 3, new DbBaseData { def = .002d }, new DbBaseData());
    wearer.equipLevel[1] = 0;
    Check(stats.GetBonusData(wearer).Def == 13, "combine base values before rounding the full set");
    stats.raritydatas.Add(rarity.raritydatas[0]);
    stats.ratitydatas_rate.Add(new double[17]);
    stats.rankData.datas.AddRange(Enumerable.Repeat(rarity.rankData.datas[0], 2));
    stats.rankData.rankEquipments.Add(new[] { 2, 1, 3, 4, 5, 6 });
    stats.rankData.rankEquipments.Add(new[] { 1, 2, 3, 4, 5, 6 });
    wearer.rank = 3;
    wearer.equipLevel[0] = wearer.equipLevel[1] = -1;
    equipmentManager.Rbs[wearer.unitId] = new() { [2] = new promotion_bonus() };
    var unarmed = stats.GetBaseDataForEnergyCalc(wearer).Def;
    wearer.equipLevel[0] = 0;
    Check(stats.GetBaseDataForEnergyCalc(wearer).Def == unarmed + 10, "TP equipment uses the original rank across a bonus gap");
    equipmentManager.Rbs[wearer.unitId][3] = new promotion_bonus();
    Check(stats.GetBaseDataForEnergyCalc(wearer).Def == unarmed, "a bonus at the original rank excludes equipment");
    MainManager.Instance = saved;
}
var legacyRate = new PCRCaculator.SQL.unique_equipment_enhance_rate { baseData = unique, hp = 1.25 };
Check(new[] { legacyRate }.CalcUniqueValue(2).RealHp == 27, "legacy rates use the level offset without segment bonuses");
{
    var db = SQLData.OpenDB(new UniqueEquipmentSource());
    const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    var normalRates = new Dictionary<int, equipment_enhance_rate>();
    typeof(SQLData).GetField("dic2", hidden)!.SetValue(db, normalRates);
    var getSlot = typeof(SQLData).GetMethod("GetUEQData", hidden)!
        .CreateDelegate<Func<int, Dictionary<int, unique_equip_enhance_rate[]>>>(db);
    var path = Path.GetTempFileName();
    typeof(SQLiteTool).GetField("path", hidden)!.SetValue(db, path);
    try
    {
        void Execute(params string[] sql)
        {
            using var conn = new SQLite4Unity3d.SQLiteConnection(path);
            foreach (var statement in sql) conn.Execute(statement);
        }
        using (var conn = new SQLite4Unity3d.SQLiteConnection(path))
        {
            conn.Execute("CREATE TABLE relic_skill_exec_time (id INTEGER, skill_id INTEGER, exec_time REAL)");
            conn.Execute("INSERT INTO relic_skill_exec_time VALUES (1, 7, 2.5)");
            var legacy = conn.Table<relic_skill_exec_time>().Single();
            Check(legacy.repeat_count == 0 && legacy.repeat_interval == 0, "old relic timing schema");
            conn.Execute("ALTER TABLE relic_skill_exec_time ADD COLUMN repeat_count INTEGER DEFAULT -1");
            conn.Execute("ALTER TABLE relic_skill_exec_time ADD COLUMN repeat_interval REAL DEFAULT 0.1");
            var current = conn.Table<relic_skill_exec_time>().Single();
            Check(current.repeat_count == -1 && current.repeat_interval == .1d, "read relic interval as double");
        }
        Execute("CREATE TABLE unit_unique_equipment (equip_id INTEGER, unit_id INTEGER, equip_slot INTEGER)",
            "INSERT INTO unit_unique_equipment VALUES (1, 100101, 1)",
            "CREATE TABLE unique_equipment_data (equipment_id INTEGER, def REAL)",
            "INSERT INTO unique_equipment_data VALUES (1, 100)",
            "CREATE TABLE unique_equipment_bonus (equipment_id INTEGER, min_lv INTEGER, def REAL)",
            "INSERT INTO unique_equipment_bonus VALUES (1, 1, 7)",
            "CREATE TABLE unique_equipment_enhance_rate (equipment_id INTEGER, def REAL)",
            "INSERT INTO unique_equipment_enhance_rate VALUES (1, .334)");
        void CheckSlot(int before, int atBoundary)
        {
            var rows = getSlot(1)[100101];
            db.CloseDB();
            var cached = Newtonsoft.Json.JsonConvert.DeserializeObject<unique_equip_enhance_rate[]>(
                Newtonsoft.Json.JsonConvert.SerializeObject(rows))!;
            foreach (var data in new[] { rows, cached })
            {
                Check(data.CalcUniqueValue(4).Def == before, "fallback before the first segment excludes its bonus");
                Check(data.CalcUniqueValue(5).Def == atBoundary, "the first segment applies at min_lv minus one");
            }
        }
        CheckSlot(102, 102);
        Execute("CREATE TABLE unique_equip_enhance_rate (equipment_id INTEGER, min_lv INTEGER, max_lv INTEGER, def REAL)",
            "INSERT INTO unique_equip_enhance_rate VALUES (1, 6, -1, .1)");
        CheckSlot(102, 107);
        Execute("CREATE TABLE ex_unique_equipment_1 (equipment_id INTEGER, hp INTEGER, def INTEGER, " +
                "penetration INTEGER, magic_penetration INTEGER)",
            "INSERT INTO ex_unique_equipment_1 VALUES (1, 16777217, 23, 41, 45)");
        var special = getSlot(1)[100101];
        db.CloseDB();
        var reloaded = Newtonsoft.Json.JsonConvert.DeserializeObject<unique_equip_enhance_rate[]>(
            Newtonsoft.Json.JsonConvert.SerializeObject(special))!;
        foreach (var rows in new[] { special, reloaded })
        {
            var values = new double[17];
            addUnique(values, rows, 6, true);
            Check(values[0] == 16_777_217d && values[2] == 124d, "specialization adds Int32 after growth ceil");
            Check(values[11] == 41d && values[12] == 45d, "specialized penetration column names");
            Check(rows.CalcUniqueValue(6).Def == 101, "no specialization or old level bonus on normal equipment");
        }
        var savedManager = MainManager.Instance;
        try
        {
            var main = MainManager.Instance = new MainManager();
            main.ConnectRankBonusList.Add(new() { bonus_level = 1, bonus_type = 4, value_1 = 10 });
            main.ConnectRankBonusList.Add(new() { bonus_level = 1, bonus_type = 1, value_1 = 20 });
            var ranks = new ConnectRankTempData();
            main.UnitExEquips[100101] = new Dictionary<int, ex_equipment_data>[] { new() { [1] = new() } };
            main.UniqueEquipment2DataDic[100101] = special;
            var ordinary = ranks.CreateRankBonusDictionaryForUnit(100101, 1);
            Check(ordinary.Values.Single().PrimaryValue == 20, "EX gear and slot two do not unlock slot one");
            main.UnitExEquips.Clear();
            main.UniqueEquipment2DataDic.Clear();
            main.UniqueEquipmentDataDic[100101] = reloaded;
            Check(ranks.CreateRankBonusDictionaryForUnit(100101, 1).Count == 2,
                "only the first unique equipment's specialization unlocks rank bonus 4");
            Check(ranks.CreateRankBonusDictionaryForUnit(100102, 1).Count == 1,
                "a different unit does not inherit the release flag");
        }
        finally
        {
            MainManager.Instance = savedManager;
        }
        Execute("DROP TABLE ex_unique_equipment_1");
        normalRates[1] = new() { equipment_id = 1, def = 1 };
        CheckSlot(104, 105);
        normalRates.Clear();
        Execute("DROP TABLE unique_equipment_enhance_rate", "ALTER TABLE unit_unique_equipment RENAME TO unit_unique_equip");
        CheckSlot(100, 107);
        Execute("DROP TABLE unique_equip_enhance_rate");
        normalRates[1] = new() { equipment_id = 1, def = 1 };
        CheckSlot(104, 105);
        normalRates.Clear();
        CheckSlot(100, 100);

        Execute("CREATE TABLE skill_data (skill_id INTEGER, skill_cast_time REAL, boss_ub_cool_time REAL, action_11 INTEGER, depend_action_11 INTEGER)",
            "INSERT INTO skill_data VALUES (3127001, 1.0000000000000002, 5.55, 17, 12)");
        var loaded = typeof(SQLData).GetMethod("GetSkillDataDic", hidden)!
            .CreateDelegate<Func<Dictionary<int, PCRCaculator.SkillData>>>(db)()[3127001];
        db.CloseDB();
        var cachedSkill = Newtonsoft.Json.JsonConvert.DeserializeObject<PCRCaculator.SkillData>(
            Newtonsoft.Json.JsonConvert.SerializeObject(loaded))!;
        foreach (var row in new[] { loaded, cachedSkill, new PCRCaculator.SkillData(loaded.ToString()) })
        {
            Check(row.casttime == Math.BitIncrement(1d) && row.boss_ub_cool_time == 5.55d,
                "skill data keeps both SQLite REAL times before skill registration");
            Check(row.skillactions[10] == 17 && row.dependactions[10] == 12, "times do not shift action slots");
        }
    }
    finally
    {
        db.CloseDB();
        File.Delete(path);
    }
}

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
    manager.LabyrinthRelicEffectGroupDic[1].effect_id_2 = 2;
    manager.LabyrinthRelicEffectDic[2] = new() { effect_id = 2, effect_type = 1, effect_value_1 = 7 };
    manager.RelicSkillExecTimeDic[7] = new()
    {
        new() { exec_time = 1, repeat_count = 3, repeat_interval = .1 },
        new() { exec_time = 179.9, repeat_count = -1, repeat_interval = .1 },
        new() { exec_time = 179.5, repeat_count = 5, repeat_interval = .25 },
        new() { exec_time = 181 },
        new() { exec_time = 182, repeat_count = -1, repeat_interval = 1 }
    };
    var timings = LabyrinthRelicTempData.Instance.CreateBattleSkillSpecs(new[] { 1 }).Single().ExecTimes;
    Check(timings.SequenceEqual(new[] { 1f, 1.1f, 1.2f, MathF.BitIncrement(1.3f),
        179.9f, 180f, 179.5f, 179.75f, 180f, 181f, 182f }), "relic first cast, float additions and 180s repeat cap");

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

{
    var priorGame = MyGameCtrl.Instance;
    var priorBattle = BattleManager.Instance;
    try
    {
        BattleManager.Instance = new BattleManager();
        MyGameCtrl.Instance = new MyGameCtrl
        {
            tempData = new TempData
            {
                IsLabyrinthBattle = true,
                LabyrinthOwnedUnits = LabyrinthRelicTempData.Instance.CreateOwnedUnitList(3,
                    new Dictionary<int, int> { [3] = 2 }, new Dictionary<int, int> { [2] = 1 }),
                LabyrinthAlphaRupee = 16_777_217,
                LabyrinthRelicMarkCounts = new Dictionary<int, int> { [1] = 5 }
            }
        };
        double ApplyRelic(double type, double scale, double limit = 0d, double? masterScale = null)
        {
            var child = new ActionParameter { ActionId = 299920302 };
            var action = new GiveValueAdditiveForLabyrinthAction
            {
                ActionDetail1 = child.ActionId, ActionDetail2 = 1,
                MasterData = new MasterSkillAction.SkillAction(new PCRCaculator.SkillAction
                {
                    details = new int[3], values = new[] { type, masterScale ?? scale, limit, 0d, 0d, 0d, 0d }
                }),
                Value = new ValueDictionary { [eValueNumber.VALUE_3] = limit }
            };
            action.Initialize();
            var skill = new Skill { ActionParameters = new() { action, child } };
            var runtime = new ValueDictionary
            {
                [eValueNumber.VALUE_1] = type, [eValueNumber.VALUE_2] = scale, [eValueNumber.VALUE_3] = 99d
            };
            action.ExecAction(statOwner, ratePart, 0, null!, skill, 0f, null!, runtime);
            return child.AdditionalValue[eValueNumber.VALUE_1];
        }

        Check(ApplyRelic(Math.BitDecrement(1d), 10d) == 30d, "299920301 counts owned units after DoubleToInt");
        Check(ApplyRelic(13d, 10d) == 20d && ApplyRelic(22d, 10d) == 10d, "role and talent relic counts");
        Check(ApplyRelic(30d, Math.BitIncrement(1d)) == 16_777_217d * Math.BitIncrement(1d), "alpha rupee times Double");
        Check(ApplyRelic(101d, .05d) == .25d && ApplyRelic(102d, 1d) == 0d, "relic series and missing mark");
        Check(ApplyRelic(1d, 5d, 3.5d) == 3.5d && ApplyRelic(1d, -5d, -4.5d) == -4.5d,
            "both signs clamp to the action's original third value");
        Check(ApplyRelic(1d, -2d, 0d, 1d) == 0d && ApplyRelic(1d, 2d, 0d, -1d) == 0d,
            "the master coefficient determines the sign even when the runtime scale has changed");
    }
    finally
    {
        MyGameCtrl.Instance = priorGame;
        BattleManager.Instance = priorBattle;
    }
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
    Check(nodes[eParamType.ATK] == (long)int.MaxValue + 1, "aggregate maze nodes in Int64");
    manager.LabyrinthRelicDic[1] = new() { effect_group_id = 1 };
    manager.LabyrinthRelicEffectGroupDic[1] = new() { effect_id_1 = 1 };
    manager.LabyrinthRelicEffectDic[1] = new()
        { effect_type = 14, effect_value_1 = 2, effect_value_2 = int.MaxValue, effect_value_3 = 30, effect_value_4 = 2 };
    var relics = LabyrinthRelicTempData.Instance.CreatePassiveParameterDictionary(new[] { 1 }, null, 3);
    Check(relics[eParamType.ATK] == -2, "apply relic cap before Int32 multiplication");
    manager.LabyrinthRelicEffectGroupDic[1].effect_id_2 = 2;
    manager.LabyrinthRelicEffectDic[2] = new() { effect_type = 14, effect_value_1 = 2, effect_value_2 = int.MinValue };
    relics = LabyrinthRelicTempData.Instance.CreatePassiveParameterDictionary(new[] { 1 }, null, 3);
    Check(relics[eParamType.ATK] == (long)int.MinValue - 2, "sign extend each product before summing relics");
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

var specialized = new PCRCaculator.UnitSkillData
{
    skill_1 = 1061002, skill_1_ev = 1061012, skill_1_rev = 1061022,
    SPskill_1 = 1061101, SPskill_1_ev = 1061111, SPskill_1_rev = 1061121, SPskill_2 = 1061102
};
var skillOwner = new PCRCaculator.UnitData { uniqueEqLv = 1, uniqueEqPlus = true, skillLevel = new[] { 1, 100, 100, 1 } };
var listed = specialized.GetSkillList(skillOwner);
Check(listed[1] == 1061022 && listed[4] == 1061121 && listed[5] == 1061102, "specialized first skill and matching SP");
skillOwner.uniqueEqPlus = false;
listed = specialized.GetSkillList(skillOwner);
Check(listed[1] == 1061012 && listed[4] == 1061111, "first skill and SP evolve without specialization");
specialized.SPskill_1 = 0;
Check(specialized.GetSkillList(skillOwner)[4] == 1061111, "select the evolved SP before filtering empty base IDs");
skillOwner.skillLevel[1] = 0;
Check(specialized.GetSkillList(skillOwner)[4] == 1061102, "a locked main skill does not activate the evolved SP");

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
var labyrinth = UnitDefine.eParameterEnhanceType.LABYRINTH;
{
    var role = new TeamEnhanceParameter();
    role.roleBuffParameter[1] = new() { [eRoleParamType.DAMAGE_UP_PERCENT] = 125 };
    var locks = MasterContentReleaseData.LockContentList;
    try
    {
        foreach (bool locked in new[] { false, true })
        {
            MasterContentReleaseData.LockContentList = locked ? new() { 999010 } : new() { 999009 };
            foreach (int atkType in new[] { 1, 2 })
            {
                var owner = new UnitCtrl { RoleId = 1 };
                typeof(UnitCtrl).GetField("staticBattleManager", members)!.SetValue(owner, new BattleManager());
                typeof(UnitCtrl).GetProperty("AtkType")!.SetValue(owner, atkType);
                typeof(UnitCtrl).GetMethod("setRoleEnhance", members)!.Invoke(owner, new object[] { role });
                typeof(UnitCtrl).GetMethod("applyRoleEnhance", members)!.Invoke(owner, new object[] { true });
                Check(owner.AdditionalWholeDamageUpPermyriad == (locked ? 0 : 125), "role mixed damage lock");
                Check(owner.PhysicalDamageUpPercentOrMin == (locked && atkType == 2 ? 100d : 101.25d) &&
                    owner.MagicDamageUpPercentOrMin == (locked && atkType == 1 ? 100d : 101.25d), "role damage targets");
            }
        }
    }
    finally { MasterContentReleaseData.LockContentList = locks; }
}
{
    var key = eParamType.PHYSICAL_PENETRATE;
    const long nodeSum = (long)int.MaxValue + 1;
    var content = new ContentEnhanceParameter(new() { [key] = nodeSum }, new() { [key] = 7 });
    var extra = new ExtraEnhanceParameterContainer(null, content);
    typeof(UnitCtrl).GetMethod("SetContentsEnhanceData", members)!.Invoke(enhanced, new object[] { extra.ContentEnhanceParameter });
    typeof(UnitCtrl).GetMethod("SetTeamEnhanceData", members)!.Invoke(enhanced, new object[] { extra.ContentEnhanceParameter });
    content.BuffParameterDictionary[key] = 11;
    content.RelicPassiveParameter[key] = -3;
    typeof(UnitCtrl).GetMethod("applyContentEnhance", members)!.Invoke(enhanced, new object[] { true });
    Check(enhanced.PhysicalPenetrate == nodeSum, "Int64 node value is copied at setup");
    typeof(UnitCtrl).GetMethod("ApplyRelicPassiveSkill", members)!.Invoke(enhanced, new object[] { true, false });
    Check(enhanced.PhysicalPenetrate == nodeSum - 3, "read the relic only when applied");
    var load = typeof(UnitCtrl).GetMethod("SetContentsEnhanceData", members)!;
    var loadedNodes = (Dictionary<eParamType, long>)typeof(UnitCtrl).GetField("contentBuffParameter", members)!.GetValue(enhanced)!;
    var next = new ContentEnhanceParameter(new() { [key] = -3 }, new());
    load.Invoke(enhanced, new object[] { next });
    load.Invoke(enhanced, new object[] { null! });
    Check(loadedNodes[key] == nodeSum - 3, "node loads accumulate Int64 values");

    var source = typeof(UnitCtrl).GetProperty("contentBuffParameterEnhanceType", members)!;
    Check((UnitDefine.eParameterEnhanceType)source.GetValue(enhanced)! == labyrinth,
        "null content leaves the last node enhancement type unchanged");
    var relicOnly = new ContentEnhanceParameter(new() { [key] = 4 });
    load.Invoke(enhanced, new object[] { relicOnly });
    Check((int)(UnitDefine.eParameterEnhanceType)source.GetValue(enhanced)! == 0 &&
        relicOnly.BuffParameterDictionary == null && loadedNodes[key] == nodeSum - 3,
        "relic-only content sets type zero before skipping the absent node dictionary");
    typeof(UnitCtrl).GetMethod("SetTeamEnhanceData", members)!.Invoke(enhanced, new object[] { relicOnly });
    typeof(UnitCtrl).GetMethod("ApplyRelicPassiveSkill", members)!.Invoke(enhanced, new object[] { true, false });
    Check(enhanced.PhysicalPenetrate == nodeSum + 1, "relic-only content still applies its passive");
}
typeof(UnitCtrl).GetProperty("StartMaxHP", members)!.SetValue(enhanced, 1001L);
typeof(UnitCtrl).GetProperty("StartHpWithoutPassive", members)!.SetValue(enhanced, 255L);
typeof(UnitCtrl).GetProperty("MaxHp", members)!.SetValue(enhanced, 1001L);
enhance.Invoke(enhanced, new object[] { eParamType.HP, 10000L, true, false, labyrinth });
Check(enhanced.MaxHp == 2002 && enhanced.Hp == 510, "recover the integer just above 509.99999999999994");
enhance.Invoke(enhanced, new object[] { eParamType.HP, 100L, true, false, labyrinth });
Check(enhanced.MaxHp == 2013 && enhanced.Hp == 512, "truncate genuinely fractional HP");

typeof(UnitCtrl).GetProperty("StartMaxHP", members)!.SetValue(enhanced, 1L << 62);
enhance.Invoke(enhanced, new object[] { eParamType.HP, 4L, true, false, labyrinth });
Check(enhanced.MaxHp == 2013, "HP enhancement multiplies in Int64 before converting to Double");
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

{
    var oldManager = MainManager.Instance;
    var manager = MainManager.Instance = new MainManager();
    var unit = Newtonsoft.Json.JsonConvert.DeserializeObject<PCRCaculator.UnitData>(
        @"{""unitId"":100701,""rarity"":5,""unlock_rarity_6_item"":{""slot_1"":1,""slot_3"":2}}")!;
    manager.UnitStoryEffectDic[unit.unitId] = new();
    var stats = new UnitRarityData
    {
        unitId = unit.unitId, rankData = new UnitRankData(),
        unlockRarity6 = new PCRCaculator.SQL.unlock_rarity_6[]
        {
            new() { slot_id = 1, unlock_level = 1, hp = 1500, def = 10, dodge = 4 },
            new() { slot_id = 3, unlock_level = 1, hp = 50 },
            new() { slot_id = 3, unlock_level = 2, hp = 100 }
        }
    };
    for (int i = 0; i < 6; i++)
    {
        stats.raritydatas.Add(Raw((eParamType.HP, 37685), (eParamType.DEF, 741)));
        stats.ratitydatas_rate.Add(new double[17]);
    }
    var copy = unit.Clone();
    copy.unlock_rarity_6_item.slot_3 = 0;
    Check(unit.GetHashCode() != copy.GetHashCode() && stats.GetBaseData(unit).RealHp == 39285, "current slot level only");
    var equipped = stats.GetBaseData(copy);
    var tp = stats.GetBaseDataForEnergyCalc(copy);
    Check(equipped.RealHp == 39185 && equipped.Dodge == 4 && tp.RealHp == 39185 && tp.Def == 751, "five-star slots");
    copy.unlock_rarity_6_item.slot_1 = 257;
    Check(stats.GetBaseData(copy).RealHp == 39185 && stats.GetBaseDataForEnergyCalc(copy).RealHp == 39185,
        "look up the byte unlock level after testing the original TP slot level");
    stats.unlockRarity6[0].hp = int.MaxValue;
    stats.unlockRarity6[2].hp = 1;
    long wrapped = 37685L + int.MinValue;
    var addSlots = typeof(UnitRarityData).GetMethod("AddHighRarityParameters", BindingFlags.NonPublic | BindingFlags.Instance)!
        .CreateDelegate<Func<BaseData, PCRCaculator.UnitData, bool, BaseData>>(stats);
    Check(addSlots(new BaseData { Hp = 37685 }, unit, false).RealHp == wrapped
        && stats.GetBaseDataForEnergyCalc(unit).RealHp == wrapped, "slot sum wraps before widening for HP");
    stats.unlockRarity6[0].atk = int.MaxValue;
    int atkIndex = (int)eParamType.ATK - 1;
    Check(addSlots(new BaseData { Atk = 1 }, unit, false).dataint[atkIndex] == int.MinValue * 100L,
        "panel ATK wraps before EX equipment");
    Check(addSlots(new BaseData { Atk = 1 }, unit, true).dataint[atkIndex] == 2147483648L * 100,
        "damaged energy adds the slot total in Int64");
    copy.unlock_rarity_6_item.slot_1 = 2;
    Check(stats.GetBaseData(copy).RealHp == 37685, "a missing panel row contributes zero");
    try
    {
        stats.GetBaseDataForEnergyCalc(copy);
        throw new InvalidOperationException("missing positive TP unlock level was accepted");
    }
    catch (KeyNotFoundException) { }
    copy.rarity = 6;
    Check(stats.GetBaseData(copy).RealHp == 37685 && stats.GetBaseDataForEnergyCalc(copy).Def == 741, "six-star base");
    unit.unlock_rarity_6_item = null;
    Check(stats.GetBaseData(unit).RealHp == 37685, "omitted slots");
    MainManager.Instance = oldManager;
}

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
    equip.exceedStatus = new() { [5] = new() { type_1 = 2, value_1 = 702 } };
    owner.exEquipExceedRank[0] = 5;
    Check(stats.GetBaseData(owner).Atk == 1087, "R5 replaces the default before adding substats and rounding once");
    var rankCopy = owner.Clone();
    rankCopy.exEquipExceedRank[0] = 0;
    Check(owner.ExceedRank(0) == 5 && stats.GetBaseData(rankCopy).Atk == 1027, "clone keeps independent EX ranks");
    owner.exEquipExceedRank = null;
    Check(owner.Clone().ExceedRank(0) == 0, "missing legacy rank is not the ordinary enhancement level");
    equip.exceedStatus = null;
    owner.exEquipLevel[0] = equip.enhanceRecordCount + 1;
    Check(stats.GetBaseData(owner).Atk == 1027, "five-star EX ignores the low-rarity enhancement range");
    owner.exEquipLevel[0] = equip.enhanceRecordCount;
    equip.rarity = 4;
    Check(stats.GetBaseData(owner).Atk == 1052, "ordinary EX growth ignores substats");
    equip.levelMax = 6;
    owner.exEquipLevel[0] = 3;
    Check(stats.GetBaseData(owner).Atk == 1036, "interpolate over the enhancement record count");
    var ratio = equip.GetType().GetMethod("GetEnhanceRatio", BindingFlags.NonPublic | BindingFlags.Instance)!
        .CreateDelegate<Func<int, double>>(equip);
    Check(ratio(0) == 0d && ratio(5) == 1d, "both ends of the low-rarity enhancement cache are valid");
    foreach (int level in new[] { -1, 6 })
    {
        try
        {
            ratio(level);
            throw new InvalidOperationException("extrapolated outside the low-rarity enhancement cache");
        }
        catch (ArgumentOutOfRangeException) { }

        owner.exEquipLevel[0] = level;
        try
        {
            stats.GetBaseData(owner);
            throw new InvalidOperationException($"returned a panel for invalid EX level {level}");
        }
        catch (ArgumentOutOfRangeException error)
        {
            Check(Equals(error.ActualValue, level), "the panel reports the invalid EX level");
        }
    }
    owner.exEquipLevel[0] = 0;
    Check(stats.GetBaseData(owner).Atk == 1012, "level zero still uses the default EX bonus");
    var steal = new PCRCaculator.SQL.ex_equipment_data { rarity = 5, default_life_steal = int.MaxValue };
    manager.UnitExEquips[owner.unitId] = Enumerable.Repeat(
        new Dictionary<int, PCRCaculator.SQL.ex_equipment_data> { [1] = steal }, 3).ToArray();
    owner.exEquip[1] = 1;
    int stealIndex = (int)eParamType.LIFE_STEAL - 1;
    Check(stats.GetBaseData(owner).dataint[stealIndex] == 0, "sum EX slots in Int32 before the nonnegative clamp");
    owner.exEquip[1] = 0;
    Check(stats.GetBaseData(owner).dataint[stealIndex] == int.MaxValue * 100L, "one slot without base stats");
    owner.level = 1;
    stats.ratitydatas_rate[0][stealIndex] = 1;
    Check(stats.GetBaseData(owner).dataint[stealIndex] == 0, "wrap base plus EX as Int32 before the clamp");
    // Both bases reach 2^31 after equipping. ATK wraps before the rate multiplication, HP stays positive.
    stats.ratitydatas_rate[0][(int)eParamType.HP - 1] = int.MaxValue / 2d;
    stats.ratitydatas_rate[0][(int)eParamType.ATK - 1] = (int.MaxValue - 1001d) / 2d;
    owner.uniqueEqLv = 1;
    manager.UniqueEquipmentDataDic[owner.unitId] = new PCRCaculator.SQL.unique_equip_enhance_rate[]
    {
        new() { baseData = new() { hp = 1, atk = 1 }, min_lv = 2, max_lv = -1 }
    };
    steal.default_hp = steal.default_atk = 100;
    var rated = stats.GetBaseData(owner);
    Check(rated.RealHp == 2_168_958_485L && rated.dataint[(int)eParamType.ATK - 1] == 2_126_008_812L * 100,
        $"sign-extend ATK before multiplying the EX rate: HP {rated.RealHp}, ATK {rated.dataint[(int)eParamType.ATK - 1] / 100}");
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

ConversionCheck.Run();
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
    manager.UnitRarityDic[425801] = new UnitRarityData
    {
        unitId = 425801, detailData = new UnitDetailData(),
        skillData = new PCRCaculator.UnitSkillData { EXskill = 11, EXskill_ev = 12, skill_1 = 13 }
    };
    manager.SkillDataDic[11] = new PCRCaculator.SkillData { skillactions = new[] { 1008 } };
    Action(1008, 1, 15, 1, 15);
    manager.SkillDataDic[13] = new PCRCaculator.SkillData { skillactions = new[] { 1009 } };
    Action(1009, 1, 10, 1);
    manager.SkillActionDic[1009].details[0] = (int)eParamType.DEF;
    foreach (var summonType in new[] { SummonAction.eSummonType.SUMMON, SummonAction.eSummonType.PHANTOM })
    foreach (int rank in new[] { 6, 7 })
    foreach (int stars in new[] { 4, 5 })
    foreach (bool inherit in new[] { true, false })
    foreach (bool useEx in new[] { true, false })
    {
        settings.exDivisionFixed = useEx;
        var scenario = $"{summonType} rank={rank} stars={stars} inherit={inherit} useEx={useEx}";
        var input = new PCRCaculator.UnitData(425801, 150, stars, rank);
        var summonData = TempData.CreateSummonUnitParameter(input, inherit, Evolution.NORMAL, Evolution.NORMAL).UniqueData;
        bool hasEx = inherit && rank == 7;
        Check(summonData.ExSkill.Count == (hasEx ? 1 : 0), $"EX slots: {scenario}");
        if (hasEx)
            Check(summonData.ExSkill[0].SkillId == (stars == 5 ? 12 : 11) && summonData.ExSkill[0].SkillLevel == 150,
                $"EX selection: {scenario}");
        // The same DEF passive in Free and Main should register twice, independently of EX.
        summonData.FreeSkill.Add(new SkillLevelInfo(13, 150, 0));
        var summon = new UnitCtrl
        {
            SummonType = summonType, unitActionController = new UnitActionController(), MagicStr = 0, Atk = 10131, Def = 0
        };
        typeof(UnitCtrl).GetField("staticBattleManager", flags)!.SetValue(summon, battle);
        typeof(UnitCtrl).GetProperty("OwnerPassiveAction")!.SetValue(summon, new Dictionary<eParamType, PassiveActionValue>());
        typeof(UnitCtrl).GetProperty("StartAtk")!.SetValue(summon, 10131L);
        typeof(UnitCtrl).GetProperty("StartMaxHP")!.SetValue(summon, 1000L);
        typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(summon, 1000L);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(summon, (LongWithEx)500L);
        UnitCtrl.InitializeExAndFreeSkill(summonData, ePassiveInitType.OWNER, 0, summon);
        bool registerEx = hasEx && useEx;
        Check(summon.OwnerPassiveAction.ContainsKey(eParamType.ATK) == registerEx, $"owner EX: {scenario}");
        Check(summon.OwnerPassiveAction[eParamType.DEF].Value == 20, $"Free and Main: {scenario}");
        summon.ApplyPassiveSkill(true, inherit);
        Check(summon.StartHpWithoutPassive == 500 && summon.MaxHp == (inherit ? 1100 : 1000)
            && summon.Hp == (inherit ? 550 : 500), $"team HP: {scenario}");
        int expectedAtk = inherit ? 10106 : 10131;
        if (registerEx)
            expectedAtk = stars == 5 ? 13600 : 12371;
        Check(summon.Atk == expectedAtk && summon.Def == (inherit ? 20 : 0), $"applied passives: {scenario}");
    }

    manager.UnitRarityDic[425801].skillData.EXskill_ev = 0;
    Check(TempData.CreateSummonUnitParameter(new PCRCaculator.UnitData(425801, 150, 5, 7), true, Evolution.NORMAL, Evolution.NORMAL)
        .UniqueData.ExSkill.Count == 0, "no placeholder for a missing summon EX");

    var summonSkills = manager.UnitRarityDic[425801].skillData;
    summonSkills.skill_1_ev = 14;
    manager.SkillDataDic[14] = new PCRCaculator.SkillData { skillactions = new[] { 1010 } };
    Action(1010, 1, 20, 1);
    manager.SkillActionDic[1010].details[0] = (int)eParamType.DEF;
    foreach (bool evolved in new[] { false, true })
    {
        // An equipped item alone does not determine the owner's active skill.
        var input = new PCRCaculator.UnitData(425801, 150, 5, 7) { uniqueEqLv = evolved ? 0 : 1 };
        var skills = TempData.CreateSummonUnitParameter(input, true,
            evolved ? Evolution.EVOLUTION : Evolution.NORMAL, Evolution.NORMAL).UniqueData;
        Check(skills.MainSkill.Single().SkillId == (evolved ? 14 : 13) && skills.MainSkill[0].SkillLevel == 150,
            "summons keep only the selected first skill");
        var summon = new UnitCtrl { SummonType = SummonAction.eSummonType.SUMMON };
        typeof(UnitCtrl).GetProperty("OwnerPassiveAction")!.SetValue(summon, new Dictionary<eParamType, PassiveActionValue>());
        UnitCtrl.InitializeExAndFreeSkill(skills, ePassiveInitType.OWNER, 0, summon);
        Check(summon.OwnerPassiveAction[eParamType.DEF].Value == (evolved ? 20 : 10),
            "base and evolved passives must not stack");
        Check(TempData.CreateUnitParameter(input).UniqueData.MainSkill.Count == 6, "ordinary skill slots unchanged");
    }

    summonSkills.skill_1 = 0;
    summonSkills.skill_2 = 15;
    summonSkills.skill_2_ev = 16;
    var lowRank = new PCRCaculator.UnitData(425801, 150, 5, 3) { uniqueEq2Lv = 1 };
    var selected = TempData.CreateSummonUnitParameter(lowRank, false, Evolution.EVOLUTION, Evolution.NORMAL).UniqueData.MainSkill;
    Check(selected.Select(skill => (skill.SkillId, skill.SkillLevel)).SequenceEqual(new[] { (14, 150), (15, 0) }),
        "substitute the first skill before filtering empty slots, keep the second base skill locked");
    var second = TempData.CreateSummonUnitParameter(lowRank, false, Evolution.NORMAL, Evolution.NORMAL).UniqueData.MainSkill.Single();
    Check(second.SkillId == 15 && second.SkillLevel == 0, "empty first slot does not move the second unlock rank");

    summonSkills.skill_1_rev = 17;
    summonSkills.skill_2_rev = 18;
    var mixed = TempData.CreateSummonUnitParameter(lowRank, false, Evolution.REVOLUTION, Evolution.EVOLUTION);
    Check(mixed.UniqueData.MainSkill.Select(s => (s.SkillId, s.SkillLevel)).SequenceEqual(new[] { (17, 150), (16, 0) }),
        "summon inherits the owner's two evolution types independently before rank gating");
    summonSkills.skill_1_rev = 0;
    var revolved = TempData.CreateSummonUnitParameter(lowRank, false, Evolution.REVOLUTION, Evolution.REVOLUTION);
    Check(revolved.UniqueData.MainSkill.Single().SkillId == 18,
        "missing revolution falls back to the original slot, never its evolution");
    summonSkills.skill_2_rev = 0;
    Check(TempData.CreateSummonUnitParameter(lowRank, false, Evolution.NORMAL, Evolution.REVOLUTION)
        .UniqueData.MainSkill.Single().SkillId == 15, "missing second revolution keeps its nonzero base skill");

    manager.databaseCache.unlockSkillRanks[202] = 3;
    Check(TempData.CreateSummonUnitParameter(lowRank, true, Evolution.NORMAL, Evolution.NORMAL).UniqueData.MainSkill.Single().SkillLevel == 150,
        "use the unlock rank of the original slot from the master table");
    manager.databaseCache.unlockSkillRanks[202] = 4;

    var source = TempData.CreateUnitParameter(lowRank);
    manager.SkillDataDic[15] = new PCRCaculator.SkillData { skillactions = new[] { 1011, 1012 } };
    foreach (int id in new[] { 1011, 1012 })
        manager.SkillActionDic[id] = new PCRCaculator.SkillAction
        {
            type = 15, details = new[] { 3, 425801, 1 },
            values = new[] { 0d, 0d, 0d, id == 1011 ? Math.BitDecrement(407d) : 0d, 0d, 0d, 0d }
        };
    var summons = (List<UnitUtility.SummonSkillData>)typeof(UnitUtility)
        .GetMethod("searchSummonSkill", BindingFlags.Static | BindingFlags.NonPublic)!
        .Invoke(null, new object[] { source, lowRank })!;
    Check(summons.Select(row => (row.Rarity, row.PromotionLevel)).SequenceEqual(new[] { (4, 7), (5, 3) }),
        "read summon Value4 as Single before truncation, zero falls back to the owner");

    Action(1006, 1, 70, 1);
    manager.SkillActionDic[1006].target_assigment = 2;
    Action(1007, 1, 90, 1);
    manager.SkillActionDic[1007].target_assigment = 2;
    manager.SkillActionDic[1007].details = new[] { (int)eParamType.HP, 0, 0 };
    manager.SkillDataDic[12].skillactions = new[] { 1001, 1005, 1006, 1007 };
    void CheckMissingPassive(int skillId)
    {
        var info = new SkillLevelInfo();
        info.SetSkillId(skillId);
        try
        {
            typeof(UnitCtrl).GetMethod("initializePassiveSkill", BindingFlags.Static | BindingFlags.NonPublic)!
                .Invoke(null, new object[] { info, ePassiveInitType.OWNER, 0, owner });
        }
        catch (TargetInvocationException e) when (e.InnerException is KeyNotFoundException) { return; }
        throw new InvalidOperationException("a nonzero missing skill or action must not be skipped");
    }
    CheckMissingPassive(123456);
    manager.SkillDataDic[123456] = new PCRCaculator.SkillData { skillactions = new[] { 0, 123457 } };
    CheckMissingPassive(123456);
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
    Check(TempData.CreateUnitParameter(unit).UniqueData.ExSkill.Single().SkillLevel == 0,
        "ordinary units retain their locked EX slot");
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

var roundBase = typeof(UnitUtility).GetMethod("round", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<double, int>>();
Check(roundBase(1.49d) == 1 && roundBase(Math.BitDecrement(1.5d)) == 2 && roundBase(-1.75d) == -1,
    "base stat half threshold after truncating to Int32");
Check(roundBase(int.MaxValue + .5d) == int.MinValue, "increment the Int32 part before widening");

bool x86 = RuntimeInformation.ProcessArchitecture is Architecture.X64 or Architecture.X86;
Check(roundBase(2147483648d) == (x86 ? int.MinValue + 1 : int.MinValue) && roundBase(-2147483649d) == int.MinValue,
    "native Int32 conversion precedes the fractional test and unchecked increment");
Check(roundBase(double.NaN) == (x86 ? int.MinValue : 0) && roundBase(double.PositiveInfinity) == int.MinValue + 1
    && roundBase(double.NegativeInfinity) == int.MinValue, "IL2CPP non-finite conversions");

Console.WriteLine("PASS AttributePrecisionProbe");

delegate bool ParseHp(string text, out long hp);

sealed class UniqueEquipmentSource : PCRApi.CN.IDataBaseManager
{
    public string DataVer => "unique-equipment-probe";
    public byte[] ResolveDatabase() => throw new NotSupportedException();
}
