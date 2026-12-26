using UnityEngine;
using Move = PCRCaculator.Battle.eMoveTypes;
using System.Reflection;
using Elements;
using Elements.Battle;


static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
}

Check(new BattleManager { BattleLeftTime = 89.993f }.GetMiliLimitTime() == 89993, "milliseconds");

const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
var unit = new UnitCtrl { PlayingNoCutinMotion = true };
var lists = (Dictionary<UnitCtrl.eAbnormalState, List<int>>)typeof(UnitCtrl)
    .GetField("overlapAbnormalStateIndexList", hidden)!.GetValue(unit)!;
var states = (Dictionary<int, AbnormalStateCategoryData>)typeof(UnitCtrl)
    .GetField("overlapAbnormalStateData", hidden)!.GetValue(unit)!;
lists[UnitCtrl.eAbnormalState.SLOW_OVERLAP].Add(1);
states[1] = new AbnormalStateCategoryData { MainValue = -1d };
Check(unit.CalcAbnormalStateSpeed() == (double).1f, "opposing speeds");
states[1].MainValue = -1.25d;
Check(unit.CalcAbnormalStateSpeed() == (double).1f, "negative combined speed");
states[1].MainValue = -.123456789d;
Check(unit.CalcAbnormalStateSpeed() == (float)(1d - .123456789d), "one final float conversion");

SharedSpineCheck.Run();
CurrentEnemyCheck.Run();

var timer = new TranscendDamageDataForSkillAction { Timer = unit.DeltaTimeForPause, Target = unit };
var job = (System.Collections.IEnumerator)typeof(TranscendDamageDataForSkillAction)
    .GetMethod("updateTimer", hidden)!.Invoke(timer, null)!;
Check(job.MoveNext() && timer.Timer > 0, "wait before first tick");
Check(job.MoveNext() && timer.Timer == 0, "survive exact zero");
Check(!job.MoveNext(), "expire below zero");

var shot = new Shot();
Check(shot.Test(10, 1) && shot.Test(-10, -1), "linear pass-through");
Check(!shot.Test(-10, 1) && !shot.Test(10, -1), "not reached");
Check(!shot.Test(10, 1, Move.HORIZONTAL), "horizontal overlap only");
Check(!shot.Test(10, 1, Move.PARABORIC), "arc overlap only");
Check(shot.Test(0, 1, Move.HORIZONTAL), "horizontal contact");

Console.WriteLine("PASS TimingPrecisionProbe");

sealed class Target : BasePartsData
{
    public override Vector3 GetPosition() => Vector3.zero;
    public override Vector3 GetColliderCenter() => Vector3.zero;
    public override Vector3 GetColliderSize() => new Vector3(2, 0, 0);
}

sealed class Shot : FirearmCtrl2
{
    public Shot() : base("probe") { FireTarget = new Target(); data = new FirearmCtrlData(); }
    public bool Test(float x, float direction, Move mode = Move.LINEAR)
    {
        data.MoveType = mode;
        speed = new Vector3(direction, 0, 0);
        position = new Vector3(x, 0, 0);
        return (bool)typeof(FirearmCtrl2).GetMethod("collisionDetection",
            BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(this, new object[] { false, 1f })!;
    }
}
