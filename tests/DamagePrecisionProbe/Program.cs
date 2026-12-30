using System.Reflection;
using Assets.Scrips;
using System.Runtime.InteropServices;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

{
    var source = new UnitCtrl { IsOther = true };
    var ally = new UnitCtrl { IsOther = true };
    typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.NonPublic | BindingFlags.Instance)!
        .SetValue(ally, new BattleManager { skipping = true });
    typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.Hp))!.SetValue(ally, (LongWithEx)1000L);
    var counter = new StrikeBackData { Source = source, Damage = 100 };
    int callbacks = 0;
    counter.Exec(ally, source, 0, () => callbacks++);
    Check((long)ally.Hp == 1000 && callbacks == 1, "skip a same-side counter and finish once");
}

{
    var target = new UnitCtrl { ToadDatas = new() };
    new UnityEngine.GameObject().AddComponent(target);
    target.Awake();
    var manager = new BattleManager { skipping = true };
    var clock = new CoroutineManager();
    clock.Init(new());
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(manager, clock);
    const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(target, manager);
    var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", hidden)!.GetValue(target)!;
    var effect = new DebuffDamageUpData
    {
        EffectType = DebuffDamageUpData.eEffectType.ADD,
        DebuffDamageUpValue = .02d, DebuffDamageUpLimitValue = 1.24d, DebuffDamageUpTimer = 180f
    };
    flags[(int)UnitCtrl.eAbnormalState.TAUNT] = true;
    Check(target.GetDebuffDamageUpValue() == 1d, "taunt alone grants no damage bonus");
    target.AddDebuffDamageUpData(effect);
    Check(target.GetDebuffDamageUpValue() == 1.02d, "taunt adds one negative effect");
    flags[(int)UnitCtrl.eAbnormalState.TAUNT] = false;
    flags[(int)UnitCtrl.eAbnormalState.UB_SILENCE] = true;
    Check(target.GetDebuffDamageUpValue() == 1.02d, "UB silence adds one negative effect");
    flags[(int)UnitCtrl.eAbnormalState.SILENCE] = true;
    flags[(int)UnitCtrl.eAbnormalState.TAUNT] = true;
    Check(target.GetDebuffDamageUpValue() == 1.06d, "silence, UB silence and taunt count separately");
    Check(target.GetNegativeEffectCount() == 3, "GiveValue and damage use the same negative effect count");
    effect.DebuffDamageUpLimitValue = 1.05d;
    Check(target.GetDebuffDamageUpValue() == 1.05d, "apply the cap after counting all effects");

    var reduction = new DebuffDamageUpData
    {
        EffectType = DebuffDamageUpData.eEffectType.SUBTRACT,
        DebuffDamageUpValue = Math.BitIncrement(.125d), DebuffDamageUpLimitValue = .6d, DebuffDamageUpTimer = 180f
    };
    target.AddDebuffDamageUpData(reduction);
    Check(target.GetDebuffDamageUpValue() == 1.05d * Math.BitDecrement(.625d),
        "preserve double precision when combining capped addition and subtraction");
    reduction.DebuffDamageUpLimitValue = .75d;
    Check(target.GetDebuffDamageUpValue() == 1.05d * .75d, "apply the subtraction floor before multiplying");
}

Check(BattleUtil.DoubleToLong(16_777_216.999999996) == 16_777_217L, "wide round");
Check(BattleUtil.DoubleToLong(2_147_483_648.9999995) == 2_147_483_649L, "64-bit conversion");
Check(BattleUtil.DoubleToIntReverseTruncate(1000.00001) == 1001, "positive reverse");
Check(BattleUtil.DoubleToLongReverseTruncate(-1000.00001) == -1001L, "negative reverse");
Check(BattleUtil.DoubleToLongReverseTruncate(Math.BitIncrement(1000d)) == 1000L, "near integer");
Check(BattleUtil.DoubleToIntReverseTruncate(-2.125d) == -3, "int reverse uses floor below zero");
Check(BattleUtil.DoubleToLongReverseTruncate(4_294_967_296.25d) == 4_294_967_297L &&
      BattleUtil.DoubleToLongReverseTruncate(Math.BitDecrement(-4_294_967_296d)) == -4_294_967_296L,
      "keep the whole part and rounded result in Int64");
