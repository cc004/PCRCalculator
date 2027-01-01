using Elements;
using Elements.Battle;

static class UbTriggerSealCheck
{
    public static void Run(CoroutineManager turns, Func<UnitCtrl> target)
    {
        const eStateIconType icon = (eStateIconType)226;
        foreach (bool sourceDies in new[] { true, false })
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
                [eValueNumber.VALUE_1] = (int)icon, [eValueNumber.VALUE_3] = 1, [eValueNumber.VALUE_4] = 180
            });
            var seal = unit.SealDictionary[icon];
            turns._Update();
            if (seal.Count != 1) throw new Exception("UB trigger seal was not applied");
            source.IsDead = sourceDies;
            turns._Update();
            if (seal.Count != (sourceDies ? 0 : 1))
                throw new Exception($"UB trigger seal count {seal.Count}, source dead: {sourceDies}");
            turns.ClearAll();
        }
    }
}
