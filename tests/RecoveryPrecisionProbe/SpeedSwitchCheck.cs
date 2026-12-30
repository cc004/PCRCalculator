using System.Reflection;
using Elements;
using Elements.Battle;
using State = Elements.UnitCtrl.eAbnormalState;

static class SpeedSwitchCheck
{
    sealed class Field : AbnormalStateFieldData
    {
        public readonly List<(State State, bool Strict, float Speed)> Resets = new();

        public override void ResetTarget(UnitCtrl unit, State state, bool strict = false)
        {
            Resets.Add((state, strict, unit.CalcAbnormalStateSpeed()));
            base.ResetTarget(unit, state, strict);
        }
    }

    public static void Run(BattleManager battle, CoroutineManager turns, Func<UnitCtrl> target)
    {
        var fields = typeof(BattleManager).GetProperty("FieldDataDictionary", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var saved = fields.GetValue(battle);
        try
        {
            foreach (var old in new[] { State.SLOW, State.HASTE })
            {
                var unit = target();
                var next = old == State.SLOW ? State.HASTE : State.SLOW;
                var fieldAction = new AbnormalStateFieldAction { TargetAbnormalState = old };
                var action = new ChangeSpeedAction { ActionId = 1, ActionEffectList = new(), AbnormalStateFieldAction = fieldAction };
                action.Initialize();
                var field = new Field { TargetAction = action, TargetList = new() { unit.DummyPartsData } };
                field.TargetSet.Add(unit.DummyPartsData);
                fields.SetValue(battle, new Dictionary<int, List<AbnormalStateDataBase>> { [1] = new() { field } });
                void Apply(State state) => unit.SetAbnormalState(unit, state, 10f, null, new Skill(),
                    state == State.HASTE ? 2d : .8d);

                Apply(old);
                Apply(old);
                turns._Update();
                Apply(next);
                if (!field.Resets.SequenceEqual(new[] { (next, true, 1f), (next, true, 1f) }) ||
                    unit.IsAbnormalState(old) || !unit.IsAbnormalState(next) ||
                    unit.CalcAbnormalStateSpeed() != (next == State.HASTE ? 2f : .8f))
                    throw new InvalidOperationException($"Switch {old} to {next} before registering the new speed");

                turns._Update();
                if (field.Resets.Count != 2 || !field.TargetSet.Contains(unit.DummyPartsData))
                    throw new InvalidOperationException("A switched timer must not re-enter the opposite field on the next tick");

                unit.DisableAbnormalStateById(next, 0, false);
                turns._Update();
                if (field.Resets.Count != 3 || field.Resets[2] != (next, false, 1f) || field.TargetSet.Count != 0)
                    throw new InvalidOperationException("Ordinary removal still resets the whole speed category");
                // A newly scheduled timer has not reached its first yield yet.
                field.Resets.Clear();
                Apply(old);
                Apply(next);
                if (field.Resets.Count != 0)
                    throw new InvalidOperationException("Do not drain an unstarted timer during a switch");
                turns._Update();
                if (field.Resets.Count != 1 || field.Resets[0] != (next, true, unit.CalcAbnormalStateSpeed()))
                    throw new InvalidOperationException("The pending timer resumes once with its switch target");
            }
        }
        finally
        {
            fields.SetValue(battle, saved);
        }
    }
}
