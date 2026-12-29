using System.Collections;
using System.Reflection;
using Elements;
using Elements.Battle;
using State = Elements.UnitCtrl.eAbnormalState;
using ActionState = Elements.UnitCtrl.ActionState;

internal static class WalkTargetCheck
{
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    public static void Run()
    {
        var previous = BattleManager.Instance;
        var previousGame = MyGameCtrl.Instance;
        var battle = BattleManager.Instance = new BattleManager { skipping = true, UnitList = new(), EnemyList = new() };
        typeof(BattleManager).GetProperty("FieldDataDictionary", Hidden)!.SetValue(battle, new Dictionary<int, List<AbnormalStateDataBase>>());
        var turns = new CoroutineManager();
        turns.Init(new());
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
        var failures = new List<string>();
        void Check(bool condition, string reason) { if (!condition) failures.Add(reason); }
        UnitCtrl Create(bool other, float x)
        {
            var unit = new UnitCtrl { IsOther = other, ToadDatas = new() };
            new UnityEngine.GameObject().AddComponent(unit);
            unit.Awake();
            typeof(UnitCtrl).GetField("staticBattleManager", Hidden)!.SetValue(unit, battle);
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)1000L);
            unit.DummyPartsData = new BasePartsData { Owner = unit };
            unit.transformCache = unit.transform;
            unit.m00 = unit.lossyx = 1f;
            unit.SetLocalPosX(x);
            unit.SearchAreaSize = 200;
            unit.UnionBurstSkillId = 2;
            unit.SkillAreaWidthList[2] = 200;
            (other ? battle.EnemyList : battle.UnitList).Add(unit);
            return unit;
        }
        void Set(UnitCtrl unit, State state, bool enabled) =>
            ((bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", Hidden)!.GetValue(unit)!)[(int)state] = enabled;

        try
        {
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
            var actor = Create(false, 0);
            var ally = Create(false, 40);
            var near = Create(true, 100);
            var source = Create(true, 400);
            actor.UpdateAttackTargetImpl(null);
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.SequenceEqual(new[] { near }), "front enemy is in range");
            near.EnableAbnormalState(State.SPY, true);
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.Count == 0, "spy disappears without a position change");
            near.EnableAbnormalState(State.SPY, false);
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.SequenceEqual(new[] { near }), "a revealed target returns");

            var veil = new EtherealizationAction
            {
                ActionDetail1 = (int)EtherealizationAction.eTargetAttackType.BOTH,
                ActionDetail2 = 198, SkipAppendIsAlreadyExeced = true
            };
            veil.ExecAction(near, near.DummyPartsData, 0, null, new Skill(), 0, null, null, _ => { });
            var icon = (eStateIconType)veil.ActionDetail2;
            var seal = near.SealDictionary[icon];
            seal.Max = 2;
            seal.AddSeal(10, near, icon, 2);
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.Count == 0, "ethereal target leaves the cached range");
            seal.RemoveSeal(1, true);
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.Count == 0, "one remaining seal still hides the target");
            seal.RemoveSeal(1, true);
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.SequenceEqual(new[] { near }), "last seal restores the target without movement");

            var part = new PartsData { Owner = near };
            part.SetBattleManager(battle);
            part.AttachmentNamePairList.Add(new());
            near.BossPartsList.Add(part);
            near.BossPartsListForBattle = new() { part };
            battle.QueueUpdateSkillTarget();
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.Contains(near), "targetable boss part is in range");
            part.IsBreak = true;
            actor.UpdateAttackTargetImpl(null);
            Check(!actor.TargetEnemyList.Contains(near), "a broken part can leave the cached range without moving");
            battle.QueueUpdateSkillTarget();
            actor.UpdateAttackTargetImpl(null);
            part.IsBreak = false;
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.Contains(near), "restored part is targetable again");
            part.AttachmentNamePairList.Clear();
            part.IsBreak = true;
            Check(part.GetTargetable(), "breaking a part without an attachment keeps it targetable");
            near.BossPartsList.Clear();
            near.BossPartsListForBattle.Clear();

            source.UpdateAttackTargetImpl(null);
            source.UpdateAttackTargetImpl(null);
            source.UpdateSkillTarget();
            Check(!source.HasSkillTarget, "defender cannot use itself as the enemy at the same range");

            var walk = typeof(UnitCtrl).GetMethod("updateWalk", Hidden)!;
            IEnumerator Step() => (IEnumerator)walk.Invoke(actor, new object[] { 0 })!;
            actor.CurrentState = ActionState.WALK;
            actor.MotionPrefix = 1;
            actor.unitActionController = new UnitActionController { Owner = actor };
            actor.UnitSpineCtrlModeChange = new BattleSpineController();
            new UnityEngine.GameObject().AddComponent(actor.UnitSpineCtrlModeChange);
            actor.UnitSpineCtrlModeChange.state = new Spine.AnimationState(new Spine.AnimationStateData(new Spine.SkeletonData()));
            actor.TauntSource = source.DummyPartsData;
            Set(actor, State.TAUNT, true);
            battle.QueueUpdateSkillTarget();
            actor.UpdateAttackTargetImpl(actor.GetTauntSource());
            var step = Step();
            Check(step.MoveNext(), "keep walking to the taunter despite a nearer enemy");
            source.SetLocalPosX(150);
            actor.UpdateAttackTargetImpl(actor.GetTauntSource());
            Check(!step.MoveNext(), "stop when the taunter is in range");

            Set(actor, State.TAUNT, false);
            Set(actor, State.CONFUSION, true);
            Set(ally, State.SPY, true);
            battle.QueueUpdateSkillTarget();
            actor.UpdateAttackTargetImpl(null);
            var shouldWalk = typeof(UnitCtrl).GetMethod("judgeStateIsWalk", Hidden)!.CreateDelegate<Func<bool>>(actor);
            Check(!shouldWalk(), "the only other ally is a spy");
            Set(ally, State.SPY, false);
            ally.SetLocalPosX(700);
            actor.UpdateAttackTargetImpl(null);
            Check(shouldWalk(), "a visible ally outside the search area still counts");
        }
        finally
        {
            BattleManager.Instance = previous;
            MyGameCtrl.Instance = previousGame;
        }
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(", ", failures));
    }
}
