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
                CheckInputs(enchanted);
                CheckRedirect(enchanted, replaceOnCount: false);
                CheckRedirect(enchanted, replaceOnCount: true);
                CheckAction(enchanted, 0d);
                CheckAction(enchanted, Math.BitDecrement(2d));
            }
            foreach (bool protectorLeaves in new[] { false, true })
            foreach (bool dead in new[] { false, true })
                CheckRemoval(protectorLeaves, dead);
            CheckTimer();
            CheckReplacementDuringNotification();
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

    private static void CheckInputs(bool enchanted)
    {
        var (ticks, target, protector) = Create();
        var effect = new NormalSkillEffect
        {
            Prefab = new UnityEngine.GameObject(), PrefabLeft = new UnityEngine.GameObject(),
            TargetBone = eTargetBone.HEAD, TrackType = eTrackType.BOTTOM
        };
        double aboveHalf = Math.BitIncrement(1d + Math.ScaleB(1d, -24));
        ActionParameter action = enchanted ? new EnchantProtectAction() : new ProtectAction();
        action.ActionEffectList = new() { effect };
        action.ActionSubEffectList = new() { effect };
        action.Value = new ValueDictionary
        {
            [eValueNumber.VALUE_1] = .75d, [eValueNumber.VALUE_3] = aboveHalf,
            [eValueNumber.VALUE_5] = Math.BitDecrement(3d), [eValueNumber.VALUE_6] = Math.BitDecrement(aboveHalf)
        };
        var caster = enchanted ? target : protector;
        action.ExecAction(caster, (enchanted ? protector : target).DummyPartsData, 0, null,
            new Skill(), 0, new(), action.PrepareActionValue(caster), _ => { });
        var data = target.ProtectionTargetData;
        Check(!new ProtectionData().HasCountLimit && data.Counter == -1 && data.EffectMaxCount == 3,
            "default and truncated zero are unlimited, effect count rounds independently");
        Check(data.Timer == MathF.BitIncrement(1f) && data.EffectDuration == 1f,
            "Single conversion at and just above the midpoint");
        Check(data.EffectPrefab == effect.Prefab && data.EffectPrefabLeft == effect.PrefabLeft,
            "primary protection effect");
        Check(data.EffectPrefabForProtectionPartsList.Count == (enchanted ? 1 : 0), "protector effect list");
        if (enchanted)
        {
            var part = data.EffectPrefabForProtectionPartsList[0];
            Check(part.LeftEffectPrefab == effect.PrefabLeft && part.RightEffectPrefab == effect.Prefab &&
                  part.TargetBone == effect.TargetBone && part.TrackType == effect.TrackType, "protector effect data");
        }
        ticks._Update();
        Check(data.Timer == MathF.BitIncrement(1f) - BattleManager.DeltaTime_60fps, "Single timer decrement");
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

    private sealed class RecordingHit : ActionParameter
    {
        public BasePartsData Recipient { get; private set; }

        public override void ExecAction(UnitCtrl source, BasePartsData target, int num,
            UnitActionController controller, Skill skill, float startTime,
            Dictionary<int, bool> children, ValueDictionary values) => Recipient = target;
    }

    private static void CheckRedirect(bool enchanted, bool replaceOnCount)
    {
        var (ticks, target, protector) = Create();
        var original = new BasePartsData { Owner = target };
        original.SetAbnormalResistId(0, true);
        protector.DummyPartsData.SetAbnormalResistId(0, true);
        var protection = Apply(target, protector, enchanted, 2d);
        var battle = BattleManager.Instance;
        battle.skipping = true;
        var controller = new UnitActionController { Owner = new UnitCtrl { IsOther = true } };
        typeof(UnitCtrl).GetField("staticBattleManager", Hidden)!.SetValue(controller.Owner, battle);
        typeof(UnitActionController).GetField("staticBattleManager", Hidden)!.SetValue(controller, battle);
        var skill = new Skill { ActionParameters = new() };

        RecordingHit Hit()
        {
            var hit = new RecordingHit
            {
                ActionType = eActionType.ATTACK, TargetAssignment = eTargetAssignment.OTHER_SIDE,
                ActionChildrenIndexes = new(), Value = new()
            };
            hit.Initialize();
            hit.AppendTargetNum(target, 0);
            skill.ActionParameters.Add(hit);
            controller.ExecAction(hit, skill, original, 0, 0f);
            return hit;
        }

        var charm = new CharmAction { Value = new() { [eValueNumber.VALUE_6] = Math.BitDecrement(1d) } };
        charm.ExecActionOnStart(skill, controller.Owner, controller);
        Check(charm.IgnoreProtect, "charm checks VALUE_6 at start");
        charm.Value[eValueNumber.VALUE_6] = 0;
        charm.Value[eValueNumber.VALUE_5] = 1;
        charm.ExecActionOnStart(skill, controller.Owner, controller);
        Check(!charm.IgnoreProtect, "guaranteed hit does not bypass protection");

        var bypass = new RecordingHit
        {
            ActionType = eActionType.CHARM, TargetAssignment = eTargetAssignment.OTHER_SIDE,
            IgnoreProtect = true, ActionChildrenIndexes = new(), Value = new()
        };
        bypass.Initialize();
        bypass.AppendTargetNum(target, 0);
        skill.ActionParameters.Add(bypass);
        controller.ExecAction(bypass, skill, original, 0, 0f);
        Check(bypass.Recipient == original && protection.Counter == 2, "direct charm bypass");
        bypass.Initialize();
        var parent = new ActionParameter { ActionChildrenIndexes = new() { 0 } };
        controller.ExecChildrenAction(parent, skill, protector.DummyPartsData, 0, 0f, new(), true, original);
        Check(bypass.IsAppendTargetNum(target) && !bypass.IsAppendTargetNum(protector), "child restores original target");

        ProtectionData replacement = null;
        if (replaceOnCount)
        {
            var nextPart = new BasePartsData { Owner = new UnitCtrl { ToadDatas = new() } };
            nextPart.SetAbnormalResistId(0, true);
            replacement = new ProtectionData { Enable = true, Target = target, ProtectionParts = nextPart, Counter = 2 };
            var iconOwner = enchanted ? protector : target;
            iconOwner.OnChangeStateNum += (_, _, count) =>
            {
                if (count == 1) target.ProtectionTargetData = replacement;
            };
        }

        var first = Hit();
        Check(first.Recipient == protector.DummyPartsData && skill.ProtectParts[original] == first.Recipient,
            "first hit and skill cache use the protector");
        Check(first.ProtectedParts == original, "first redirect keeps the original target part");
        Check(protection.Counter == 1, "first redirect consumes one protection");

        if (replaceOnCount)
        {
            Check(target.ProtectionTargetData == replacement && replacement.Counter == 2,
                "the notification installs the next protection without spending its charges");
            Check(Hit().Recipient == protector.DummyPartsData && replacement.Counter == 2,
                "the rest of the skill still uses the protector that accepted the hit");
            return;
        }

        protector.IsDead = true;
        ticks._Update();
        Check(!protection.Enable, "the timer has released protection");
        var cached = Hit();
        Check(cached.Recipient == first.Recipient && cached.ProtectedParts == original && protection.Counter == 1,
            "another action in the same skill reuses the redirect without consuming protection");

        skill.ReadySkill();
        Check(Hit().Recipient == original && skill.ProtectParts.Count == 0,
            "the next cast no longer redirects to the dead protector");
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

    private static void CheckReplacementDuringNotification()
    {
        var (_, target, protector) = Create();
        var old = Apply(target, protector, false, 0);
        var other = new ProtectionData { Enable = true, Timer = 3f };
        target.OnChangeStateNum += (_, _, _) => target.ProtectionTargetData = other;
        var next = new ProtectionData { Enable = true, Target = target, IconType = old.IconType, Counter = 2,
            ProtectionParts = protector.DummyPartsData, Timer = 8f };
        target.EnchantProtection(next);
        Check(!old.Enable && old.Timer == 0f && other.Enable && other.Timer == 3f && target.ProtectionTargetData == next,
            "the timer cleared after icon callbacks belongs to the original protection");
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
