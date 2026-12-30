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
        private Dropdown eventSeries, eventQuest, eventParty, clanTrial;
        private Dropdown burstDown, burstEnd;
        private InputField worldHp;
        private readonly List<int> supports = new();
        private readonly List<int> downIds = new();
        private readonly List<int> endIds = new();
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
            burstDown = EventDropdown(eventPanel.transform, -15, -89, 155);
            burstEnd = EventDropdown(eventPanel.transform, 147, -89, 155);
            burstDown.onValueChanged.AddListener(i => ToggleEffect(burstDown, downIds, i));
            burstEnd.onValueChanged.AddListener(i => ToggleEffect(burstEnd, endIds, i));
            worldHp = Instantiate(specialInput, eventPanel.transform, false);
            worldHp.onEndEdit = new InputField.EndEditEvent();
            worldHp.onValueChanged = new InputField.OnChangeEvent();
            worldHp.lineType = InputField.LineType.SingleLine;
            worldHp.contentType = InputField.ContentType.IntegerNumber;
            worldHp.characterLimit = 19;
            if (worldHp.placeholder is Text hint) hint.text = "全服剩余 HP";
            PositionEventControl(worldHp, 66, -89, 316, 34);
            eventParty.onValueChanged.AddListener(_ => RefreshWorldHp());
            var clanPanel = dropdowns_ChooseBoss[0].transform.parent;
            clanTrial = EventDropdown(clanPanel, -110, -79, 192);
            SetEventOptions(clanTrial, new List<string> { "普通会战", "试用 · 正常 HP", "试用 · 无限 HP" }, 0);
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
                    Events.Stages[id].ExtraTargets.All(Events.Enemies.ContainsKey))
                .GroupBy(id => (Events.Stages[id].SystemId, Events.Stages[id].ScheduleId))
                .OrderBy(g => g.Key.SystemId).ThenByDescending(g => g.Key.ScheduleId).ToList();
            eventToggle.interactable = eventSchedules.Count != 0;
        }

#endif
        private static string SeriesLabel((eSystemId system, int schedule) key)
        {
            if (key.system == eSystemId.TRIAL_BATTLE) return "试用战";
            if (key.system == eSystemId.SEKAI) return "Sekai · 全服战";
            if (key.system == eSystemId.STORY_RAID_EVENT) return "剧情团战 · 米洛克";
            string name = key.system == eSystemId.INVASION ? "讨魔战线" : "挑战任务";
            return $"{name} · 第{key.schedule % 1000}期";
        }

        private string QuestLabel(int id)
        {
            var stage = Events.Stages[id];
            string name = Events.Enemies[id].name;
            if (stage.Miroku != null) return $"第{stage.Miroku.mode}阶段 · {name}";
            if (stage.Category == eBattleCategory.LEGION_BATTLE_SUB)
            {
                string targets = string.Join("＋", stage.ExtraTargets.Prepend(id).Select(i => Events.Enemies[i].name));
                return $"难度{stage.StoryDifficulty} · {targets}";
            }
            if (stage.Category == eBattleCategory.TRIAL_BATTLE) return $"{name} · {stage.TrialQuestId}";
            if (stage.Category == eBattleCategory.GLOBAL_RAID) return $"{name} · {id}";
            if (stage.SystemId == eSystemId.HUNT) return $"第{stage.QuestId % 100}层 · {name}";
            int difficulty = stage.InvasionDifficulty.difficulty;
            string prefix = difficulty switch { 1 => "N", 2 => "H", 3 => "VH", 4 => "EX", _ => $"难度{difficulty}-" };
            return $"{prefix}{stage.QuestId % 10} · {name}";
        }

