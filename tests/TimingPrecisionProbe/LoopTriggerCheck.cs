using System.Reflection;
using Elements;
using Elements.Battle;

internal static class LoopTriggerCheck
{
    private sealed class Motion : BattleSpineController
    {
        public int Plays;
        public override void PlayAnime(string name, bool loop = true)
        {
            ++Plays;
            IsPlayAnimeBattle = true;
        }
    }

    public static void Run()
    {
        var saved = BattleManager.Instance;
        var game = MyGameCtrl.Instance;
        var battle = BattleManager.Instance = new BattleManager { skipping = true, UnitList = new(), EnemyList = new() };
        var blackout = new List<UnitCtrl>();
        var turns = new CoroutineManager();
        turns.Init(blackout);
        typeof(BattleManager).GetProperty("BlackOutUnitList")!.SetValue(battle, blackout);
        typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, turns);
        var errors = new List<string>();
        void Check(bool ok, string message) { if (!ok) errors.Add(message); }

        try
        {
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var motion = new Motion();
            new UnityEngine.GameObject().AddComponent(motion);
            var skeleton = new Spine.SkeletonData();
            motion.state = new Spine.AnimationState(new Spine.AnimationStateData(skeleton));
            var owner = new UnitCtrl { ToadDatas = new(), UnitSpineCtrl = motion, MotionPrefix = -1, CurrentState = UnitCtrl.ActionState.SKILL };
            new UnityEngine.GameObject().AddComponent(owner);
            owner.Awake();
            owner.UnionBurstSkillId = 1;
            owner.StandByDone = true;
            var idle = motion.ConvertAnimeIdToAnimeName(eSpineCharacterAnimeId.IDLE, owner.MotionPrefix);
            skeleton.Animations.Add(idle, new Spine.Animation(idle, new(), 1f));
            motion.state.SetAnimation(0, idle, true);
            var controller = new UnitActionController { Owner = owner };
            owner.unitActionController = controller;
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(owner, battle);
            typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(controller, battle);
            var skill = new Skill { SkillId = 2, AnimId = eSpineCharacterAnimeId.SKILL, SkillNum = 2 };
            LoopTriggerAction Register()
            {
                owner.OnSetCrowndControlForLoopTriggerList.Clear();
                var trigger = new LoopTriggerAction { ActionDetail1 = 14 };
                trigger.Initialize();
                trigger.ExecActionOnStart(skill, owner, controller);
                return trigger;
            }
            bool Blocks() => owner.OnSetCrowndControlForLoopTriggerListCall();
            void Begin()
            {
                turns.ClearAll();
                skill.Cancel = false;
                motion.IsPlayAnimeBattle = false;
                motion.Plays = 0;
                var trigger = Register();
                trigger.ReadyAction(owner, controller, skill);
                trigger.ExecAction(owner, null, 0, controller, skill, 0, null,
                    new ValueDictionary { [eValueNumber.VALUE_4] = BattleManager.DeltaTime_60fps });
            }

            void EnterLoop()
            {
                Begin();
                turns._Update(); // Start looping.
                turns._Update(); // First yield of updateLoopMotion.
            }

            Register();
            Check(!Blocks(), "no control immunity before the first taunt");
            foreach (bool inLoop in new[] { false, true })
            foreach (bool countered in new[] { false, true })
            {
                if (inLoop) EnterLoop();
                else Begin();
                if (countered) Check(Blocks(), "a control effect inside the window triggers the counter");
                skill.Cancel = true;
                turns._Update();
                Check(!Blocks(), $"control immunity after cancel (loop={inLoop}, triggered={countered})");
            }

            EnterLoop();
            blackout.Add(owner);
            turns._Update();
            blackout.Clear();
            battle.IsPausingEffectSkippedInThisFrame = true;
            turns._Update();
            battle.IsPausingEffectSkippedInThisFrame = false;
            turns._Update();
            Check(motion.Plays == 1, "paused frames do not count and zero is not yet a timeout");
            turns._Update();
            Check(motion.Plays == 2 && !Blocks(), "timeout closes the trigger before the end motion finishes");

            EnterLoop();
            Check(Blocks(), "the loop accepts the first control effect");
            turns._Update();
            Check(motion.Plays == 2 && Blocks(), "a successful counter blocks control until its end motion stops");
            skill.Cancel = true;
            turns._Update();
            Check(!Blocks(), "cancelling the end motion releases control immunity");

            EnterLoop();
            Check(Blocks(), "counter before a normal exit");
            turns._Update();
            bool? blockedOnIdle = null;
            owner.SemanOnChangeState = (_, state) =>
            {
                if (state == UnitCtrl.ActionState.IDLE) blockedOnIdle = Blocks();
            };
            motion.IsPlayAnimeBattle = false;
            turns._Update();
            Check(blockedOnIdle == false, "immunity ends before the transition to idle");
        }
        finally
        {
            BattleManager.Instance = saved;
            MyGameCtrl.Instance = game;
        }
        if (errors.Count != 0) throw new InvalidOperationException(string.Join(", ", errors));
    }
}