var cpu = RuntimeInformation.ProcessArchitecture;
bool x86 = cpu == Architecture.X64 || cpu == Architecture.X86;
bool arm32 = cpu == Architecture.Arm;
Check(BattleUtil.DoubleToIntReverseTruncate(double.NaN) == (x86 ? int.MinValue : 0),
    "native Int32 unordered conversion");
Check(BattleUtil.DoubleToIntReverseTruncate(2147483647.25d) == (x86 ? int.MinValue : int.MaxValue) &&
      BattleUtil.DoubleToIntReverseTruncate(-2147483648.25d) == int.MinValue, "native Int32 overflow");
foreach (var (input, expected) in new (double, long)[]
{
    (double.NaN, x86 ? long.MinValue : 0L), (double.PositiveInfinity, long.MinValue),
    (double.NegativeInfinity, arm32 ? 1L : long.MinValue),
    (double.MaxValue, x86 ? long.MinValue : arm32 ? -1L : long.MaxValue),
    (9223372036854775808d, x86 || arm32 ? long.MinValue : long.MaxValue),
    (Math.BitDecrement(9223372036854775808d), 9223372036854774784L)
})
{
    Check(BattleUtil.DoubleToLong(input) == expected && BattleUtil.DoubleToLongReverseTruncate(input) == expected,
        "scalar Int64 boundary");
    Check((long)BattleUtil.DoubleToLong((DoubleWithEx)input) == expected &&
          (long)BattleUtil.DoubleToLongReverseTruncate((DoubleWithEx)input) == expected,
        "keep Int64 through the expression result");
}
Check(BattleUtil.DoubleToPerMile(3_123_456.7891) == 3_123_456.789, "uncapped per mille");
Check((double)BattleUtil.ReverseTruncateParameter(-1000.00001) == -1001, "shield parameter");

var boss = new MasterEnemyMParts.EnemyMParts(90, 31, 42, 53, 64, 75);
Check(Enumerable.Range(1, 5).Select(boss.GetChildUnitId).SequenceEqual(new[] { 31, 42, 53, 64, 75 }),
    "multipart enemy slots are one-based");
Check(typeof(PartsData).GetMethod("Initialize", new[] { typeof(MasterEnemyMParts.EnemyMParts), typeof(BattleManager) }) != null,
    "multipart initialization takes the battle manager");

var wide = new WidePart { Owner = new UnitCtrl() };
var resist = typeof(BasePartsData).GetField("debuffResistIdDictionary", BindingFlags.Instance | BindingFlags.NonPublic)!;
var resistance = (Dictionary<int, Dictionary<UnitCtrl.BuffParamKind, int>>)resist.GetValue(wide)!;
resistance[0] = new() { [UnitCtrl.BuffParamKind.ATK] = 30 };
var absolute = BuffDebuffAction.eChangeParameterType.FIXED;
var percent = BuffDebuffAction.eChangeParameterType.PERCENTAGE;
Check((int)UnitCtrl.BuffParamKind.NONE == 211 && UnitCtrl.BuffParamKind.NONE == UnitCtrl.BuffParamKind.NUM,
      "buff sentinel");
var kind = BuffDebuffAction.GetChangeParamKind(210);
Check(kind == UnitCtrl.BuffParamKind.DEBUFF_ENHANCE && (int)kind == 210 &&
      AbnormalStateDefine.IS_EFFECT_BOSS_BODY_ONLY[kind], "debuff enhancement targets the boss body");
wide.Owner.StartDebuffEnhance = 40_407_330;
wide.Owner.DebuffEnhance = -505;
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(wide, 10, percent, kind, true) == 4_040_733,
    "debuff enhancement uses the wide initial stat and bypasses resistance");
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(wide, 10,
    BuffDebuffAction.eChangeParameterType.CURRENT_VALUE_PERCENTAGE, kind, true) == 51, "current debuff enhancement uses magnitude and ceiling");
wide.Owner.BuffEnhance = -35;
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(wide, 10,
    BuffDebuffAction.eChangeParameterType.CURRENT_VALUE_PERCENTAGE, UnitCtrl.BuffParamKind.BUFF_ENHANCE, true)
    == 4, "current enhancement uses raw -35 before magnitude and ceiling, with no debuff sign");
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(wide, 10, absolute, UnitCtrl.BuffParamKind.DEF, true)
    == -10, "ordinary debuffs keep their sign");
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(wide, 100, percent, UnitCtrl.BuffParamKind.ATK, false)
    == 40_407_330, "base ATK is not rounded through float");
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(wide, 100, absolute, UnitCtrl.BuffParamKind.ATK, true)
    == -70, "resistance keeps double precision");
typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.StartMaxHP))!.SetValue(wide.Owner, 40_407_330L);
Check((long)BuffDebuffAction.CalculateBuffDebuffParam(wide, 10, percent, UnitCtrl.BuffParamKind.MAX_HP, false)
    == -4_040_733, "wide start HP in percentage debuffs");

{
    var attack = (AttackAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AttackAction));
    attack.Initialize();
    new UnityEngine.GameObject().AddComponent(wide.Owner);
    wide.Owner.Awake();
    wide.Owner.Atk = 0;
    attack.ActionExecTimeList = new() { new() };
    attack.ActionWeightSum = 1d;
    attack.LimitDamageDictionaryAtk = new() { [wide] = 100 };
    attack.LimitDamageDictionaryMgc = new() { [wide] = 100 };
    var create = typeof(AttackAction).GetMethod("createDamageData", BindingFlags.Instance | BindingFlags.NonPublic)!;
    foreach (bool physical in new[] { true, false })
    {
        var hit = (DamageData)create.Invoke(attack, new object[] { wide.Owner, wide, 0,
            new ValueDictionary { [eValueNumber.VALUE_1] = 0, [eValueNumber.VALUE_3] = 0,
                [eValueNumber.VALUE_5] = 0, [eValueNumber.VALUE_6] = 0, [eValueNumber.VALUE_7] = 0 },
            AttackActionBase.eAttackType.PHYSICAL, false, new Skill(), eActionType.ATTACK, physical })!;
        double first = Math.BitDecrement(40d);
        Check(hit.LimitDamageFunc(first) == first && hit.LimitDamageFunc(80d) == 60d &&
            hit.LimitDamageFunc(1d) == 0d, "charge 40 to the damage limit without rounding the outgoing hit");
    }
}

{
    UnitCtrl Fighter(bool isOther)
    {
        var unit = new UnitCtrl { IsOther = isOther };
        new UnityEngine.GameObject().AddComponent(unit);
        unit.Awake();
        unit.Atk = 0;
        return unit;
    }
    var attack = (AttackAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AttackAction));
    attack.Initialize();
    attack.ActionExecTimeList = Enumerable.Repeat(new Elements.ActionExecTime { Weight = 1d }, 3).ToList();
    attack.ActionWeightSum = 3d;
    attack.LimitDamageDictionaryAtk = new();
    attack.LimitDamageDictionaryMgc = new();
    var create = typeof(AttackAction).GetMethod("createDamageData", BindingFlags.Instance | BindingFlags.NonPublic)!;
    (long total, long damage) Hit(UnitCtrl from, UnitCtrl to, int index)
    {
        var hit = (DamageData)create.Invoke(attack, new object[] { from, new BasePartsData { Owner = to }, index,
            new ValueDictionary { [eValueNumber.VALUE_1] = 300, [eValueNumber.VALUE_3] = 0,
                [eValueNumber.VALUE_5] = 0, [eValueNumber.VALUE_6] = 0, [eValueNumber.VALUE_7] = 0 },
            AttackActionBase.eAttackType.PHYSICAL, false, new Skill(), eActionType.ATTACK, true })!;
        return ((long)hit.TotalDamageForLogBarrier, (long)hit.Damage);
    }

    var attacker = Fighter(false);
    var victim = Fighter(true);
    attacker.AccumulativeDamageSourceDataDictionary[1] = new(eAccumulativeDamageType.FIXED, 10, 5);
    Check(Hit(attacker, victim, 0) == (330, 100), "the first hit already counts the ramp of later segments");
    Check(Hit(attacker, victim, 1) == (330, 110), "segment offsets start from the first hit");
    Check(Hit(attacker, victim, 2) == (330, 120), "the total stays the same through the last segment");

    var stacked = Fighter(false);
    victim = Fighter(true);
    for (int i = 0; i < 2; i++)
        stacked.AccumulativeDamageSourceDataDictionary[i] = new(eAccumulativeDamageType.PERCENTAGE, 10, 5);
    Hit(stacked, victim, 0);
    Check(Hit(stacked, victim, 1) == (360, 120), "every source scales the unboosted segment");
}

