// Also runnable in Unity by copying this file into Assets/Editor in an
// isolated project and invoking -executeMethod ShakeTimingCheck.Run.
using System;
using System.Collections.Generic;
using System.Linq;
using Elements;
using Elements.Battle;
using PCRCaculator.Guild;
using Rng = UnityEngine.Random;

public static class ShakeTimingCheck
{
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    public static void Run()
    {
        var callback = BattleManager.OnCallRandom;
        int counter = BattleManager.randomCounter;
        var state = Rng.state;
        try { CheckShake(); }
        finally
        {
            Rng.state = state;
            BattleManager.randomCounter = counter;
            BattleManager.OnCallRandom = callback;
        }
    }

    private static void CheckShake()
    {
        var log = new List<RandomData>();
        BattleManager.OnCallRandom = log.Add;
        void Simulate(float start, float end, float duration, int[] expected)
        {
            var shake = new ShakeEffect { ShakeType = ShakeType.RANDOM, StartFrequency = start,
                EndFrequency = end, Duration = duration };
            shake.ResetStart(null, null);
            var ticks = new List<int>();
            log.Clear();
            Rng.InitState(8128);
            BattleManager.randomCounter = 0;
            for (int i = 1; i <= 200; ++i)
            {
                int n = log.Count;
                bool finished = shake.Simulate(BattleManager.DeltaTime_60fps);
                if (log.Count != n) ticks.Add(i);
                if (finished) break;
            }
            Check(ticks.SequenceEqual(expected) && log.Count == ticks.Count, "CN shake timing");
            Check(log.Select((x, i) => x.id == i && x.type == RandomData.RandomShake).All(x => x),
                "one trace entry per shake draw");
        }
        Simulate(15, 10, .7f, new[] { 5, 10, 15, 22, 29, 36, 42 });
        Simulate(10, 10, 1f, new[] { 6, 12, 18, 24, 30, 36, 42, 49, 55, 61 });
        Simulate(20, 20, .9f, new[] { 3, 6, 9, 12, 15, 18, 21, 24, 27, 30, 33, 36, 39, 42, 45, 49, 52, 55 });
        Simulate(15, 3, 1f, new[] { 5, 11, 30, 31, 60 });
        var skill = new Skill();
        var cancelled = new ShakeEffect { ShakeType = ShakeType.RANDOM, StartFrequency = 60, EndFrequency = 60, Duration = 1 };
        cancelled.ResetStart(skill, null);
        skill.Cancel = true;
        int count = log.Count;
        Check(cancelled.Simulate(BattleManager.DeltaTime_60fps) && log.Count == count, "cancel before shake");
    }
}
