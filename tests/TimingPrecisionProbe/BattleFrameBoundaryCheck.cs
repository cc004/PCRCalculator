using System.Reflection;
using Elements;
using Elements.Battle;
using PCRCaculator.Guild;
using TMPro;

internal static class BattleFrameBoundaryCheck
{
    public static void Run()
    {
        CheckTimelineExport();
        CheckAtlExport();
        CheckTimelinePauseOrder();
        CheckAnimationPause();

        var savedGuild = GuildManager.Instance;
        const BindingFlags hidden = BindingFlags.NonPublic;
        var settingsField = typeof(GuildManager).GetField("staticsettingData", BindingFlags.Static | hidden)!;
        var savedSettings = settingsField.GetValue(null);
        var savedFrame = BattleHeaderController.CurrentFrameCount;
        try
        {
            GuildManager.Instance = new GuildManager();
            var settings = new GuildSettingData { limitTime = 1 };
            settingsField.SetValue(null, settings);
            var editor = new UBTime { inputField = new TMP_InputField() };
            var text = typeof(TMP_InputField).GetField("text", BindingFlags.Instance | hidden)!;

            // A programmatically loaded timeline is already encoded in frames.
            var stored = new List<float> { 59f, 60f, 60.001f };
            editor.SetUBTimes(stored);
            editor.StartEdit();
            editor.FinishEdit();
            Check(stored.SequenceEqual(new[] { 59f, 60f, 60.001f }), "load must preserve original timeline");
            Check(editor.GetUBTimes().SequenceEqual(stored), "short frames must survive edit and save");

            var otherLane = new UBTime { inputField = new TMP_InputField() };
            editor.SetUBTimes(new() { 60f });
            otherLane.SetUBTimes(new());
            var timeline = new PCRCaculator.UBTimeEditor { UnitUBTimes = new() { editor, otherLane } };
            timeline.AddUBTime(1);
            otherLane.FinishEdit();
            Check(otherLane.GetUBTimes().SequenceEqual(new[] { 60.001f }), "add an ordered UB to a short frame");
            timeline.BatchRemove("60.001f");
            editor.FinishEdit();
            otherLane.FinishEdit();
            Check(editor.GetUBTimes().SequenceEqual(new[] { 60f }) && otherLane.GetUBTimes().Count == 0,
                "remove only UBs at or after the specified frame and same-frame order");

            editor.SetUBTimes(new());
            timeline.AddUBTime(0);
            editor.FinishEdit();
            Check(editor.GetUBTimes().SequenceEqual(new[] { 1.001f }), "add the first UB to a blank one-second timeline");

            settings.limitTime = 51;
            text.SetValue(editor.inputField, "0\n0.001\n60f\n3061");
            editor.FinishEdit();
            Check(editor.GetUBTimes().SequenceEqual(new[] { 3060f, 3060.001f, 60f, 3061f }),
                "countdown input and explicit same-frame values must round-trip");

            settings.limitTime = 90;
            text.SetValue(editor.inputField, "61.001\n5399.001");
            editor.FinishEdit();
            Check(editor.GetUBTimes().SequenceEqual(new[] { 1740.001f, 5399.001f }),
                "legacy countdown and long frame formats");

            var replay = new AutoubManager();
            replay.SetUbExec(new() { new() { 3060f }, new() { 3060.001f }, new() { 3061f } }, 0);
            BattleHeaderController.CurrentFrameCount = 3060;
            Check(replay.IsUbExec(0) && !replay.IsUbExec(1), "the first UB must precede the next same-frame UB");
            replay.UbExecCallback(0);
            Check(replay.IsUbExec(1) && !replay.IsUbExec(2), "same-frame order must not advance the battle clock");
        }
        finally
        {
            GuildManager.Instance = savedGuild;
            settingsField.SetValue(null, savedSettings);
            BattleHeaderController.CurrentFrameCount = savedFrame;
        }
    }

