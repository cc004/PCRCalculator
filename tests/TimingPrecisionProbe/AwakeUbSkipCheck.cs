using System.Reflection;
using Elements;
using Elements.Battle;
using UnityEngine;

static class AwakeUbSkipCheck
{
    public static void Run()
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        var saved = BattleManager.Instance;
        try
        {
            // HP, limit time and damaged HP each start their own blackout.
            foreach (int trigger in new[] { 3, 7, 13 })
            foreach (var (other, guest) in new[] { (true, false), (false, true), (false, false) })
            {
                var battle = BattleManager.Instance = new BattleManager { skipping = true, EnemyList = new() };
                void Set(string name, object value) => typeof(BattleManager).GetProperty(name, hidden)!.SetValue(battle, value);
                var blackOut = new List<UnitCtrl>();
                var turns = new CoroutineManager();
                turns.Init(blackOut);
                Set("CoroutineManager", turns);
                Set("UnitList", new List<UnitCtrl>());
                Set("BlackOutUnitList", blackOut);
                Set("BlackoutUnitTargetList", new HashSet<UnitCtrl>());

                var unit = new UnitCtrl { IsOther = other, IsGuest = guest, BossPartsListForBattle = new(), ToadDatas = new() };
                new GameObject().AddComponent(unit);
                unit.Awake();
                unit.DummyPartsData = new BasePartsData { Owner = unit };
                unit.unitActionController = new UnitActionController { Owner = unit };
                typeof(UnitActionController).GetProperty(nameof(UnitActionController.skillDictionary))!
                    .SetValue(unit.unitActionController, new Dictionary<int, Skill>());
                typeof(UnitCtrl).GetField("staticBattleManager", hidden)!.SetValue(unit, battle);
                typeof(UnitCtrl).GetProperty("MaxHp")!.SetValue(unit, 10000L);
                typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)10000L);
                // The fixture has no Spine data, so stop when the state changes to SKILL.
                var entered = new InvalidOperationException();
                unit.SemanOnChangeState = (_, state) => { if (state == UnitCtrl.ActionState.SKILL) throw entered; };

                var skill = new Skill { SkillId = 9, BlackOutTime = 1f };
                unit.SkillUseCount[skill.SkillId] = 0;
                var action = new TriggerAction
                {
                    ActionDetail1 = trigger,
                    Value = new ValueDictionary
                    {
                        [eValueNumber.VALUE_1] = 100, [eValueNumber.VALUE_3] = trigger == 13 ? 1 : 50, [eValueNumber.VALUE_4] = 0
                    }
                };
                action.Initialize();
                action.ExecActionOnStart(skill, unit, null);
                typeof(UnitCtrl).GetProperty("Hp")!.SetValue(unit, (LongWithEx)1000L);
                try
                {
                    if (trigger == 3) unit.OnHpChange(true, 1, false);
                    else if (trigger == 7) unit.OnUpdateWhenIdle(5f);
                    else unit.OnHpChangeForDamagedHP(true, 1, false);
                    throw new Exception($"trigger {trigger} did not start the skill");
                }
                catch (InvalidOperationException ex) when (ex == entered) { }
                if (!blackOut.Contains(unit) || battle.IsEnemyUbOrAwakePlaying != (other || guest))
                    throw new Exception($"trigger {trigger}: enemy {other}, guest {guest}, flag {battle.IsEnemyUbOrAwakePlaying}");
            }
        }
        finally { BattleManager.Instance = saved; }
    }
}