var weights = Enumerable.Repeat(new Elements.ActionExecTime { Weight = 1.3d }, 10);
var action = (AttackAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AttackAction));
action.Value = new ValueDictionary();
var controller = new UnitActionController { Attack = new Skill { ActionParameters = new() { action } } };
controller.SetAttackValue(3333);
Check((double)action.Value[eValueNumber.VALUE_3] == 1d + 3333d / 10000d, "normal attack keeps the double multiplier");
controller.SetAttackValue(0);
Check((double)action.Value[eValueNumber.VALUE_3] == 1d, "normal attack resets its multiplier");
foreach (var beat in weights) action.ActionWeightSum += beat.Weight;
Check(action.ActionWeightSum == 13.000000000000002d, "unrounded sequential weights");

{
    var reuse = (ActionParameter)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ActionParameter));
    reuse.Initialize();
    reuse.ExecedMultiBossList = new();
    reuse.AllSealDamageCutExecValueDic = new();
    var budgets = new[]
    {
        reuse.ReductionDamageDictionaryAtk, reuse.ReductionDamageDictionaryMgc, reuse.ReductionDamageDictionaryAll,
        reuse.ReductionDamageDictionaryAtkForEnergy, reuse.ReductionDamageDictionaryMgcForEnergy, reuse.ReductionDamageDictionaryAllForEnergy
    };
    reuse.ReadyAction(null, null, null);
    foreach (var budget in budgets) budget[wide] = 80;
    reuse.ReadyAction(null, null, null);
    Check(budgets.All(budget => budget.Count == 0), "reset all damage and TP reduction budgets on recast");
}

// Replay D4, skill 135700103. Each source weight is a float, but the client adds them as doubles.
action.ActionWeightSum = 0;
for (int i = 0; i < 10; ++i) action.ActionWeightSum += (double)1.3f;
Check(BattleUtil.DoubleToLong(2_212_490d * (double)1.3f / action.ActionWeightSum) == 221_249L,
    "the source float must not narrow the running sum");

var td = new TranscendDamageDataForSkillAction { TranscendRate = 2, TranscendLimit = 3 };
double Extra(double hit, double total) => td.CalcTranscendDamage((DoubleWithEx)hit, (DoubleWithEx)total);
Check(Extra(3, 0) == 0 && Extra(3, 10) == .9d, "transcend operation order");

{
    var branch = (IfHasTargetAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(IfHasTargetAction));
    branch.Value = new ValueDictionary
    {
        [eValueNumber.VALUE_1] = Math.BitDecrement(3d),
        [eValueNumber.VALUE_2] = Math.BitDecrement(5d)
    };
    branch.ActionDetail1 = branch.ActionDetail2 = action.ActionId;
    action.TargetList = new();
    var skill = new Skill { ActionParameters = new() { action } };
    branch.ExecAction(null, null, 0, null, skill, 0, null, branch.Value);
    Check(skill.EffectBranchId == 5, "no-target branch rounds near-integer effect ID");
    action.TargetList.Add(wide);
    branch.ExecAction(null, null, 0, null, skill, 0, null, branch.Value);
    Check(skill.EffectBranchId == 3, "target branch rounds near-integer effect ID");
}

