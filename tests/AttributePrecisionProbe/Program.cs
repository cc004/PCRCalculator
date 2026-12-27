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

var baseData = new BaseData(99_999_999, 10000.49, 10000.50, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
Check(baseData.RealHp == 99_999_999 && baseData.CurrentHp == 99_999_999, "initial HP");
baseData = BaseData.Round(baseData);
Check(baseData.dataint[1] == 1_000_000 && baseData.dataint[2] == 1_000_100, "stat midpoint");

baseData.realhp = 99_999_999;
baseData.CurrentHp = 99_999_993;
Check(baseData.CurrentHp == 99_999_993 && baseData.RealHp == 99_999_999, "override stays independent");
var cap = typeof(BattleUtil).GetMethod("GetEffectiveParameter", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<LongWithEx, LongWithEx, LongWithEx>>();
Check((long)cap(1_900_000_000, 300_000_000) == 2_000_000_000, "upper bound");
Check((long)cap(2_100_000_000, -200_000_000) == 1_900_000_000, "clamp after adjustments");
Check((long)cap(-10, 30) == 30, "nonnegative base");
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

var ceil = typeof(BaseData).GetMethod("DivideRoundingUp", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<long, long, long>>();
Check(ceil(10100L * (100 + 100), 1_000_000) == 3, "same slot");
Check(2 * ceil(10100L * 100, 1_000_000) == 4, "separate slots");
Check(ceil(-199, 100) == -1, "negative ceiling");

var opening = typeof(GuildManager).GetMethod("DefaultOpeningHp", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<GuildPlayerGroupData, EnemyData, long>>();
var group = new GuildPlayerGroupData { isViolent = false };
var enemy = new EnemyData { unit_id = 314801, baseData = baseData };
foreach (var hp in new[] { 0L, 5_625_000L, 16_777_217L, 99_999_999L, 999_999_999L })
{
    baseData.CurrentHp = hp;
    Check(opening(group, enemy) == hp, "opening HP uses exact current HP");
}
group.isViolent = true;
Check(opening(group, enemy) == 49_999_998L, "violent boss uses maximum");
enemy.unit_id = 209000;
Check(opening(group, enemy) == 99_999_999L, "non-boss uses maximum");

var parse = typeof(GuildBossDataEditdr).GetMethod("TryParseCurrentHp", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<ParseHp>();
const long limit = long.MaxValue / 100;
Check(parse("0", out _) && parse(limit.ToString(), out var value) && value == limit, "current HP boundaries");
baseData.CurrentHp = limit;
Check(baseData.CurrentHp == limit && !parse((limit + 1).ToString(), out _) && !parse("-1", out _)
    && !parse("9223372036854775808", out _) && !parse("", out _), "reject overflow and invalid HP before save");

// Keep the same source bytes across the conversion change. The old cache
// could contain 100,000,000 even when the raw enemy HP was 99,999,999.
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
Console.WriteLine("PASS AttributePrecisionProbe");

delegate bool ParseHp(string text, out long hp);
