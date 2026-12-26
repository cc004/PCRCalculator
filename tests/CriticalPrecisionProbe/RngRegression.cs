using System.Reflection;
using Elements;
using Elements.Battle;
using Rule = PCRCaculator.Guild.GuildRandomSpecialData;
using PCRCaculator.Guild;
using Rng = UnityEngine.Random;

internal static class RngRegression
{
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    internal static void Run(UnitCtrl actor, Target victim, Skill skill, AttackAction action)
    {
        var prior = BattleManager.OnCallRandom;
        var state = Rng.state;
        int counter = BattleManager.randomCounter;
        var game = MyGameCtrl.Instance;
        var main = PCRCaculator.MainManager.Instance;
        try
        {
            var settings = new GuildRandomData();
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData { isGuildBattle = true, randomData = settings } };
            PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
            new UnityEngine.GameObject().AddComponent(actor);
            actor.Awake();
            CheckAccuracy(actor, victim, skill, action, settings);
        }
        finally
        {
            MyGameCtrl.Instance = game;
            PCRCaculator.MainManager.Instance = main;
            Rng.state = state;
            BattleManager.randomCounter = counter;
            BattleManager.OnCallRandom = prior;
        }
    }

    private static void CheckAccuracy(UnitCtrl actor, Target victim, Skill skill,
        AttackAction action, GuildRandomData settings)
    {
        var judge = typeof(AttackActionBase).GetMethod("judgeMiss", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var states = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr",
            BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(actor)!;
        var log = new List<RandomData>();
        BattleManager.OnCallRandom = log.Add;
        void Test(bool miss, params int[] types)
        {
            log.Clear();
            BattleManager.randomCounter = 0;
            Rng.InitState(8128);
            bool actual = (bool)judge.Invoke(action, new object[] { victim, actor, 0, null, skill, 0f,
                null, AttackActionBase.eAttackType.PHYSICAL })!;
            Check(actual == miss && log.Select(x => x.type).SequenceEqual(types), "accuracy and darkness order");
            Check(log.Select(x => x.randomResult).SequenceEqual(new[] { 46, 336 }.Take(types.Length)),
                "accuracy events keep original samples");
            Check(Rng.Range(0, 1000) == (types.Length == 1 ? 336 : 20), "next RNG position");
        }

        Test(true, 2);
        settings.ForceIgnoreDodge_player = true;
        Test(false, 2);
        actor.IsOther = true;
        Test(true, 2);
        settings.ForceIgnoreDodge_enemy = true;
        Test(false, 2);
        actor.IsOther = false;
        states[(int)UnitCtrl.eAbnormalState.PHYSICS_DARK] = true;
        actor.SetCategoryDataSafe(UnitCtrl.eAbnormalStateCategory.PHYSICAL_DARK, new() { MainValue = 0 });
        Test(false, 2, 3);
        skill.CountBlind = true;
        skill.CountBlindType = AttackActionBase.eAttackType.PHYSICAL;
        Test(false, 2);
        skill.CountBlind = false;
        states[(int)UnitCtrl.eAbnormalState.PHYSICS_DARK] = false;
        settings.ForceIgnoreDodge_player = settings.ForceIgnoreDodge_enemy = false;
        var miss = new Rule { sourceNum = Rule.UnitType.ALLPLAYER, targetNum = Rule.UnitType.BOSS,
            sourceSkillNum = Rule.skillNameType.SKILL1, sourceSkillType = Rule.skillType.ATK,
            resuleType = Rule.ResultType.FORCE_MISS };
        var crit = new Rule { sourceNum = miss.sourceNum, targetNum = miss.targetNum,
            sourceSkillNum = miss.sourceSkillNum, sourceSkillType = miss.sourceSkillType,
            resuleType = Rule.ResultType.FORCE_CRI };
        actor.MainSkillIdList = new() { 3016002 };
        skill.SkillId = 3016002;
        victim.Owner.IsBoss = victim.Owner.IsOther = true;
        victim.DodgeRate = 0;
        int dodges = 0;
        victim.Owner.OnDodge = () => dodges++;
        Test(false, 2);
        settings.randomSpecialDatas = new() { miss, crit };
        Test(true, 2);
        action.ActionType = eActionType.UPPER_LIMIT_ATTACK;
        Test(true, 2);
        settings.randomSpecialDatas.Reverse();
        Test(true, 2);
        Check(dodges == 3, "forced misses at zero dodge dispatch once per attack");
        settings.randomSpecialDatas = new() { crit };
        Test(false, 2);
        settings.randomSpecialDatas = new() { miss };
        settings.ForceIgnoreDodge_player = true;
        Test(false, 2);
        settings.ForceIgnoreDodge_player = false;
        CheckUpperLimitCritical(actor, skill, settings, miss, crit);
    }

    private static void CheckUpperLimitCritical(UnitCtrl source, Skill skill, GuildRandomData settings, Rule miss, Rule crit)
    {
        // Independently exercise the non-pre-rolled damage path. An accuracy
        // rule must never be reinterpreted as a critical result here.
        var part = new Target();
        var unit = part.Owner;
        new UnityEngine.GameObject().AddComponent(unit);
        unit.Awake();
        unit.IsOther = true;
        miss.targetNum = crit.targetNum = Rule.UnitType.ALLPLAYER;
        const BindingFlags member = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(UnitCtrl).GetField("staticBattleManager", member)!.SetValue(unit, new BattleManager { skipping = true });
        typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 10000L);
        typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);
        typeof(PCRCaculator.MainManager).GetField("playerSetting", member)!.SetValue(
            PCRCaculator.MainManager.Instance, new PCRCaculator.PlayerSetting());
        var upper = (UpperLimitAttackAction)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(UpperLimitAttackAction));
        upper.ActionType = eActionType.UPPER_LIMIT_ATTACK;
        skill.ActionParameters = new() { upper };
        void Settle(bool expected, float rate, params Rule[] rules)
        {
            settings.randomSpecialDatas = new(rules);
            bool? actual = null;
            unit.OnDamage = (_, _, critical) => actual = critical;
            var damage = new DamageData
            {
                ActionType = eActionType.UPPER_LIMIT_ATTACK, DamageType = DamageData.eDamageType.ATK,
                Source = source, Target = part, Damage = 100, IgnoreDef = true, TargetIncludeMyTeam = true,
                IgnoreStrikeBackAndAllUnitDamageCutTrigger = true, CriticalRate = rate, CriticalDamageRate = 1d
            };
            var amount = unit.SetDamage(damage, true, upper.ActionId, _hasEffect: false, _skill: skill,
                _energyAdd: false, _noMotion: true);
            Check(actual == expected && amount == (expected ? 200 : 100), "upper-limit critical decision");
        }
        Settle(false, 0, miss);
        Settle(true, 0, crit, miss);
        miss.resuleType = Rule.ResultType.FORCE_ACC;
        Settle(true, 1, miss);
        crit.resuleType = Rule.ResultType.FORCE_NORMAL;
        Settle(false, 1, crit, miss);
    }
}
