using System.Collections;
using System.Reflection;
using Elements;
using Elements.Battle;
using State = Elements.UnitCtrl.eAbnormalState;

internal static class EnvironmentSlipCheck
{
    internal static void Run(BattleManager battle)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var update = typeof(UnitCtrl).GetMethod("UpdateSlipDamage", hidden)!;
        var source = new UnitCtrl { TalentIds = new() { 1 } };
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(source, battle);
        source.SetTalentFormationBonus(new() { [1] = 2000 });

        // Only the action flag bypasses immunity. The separate argument goes into the status record.
        foreach (var immunity in new[] { State.NONE, State.NO_DAMAGE_MOTION, State.NO_ABNORMAL })
        foreach (bool environment in new[] { false, true })
        foreach (bool stored in new[] { false, true })
        {
            var target = Target(true);
            if (immunity != State.NONE)
            {
                var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", hidden)!.GetValue(target)!;
                flags[(int)immunity] = true;
            }
            var record = new AbnormalStateCategoryData();
            target.SetCategoryDataSafe(UnitCtrl.GetAbnormalStateCategory(State.POISON), record);
            var action = new SlipDamageAction { ActionEffectList = new(), IsEnvironmentAbnormalState = environment };
            bool applied = false;
            target.OnSlipDamage = () => applied = true;
            target.SetAbnormalState(source, State.POISON, 5f, action, new Skill(), 100, _isEnvironmentAbnormalState: stored);
            bool expected = immunity == State.NONE || environment;
            if (applied != expected || record.enable != expected || (expected && record.IsEnvironmentAbnormalState != stored))
                throw new InvalidOperationException($"Poison immunity={immunity}, action={environment}, stored={stored}");
        }

        // The ordinary opposing tick gets both 150% weakness and a 20% formation bonus.
        CheckTick(otherSide: true, environment: false, expected: 180);
        CheckTick(otherSide: false, environment: false, expected: 100);
        CheckTick(otherSide: true, environment: true, expected: 100);
        CheckTick(otherSide: true, environment: false, expected: 100, partOwner: source);
        CheckTick(otherSide: true, environment: false, expected: 100, state: State.RATIO_SLIP);

        UnitCtrl Target(bool otherSide)
        {
            var target = new UnitCtrl { IsOther = otherSide };
            new UnityEngine.GameObject().AddComponent(target);
            target.Awake();
            target.CurrentState = UnitCtrl.ActionState.ATK; // No idle damage animation in the headless fixture.
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(target, battle);
            typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(target, 1000L);
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(target, (LongWithEx)1000L);
            target.DummyPartsData = new BasePartsData { Owner = target, talentWeaknessPercent = new() { [1] = 150 } };
            return target;
        }

        void CheckTick(bool otherSide, bool environment, long expected, UnitCtrl partOwner = null, State state = State.POISON)
        {
            var target = Target(otherSide);
            if (partOwner != null) target.DummyPartsData.Owner = partOwner;
            target.SetCategoryDataSafe(UnitCtrl.GetAbnormalStateCategory(state), new()
            {
                enable = true, MainValue = state == State.RATIO_SLIP ? 10 : 100, SubValue = state == State.RATIO_SLIP ? 1000 : 0,
                Source = source, Skill = new(), IsEnvironmentAbnormalState = environment
            });
            var routine = (IEnumerator)update.Invoke(target, new object[] { state, 0 })!;
            for (int frame = 0; frame <= 60; frame++)
                if (!routine.MoveNext()) throw new InvalidOperationException($"{state} ended before its first tick");
            long damage = 1000L - (long)target.Hp;
            if (damage != expected)
                throw new InvalidOperationException($"{state} otherSide={otherSide}, environment={environment}: expected {expected}, got {damage}");
        }
    }
}
