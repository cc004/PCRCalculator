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
        var blackout = new List<UnitCtrl>();
        turns.Init(blackout);
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, blackout);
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

            // The unit stays at the same X when its control immunity changes.
            var fieldOwner = new UnitActionController { Owner = actor };
            typeof(UnitActionController).GetField("staticBattleManager", Hidden)!.SetValue(fieldOwner, battle);
            var poison = new DamageByBehaviourAction
            {
                ActionId = 116700103, ActionType = eActionType.DAMAGE_BY_ATTACK, ActionDetail1 = 1,
                TargetAssignment = eTargetAssignment.OTHER_SIDE, ActionChildrenIndexes = new(), ActionEffectList = new(),
                AbnormalStateFieldAction = new AbnormalStateFieldAction(),
                Value = new() { [eValueNumber.VALUE_1] = 100, [eValueNumber.VALUE_3] = 18 }
            };
            poison.Initialize();
            near.DummyPartsData.SetAbnormalResistId(0, true);
            var field = new AbnormalStateFieldData
            {
                Source = actor, SourceActionController = fieldOwner, TargetAction = poison,
                Skill = new Skill { SkillId = 1167001, ActionParameters = new() { poison } },
                FieldTargetType = eFieldTargetType.ENEMY, TargetList = new(), Size = 250, StayTime = 18
            };
            battle.ExecField(field, 116700102);
            turns._Update();
            Check(field.TargetList.Count == 1 && near.IsAbnormalState(State.POISON_BY_BEHAVIOUR), "field applies action poison");
            near.EnableAbnormalState(State.NO_DAMAGE_MOTION, true);
            turns._Update();
            Check(field.TargetList.Count == 0 && !field.TargetSet.Contains(near.DummyPartsData) &&
                !near.IsAbnormalState(State.POISON_BY_BEHAVIOUR), "invulnerability releases a stationary target");
            near.EnableAbnormalState(State.NO_DAMAGE_MOTION, false);
            turns._Update();
            Check(field.TargetList.Count == 1 && near.IsAbnormalState(State.POISON_BY_BEHAVIOUR), "poison returns after immunity");
            near.ModeChangeUnableStateBarrier = true;
            turns._Update();
            Check(field.TargetList.Count == 0, "mode change removes the target without movement");
            near.ModeChangeUnableStateBarrier = false;
            turns._Update();
            Check(field.TargetList.Count == 1, "the field resumes after the barrier");
            near.IsUnbeatableForAutoRevival = true;
            turns._Update();
            Check(field.TargetList.Count == 0, "revival immunity releases the field target");
            near.IsUnbeatableForAutoRevival = false;
            turns._Update();
            Check(field.TargetList.Count == 1, "a revived unit can reenter the field");
            field.StopField(eTargetAssignment.ALL, false);
            turns._Update();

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
            var partsField = new AbnormalStateDataBase { AllTargetList = new() { near }, TargetList = new(), Size = 300, StayTime = 18 };
            partsField.Cache();
            partsField.StartField();
            turns._Update();
            Check(partsField.TargetSet.Contains(part), "a field can target the intact part");
            part.IsBreak = true;
            turns._Update();
            Check(!partsField.TargetSet.Contains(part), "a field must release an untargetable broken part");
            actor.UpdateAttackTargetImpl(null);
            Check(!actor.TargetEnemyList.Contains(near), "a broken part can leave the cached range without moving");
            battle.QueueUpdateSkillTarget();
            actor.UpdateAttackTargetImpl(null);
            part.IsBreak = false;
            turns._Update();
            Check(partsField.TargetSet.Contains(part), "a field can target the restored part");
            actor.UpdateAttackTargetImpl(null);
            Check(actor.TargetEnemyList.Contains(near), "restored part is targetable again");
            part.AttachmentNamePairList.Clear();
            part.IsBreak = true;
            Check(part.GetTargetable(), "breaking a part without an attachment keeps it targetable");
            var farPart = new PartsData { Owner = near, PositionX = 300f };
            near.BossPartsListForBattle.Add(farPart);
            var tauntInRange = typeof(UnitCtrl).GetProperty("IsTauntSourceInSearchArea", Hidden)!;
            actor.UpdateAttackTargetImpl(farPart);
            Check(!(bool)tauntInRange.GetValue(actor)! && actor.TargetEnemyList.Contains(near),
                "a nearer part cannot satisfy the taunting part's distance check");
            actor.UpdateAttackTargetImpl(part);
            Check((bool)tauntInRange.GetValue(actor)!, "changing taunting parts without moving updates range");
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

            actor.transform.positionX = 100001;
            near.transform.positionX = 100002;
            var inRange = typeof(UnitCtrl).GetMethod("judgeFrontAreaTarget", Hidden)!
                .CreateDelegate<Func<UnitCtrl, float, bool>>(actor);
            Check(!inRange(near, 0.01f) && inRange(near, 0.01001f),
                "subtract the separately rounded world coordinates");
        }
        finally
        {
            BattleManager.Instance = previous;
            MyGameCtrl.Instance = previousGame;
        }
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(", ", failures));
    }
}
