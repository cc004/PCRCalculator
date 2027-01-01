using Elements;
using Elements.Battle;
using PCRCaculator;
using System.Reflection;

static class RelicQueueCheck
{
    private const eActionType Probe = (eActionType)9998;
    private static readonly List<int> order = new();

    private sealed class CastProbe : ActionParameter
    {
        public override void ExecActionOnStart(Skill skill, UnitCtrl source, UnitActionController controller)
        {
            // Record the cast only. This fixture has no targets or animation.
            skill.ForcePlayNoTarget = true;
            ReferencedByReflection = true;
            IgnoreTriggerCausedByTrigger = true;
        }

        public override void ReadyAction(UnitCtrl source, UnitActionController controller, Skill skill) => order.Add(skill.SkillId);
    }

    public static void Run()
    {
        var savedMain = MainManager.Instance;
        var savedBattle = BattleManager.Instance;
        var savedGame = MyGameCtrl.Instance;
        SkillDefine.SkillActionTypeDictionary.Add(Probe, typeof(CastProbe));
        try
        {
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData() };
            var main = MainManager.Instance = new MainManager();
            void Skill(int id, params double[] times)
            {
                var row = main.SkillDataDic[id] = new PCRCaculator.SkillData { skillid = id };
                row.skillactions[0] = id;
                main.SkillActionDic[id] = new PCRCaculator.SkillAction
                    { actionid = id, type = (int)Probe, target_range = 1, details = new int[3], values = new double[7] };
                main.LabyrinthRelicEffectDic[id] = new() { effect_id = id, effect_type = 1, effect_value_1 = id };
                main.RelicSkillExecTimeDic[id] = times.Select(t => new PCRCaculator.SQL.relic_skill_exec_time { exec_time = t }).ToList();
            }
            Skill(11, .07);
            Skill(12, .07, .07);
            Skill(21, .07);
            Skill(31, .08);
            Skill(32, .07);
            main.LabyrinthRelicEffectGroupDic[1] = new() { effect_id_1 = 11, effect_id_2 = 12 };
            main.LabyrinthRelicEffectGroupDic[2] = new() { effect_id_1 = 21 };
            main.LabyrinthRelicEffectGroupDic[3] = new() { effect_id_1 = 31, effect_id_2 = 32 };
            main.LabyrinthRelicDic[1] = new() { relic_id = 1, effect_group_id = 1, relic_mark_id = 5, relic_mark_count = 1 };
            main.LabyrinthRelicDic[2] = new() { relic_id = 2, effect_group_id = 2, relic_mark_id = 5, relic_mark_count = 1 };
            main.LabyrinthRelicMarkEffectDic[5] = new() { new() { relic_mark_id = 5, trigger_count = 2, effect_group_id = 3 } };

            void Expect(int[] relics, params int[] expected)
            {
                var battle = BattleManager.Instance = new BattleManager { skipping = true };
                typeof(BattleManager).GetProperty("BlackoutUnitTargetList")!.SetValue(battle, new HashSet<UnitCtrl>());
                var unit = new UnitCtrl();
                new UnityEngine.GameObject().AddComponent(unit);
                unit.Awake();
                typeof(UnitCtrl).GetField("staticBattleManager", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(unit, battle);
                unit.UnitSpineCtrl = new BattleSpineController();
                new UnityEngine.GameObject().AddComponent(unit.UnitSpineCtrl);
                unit.UnitSpineCtrl.state = new Spine.AnimationState(new Spine.AnimationStateData(new Spine.SkeletonData()));
                unit.ToadDatas = new();
                var controller = unit.unitActionController = new UnitActionController { Owner = unit };
                controller.transform = new FixedTransformMonoBehavior.FixedTransform(new UnityEngine.GameObject().transform);
                typeof(UnitActionController).GetField("staticBattleManager", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .SetValue(controller, battle);
                typeof(UnitActionController).GetProperty(nameof(UnitActionController.skillDictionary))!
                    .SetValue(controller, new Dictionary<int, Skill>());
                var executor = new LabyrinthRelicBattleSkillExecutor();
                executor.Initialize(unit, LabyrinthRelicTempData.Instance.CreateBattleSkillGroups(relics));
                order.Clear();
                executor.TryExec(.06f);
                if (order.Count != 0) throw new Exception("relic cast before its time");
                executor.TryExec(.09f);
                if (!order.SequenceEqual(expected))
                    throw new Exception($"relic casts {string.Join(",", order)}, expected {string.Join(",", expected)}");
            }
            // Groups run from the last one. Inside a group, time comes first and then the effect slot.
            Expect(new[] { 1, 2 }, 32, 31, 21, 11, 12, 12);
            main.LabyrinthRelicMarkEffectDic.Clear();
            main.RelicSkillExecTimeDic[12][1].exec_time = .08;
            Expect(new[] { 1, 1 }, 11, 12, 12, 11, 12, 12);
        }
        finally
        {
            MainManager.Instance = savedMain;
            BattleManager.Instance = savedBattle;
            MyGameCtrl.Instance = savedGame;
            SkillDefine.SkillActionTypeDictionary.Remove(Probe);
        }
    }
}