    private static void CheckAtlExport()
    {
        var main = PCRCaculator.MainManager.Instance;
        var game = MyGameCtrl.Instance;
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            PCRCaculator.MainManager.Instance = new PCRCaculator.MainManager();
            MyGameCtrl.Instance = new MyGameCtrl { tempData = new TempData { SettingData = new GuildSettingData { limitTime = 60 } } };
            var player = new PCRCaculator.UnitData { unitId = 100101, level = 310, rarity = 5, rank = 32, connectRank = 7 };
            var data = new GuildTimelineData
            {
                currentRandomSeed = 678,
                playerGroupData = new GuildPlayerGroupData { playerData = new PCRCaculator.AddedPlayerData { playrCharacters = new() { player } } },
                UBExecTime = new() { new() { 1.25f } }
            };
            data.allUnitStateChangeDic[player.unitId] = new()
            {
                new UnitStateChangeData { currentFrameCount = 188, realFrameCount = 200,
                    changStateTo = UnitCtrl.ActionState.UNION_BURST, operation = "AUTO(容错3帧)" },
                new UnitStateChangeData { currentFrameCount = 787, realFrameCount = 806,
                    changStateTo = UnitCtrl.ActionState.UNION_BURST, operation = "AUTO(容错60帧)" }
            };
            string path = Path.Combine(folder.FullName, "axis");
            ExcelHelper.AutoTimelineLegacyScriptExporter.WriteScriptSet(data, path, debug: true,
                autoOffsetFrames: 20, speedModes: new[] { "x1", "x4" });
            string script = path + ".x4.py";
            string text = File.ReadAllText(script);
            Check(File.Exists(path + ".x1.py") && !File.Exists(path + ".x2.py"), "only selected ATL speeds");
            Check(text.Contains("waitFrame(200); minitouch.press") && text.Contains("waitFrame(806 - 20)"),
                "low tolerance uses direct tap and normal AUTO respects the selected offset");
            Check(text.Contains("60.0 - autopcr.getTime()") && text.Contains("debugFrame(188,"), "short ATL countdown and debug");
            File.AppendAllText(script, "\\nraise RuntimeError('data only')\\n");
            Check(ExcelHelper.ExcelHelper.ReadExcelTimeLineData(out var restored, path0: script) &&
                  restored.currentRandomSeed == 678 && restored.UBExecTime[0][0] == 1.25f &&
                  restored.playerGroupData.playerData.playrCharacters[0].connectRank == 7, "read the embedded save only");
            File.WriteAllText(script, text.Split("mzq导入用结束")[0]);
            try
            {
                ExcelHelper.AutoTimelineLegacyScriptExporter.ReadTimeline(script);
                throw new InvalidOperationException("an incomplete ATL save must not be imported");
            }
            catch (InvalidDataException) { }
        }
        finally
        {
            MyGameCtrl.Instance = game;
            PCRCaculator.MainManager.Instance = main;
            folder.Delete(true);
        }
    }

    private static void CheckTimelineExport()
    {
        const int boss = 301204;
        const int bossId = 401812101;
        foreach (var (seconds, lastFrame, realFrame, remaining) in new[]
        {
            (1, 60, 100, "0:00:00"),
            (5, 299, 390, "0:00:01"),
            (51, 3060, 4000, "0:00:00"),
            (90, 5399, 6200, "0:00:01"),
            (120, 7199, 7600, "0:00:01"),
        })
        {
            var timeline = new GuildTimelineData();
            timeline.allUnitStateChangeDic[boss] = new() { new UnitStateChangeData
            {
                currentFrameCount = lastFrame, realFrameCount = realFrame, changStateTo = UnitCtrl.ActionState.UNION_BURST,
            } };
            timeline.allUnitHPDic[boss] = new()
            {
                new ValueChangeData { xValue = lastFrame - 1, realFrameCount = realFrame - 1, damage = 1 },
                new ValueChangeData { xValue = lastFrame, realFrameCount = realFrame, damage = 1 },
                new ValueChangeData { xValue = lastFrame + 1, realFrameCount = realFrame + 1, damage = 1 },
            };
            var context = new ExcelHelper.AsmTimelineScriptContext(timeline, bossId, new[] { boss },
                Array.Empty<ExcelHelper.AsmTimelineUnitExportData>(), string.Empty, string.Empty);
            string actual = ExcelHelper.AsmTimelineScriptExporter.CreateContent(context, seconds);
            Check(actual.Contains($"//{remaining} ({lastFrame:D4}:{realFrame})\tboss"), "ASM countdown");
            Check(actual.Contains($"wait {realFrame}; pause;") &&
                !actual.Contains($"wait {realFrame + 1}; pause;"), "ASM pause on last executable damage");
            if (seconds == 90)
                Check(ExcelHelper.AsmTimelineScriptExporter.CreateContent(context) == actual, "ASM legacy default");

            timeline.allUnitHPDic[boss].RemoveAt(1);
            string earlierDamage = ExcelHelper.AsmTimelineScriptExporter.CreateContent(context, seconds);
            Check(!earlierDamage.Contains("; pause;"), "ASM must not pause when last damage is earlier");
        }
    }

    private static void CheckTimelinePauseOrder()
    {
        const int boss = 301204;
        const int player = 100101;
        var timeline = new GuildTimelineData();
        timeline.allUnitStateChangeDic[player] = new()
        {
            new UnitStateChangeData { currentFrameCount = 3060, realFrameCount = 9773, changStateTo = UnitCtrl.ActionState.UNION_BURST },
            new UnitStateChangeData { currentFrameCount = 3060, realFrameCount = 10076, changStateTo = UnitCtrl.ActionState.UNION_BURST },
        };
        timeline.allUnitHPDic[boss] = new()
        {
            new ValueChangeData { xValue = 3060, realFrameCount = 9948, damage = 1 },
        };
        var unit = new PCRCaculator.UnitData();
        typeof(PCRCaculator.UnitData).GetField("_unitId", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(unit, player);
        var players = new[] { new ExcelHelper.AsmTimelineUnitExportData(unit, "player", string.Empty) };
        var context = new ExcelHelper.AsmTimelineScriptContext(
            timeline, 401812101, new[] { boss }, players, string.Empty, string.Empty);
        string script = ExcelHelper.AsmTimelineScriptExporter.CreateContent(context, 51);
        string finalUbAndPause = $"wait 10076; pressub player; // lframe 3060{Environment.NewLine}wait 10077; pause;";
        Check(script.Contains(finalUbAndPause), "ASM pause allows the final press to reach battle update");
    }

    private static void CheckAnimationPause()
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        var battle = new BattleManager();
        var spine = new UnityEngine.GameObject().AddComponent<BattleSpineController>();
        var manager = typeof(BattleSpineController).GetField("staticBattleManager", hidden)!;
        var previous = manager.GetValue(spine);
        try
        {
            manager.SetValue(spine, battle);
            spine.state = new Spine.AnimationState(new Spine.AnimationStateData(new Spine.SkeletonData()));
            spine.IsPlayAnimeBattle = true;
            var timer = (System.Collections.IEnumerator)typeof(BattleSpineController)
                .GetMethod("updateAnime", hidden)!.Invoke(spine, new object[] { 0f, 2f * battle.DeltaTime, 0 })!;
            Check(timer.MoveNext(), "first animation tick");
            battle.IsPausingEffectSkippedInThisFrame = true;
            Check(timer.MoveNext() && spine.IsPlayAnimeBattle, "skipped effect consumes no animation time");
            battle.IsPausingEffectSkippedInThisFrame = false;
            spine.Pause();
            Check(timer.MoveNext() && spine.IsPlayAnimeBattle, "paused spine consumes no animation time");
            spine.Resume();
            Check(!timer.MoveNext() && !spine.IsPlayAnimeBattle, "finish on the second active tick");
        }
        finally { manager.SetValue(spine, previous); }
    }

    private static void Check(bool ok, string label)
    {
        if (!ok)
            throw new InvalidOperationException(label);
    }
}
