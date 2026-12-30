using Elements;
using Elements.Battle;
using System.Reflection;
using UnityEngine;

static class DamageResumeCheck
{
    public static void Run()
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        var saved = BattleManager.Instance;
        try
        {
            var battle = BattleManager.Instance = new BattleManager { skipping = true };
            var routines = new CoroutineManager();
            routines.Init(new());
            var targets = new HashSet<UnitCtrl>();
            typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
            typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, new List<UnitCtrl>());
            typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, targets);

            var spine = new GameObject("resume").AddComponent<BattleSpineController>();
            typeof(BattleUnitBaseSpineController).GetProperty("UnitId")!.SetValue(spine, 316300);
            typeof(BattleSpineController).GetField("staticBattleManager", hidden)!.SetValue(spine, battle);
            var data = new Spine.SkeletonData();
            var damage = spine.ConvertAnimeIdToAnimeName(eSpineCharacterAnimeId.DAMEGE, -1);
            var skill = spine.ConvertAnimeIdToAnimeName(eSpineCharacterAnimeId.SKILL, 4);
            data.Animations[damage] = new Spine.Animation(damage, new(), 0.5f);
            data.Animations[skill] = new Spine.Animation(skill, new(), 0.8f);
            spine.state = new Spine.AnimationState(new Spine.AnimationStateData(data));
            spine.skeleton = new Spine.Skeleton(data);
            spine.valid = true;
            var unit = new UnitCtrl { MotionPrefix = -1, ToadDatas = new(), UnitSpineCtrl = spine,
                CurrentState = UnitCtrl.ActionState.SKILL };
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
            typeof(UnitCtrl).GetField("_hp", hidden)!.SetValue(unit, (LongWithEx)1000L);
            var held = typeof(UnitCtrl).GetField("isIdleDamage", hidden)!;
            targets.Add(unit);
            spine.state.SetAnimation(0, damage, false).TrackTime = 0.125f;
            unit.PlayDamageWhenIdle(true, true);
            if ((bool)held.GetValue(unit)!) throw new Exception("same pose retained an unowned snapshot");

            spine.state.SetAnimation(0, skill, false).TrackTime = 0.25f;
            unit.PlayDamageWhenIdle(true, true);
            unit.PlayDamageWhenIdle(true, true);
            if (!(bool)held.GetValue(unit)!) throw new Exception("lost the pending skill snapshot");
            routines._Update();
            targets.Remove(unit);
            routines._Update();
            if (spine.AnimationName != skill || spine.state.GetCurrent(0).TrackTime != 0.25f ||
                (bool)held.GetValue(unit)!)
                throw new Exception("wrong skill or track time after blackout");
        }
        finally { BattleManager.Instance = saved; }
    }
}
