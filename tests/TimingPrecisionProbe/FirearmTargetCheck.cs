using System.Reflection;
using Elements;
using Elements.Battle;
using Move = PCRCaculator.Battle.eMoveTypes;
using UnityEngine;

static class FirearmTargetCheck
{
    sealed class Part : BasePartsData
    {
        public float X;
        public override Vector3 GetPosition() => new(X, 0f, 0f);
        public override Vector3 GetBottomTransformPosition() => GetPosition();
        public override Vector3 GetFixedCenterPos() => Vector3.zero;
    }

    public static void Run()
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var saved = BattleManager.Instance;
        try
        {
            var battle = BattleManager.Instance = new BattleManager { skipping = true };
            var routines = new CoroutineManager();
            routines.Init(new());
            typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
            var active = (System.Collections.IList)typeof(BattleManager).GetField("effectUpdateList", hidden)!.GetValue(battle)!;
            var ctrl = new UnitActionController
            {
                Owner = new UnitCtrl(),
                transform = new FixedTransformMonoBehavior.FixedTransform(new GameObject().transform)
            };
            typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(ctrl, battle);
            var create = typeof(UnitActionController).GetMethod("createNormalEffectPrefab2", hidden)!;
            var unit = new UnitCtrl { FirearmCtrlsOnMe = new(), RotateCenter = new GameObject().transform };
            var part = new Part { X = 2f, Owner = unit };
            var action = new AttackAction { TargetList = new() { part, new Part { X = 10f, Owner = unit } } };
            var effect = new NormalSkillEffect
            {
                EffectBehavior = eEffectBehavior.FIREARM, EffectTarget = eEffectTarget.OWNER,
                TargetBone = eTargetBone.BOTTOM, FireArmEndTargetBone = eTargetBone.HEAD,
                FireArmEndTarget = eEffectTarget.TARGET_CENTER_FOR_FIREARM, TargetAction = action
            };
            void Fire(FirearmCtrl prefab, float x, float y)
            {
                prefab.SetDatas(new FirearmCtrlData { MoveType = Move.LINEAR, MoveRate = 60f });
                effect.Prefab = effect.PrefabLeft = prefab.gameObject;
                create.Invoke(ctrl, new object[] { effect, new Skill(), part, part, true, 0f, false, 0, false });
                var shot = (FirearmCtrl2)active[active.Count - 1]!;
                if (shot.TargetPos.x != x || shot.TargetPos.y != y || shot.TargetPos.z != 0f)
                    throw new Exception($"unexpected target {shot.TargetPos}, expected ({x}, {y}, 0)");
            }

            var normal = new GameObject("normal").AddComponent<FirearmCtrl>();
            var special = new GameObject("special").AddComponent<FirearmCtrlEx>();
            foreach (int limit in new[] { 1, 0, 2, -1, 3 })
            {
                action.TargetNum = limit;
                Fire(special, limit == 1 || limit == -1 ? 2f : 6f, 0f);
                if (action.TargetList.Count != 2) throw new Exception("projectile modified the shared target list");
            }

            var skeleton = new Spine.SkeletonData();
            skeleton.Bones.Add(new Spine.BoneData(0, "State", null));
            unit.StateBone = new Spine.Skeleton(skeleton).Bones.Items[0];
            typeof(Spine.Bone).GetField("worldX", hidden)!.SetValue(unit.StateBone, 6f);
            typeof(Spine.Bone).GetField("worldY", hidden)!.SetValue(unit.StateBone, 8f);
            var bottom = new GameObject().transform;
            unit.RotateCenter.localScale = bottom.localScale = Vector3.one;
            typeof(UnitCtrl).GetField("bottomTransform", hidden)!.SetValue(unit, bottom);
            effect.FireArmEndTarget = eEffectTarget.ALL_TARGET;
            Fire(special, 6f, 8f);
            Fire(normal, 2f, 0f);
        }
        finally { BattleManager.Instance = saved; }
    }
}
