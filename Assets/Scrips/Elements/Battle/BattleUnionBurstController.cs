// Decompiled with JetBrains decompiler
// Type: Elements.Battle.KGNDCAGJKDC
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

using PCRCaculator.Guild;
using static UnityEngine.UI.GridLayoutGroup;

namespace Elements.Battle
{
    public class BattleUnionBurstController
    {
        private BattleManager battleManager;

        public BattleUnionBurstController(BattleManager BattleManager) => battleManager = BattleManager;

        public void TryExecUnionBurst()
        {
            if (battleManager.GetIsPlayCutin() || battleManager.GameState == eBattleGameState.NEXT_WAVE_PROCESS)
                return;
            bool flag = false;

#if !NO_CRIT_EVENT
            foreach (var unitCtrl in battleManager.UnitList)
            {
                unitCtrl.skillReleased = false;
            }

            foreach (var unitCtrl in battleManager.UnitList)
            {
                if (unitCtrl.UnionBurstSkillId != 0)
                    unitCtrl.UpdateSkillTarget();
                else continue;

                var ready = unitCtrl.JudgeSkillReadyAndIsMyTurn();
                bool hasCurrentFrameAutoPoint = unitCtrl.critPoint?.frame == BattleHeaderController.CurrentFrameCount &&
                                                unitCtrl.critPoint.description2 == "AUTO";
                if (ready && !unitCtrl.lastCanReleaseSkill)
                {
                    if (hasCurrentFrameAutoPoint)
                        unitCtrl.critPoint.hasRepeatedPressCandidate = true;
                    else
                        unitCtrl.critPoint = new UnitCtrl.CritPoint
                        {
                            description = "连点",
                            description2 = "连点",
                            priority = UnitCtrl.eCritPointPriority.FullEnergy
                        };
                }
                unitCtrl.lastCanReleaseSkill = ready;

                if (unitCtrl.IsAutoOrUbExecTrying() && ready)
                {
                    unitCtrl.SetDirectionAuto();
                    unitCtrl.UpdateSkillTarget();
                    if (unitCtrl.IsAutoOrUbExecTrying() && unitCtrl.JudgeSkillReadyAndIsMyTurn())
                    {
                        unitCtrl.skillReleased = true;
                        battleManager.ChargeSkillTurn = eChargeSkillTurn.PLAYER;

                        battleManager.HBDACBKGHIK = unitCtrl;
                        //this.battleManager.UnitUiCtrl.UpdateUi();
                        //if (!this.battleManager.IsDefenceReplayMode)
                        // this.battleManager.UnitUiCtrl.PlaySkillOn(unitCtrl);
                        unitCtrl.StartCutIn();
                        flag = true;
                        break;
                    }
                }
            }

            var setStatus = new BattleManager.eSetStatus[5];

            for (int i = 0; i < 5; ++i) setStatus[i] = BattleManager.eSetStatus.MAY;

            foreach (var unitCtrl in battleManager.UnitList)
            {
                unitCtrl.IsUbExecTrying = false;
                if (unitCtrl.Index < 5 && unitCtrl.Index >= 0)
                    if (unitCtrl.lastCanReleaseSkill)
                    {
                        setStatus[unitCtrl.Index] = unitCtrl.skillReleased ? BattleManager.eSetStatus.MUST : BattleManager.eSetStatus.MUST_NOT;
                    }
                    else
                    {
                        setStatus[unitCtrl.Index] = BattleManager.eSetStatus.MAY;
                    }
            }
            
            battleManager.setStatus.Add((BattleHeaderController.CurrentFrameCount, setStatus));
            
            if (flag)
                return;
            TryExecEnemyUnionBurst();
            /*for (int DNGOJHOHHMF = 0; DNGOJHOHHMF < battleManager.GetEnemyCtrlLength(); ++DNGOJHOHHMF)
            {
                UnitCtrl enemyCtrl = battleManager.GetEnemyCtrl(DNGOJHOHHMF);
                if (enemyCtrl.UnionBurstSkillId != 0)
                    enemyCtrl.UpdateSkillTarget();
                if (enemyCtrl.JudgeSkillReadyAndIsMyTurn() && enemyCtrl.CurrentState == UnitCtrl.ActionState.IDLE)
                {
                    enemyCtrl.SetDirectionAuto();
                    enemyCtrl.UpdateSkillTarget();
                    if (enemyCtrl.JudgeSkillReadyAndIsMyTurn() && enemyCtrl.CurrentState == UnitCtrl.ActionState.IDLE)
                    {
                        battleManager.ChargeSkillTurn = eChargeSkillTurn.ENEMY;
                        //this.battleManager.UnitUiCtrl.UpdateUi();
                        //if (this.battleManager.IsDefenceReplayMode)
                        //  this.battleManager.UnitUiCtrl.PlaySkillOn(enemyCtrl);
                        enemyCtrl.StartCutIn();
                        break;
                    }
                }
            }*/
#else
            foreach (var unitCtrl in battleManager.UnitList)
            {
                if (unitCtrl.UnionBurstSkillId != 0)
                    unitCtrl.UpdateSkillTarget();
                else
                    continue;

                var ready = unitCtrl.JudgeSkillReadyAndIsMyTurn();
                bool hasCurrentFrameAutoPoint = unitCtrl.critPoint?.frame == BattleHeaderController.CurrentFrameCount &&
                                                unitCtrl.critPoint.description2 == "AUTO";
                if (ready && !unitCtrl.lastCanReleaseSkill && hasCurrentFrameAutoPoint)
                    unitCtrl.critPoint.hasRepeatedPressCandidate = true;
                unitCtrl.lastCanReleaseSkill = ready;
                if (ready && unitCtrl.IsAutoOrUbExecTrying())
                {
                    unitCtrl.SetDirectionAuto();
                    unitCtrl.UpdateSkillTarget();
                    if (unitCtrl.JudgeSkillReadyAndIsMyTurn() && unitCtrl.IsAutoOrUbExecTrying())
                    {
                        unitCtrl.skillReleased = true;
                        battleManager.ChargeSkillTurn = eChargeSkillTurn.PLAYER;

                        battleManager.HBDACBKGHIK = unitCtrl;
                        unitCtrl.StartCutIn();
                        flag = true;
                        break;
                    }
                }
            }

            foreach (var unitCtrl in battleManager.UnitList)
            {
                unitCtrl.IsUbExecTrying = false;
            }

            if (flag)
                return;
            TryExecEnemyUnionBurst();
#endif
        }
        public void TryExecEnemyUnionBurst()
        {
            foreach (var enemyCtrl in battleManager.EnemyList)
            {
                if (enemyCtrl.UnionBurstSkillId != 0)
                {
                    enemyCtrl.UpdateSkillTarget();
                }
                if ((enemyCtrl.IsSummonOrPhantom && (enemyCtrl.SummonSource == null || (long)enemyCtrl.SummonSource.Hp <= 0)) || !enemyCtrl.JudgeSkillReadyAndIsMyTurn() || enemyCtrl.CurrentState != 0)
                {
                    if (!enemyCtrl.energyjudged && enemyCtrl.JudgeSkillReadyAndIsMyTurnExceptEnergy() && enemyCtrl.CurrentState == UnitCtrl.ActionState.IDLE)
                    {
                        enemyCtrl.energyjudged = true;
                        var e = enemyCtrl.Energy;

#if !NO_PROB_EVENT
                        GuildCalculator.Instance.dmglist.Add(new ProbEvent
                        {
                            unit = enemyCtrl.UnitNameEx,
                            predict = hash => EnergyPrecision.IsFull(e.Emulate(hash)),
                            exp = hash => $"{e.ToExpression(hash)} >= 1000",
                            description = $"({BattleHeaderController.CurrentFrameCount}){enemyCtrl.UnitNameEx}的UB提前开出"
                        });
#endif
                    }
                    continue;
                }
                enemyCtrl.SetDirectionAuto();
                enemyCtrl.UpdateSkillTarget();
                if (enemyCtrl.JudgeSkillReadyAndIsMyTurn() && enemyCtrl.CurrentState == UnitCtrl.ActionState.IDLE)
                {
                    battleManager.ChargeSkillTurn = eChargeSkillTurn.ENEMY;
                    battleManager.HBDACBKGHIK = enemyCtrl;
                    //battleManager.OFMPGBKBOPM.UpdateUi();
                    //if (battleManager.BJKKBMOLHDH)
                    //{
                    //    battleManager.OFMPGBKBOPM.PlaySkillOn(enemyCtrl);
                    //}
                    enemyCtrl.StartCutIn();
                    break;
                }
            }
        }


        public void Release() => battleManager = null;
    }
}
