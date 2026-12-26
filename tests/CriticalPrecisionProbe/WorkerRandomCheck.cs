using Elements.Battle;
using PCRCaculator.Guild;
using Rng = UnityEngine.Random;

internal static class WorkerRandomCheck
{
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    internal static void Run()
    {
        var prior = BattleManager.OnCallRandom;
        int counter = BattleManager.randomCounter;
        var state = Rng.state;
        try { CheckWorkers(); }
        finally
        {
            Rng.state = state;
            BattleManager.randomCounter = counter;
            BattleManager.OnCallRandom = prior;
        }
    }

    private static void CheckWorkers()
    {
        var outer = new List<RandomData>();
        var inner = new List<RandomData>();
        BattleManager.OnCallRandom = outer.Add;
        BattleManager.randomCounter = 0;
        Rng.InitState(8128);
        void Draw()
        {
            var data = new RandomData();
            BattleManager.Random(0, 1000, ref data);
        }
        Draw();
        var worker = new Thread(() =>
        {
            BattleManager.OnCallRandom = inner.Add;
            BattleManager.randomCounter = 0;
            Rng.InitState(666);
            Draw();
            Draw();
        });
        worker.Start();
        worker.Join();
        Draw();
        Check(outer.Select(x => (x.id, x.randomResult)).SequenceEqual(new[] { (0, 46), (1, 336) }) &&
            inner.Select(x => (x.id, x.randomResult)).SequenceEqual(new[] { (0, 279), (1, 936) }),
            "worker-local RNG, callback and counter");
        Check(BattleManager.HeldRandom(0, 1000) == 20 && Rng.Range(0, 1000) == 20 &&
            outer.Count == 2 && BattleManager.randomCounter == 2, "peek restores state and does not log a draw");
    }
}
