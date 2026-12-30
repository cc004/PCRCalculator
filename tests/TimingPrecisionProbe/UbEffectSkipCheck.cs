using System.Reflection;
using Elements;
using Elements.Battle;
using UnityEngine;
using Random = UnityEngine.Random;

static class UbEffectSkipCheck
{
    sealed class Part : BasePartsData
    {
        public override Vector3 GetBottomTransformPosition() => Vector3.zero;
    }

    public static void Run()
    {
        var request = new BattleSimulationRequest { IsSkipping = false, IsUbSkipMode = true }.DeepClone();
        if (request.IsSkipping || !request.IsUbSkipMode || new BattleSimulationRequest().IsUbSkipMode)
            throw new Exception("UB skip setting should be opt-in and survive a repeat");
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var saved = BattleManager.Instance;
        var rng = Random.state;
        var onRandom = BattleManager.OnCallRandom;
        try
        {
            var battle = BattleManager.Instance = new BattleManager();
            var blackOut = new List<UnitCtrl>();
            typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, blackOut);
            var owner = new UnitCtrl { gameObject = new GameObject() };
            owner.gameObject.SetActive(true);
            owner.FirearmCtrlsOnMe = new();
            owner.DummyPartsData = new Part { Owner = owner };
            var ctrl = new UnitActionController { Owner = owner };
            typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(ctrl, battle);
            var solve = typeof(UnitActionController).GetMethod("dependActionSolve", hidden)!;
            var routines = new CoroutineManager();
            typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
            int calls = 0;
            BattleManager.OnCallRandom = _ => calls++;
            void Dispatch(bool marked, int expected)
            {
                routines.Init(blackOut);
                var prefab = new GameObject();
                if (marked) prefab.AddComponent<IgnoreUbSkipEffect>();
                var skill = new Skill { BlackOutTime = 1f };
                skill.ActionParameters.Add(new AttackAction { ActionChildrenIndexes = new() });
                skill.SkillEffects.Add(new NormalSkillEffect { Prefab = prefab, EffectTarget = eEffectTarget.OWNER,
                    EffectBehavior = eEffectBehavior.SKILL_AREA_RANDOM });
                solve.Invoke(ctrl, new object[] { skill });
                Random.InitState(1234);
                int first = Random.Range(0, 1000);
                Random.InitState(1234);
                calls = 0;
                ctrl.CreateNormalPrefabWithTargetMotion(skill, 0, true);
                for (int i = 0; i < 4; i++) routines._Update();
                if (calls != expected || expected == 0 && Random.Range(0, 1000) != first)
                    throw new Exception($"UB effect took {calls} random draws, expected {expected}");
            }

            blackOut.Add(owner);
            battle.skipping = battle.skipUB = true;
            Dispatch(false, 2);
            battle.skipping = battle.skipUB = false;
            battle.IsUbSkipMode = true;
            Dispatch(false, 0);
            Dispatch(true, 2);

            ctrl.transform = new FixedTransformMonoBehavior.FixedTransform(new GameObject().transform);
            var create = typeof(UnitActionController).GetMethod("createNormalEffectPrefab2", hidden)!;
            var active = (System.Collections.IList)typeof(BattleManager).GetField("effectUpdateList", hidden)!.GetValue(battle)!;
            var prefab = new GameObject("firearm");
            prefab.AddComponent<FirearmCtrl>().SetDatas(new FirearmCtrlData { MoveRate = 1f });
            foreach (var type in new[] { eEffectBehavior.FIREARM, eEffectBehavior.SERIES_FIREARM })
            {
                int before = active.Count;
                var effect = new NormalSkillEffect { Prefab = prefab, PrefabLeft = prefab, EffectBehavior = type,
                    FireAction = new AttackAction(), TargetBone = eTargetBone.BOTTOM, FireArmEndTargetBone = eTargetBone.BOTTOM };
                create.Invoke(ctrl, new object[] { effect, new Skill(), owner.DummyPartsData, owner.DummyPartsData,
                    true, 0f, false, 0, false });
                if (active.Count != before + 1) throw new Exception($"UB skip suppressed {type}");
            }

            // Target scaling runs before SetSkillExeScreen adds the caster to the blackout list.
            blackOut.Clear();
            typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl> { owner });
            owner.IsScaleChangeTarget = true;
            var scaleSkill = new Skill { ScaleChangers = new() };
            battle.StartChangeScale(scaleSkill, 0f);
            if (!owner.IsScaleChangeTarget) throw new Exception("skipped UB touched the target scale");
            battle.IsEnemyUbOrAwakePlaying = true;
            battle.StartChangeScale(scaleSkill, 0f);
            if (owner.IsScaleChangeTarget) throw new Exception("enemy UB did not process target scaling");
            blackOut.Add(owner);
            Dispatch(false, 2);
            battle.IsEnemyUbOrAwakePlaying = false;
            blackOut.Clear();
            Dispatch(false, 2);
        }
        finally
        {
            BattleManager.OnCallRandom = onRandom;
            Random.state = rng;
            BattleManager.Instance = saved;
        }
    }
}
