using System;
using System.Collections.Generic;
using System.Linq;
using Elements;
using Elements.Battle;
using PCRCaculator.SQL;
using UnityEngine;
using UnityEngine.UI;

namespace PCRCaculator.Guild
{
    public partial class GuildManager
    {
        private EventBattleData Events => MainManager.Instance.databaseCache.EventBattles;

#if UNITY_5_3_OR_NEWER
        private Toggle eventToggle;
        private GameObject eventPanel;
        private Dropdown eventSeries, eventQuest, eventParty;
        private List<IGrouping<(eSystemId system, int schedule), int>> eventSchedules;
        private List<int> eventEnemies;
        internal Button EventButton(Transform parent, string label, float x, float y, float width,
            UnityEngine.Events.UnityAction click)
        {
            var template = dropdowns_ChooseMirageBoss[0].transform.parent.parent.Find("ok").GetComponent<Button>();
            var button = Instantiate(template, parent, false);
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(click);
            button.GetComponentInChildren<Text>(true).text = label;
            PositionEventControl(button, x, y, width, 34);
            return button;
        }

        private void InitEventQuestControls()
        {
            if (eventToggle != null) return;
            var host = dropdowns_ChooseMirageBoss[0].transform.parent.parent;
            eventPanel = new GameObject("活动关卡", typeof(RectTransform));
            eventPanel.transform.SetParent(host, false);
            eventPanel.SetActive(false);
            eventSeries = EventDropdown(eventPanel.transform, 66, 40, 316);
            eventQuest = EventDropdown(eventPanel.transform, 66, -3, 316);
            eventParty = EventDropdown(eventPanel.transform, 66, -46, 316);
            eventSeries.onValueChanged.AddListener(_ => UpdateEventQuests(0));
            eventQuest.onValueChanged.AddListener(_ => PreviewEventQuest());

            eventToggle = Instantiate(toggles_ChooseType[4], toggles_ChooseType[0].transform.parent, false);
            eventToggle.onValueChanged = new Toggle.ToggleEvent();
            eventToggle.SetIsOnWithoutNotify(false);
            eventToggle.GetComponentInChildren<Text>(true).text = "活动关卡";
            eventToggle.gameObject.SetActive(true);
            eventToggle.onValueChanged.AddListener(on =>
            {
                eventPanel.SetActive(on);
                if (on) OpenEventQuest();
            });
            toggles_ChooseType.Add(eventToggle);
            for (int i = 0; i < toggles_ChooseType.Count; i++)
            {
                var rect = (RectTransform)toggles_ChooseType[i].transform;
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -23 - 44 * i);
            }
            eventSchedules = Events.Stages.Keys.Where(id => Events.Enemies.ContainsKey(id) &&
                    (Events.Stages[id].SystemId == eSystemId.HUNT || Events.Stages[id].SystemId == eSystemId.INVASION))
                .GroupBy(id => (Events.Stages[id].SystemId, Events.Stages[id].ScheduleId))
                .OrderBy(g => g.Key.SystemId).ThenByDescending(g => g.Key.ScheduleId).ToList();
            eventToggle.interactable = eventSchedules.Count != 0;
        }

#endif
        private static string SeriesLabel((eSystemId system, int schedule) key)
        {
            string name = key.system == eSystemId.INVASION ? "讨魔战线" : "挑战任务";
            return $"{name} · 第{key.schedule % 1000}期";
        }

        private string QuestLabel(int id)
        {
            var stage = Events.Stages[id];
            string name = Events.Enemies[id].name;
            if (stage.SystemId == eSystemId.HUNT) return $"第{stage.QuestId % 100}层 · {name}";
            int difficulty = stage.InvasionDifficulty.difficulty;
            string prefix = difficulty switch { 1 => "N", 2 => "H", 3 => "VH", 4 => "EX", _ => $"难度{difficulty}-" };
            return $"{prefix}{stage.QuestId % 10} · {name}";
        }

#if UNITY_5_3_OR_NEWER
        private bool RestoreEventQuest()
        {
            int saved = selectedBossEnemyids.FirstOrDefault();
            if (eventToggle == null || !eventSchedules.Any(g => g.Contains(saved))) return false;
            if (eventToggle.isOn) OpenEventQuest();
            else eventToggle.isOn = true;
            return true;
        }

        private void OpenEventQuest()
        {
            int saved = selectedBossEnemyids.FirstOrDefault();
            SetEventOptions(eventSeries, eventSchedules.Select(g => SeriesLabel(g.Key)).ToList(),
                eventSchedules.FindIndex(g => g.Contains(saved)));
            UpdateEventQuests(saved);
        }

        private void UpdateEventQuests(int saved)
        {
            eventEnemies = eventSchedules[eventSeries.value].OrderBy(id => Events.Stages[id].QuestId).ThenBy(id => id).ToList();
            SetEventOptions(eventQuest, eventEnemies.Select(QuestLabel).ToList(), eventEnemies.IndexOf(saved));
            PreviewEventQuest();
        }

        private void PreviewEventQuest()
        {
            int id = eventEnemies[eventQuest.value];
            var stage = Events.Stages[id];
            bool triple = stage.Category == eBattleCategory.INVASION_TRIPLE;
            eventParty.gameObject.SetActive(triple);
            if (triple)
                SetEventOptions(eventParty, new List<string> { "第一队", "第二队", "第三队" },
                    id == selectedBossEnemyids.FirstOrDefault() ? SettingData.GetCurrentPlayerGroup().invasionPartyIndex : 0);
            specialEnemyid = new[] { id };
            WaveGroupId = stage.WaveGroupId;
            SetBossImages(specialEnemyid, Events.Enemies);
        }

        private bool ApplyEventQuest(GuildPlayerGroupData group)
        {
            int id = eventEnemies[eventQuest.value];
            var stage = Events.Stages[id];
            specialEnemyid = new[] { id };
            WaveGroupId = stage.WaveGroupId;
            eventEffectIds = Events.InvasionRelics.SelectRelics(stage.InvasionScheduleId, group.invasionRelicIds);
            eventOptions = stage.Category == eBattleCategory.INVASION_TRIPLE ? new[] { eventParty.value } : Array.Empty<int>();
            return true;
        }
#endif
    }
}