// ScriptManager opens logger.txt in the working directory.
var originalDirectory = Environment.CurrentDirectory;
var sandbox = Directory.CreateTempSubdirectory();
try
{
    Environment.CurrentDirectory = sandbox.FullName;
    var manager = new ScriptManager(null);
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    var vars = (Dictionary<string, double>)typeof(ScriptManager).GetField("variables", flags)!.GetValue(manager)!;
    vars["seed"] = 1;
    double Eval(string expression)
    {
        typeof(ScriptManager).GetMethod("CompileScript", flags)!.Invoke(manager, new[] { $"eval {expression},result" });
        var code = (Func<int, (int, bool)>[])typeof(ScriptManager).GetField("compiled", flags)!.GetValue(manager)!;
        code[0](0);
        return vars["result"];
    }
    var previousMain = PCRCaculator.MainManager.Instance;
    try
    {
        var main = PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
        main.databaseCache.tpRecoveryAttenuation = main.databaseCache.lifeStealAttenuation =
            new PCRCaculator.SQL.RecoveryAttenuation[] {
                new() { limit_value = -1, correction_value = .25 },
                new() { limit_value = 100, correction_value = 1 },
                new() { limit_value = 200, correction_value = .5 }
            };
        Check(Eval("pure:80|pure:0.002|attenuateTp:0:1|SetEnergy:2") == .002d, "script preserves sub-tier TP");
        Check(Eval("pure:150|pureLong:9223372036854775658|attenuateDrainLong:0:1") == (double)(1L << 62),
            "script compares the signed drain sum before converting to Double");
    }
    finally { PCRCaculator.MainManager.Instance = previousMain; }
    Check(Eval("pure:11000000|barrier:100000:10000000:0|pure:11023|mul:1:2|pure:0.005|mul:3:4|min:1000:5|max:0:6:SetEnergy") == 51.305,
        "a marked shield expression keeps double precision until TP is quantized");
    Check(Eval("pure:23.999999999999996|floor:0:TruncateLong") == 24 &&
        Eval("pure:-4.5|floor:0:TruncateLong") == -4 && Eval("pure:-4.5|floor:0") == -5, "per-outcome truncation and legacy floor");
    Check(Eval("pure:2.25|ReverseLong:0") == 3, "earlier ReverseLong root");
    Check(Eval("pure:-2.25|ceil:0:ReverseLong") == -3, "negative reverse root");
    Check(Eval("pure:1.0000000000000102|ceil:0:ReverseInt") == 2, "near tolerance");
    Check(Eval("pure:16777217") == 16777216, "legacy literal");
    Check(Eval("pure:16777216|pure:1|add:0:1") == 16777216, "legacy intermediate");
    Check(Eval("pure:16777217:WideInt") == 16777217, "wide literal");
    Check(Eval("pure:-16777217:WideInt|pure:16777216|add:0:1") == -1, "wide intermediate");
    if (!typeof(LongWithEx).IsValueType)
    {
        var draw = DoubleWithEx.Binomial(.5d, false, "rnd:0:499", 0);
        var split = BattleUtil.DoubleToLong(6999999d + 2d * draw) * (LongWithEx)1399999999L / (LongWithEx)1400000199L;
        var text = new System.Text.StringBuilder();
        typeof(LongWithEx).GetMethod("ToExpression", flags)!.Invoke(split, new object[] { text, 123456, 0 });
        string expression = text.ToString().TrimEnd('|');
        Check(expression.Contains("mulLong:") && expression.Contains("divLong:"), "export integer split");
        for (int seed = 201; seed <= 232; seed++)
        {
            DoubleWithEx.SetState(seed);
            vars["seed"] = seed;
            long expected = (6999999L + 2L * (long)draw.Emulate(seed)) * 1399999999L / 1400000199L;
            Check(split.Emulate(seed) == expected && Eval(expression) == expected, "script and memory split identically");
        }

        const long floor = 1L << 53;
        var above = typeof(LongWithEx).GetMethod("Above", flags)!.CreateDelegate<Func<LongWithEx, long, DoubleWithEx>>();
        var choose = typeof(LongWithEx).GetMethod("SelectCritical", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Func<DoubleWithEx, LongWithEx, LongWithEx, LongWithEx>>();
        var before = (LongWithEx)(floor + 2L) - BattleUtil.DoubleToLong(2d * draw);
        var after = choose(above(before, floor), (before - (LongWithEx)1L).Max(floor), before);
        var loss = (before - after).Max(0L);
        text.Clear();
        typeof(LongWithEx).GetMethod("ToExpression", flags)!.Invoke(loss, new object[] { text, 123457, 0 });
        expression = text.ToString().TrimEnd('|');
        var losses = new HashSet<long>();
        for (int seed = 201; seed <= 232; ++seed)
        {
            DoubleWithEx.SetState(seed);
            vars["seed"] = seed;
            long expected = draw.Emulate(seed) == 0d ? 1L : 0L;
            Check(loss.Emulate(seed) == expected && Eval(expression) == expected, "keep HP floor selection in Int64");
            losses.Add(expected);
        }
        Check(losses.Count == 2, "exercise both HP floor branches");
    }
    Check(Eval("pure:7000001|pure:1399999999:WideInt|mulLong:0:1|pure:1400000199:WideInt|divLong:2:3") == 6999999,
        "keep the exact product beyond Double precision until integer division");
    Check(Eval("pureLong:9007199254740993|pure:9007199254740992:WideInt|subLong:0:1") == 1,
        "integer literals retain the low bit beyond 2^53");
    Check(Eval("pureLong:9007199254740993|aboveLong:9007199254740992:0") == 1,
        "compare Int64 HP before converting to Double");
    Check(Eval("pure:1|pure:0|div:0:1|selectDouble:0:0:2") == 1,
        "an unselected infinite result does not poison the selected branch");
    Check(Eval("pure:2147483649:WideInt|ceil:0:ReverseLong") == 2147483649, "wide reverse");
}
finally
{
    Environment.CurrentDirectory = originalDirectory;
    ((StreamWriter)typeof(ScriptManager).GetField("logger", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Dispose();
    sandbox.Delete(true);
}

{
    var turns = new CoroutineManager();
    var blackout = new List<UnitCtrl>();
    turns.Init(blackout);
    var battle = new BattleManager { skipping = true };
    typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
    var owner = new UnitCtrl();
    var caster = new UnitCtrl();
    const BindingFlags state = BindingFlags.Instance | BindingFlags.NonPublic;
    typeof(UnitCtrl).GetField("staticBattleManager", state)!.SetValue(owner, battle);
    typeof(UnitCtrl).GetField("staticBattleManager", state)!.SetValue(caster, battle);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(owner, (LongWithEx)1L);
    typeof(UnitCtrl).GetProperty("Hp")!.SetValue(caster, (LongWithEx)1L);
    typeof(UnitCtrl).GetField("_idleOnly", state)!.SetValue(caster, true);
    var source = new UnitActionController();
    typeof(UnitActionController).GetField("staticBattleManager", BindingFlags.Instance | BindingFlags.NonPublic)!
        .SetValue(source, battle);
    var seal = (AttackSealActionForAllEnemy)System.Runtime.CompilerServices.RuntimeHelpers
        .GetUninitializedObject(typeof(AttackSealActionForAllEnemy));
    seal.SkipAppendIsAlreadyExeced = true;
    seal.MasterData = new MasterSkillAction.SkillAction(new PCRCaculator.SkillAction
    {
        details = new[] { 1, 1, 0 }, values = new[] { 0d, 0d, 3d, 0d, 10d, 1d, 0d }
    });
    seal.Value = new() { [eValueNumber.VALUE_1] = Math.BitDecrement(3d), [eValueNumber.VALUE_2] = Math.BitDecrement(57d) };
    seal.SetLevel(2);
    void Apply() => seal.ExecAction(caster, new BasePartsData { Owner = owner }, 0, source, new Skill(), 0, null, seal.Value, _ => { });
    Apply();
    var data = owner.AttackSealDataDictionary.Values.Single();
    Check(data.maxCount == 3 && (int)data.iconType == 56, "round count but truncate icon");
    Check(data.LimitTime == 12f && data.SealEffectTime == 3f, "separate application window and seal lifetime");
    seal.Value[eValueNumber.VALUE_3] = 4;
    seal.Value[eValueNumber.VALUE_5] = 15;
    Apply();
    Check(data.LimitTime == 15f && data.SealEffectTime == 3f, "recast only refreshes the window");
    blackout.Add(caster);
    turns._Update();
    Check(data.LimitTime == 15f, "the caster's blackout does not advance the target's seal");
    blackout[0] = owner;
    turns._Update();
    Check(data.LimitTime == 15f - BattleManager.DeltaTime_60fps, "the target's clock advances even when the caster is idle");
}

{
    const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
    bool scalar = typeof(DoubleWithEx).IsValueType;
    var amount = scalar ? typeof(double) : typeof(DoubleWithEx);
    var result = scalar ? typeof(long) : typeof(LongWithEx);
    var barrier = typeof(UnitCtrl).GetMethod("execBarrier", instance)!.GetParameters();
    var recover = typeof(UnitCtrl).GetMethod("setRecoveryAndGetOverRecovery", instance)!;
    Check(barrier[1].ParameterType == amount.MakeByRefType() && barrier[2].ParameterType == result.MakeByRefType() &&
          recover.GetParameters()[0].ParameterType == result && recover.ReturnType == result,
          "carry Double damage and Int64 excess through the barrier boundary");
    var reduce = typeof(UnitCtrl).GetMethod("applyReductionDamage", instance)!.GetParameters();
    var impl = typeof(UnitCtrl).GetMethod("applyReductionDamageImpl", instance)!.GetParameters();
    Check(reduce[3].ParameterType == amount.MakeByRefType() && reduce[4].ParameterType == amount.MakeByRefType() &&
          impl[1].ParameterType == amount.MakeByRefType() && impl[2].ParameterType == amount.MakeByRefType(),
          "pass both damage channels by reference without changing the build's numeric type");
    var category = UnitCtrl.eAbnormalStateCategory.REDUCTION_ALL_DAMAGE;
    wide.Owner.SetCategoryDataSafe(category, new() { MainValue = 30d, Source = wide.Owner });
    object input = scalar ? (object)100d : (DoubleWithEx)100d;
    object[] inputs = { new DamageData { ActionType = eActionType.ATTACK }, input, input, category,
        null!, null!, scalar ? (object)false : (DoubleWithEx)0d };
    typeof(UnitCtrl).GetMethod("applyReductionDamageImpl", instance)!.Invoke(wide.Owner, inputs);
    double ReadAmount(object value) => scalar ? (double)value : (double)(DoubleWithEx)value;
    Check(ReadAmount(inputs[1]) == 70d && ReadAmount(inputs[2]) == 70d, "no target required without reduction ledgers");
    foreach (var attackType in new[] { eActionType.ATTACK, eActionType.RATIO_DAMAGE, eActionType.UPPER_LIMIT_ATTACK, eActionType.ATTACK_FIELD })
    {
        var hpLedger = (System.Collections.IDictionary)Activator.CreateInstance(impl[4].ParameterType)!;
        var tpLedger = (System.Collections.IDictionary)Activator.CreateInstance(impl[5].ParameterType)!;
        inputs[0] = new DamageData { ActionType = attackType, Target = wide };
        inputs[4] = hpLedger;
        inputs[5] = tpLedger;
        for (int segment = 0; segment < 2; ++segment)
        {
            inputs[1] = inputs[2] = input;
            typeof(UnitCtrl).GetMethod("applyReductionDamageImpl", instance)!.Invoke(wide.Owner, inputs);
            double expected = segment == 0 || attackType == eActionType.ATTACK_FIELD ? 70d : 100d;
            Check(ReadAmount(inputs[1]) == expected && ReadAmount(inputs[2]) == expected, $"reduction budget {attackType} {segment}");
        }
    }
    Check(typeof(UnitCtrl).GetMethod("setDamageImpl", instance)!.ReturnType == result, "damage result type");
}

{
    var oldBattle = BattleManager.Instance;
    try
    {
        BattleManager.Instance = new BattleManager();
        GiveValueAdditiveAction CountAction(int id, double kind) => new()
        {
            ActionId = id, ExecTime = new[] { 0f },
            Value = new ValueDictionary { [eValueNumber.VALUE_1] = kind, [eValueNumber.VALUE_6] = 0d }
        };
        var hit = new ActionParameter { ActionId = 103001101, ExecTime = new[] { 0f } };
        var first = CountAction(103001102, 2d);
        var second = CountAction(103001104, 2d);
        var skill = new Skill { ActionParameters = new() { hit, first, second } };
        CountAction(1, Math.BitDecrement(2d)).ExecActionOnStart(skill, null, null);
        Check(!skill.IsDefeatNumberCountSubscribed, "the value immediately below two does not subscribe");
        first.ExecActionOnStart(skill, null, null);
        second.ExecActionOnStart(skill, null, null);
        hit.OnDefeatEnemy();
        Check(skill.IsDefeatNumberCountSubscribed && skill.DefeatEnemyCount == 1, "one count for two consumers in 1030011");
        skill.DefeatEnemyCount = 0;
        second.ExecActionOnStart(skill, null, null);
        first.OnDefeatEnemy();
        Check(skill.DefeatEnemyCount == 1, "resetting the count preserves one subscription on every action");
    }
    finally { BattleManager.Instance = oldBattle; }
}

Console.WriteLine("PASS DamagePrecisionProbe");

sealed class WidePart : BasePartsData
{
    public override long GetStartAtk() => 40_407_330;
}
