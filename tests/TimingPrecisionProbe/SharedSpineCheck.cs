using System;
using System.Reflection;
using Elements;
using Elements.Battle;
using PCRCaculator;
using UnitData = PCRCaculator.UnitData;

// Can also be copied into Assets/Editor in an isolated project and run
// with -executeMethod SharedSpineCheck.Run.
public static class SharedSpineCheck
{
    private static readonly Func<UnitData, SpineResourceSet> Resolve =
        (Func<UnitData, SpineResourceSet>)typeof(MyGameCtrl)
            .GetMethod("ResolveBattleSpine", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate(typeof(Func<UnitData, SpineResourceSet>));

    public static void Run()
    {
        var main = MainManager.Instance;
        var battle = BattleManager.Instance;
#if UNITY_EDITOR
        var root = new UnityEngine.GameObject("Shared Spine test");
        root.SetActive(false);
#endif
        try
        {
#if UNITY_EDITOR
            MainManager.Instance = root.AddComponent<MainManager>();
            BattleManager.Instance = root.AddComponent<BattleManager>();
            var controller = root.AddComponent<BattleSpineController>();
#else
            MainManager.Instance = new MainManager();
            BattleManager.Instance = new BattleManager();
            var controller = new BattleSpineController();
#endif
            foreach (var (unit, prefab) in new[] { (316302, 316300), (316303, 316300), (322101, 322100) })
            {
                var enemy = new EnemyData
                {
                    enemy_id = 600000000 + unit, unit_id = unit, rarity = 3,
                    detailData = new EnemyDetailData { prefab_id = prefab }
                };
                MainManager.Instance.EnemyDataDic.Add(enemy.enemy_id, enemy);
                var data = enemy.CreateUnitData();
                var resource = Resolve(data);
                if (resource.SkinId != prefab || resource.UnitId != prefab || data.unitId != unit)
                    throw new InvalidOperationException($"Shared Spine identity for {unit}");
            }

            CheckSkin(new UnitData(261001, 1, 261000), 261000, 261000);
            CheckSkin(new UnitData(100501, 3), 100531, 100501);
            CheckSkin(new UnitData(600501, 3, 100501), 100531, 100501);
            CheckSkin(new UnitData(105701, 6), 170361, 170301);

            // Only the shared resource has a damage track. The controller must
            // read its event time and use the same prefix for other animations.
            var skeleton = new Spine.SkeletonData();
            var events = new Spine.EventTimeline(1);
            events.Frames[0] = .125f;
            skeleton.Animations.Add("316300_damage",
                new Spine.Animation("316300_damage", new Spine.ExposedList<Spine.Timeline> { events }, .5f));
            controller.state = new Spine.AnimationState(new Spine.AnimationStateData(skeleton));
            controller.Create(Resolve(new UnitData(316302, 3, 316300)));
            controller.SetAnimeEventDelegateForBattle(() => { });
            if (controller.StopStateTime != .125f ||
                controller.ConvertAnimeIdToAnimeName(eSpineCharacterAnimeId.GAME_START) != "316300_gamestart" ||
                controller.ConvertAnimeIdToAnimeName(eSpineCharacterAnimeId.SKILL, 4) != "316300_skill4")
                throw new InvalidOperationException("Shared Spine animation names or timing");

            skeleton.Animations.Clear();
            try
            {
                controller.SetAnimeEventDelegateForBattle(() => { });
                throw new InvalidOperationException("A missing damage clip must not be ignored");
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("316300_damage"))
            {
                // A genuinely incomplete skeleton should identify the missing clip.
            }
        }
        finally
        {
            MainManager.Instance = main;
            BattleManager.Instance = battle;
#if UNITY_EDITOR
            UnityEngine.Object.DestroyImmediate(root);
#endif
        }
    }

    private static void CheckSkin(UnitData data, int skinId, int animationId)
    {
        var resource = Resolve(data);
        if (resource.SkinId != skinId || resource.UnitId != animationId)
            throw new InvalidOperationException($"Spine skin resolution for {data.unitId}");
    }
}
