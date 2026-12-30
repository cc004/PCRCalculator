using System.Collections;
using System.Reflection;
using Elements;
using Elements.Battle;
using State = Elements.UnitCtrl.eAbnormalState;
using Category = Elements.UnitCtrl.eAbnormalStateCategory;

static class AutoRevivalCheck
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    sealed class Field : AbnormalStateDataBase
    {
        public readonly List<State> Resets = new();
        public override void ResetTarget(UnitCtrl unit, State state, bool strict = false) => Resets.Add(state);
    }

    static AutoRevivalData Create(UnitCtrl unit, eStateIconType icon = eStateIconType.NONE) => new(unit.DummyPartsData, 1, 0, new ValueDictionary
    {
        [eValueNumber.VALUE_1] = 2, [eValueNumber.VALUE_2] = 10, [eValueNumber.VALUE_4] = 0,
        [eValueNumber.VALUE_5] = 60, [eValueNumber.VALUE_6] = 1
    }, unit, icon, eEffectType.COMMON, new Skill(), unit.battleManager);

    public static void Run(BattleManager battle, Func<UnitCtrl> target)
    {
        var previous = MyGameCtrl.Instance;
        var fields = typeof(BattleManager).GetProperty("FieldDataDictionary", Hidden)!;
        var saved = fields.GetValue(battle);
        var field = new Field();
        var failures = new List<string>();
        void Expect(bool ok, string message) { if (!ok) failures.Add(message); }
        UnitCtrl Body()
        {
            var unit = target();
            unit.ToadDatas = new();
            unit.MotionPrefix = -1;
            unit.UnitSpineCtrl = new BattleSpineController();
            new UnityEngine.GameObject().AddComponent(unit.UnitSpineCtrl);
            unit.UnitSpineCtrl.state = new Spine.AnimationState(new Spine.AnimationStateData(new Spine.SkeletonData()));
            unit.UnitSpineCtrl.IsPlayAnimeBattle = true;
            unit.unitActionController = new UnitActionController { Owner = unit };
            typeof(UnitActionController).GetProperty("skillDictionary")!.SetValue(unit.unitActionController, new Dictionary<int, Skill>());
            return unit;
        }

        try
        {
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
            fields.SetValue(battle, new Dictionary<int, List<AbnormalStateDataBase>> { [1] = new() { field } });
            var u = Body();
            var flags = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", Hidden)!.GetValue(u)!;
            flags[(int)State.SILENCE] = flags[(int)State.FREEZE] = true;
            u.GetCategoryDataSafe(Category.FREEZE).ActionType = eActionType.FORCE_CHANGE_SPEED;
            int changes = 0;
            u.NoSkipOnChangeAbnormalState = (_, _, _, _, _) => changes++;
            var revival = Create(u);
            Expect(revival.TryExec() && !revival.TryExec() && (long)u.Hp == 2000, "revive and heal once");
            Expect(!u.IsAbnormalState(State.SILENCE) && u.IsAbnormalState(State.FREEZE) && changes == 1,
                "clear only active, removable states");
            Expect(field.Resets.Count == 0, "revival must not restart a field");
            field.Resets.Clear();
            flags[(int)State.SILENCE] = true;
            u.EnableAbnormalState(State.SILENCE, false);
            Expect(field.Resets.SequenceEqual(new[] { State.SILENCE }), "ordinary removal still restarts its field");

            var wide = Body();
            wide.SetMaxHp(4_294_967_300L);
            wide.KnockBackEnableCount = -1;
            var iconEvents = new List<bool>();
            wide.OnChangeState = (_, icon, shown) => { if (icon == eStateIconType.SILENCE) iconEvents.Add(shown); };
            var wideRevival = Create(wide, eStateIconType.SILENCE);
            Expect(wideRevival.TryExec() && (long)wide.Hp == 429_497_730L, "convert the full max HP before scaling");
            Expect(iconEvents.SequenceEqual(new[] { true, false }), "show the icon on grant and remove it on the last use");
            Expect(wide.CancelByAwake, "non-positive knockback count executes immediately");

            var walking = Body();
            walking.CurrentState = UnitCtrl.ActionState.WALK;
            var walkId = typeof(UnitCtrl).GetProperty("walkCoroutineId", Hidden)!;
            int initial = (int)walkId.GetValue(walking)!;
            var catchUp = typeof(UnitCtrl).GetProperty("isRunForCatchUp", Hidden)!;
            catchUp.SetValue(walking, true);
            walking.IsAutoRevivalSkillExecuting = true;
            var walk = (IEnumerator)typeof(UnitCtrl).GetMethod("updateWalk", Hidden)!.Invoke(walking, new object[] { initial })!;
            Expect(!walk.MoveNext() && (bool)catchUp.GetValue(walking)!, "walk exit leaves catch-up cleanup to the explicit stop");
            walking.IsAutoRevivalSkillExecuting = false;
            walking.StopWalkForAutoRevival();
            Expect(!(bool)catchUp.GetValue(walking)!, "explicit stop clears catch-up");
            Expect(walking.CurrentState == UnitCtrl.ActionState.IDLE && (int)walkId.GetValue(walking)! == initial + 1,
                "revival invalidates the walk coroutine");
            var timed = Create(walking);
            var timedSkill = (Skill)typeof(AutoRevivalData).GetField("skill", Hidden)!.GetValue(timed)!;
            timedSkill.ActionParameters = new()
            {
                new ActionParameter { ActionType = eActionType.AUTO_REVIVAL, ExecTime = new[] { 999f } },
                new ActionParameter { ActionType = eActionType.ATTACK, ExecTime = new[] { battle.DeltaTime, 0f } },
                new ActionParameter { ActionType = eActionType.ATTACK }
            };
            walking.IsAutoRevivalSkillExecuting = walking.IsUnbeatableForAutoRevival = true;
            walking.SetState(UnitCtrl.ActionState.WALK);
            Expect(walking.CurrentState == UnitCtrl.ActionState.IDLE, "no walk before revival actions finish");
            IEnumerator Wait(string name) => (IEnumerator)typeof(AutoRevivalData).GetMethod(name, Hidden)!.Invoke(timed, null)!;
            walking.JoyFlag = true;
            var idle = (IEnumerator)typeof(UnitCtrl).GetMethod("updateIdle", Hidden)!.Invoke(walking, null)!;
            Expect(idle.MoveNext() && walking.JoyFlag && walking.CurrentState == UnitCtrl.ActionState.IDLE,
                "revival blocks idle transitions before the simulator's queued victory action");
            walking.JoyFlag = false;
            var executing = Wait("waitAutoRevivalSkillEndAndReleaseExecuting");
            Expect(executing.MoveNext() && executing.MoveNext() && executing.MoveNext() && walking.IsAutoRevivalSkillExecuting,
                "include the last action time and yield one more frame");
            Expect(!executing.MoveNext() && !walking.IsAutoRevivalSkillExecuting && walking.IsUnbeatableForAutoRevival,
                "release execution separately from invulnerability");
            walking.IsAutoRevivalSkillExecuting = true;
            var waiting = Wait("waitChargeSkillTurnNone");
            Expect(waiting.MoveNext(), "charge wait yields before checking the turn");
            walking.IsDead = true;
            Expect(!waiting.MoveNext() && !walking.IsAutoRevivalSkillExecuting && !walking.IsUnbeatableForAutoRevival,
                "death releases both flags while waiting for charge");

            var changing = Body();
            changing.unitActionController.ModeChanging = true;
            var closing = (IEnumerator)typeof(BattleManager).GetMethod("waitForModeChangeAndSetIdleOnly", Hidden)!
                .Invoke(battle, new object[] { new List<UnitCtrl> { changing } })!;
            Expect(closing.MoveNext() && !changing.IdleOnly, "defer idle-only while changing mode");
            changing.MotionPrefix = 1;
            Expect(closing.MoveNext() && changing.IdleOnly, "request idle while transformed, keep waiting for reversion");
            changing.IsDead = true;
            Expect(!closing.MoveNext(), "death ends the wave-end wait");

            var damage = typeof(UnitCtrl).GetMethod("updateDamage", Hidden)!;
            foreach (var (state, paused) in new[]
            {
                (UnitCtrl.ActionState.DAMAGE, false),
                (UnitCtrl.ActionState.DAMAGE, true),
                (UnitCtrl.ActionState.UNION_BURST, false)
            })
            {
                var actor = Body();
                actor.CurrentState = state;
                IEnumerator Routine() => (IEnumerator)damage.Invoke(actor, new object[] { 0 })!;
                var states = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", Hidden)!.GetValue(actor)!;
                states[(int)State.FREEZE] = actor.UnitSpineCtrl.IsStopState = paused;
                var active = Routine();
                Expect(active.MoveNext(), "damage coroutine initially running");
                Expect(Create(actor).TryExec(), "trigger auto revival");
                Expect(actor.UnitSpineCtrl.IsPlayAnimeBattle, "inactive pause must not terminate the current animation");
                actor.UnitSpineCtrl.IsPlayAnimeBattle = true;
                // Reapply control before the paused iterator resumes, exercising its inner loop.
                states[(int)State.FREEZE] = paused;
                Expect(active.MoveNext() == (state != UnitCtrl.ActionState.DAMAGE), $"stop old damage from {state}, paused={paused}");
                states[(int)State.FREEZE] = false;
                Expect(Routine().MoveNext(), "a later damage coroutine can run");
            }

            var pausedActor = Body();
            pausedActor.CurrentState = UnitCtrl.ActionState.DAMAGE;
            pausedActor.SemanOnChangeState = (_, state) => throw new InvalidOperationException($"unexpected {state} at nonzero HP");
            var pausedStates = (bool[])typeof(UnitCtrl).GetField("m_abnormalStateArr", Hidden)!.GetValue(pausedActor)!;
            pausedStates[(int)State.FREEZE] = pausedActor.UnitSpineCtrl.IsStopState = true;
            var pausedDamage = (IEnumerator)damage.Invoke(pausedActor, new object[] { 0 })!;
            Expect(pausedDamage.MoveNext() && pausedActor.UnitSpineCtrl.IsPause, "pause damage while frozen");
            // The outer damage loop checks the sign. The suspended loop and resume path test all 64 bits for zero.
            typeof(UnitCtrl).GetProperty("Hp")!.SetValue(pausedActor, (LongWithEx)(-1L << 32));
            Expect(pausedDamage.MoveNext() && pausedActor.UnitSpineCtrl.IsPause, "nonzero HP keeps frozen damage paused");
            pausedStates[(int)State.FREEZE] = false;
            Expect(pausedDamage.MoveNext() && !pausedActor.UnitSpineCtrl.IsPause
                && pausedActor.CurrentState == UnitCtrl.ActionState.DAMAGE, "resuming at nonzero HP does not enter DIE");
        }
        finally
        {
            fields.SetValue(battle, saved);
            MyGameCtrl.Instance = previous;
        }
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(", ", failures));
    }
}
