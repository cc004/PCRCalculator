using System.Reflection;
using Elements;
using Elements.Battle;

internal static class ProtectionCheck
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    internal static void Run()
    {
        var previous = BattleManager.Instance;
        try
        {
            foreach (bool enchanted in new[] { false, true })
            {
                CheckAction(enchanted, 0d);
                CheckAction(enchanted, Math.BitDecrement(2d));
            }
            foreach (bool protectorLeaves in new[] { false, true })
            foreach (bool dead in new[] { false, true })
                CheckRemoval(protectorLeaves, dead);
            CheckTimer();
            CheckReplacement();
        }
        finally { BattleManager.Instance = previous; }
    }

    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    private static (CoroutineManager ticks, UnitCtrl target, UnitCtrl protector) Create()
    {
        var ticks = new CoroutineManager();
        ticks.Init(new());
        var battle = BattleManager.Instance = new BattleManager();
        typeof(BattleManager).GetProperty(nameof(BattleManager.CoroutineManager))!.SetValue(battle, ticks);
        UnitCtrl Unit()
        {
            var unit = new UnitCtrl { ToadDatas = new() };
            unit.DummyPartsData = new BasePartsData { Owner = unit };
            typeof(UnitCtrl).GetField("staticBattleManager", Hidden)!.SetValue(unit, battle);
            return unit;
        }
        return (ticks, Unit(), Unit());
    }

    private static ProtectionData Apply(UnitCtrl target, UnitCtrl protector, bool enchanted, double count)
    {
        ActionParameter action = enchanted ? new EnchantProtectAction() : new ProtectAction();
        action.ActionDetail1 = enchanted ? 193 : 141;
        action.Value = new ValueDictionary
        {
            [eValueNumber.VALUE_1] = count, [eValueNumber.VALUE_3] = 8d,
            [eValueNumber.VALUE_5] = Math.BitDecrement(3d), [eValueNumber.VALUE_6] = .5d
        };
        var caster = enchanted ? target : protector;
        action.ExecAction(caster, (enchanted ? protector : target).DummyPartsData, 0, null,
            new Skill(), 0, new(), action.PrepareActionValue(caster), _ => { });
        return target.ProtectionTargetData;
    }

    private static void CheckAction(bool enchanted, double count)
    {
        var (ticks, target, protector) = Create();
        var icons = new List<(UnitCtrl, bool)>();
        var counts = new List<(UnitCtrl, int)>();
        foreach (var unit in new[] { target, protector })
        {
            unit.OnChangeState += (sender, _, on) => icons.Add((sender, on));
            unit.OnChangeStateNum += (sender, _, n) => counts.Add((sender, n));
        }
        var data = Apply(target, protector, enchanted, count);
        var owner = enchanted ? protector : target;
        Check(data == protector.ProtectionSourceData && data.ProtectionParts == protector.DummyPartsData,
            "both actions protect the same recipient");
        Check(data.Counter == (count == 0 ? -1 : 2) && data.EffectMaxCount == 3, "protection integer conversion");
        Check(data.TryExec() && data.TryExec(), "second protected hit is accepted");
        if (count == 0)
        {
            Check(data.Enable && !data.HasCountLimit && counts.Count == 0, "zero means unlimited from the first hit");
            data.Disable();
        }
        else
        {
            Check(!data.TryExec() && counts.SequenceEqual(new[] { (owner, 2), (owner, 1) }), "limited protection counts");
        }
        ticks._Update();
        Check(icons.SequenceEqual(new[] { (owner, true), (owner, false) }), "one enable and disable on the icon owner");
    }

    private static void CheckRemoval(bool protectorLeaves, bool dead)
    {
        var (ticks, target, protector) = Create();
        var data = Apply(target, protector, false, 0);
        ticks._Update();
        var unit = protectorLeaves ? protector : target;
        if (dead) unit.IsDead = true;
        else unit.IdleOnly = true;
        Check(data.Enable, "protection belongs to the scheduled tick");
        ticks._Update();
        Check(!data.Enable && data.Timer == 0f && !target.GetIsProtected() && !data.TryExec(),
            $"delayed attack must not redirect after {(protectorLeaves ? "protector" : "target")} leaves, dead={dead}");
    }

    private static void CheckTimer()
    {
        var (ticks, target, protector) = Create();
        var data = Apply(target, protector, true, 0);
        data.Timer = BattleManager.DeltaTime_60fps;
        typeof(UnitCtrl).GetField("m_bPause", Hidden)!.SetValue(target, true);
        ticks._Update();
        Check(data.Timer == BattleManager.DeltaTime_60fps, "paused recipient freezes enchanted protection");
        typeof(UnitCtrl).GetField("m_bPause", Hidden)!.SetValue(target, false);
        ticks._Update();
        Check(data.Enable && data.Timer == 0f, "decrement to zero still yields");
        ticks._Update();
        Check(!data.Enable, "expire at next tick");
    }

    private static void CheckReplacement()
    {
        var (ticks, target, protector) = Create();
        var events = new List<bool>();
        target.OnChangeState += (_, _, on) => events.Add(on);
        var first = Apply(target, protector, false, 0);
        var other = new UnitCtrl();
        other.DummyPartsData = new BasePartsData { Owner = other };
        var second = Apply(target, other, false, 0);
        ticks._Update();
        Check(!first.Enable && second.Enable && events.SequenceEqual(new[] { true }),
            "a queued timer must not remove the replacement icon");
        var third = Apply(target, protector, true, 0);
        ticks._Update();
        Check(!second.Enable && third.Enable && events.SequenceEqual(new[] { true, false }),
            "switching icon types clears the previous owner once");
    }
}
