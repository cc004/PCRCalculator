using System.Collections.Generic;
using Elements;
using Elements.Battle;
using PCRCaculator.Guild;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
namespace PCRCaculator
{
    public class UBTimeEditor : MonoBehaviour
    {
        public List<UBTime> UnitUBTimes;

        private GuildPlayerGroupData groupData;
        public List<Text> characterTexts;

        public void Init(GuildPlayerGroupData data)
        {
            groupData = data;
            Set(data.UBExecTimeData);
            var playerUnits = MyGameCtrl.Instance.playerUnitCtrl;
            var i = 1;
            foreach (var unit in playerUnits)
            {
                characterTexts[i].text = unit.UnitName;
                i++;
                if (i > 5) return;
            }

        }
        public void Save()
        {
            groupData.UBExecTimeData.Clear();
            for (int i = 0; i < 6; i++)
            {
                UnitUBTimes[i].FinishEdit();
                groupData.UBExecTimeData.Add(UnitUBTimes[i].GetUBTimes());
            }
            GuildManager.SaveSettingData(MyGameCtrl.Instance.tempData.SettingData);
            Exit();
        }
        public void OverRideButton()
        {
            ReplaceUBTime();
        }
        public void Auto2SemanButton()
        {
            if (MyGameCtrl.Instance.IsSemanMode)
            {
                MainManager.Instance.WindowMessage("语义UB模式下无法转换成语义UB");
                return;
            }
            var snapshot = BattleManager.Instance.semanubmanager.CaptureConversionSnapshot(MyGameCtrl.Instance.tempData.useSequenceUB);
            groupData.SemanUBExecTimeData = snapshot.SemanticLanes;
            groupData.useSequenceUB = MyGameCtrl.Instance.tempData.useSequenceUB;
            if (groupData.useSequenceUB)
            {
                groupData.SemanUBSequenceData = snapshot.SemanticSequence.Select(item => item.Lane).ToList();
                MainManager.Instance.WindowMessage("已覆盖为此次战斗序列语义UB时间");
            }
            else
            {
                groupData.SemanUBSequenceData = new List<int>();
                MainManager.Instance.WindowMessage("已覆盖为此次战斗语义UB时间");
            }
            GuildManager.SaveSettingData(MyGameCtrl.Instance.tempData.SettingData);
        }
        public void ReplaceUBTime()
        {
            Set(GuildCalculator.Instance.CreateUBExecTimeData());
            MainManager.Instance.WindowMessage("已覆盖为此次战斗UB时间");
        }
        // private void ReplaceUBTime_0()
        // {
        //     Set(GuildCalculator.Instance.CreateUBExecTimeData());
        // }
        public void Set(List<List<float>> list)
        {
            for (int i = 0; i < 6; i++)
            {
                if (i < list.Count)
                {
                    UnitUBTimes[i].SetUBTimes(list[i]);
                    UnitUBTimes[i].StartEdit();
                }
                else
                {
                    UnitUBTimes[i].SetUBTimes(new List<float>());
                }
            }
        }
        public void Exit()
        {
            Destroy(gameObject);
        }
        public void AddUBTime(int i)
        {
            int limitTime = GuildManager.Instance.SettingData.limitTime;
            float lastFrame = UnitUBTimes.SelectMany(ubTime => ubTime.inputField.text.Split('\n'))
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => UBTime.ParseFrame(line, limitTime))
                .DefaultIfEmpty(limitTime < 2 ? 1f : 100f)
                .Max();
            float nextFrame = lastFrame + 0.001f;
            int logicalFrame = (int)nextFrame;
            if (logicalFrame < 0 || limitTime <= 0 ||
                BattleManager.GetLastExecutableFrame(limitTime, logicalFrame) < logicalFrame)
            {
                MainManager.Instance.WindowMessage("该 UB 时间已超出战斗末帧");
                return;
            }

            UnitUBTimes[i].inputField.text += "\n" + UBTime.FormatFrame(nextFrame);
        }
        public void BatchRemoveUBTime()
        {
            MainManager.Instance.WindowInputMessage("清除该帧之后的所有UB\n（包含该帧，默认为空即清空所有UB）", BatchRemove);
        }
        public void BatchRemove(string frame)
        {
            if (string.IsNullOrWhiteSpace(frame))
            {
                foreach (var ubTime in UnitUBTimes)
                    ubTime.inputField.text = string.Empty;
                return;
            }

            if (!UBTime.TryParseFrame(frame, null, out float targetFrame))
            {
                MainManager.Instance.WindowMessage("请输入有效的数字作为帧值");
                return;
            }

            int limitTime = GuildManager.Instance.SettingData.limitTime;
            foreach (var ubTime in UnitUBTimes)
            {
                var values = ubTime.inputField.text
                    .Split('\n')
                    .Where(line => UBTime.TryParseFrame(line, limitTime, out float value) && value < targetFrame);

                ubTime.inputField.text = string.Join("\n", values);
            }
        }
    }
}
