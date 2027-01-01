using Elements;
using Elements.Battle;

static class UbTriggerSealCheck
{
    public static void Run(CoroutineManager turns, Func<UnitCtrl> target)
    {
        const eStateIconType icon = (eStateIconType)226;
        void Check(double count, int max, int applied, bool sourceDies)
        {
            var source = target();
            var unit = target();
            var triggered = new AttackAction { ActionId = 2 };
            var skill = new Skill { ActionParameters = new() { triggered } };
            var action = new EnchantUbTriggerSealAction { ActionDetail1 = triggered.ActionId, SkipAppendIsAlreadyExeced = true };
            action.Initialize();
            action.ExecActionOnStart(skill, source, null);
            action.ExecAction(source, unit.DummyPartsData, 0, null, skill, 0, null, new ValueDictionary
            {
                [eValueNumber.VALUE_1] = (int)icon, [eValueNumber.VALUE_3] = count, [eValueNumber.VALUE_4] = 180
            });
            var seal = unit.SealDictionary[icon];
            turns._Update();
            if (seal.Max != max || seal.DisplayCount != max > 1 || seal.Count != applied)
                throw new Exception($"UB trigger seal {count:R}: max {seal.Max}, display {seal.DisplayCount}, count {seal.Count}");
            source.IsDead = sourceDies;
            turns._Update();
            if (seal.Count != (sourceDies ? 0 : applied))
                throw new Exception($"UB trigger seal count {seal.Count}, source dead: {sourceDies}");
            turns.ClearAll();
        }
        Check(1, 1, 1, sourceDies: true);
        Check(1, 1, 1, sourceDies: false);
        Check(3, 3, 3, sourceDies: true);
        // The limit is truncated, while the number of seals added is rounded within the tolerance.
        Check(Math.BitDecrement(2d), 1, 2, sourceDies: false);
        Check(double.PositiveInfinity, int.MinValue, 0, sourceDies: false);
    }
}