#if UNITY_5_3_OR_NEWER
        private bool RestoreEventQuest()
        {
            int saved = selectedBossEnemyids.FirstOrDefault();
            if (eventToggle == null) return false;
            var group = SettingData.GetCurrentPlayerGroup();
            int? key = group.trialClanBattleInfinityHpModeKey;
            clanTrial.SetValueWithoutNotify(!key.HasValue ? 0 :
                group.trialBattleInfinityHpActiveQuestIds?.Contains(key.Value) == true ? 2 : 1);
            if (!eventSchedules.Any(g => g.Contains(saved))) return false;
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
            var group = SettingData.GetCurrentPlayerGroup();
            bool saved = id == selectedBossEnemyids.FirstOrDefault();
            bool story = stage.Category == eBattleCategory.LEGION_BATTLE_SUB;
            burstDown.gameObject.SetActive(story);
            burstEnd.gameObject.SetActive(story);
            eventParty.gameObject.SetActive(true);
            worldHp.gameObject.SetActive(false);
            switch (stage.Category)
            {
                case eBattleCategory.INVASION_TRIPLE:
                    SetEventOptions(eventParty, new List<string> { "第一队", "第二队", "第三队" },
                        saved ? group.invasionPartyIndex : 0);
                    break;
                case eBattleCategory.LEGION_BATTLE_SUB:
                    supports.Clear();
                    supports.Add(0);
                    if (group.playerData?.playrCharacters != null)
                        supports.AddRange(group.playerData.playrCharacters.Where(u => u != null && u.unitId > 0)
                            .Select(u => u.unitId).Distinct());
                    SetEventOptions(eventParty, supports.Select(i => i == 0 ? "无支援" :
                        $"支援 · {MainManager.Instance.UnitRarityDic.GetValueOrDefault(i)?.unitName ?? i.ToString()}").ToList(),
                        saved ? supports.IndexOf(group.sreSupportUnitId) : 0);
                    downIds.Clear();
                    endIds.Clear();
                    if (saved && group.sreBurstDown != null)
                        downIds.AddRange(group.sreBurstDown.Where(x => x.RemainTime > -2).Select(x => x.BattleBonusId)
                            .Where(stage.BurstEffects.ContainsKey));
                    if (saved && group.sreBurstEnd != null)
                        endIds.AddRange(group.sreBurstEnd.Where(stage.BurstEffects.ContainsKey));
                    ToggleEffect(burstDown, downIds, 0);
                    ToggleEffect(burstEnd, endIds, 0);
                    break;
                case eBattleCategory.TRIAL_BATTLE:
                    SetEventOptions(eventParty, new List<string> { "正常 HP", "无限 HP" },
                        group.trialBattleInfinityHpActiveQuestIds?.Contains(stage.TrialQuestId) == true ? 1 : 0);
                    break;
                case eBattleCategory.GLOBAL_RAID:
                    long? hp = saved ? group.sekaiCurrentBossHp : null;
                    SetEventOptions(eventParty, new List<string> { "默认开场", "指定全服剩余 HP", "已讨伐 · 无限 HP" },
                        !hp.HasValue ? 0 : hp == 0 ? 2 : 1);
                    worldHp.SetTextWithoutNotify(hp > 0 ? hp.Value.ToString() : "");
                    RefreshWorldHp();
                    break;
                default:
                    eventParty.gameObject.SetActive(false);
                    break;
            }
            specialEnemyid = stage.ExtraTargets.Prepend(id).ToArray();
            WaveGroupId = stage.WaveGroupId;
            SetBossImages(specialEnemyid, Events.Enemies);
        }

        private void RefreshWorldHp()
        {
            worldHp.gameObject.SetActive(Events.Stages[eventEnemies[eventQuest.value]].Category ==
                eBattleCategory.GLOBAL_RAID && eventParty.value == 1);
        }

        private void ToggleEffect(Dropdown dropdown, List<int> selected, int index)
        {
            var ids = Events.Stages[eventEnemies[eventQuest.value]].BurstEffects.Keys.OrderBy(id => id).ToList();
            if (index > 0 && !selected.Remove(ids[index - 1])) selected.Add(ids[index - 1]);
            var labels = new List<string> { $"{(dropdown == burstDown ? "生效中" : "结束时")} · {selected.Count}" };
            labels.AddRange(ids.Select(id =>
                $"{(selected.Contains(id) ? "✓ " : "")}{id} {Events.BurstTitles.GetValueOrDefault(id)}"));
            SetEventOptions(dropdown, labels, 0);
            dropdown.interactable = ids.Count > 0;
        }

        private bool ApplyEventQuest(GuildPlayerGroupData group)
        {
            int id = eventEnemies[eventQuest.value];
            var stage = Events.Stages[id];
            specialEnemyid = stage.ExtraTargets.Prepend(id).ToArray();
            WaveGroupId = stage.WaveGroupId;
            switch (stage.Category)
            {
                case eBattleCategory.LEGION_BATTLE_SUB:
                    eventSupportUnitId = supports[eventParty.value];
                    eventEffectIds = downIds.ToArray();
                    eventOptions = endIds.ToArray();
                    break;
                case eBattleCategory.TRIAL_BATTLE:
                    eventEffectIds = eventParty.value == 1 ? new[] { stage.TrialQuestId } : Array.Empty<int>();
                    break;
                case eBattleCategory.GLOBAL_RAID:
                    sekaiCurrentBossHp = eventParty.value == 2 ? 0L : (long?)null;
                    if (eventParty.value == 1)
                    {
                        if (!long.TryParse(worldHp.text, out long hp) || hp <= 0)
                        {
                            MainManager.Instance.WindowConfigMessage("请输入正整数 HP。已讨伐请直接选择已讨伐。", null);
                            return false;
                        }
                        sekaiCurrentBossHp = hp;
                    }
                    break;
                case eBattleCategory.INVASION_SINGLE:
                case eBattleCategory.INVASION_TRIPLE:
                    eventEffectIds = Events.InvasionRelics.SelectRelics(stage.InvasionScheduleId, group.invasionRelicIds);
                    eventOptions = stage.Category == eBattleCategory.INVASION_TRIPLE ? new[] { eventParty.value } : Array.Empty<int>();
                    break;
            }
            return true;
        }
#endif
    }
}
