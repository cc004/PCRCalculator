using System.Reflection;
using Elements;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.SQL;

static class ExEquipmentRankChecks
{
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    public static void Run()
    {
        var saved = MainManager.Instance;
        var savedBattle = BattleManager.Instance;
        try
        {
            var main = MainManager.Instance = new MainManager();
            var snapshot = typeof(ex_equipment_data).Assembly.GetType("PCRCaculator.SQL.ExEquipmentRankSnapshot")!;
            const BindingFlags nonPublic = BindingFlags.NonPublic | BindingFlags.Static;
            var apply = snapshot.GetMethod("Apply", nonPublic)!.CreateDelegate<Func<ex_equipment_data, bool>>();
            var equip = new ex_equipment_data { ex_equipment_id = 4305512, rarity = 5 };
            Check(apply(equip) && equip.SliderMax == 5 && equip.exceedStatus[5].status_group_id == 203501 &&
                equip.exceedStatus[1].GetValue(4) == 354 && equip.exceedSkills[5] == 5000110, "JP rank lookup");
            Check(!apply(new ex_equipment_data { ex_equipment_id = 4101511, rarity = 5 }), "unlisted equipment");
            snapshot.GetMethod("AddSkills", nonPublic)!.Invoke(null, new object[] { main.SkillDataDic, main.SkillActionDic });

            var battle = BattleManager.Instance = new BattleManager { skipping = true };
            var routines = new CoroutineManager();
            routines.Init(new());
            typeof(BattleManager).GetProperty("CoroutineManager")!.SetValue(battle, routines);
            var unit = new UnitCtrl { UnionBurstSkillId = 1001011, TalentIds = new() { 2 } };
            var part = new BasePartsData { Owner = unit };
            var controller = unit.unitActionController = new UnitActionController { Owner = unit };
            const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
            typeof(UnitActionController).GetField("staticBattleManager", hidden)!.SetValue(controller, battle);
            unit.SetMaxHp(10);
            unit.SetCurrentHp(1L);
            var skill = controller.CreateExSkill(equip.exceedSkills[5], null, new ExSkillData { IsExceedSkill = true });
            var actions = skill.ActionParameters;
            Check(actions.Count == 4 && actions[2].DepenedActionId == actions[1].ActionId &&
                actions[3].DepenedActionId == actions[2].ActionId, "rank passive conditional chain");

            bool TestCondition(ActionParameter action, int count)
            {
                action.TargetList = Enumerable.Repeat(part, count).ToList();
                var enabled = new Dictionary<int, bool>();
                action.ExecAction(unit, part, 0, controller, skill, 0, enabled, action.Value, _ => { });
                return enabled[action.ActionDetail2];
            }

            Check(TestCondition(actions[1], 1), "owner matches element");
            unit.TalentIds.Clear();
            Check(!TestCondition(actions[1], 1), "owner has another element");
            Check(!TestCondition(actions[2], 4) && TestCondition(actions[2], 5), "same-element team count");

            var buff = actions[3];
            buff.SkipAppendIsAlreadyExeced = true;
            buff.ExecAction(unit, part, 0, controller, skill, 0, new(), buff.Value, _ => { });
            var ub = new Skill { SkillId = unit.UnionBurstSkillId };
            var normal = new Skill { SkillId = 1 };
            var other = new Skill { SkillId = 1001012 };
            Check(unit.GetSkillDamageRateMultiplier(ub) == 1.09 && unit.GetSkillDamageRateMultiplier(normal) == 1 &&
                unit.GetSkillDamageRateMultiplier(other) == 1, "UB only, no normal attack bonus");
            var accumulated = typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.AccumulativeDamageDataDictionary))!;
            accumulated.SetValue(unit, Activator.CreateInstance(accumulated.PropertyType));
            var attack = new AttackActionBase
            {
                ActionExecTimeList = new() { new ActionExecTime { Weight = 2f } },
                ActionWeightSum = 3d
            };
            var values = new ValueDictionary();
            values.Add(eValueNumber.VALUE_1, 9.75);
            values.Add(eValueNumber.VALUE_3, 0);
            long Damage(string method) => (long)(LongWithEx)typeof(AttackActionBase).GetMethod(method, hidden)!
                .Invoke(attack, new object[] { unit, part, 0, values, (LongWithEx)0, unit.GetSkillDamageRateMultiplier(ub) })!;
            Check(Damage("calcTotalDamage") == 10 && Damage("calcDamage") == 7,
                "apply multiplier before hit weights and integer conversion");
            Check(unit.ChangeSkillDamageRateList.Single().Timer == 90f, "JP EX duration");
            unit.ChangeSkillDamageRateList.Single().Timer = 0f;
            Check(Damage("calcTotalDamage") == 9 && Damage("calcDamage") == 6, "expired multiplier");
            unit.ClearChangeSkillDamageRateData();
            Check(unit.GetSkillDamageRateMultiplier(ub) == 1, "removed rank buff");
            var next = controller.CreateExSkill(5000040, null, new ExSkillData { IsExceedSkill = true });
            buff = next.ActionParameters[3];
            buff.SkipAppendIsAlreadyExeced = true;
            buff.ExecAction(unit, part, 0, controller, next, 0, new(), buff.Value, _ => { });
            Check(unit.GetSkillDamageRateMultiplier(ub) == 1 && unit.GetSkillDamageRateMultiplier(normal) == 1 &&
                unit.GetSkillDamageRateMultiplier(other) == 1.18, "normal skills only");
        }
        finally
        {
            BattleManager.Instance = savedBattle;
            MainManager.Instance = saved;
        }
    }
}
