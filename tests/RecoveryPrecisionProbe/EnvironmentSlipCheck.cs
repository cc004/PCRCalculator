using System.Collections;
using System.Reflection;
using Elements;
using Elements.Battle;

internal static class EnvironmentSlipCheck
{
    internal static void Run(BattleManager battle)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var update = typeof(UnitCtrl).GetMethod("UpdateSlipDamage", hidden)!;
        var source = new UnitCtrl { TalentIds = new() { 1 } };
        typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(source, battle);
        source.SetTalentFormationBonus(new() { [1] = 2000 });

        // The ordinary opposing tick gets both 150% weakness and a 20% formation bonus.
        CheckTick(otherSide: true, environment: false, expected: 180);
        CheckTick(otherSide: false, environment: false, expected: 100);
        CheckTick(otherSide: true, environment: true, expected: 100);

        void CheckTick(bool otherSide, bool environment, long expected)
        {
            var target = new UnitCtrl { IsOther = otherSide };
            new UnityEngine.GameObject().AddComponent(target);
            target.Awake();
            target.CurrentState = UnitCtrl.ActionState.ATK; // No idle damage animation in the headless fixture.
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(target, battle);
            typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(target, 1000L);
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(target, (LongWithEx)1000L);
            target.DummyPartsData = new BasePartsData { Owner = target, talentWeaknessPercent = new() { [1] = 150 } };
            const UnitCtrl.eAbnormalState state = UnitCtrl.eAbnormalState.POISON;
            target.SetCategoryDataSafe(UnitCtrl.GetAbnormalStateCategory(state), new()
            {
                enable = true, MainValue = 100, Source = source, Skill = new(), IsEnvironmentAbnormalState = environment
            });
            var routine = (IEnumerator)update.Invoke(target, new object[] { state, 0 })!;
            for (int frame = 0; frame <= 60; frame++)
                if (!routine.MoveNext()) throw new InvalidOperationException("Poison ended before its first tick");
            long damage = 1000L - (long)target.Hp;
            if (damage != expected)
                throw new InvalidOperationException($"Poison otherSide={otherSide}, environment={environment}: expected {expected}, got {damage}");
        }
    }
}
