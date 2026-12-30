using Elements;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.SQL;

internal static class UnitGroupCheck
{
    internal static void Run()
    {
        var oldMain = MainManager.Instance;
        var oldBattle = BattleManager.Instance;
        try
        {
            BattleManager.Instance = new BattleManager();
            var main = MainManager.Instance = new MainManager();
            using var db = new SQLite4Unity3d.SQLiteConnection(":memory:");
            var groups = db.Query<extra_effect_unit_group>(
                "SELECT 6101363 AS group_id, 41 AS target_id, 100201 AS unit_id " +
                "UNION ALL SELECT 6101365, 53, 100101 UNION ALL SELECT 6101365, 99, 105701");
            main.databaseCache.extraEffectUnitGroupDic = groups.GroupBy(g => g.group_id).ToDictionary(g => g.Key, g => g.ToList());
            main.databaseCache.originalUnitIds[170301] = 105701;
            if (UnitUtility.IsConversionUnit(170299) || !UnitUtility.IsConversionUnit(170300) ||
                !UnitUtility.IsConversionUnit(179999) || UnitUtility.IsConversionUnit(180000) ||
                UnitUtility.GetOriginalUnitId(170302) != 170302 || UnitUtility.GetOriginalUnitId(170301) != 105701)
                throw new Exception("Conversion range / missing master / original id");

            var action = new IfContainsUnitGroupAction { ActionDetail1 = 6101363, ActionDetail2 = 6101365 };
            Check(action, 100201, true);
            Check(action, 100101, true, callback: true);
            Check(action, 170301, true);
            Check(action, 100301, false);
            Check(action, 100301, false, callback: true);

            main.databaseCache.charaIdentities = db.Query<chara_identity>(
                "SELECT 180801 AS unit_id, 4 AS chara_type, 36 AS chara_type_3, 20 AS chara_type_2 " +
                "UNION ALL SELECT 105701, 57, 0, 0").ToDictionary(row => row.unit_id);
            if (!main.databaseCache.charaIdentities[180801].CharaTypes.SequenceEqual(new[] { 4, 20, 36 }))
                throw new Exception("Character types must follow slot order");
            var type = new IfContainsCharaTypeGroupAction { ActionDetail1 = 12, ActionDetail2 = 13 };
            main.databaseCache.charaTypeGroups[13] = new() { new() { chara_type = 57 } };
            Check(type, 170301, false);
            foreach (var slot in new[] { 4, 20, 36 })
            {
                main.databaseCache.charaTypeGroups[12] = new() { new() { chara_type = slot }, new() { chara_type = 0 } };
                Check(type, 180801, true, callback: true);
                Check(type, 170301, false);
                Check(type, 100301, false);
            }
            type.ActionDetail1 = 13;
            Check(type, 170301, true);
            Check(type, 180801, false);
        }
        finally
        {
            MainManager.Instance = oldMain;
            BattleManager.Instance = oldBattle;
        }
    }

    private static void Check(ActionParameter action, int unitId, bool match, bool callback = false)
    {
        var target = new UnitCtrl();
        typeof(UnitCtrl).GetProperty(nameof(UnitCtrl.OriginalUnitId))!.SetValue(target, UnitUtility.GetOriginalUnitId(unitId));
        var parts = new BasePartsData { Owner = target };
        var skill = new Skill { ActionParameters = new() { action, new ActionParameter { ActionId = 42 }, new ActionParameter { ActionId = 55 } } };
        action.ActionChildrenIndexes = new() { 1, 2 };
        action.ExecActionOnStart(skill, target, null);
        var enabled = new Dictionary<int, bool> { [42] = true, [55] = false, [1] = true };
        if (callback)
            action.ExecAction(target, parts, 0, null, skill, 0f, enabled, default, _ => { });
        else
            action.ExecAction(target, parts, 0, null, skill, 0f, enabled, default);
        if (enabled.Count != 3 || enabled[42] != match || enabled[55] || !enabled[1])
            throw new Exception($"{action.GetType().Name}: target {unitId}, match {match}");
    }
}
