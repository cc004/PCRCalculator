using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Elements;
using PCRCaculator.Guild;
using PCRCaculator.SQL;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.UI.CanvasScaler;
using Newtonsoft.Json.Linq;
using System.IO;
using Newtonsoft.Json;
using TinyPinyin;
using UnityEngine.Networking;
namespace PCRCaculator
{
    public class ChoosePannelManager : MonoBehaviour
    {
        private class ExEquipOption : Dropdown.OptionData
        {
            public int equip_id;

            public ExEquipOption(ex_equipment_data data)
            {
                var color = data.rarity switch
                {
                    1 => "铜",
                    2 => "银",
                    3 => "金",
                    4 => "粉",
                    5 => "彩",
                    _ => "未知"
                };
                equip_id = data.ex_equipment_id;
                var name = MainManager.Instance.databaseCache.exEquipmentName_cn.TryGetValue(equip_id, out var cnName) ? cnName : data.name;
                text = data.exceedStatus == null ? $"{color}-{name}" : $"彩·可突破-{name}";
                image = ABExTool.GetSprites(ABExTool.SpriteType.EX装备, equip_id);
                if (image == null)
                    ABExTool.RequestSprites(ABExTool.SpriteType.EX装备, equip_id, sprite => image = sprite);
            }

            private ExEquipOption()
            {
                equip_id = 0;
                text = "未装备";
            }

            public static ExEquipOption None = new ExEquipOption();
        }

        public static ChoosePannelManager Instance;
        public GameObject baseBack;
        public GameObject chooseBack_A;
        public GameObject settingBack;

        public RectTransform parent;
        public GameObject togglePerferb;
        public int original_hight;
        public Vector2 baseRange;//第一个按钮的位置
        public Vector2 range;//相邻按钮之间的距离
        public List<Toggle> switchToggles;
        public List<Toggle> talentToggles;

        // public GameObject enemyGroups;
        // public Text enemyTotalPointText;
        //public List<CharacterPageButton> enemyChars;

        public List<CharacterPageButton> selectedChars;
        public Sprite defaultSprite;
        public Text nextButtonText;

        public Text totalPointText_setting;
        public List<CharacterPageButton> chars_setting;
        public List<Toggle> charToggles_setting;
        public List<TextMeshProUGUI> detailTexts_setting;
        public List<Slider> detailSliders_setting;
        public List<Button> detailButtons_setting;

        [Header("Connect Rank")]
        public TextMeshProUGUI connectRankText_setting;
        public Slider connectRankSlider_setting;
        public Button connectRankMinusButton_setting;
        public Button connectRankAddButton_setting;

        [Header("SP Unique Equipment")]
        public TextMeshProUGUI uniqueEqPlusText_setting;
        [UnityEngine.Serialization.FormerlySerializedAs("uniqueEqPlusSlider_setting")]
        public Toggle uniqueEqPlusToggle_setting;
        public TextMeshProUGUI uniqueEq2PlusText_setting;
        [UnityEngine.Serialization.FormerlySerializedAs("uniqueEq2PlusSlider_setting")]
        public Toggle uniqueEq2PlusToggle_setting;

        public Dropdown[] ExEquip;

        public GameObject EXsettingPannel;
        public List<SliderPrefab> EXsettingSliders;

        private List<int> selectedCharId = new List<int>();
        private Dictionary<int, Toggle> togglePerferbs = new Dictionary<int, Toggle>();
        private bool togglesEnable;
        private AddedPlayerData playerData = new AddedPlayerData();
        private int selectedCharacterId_setting;

        private AddedPlayerData playerDataForGuild;

        private bool isinstating = true;//是否正在初始化滑动条，是则忽略滑动条的回调事件
        private int type;
        private Dictionary<int, UnitData> unitDataDic => MainManager.Instance.unitDataDic;
        public InputField Search;
        public Toggle filterToggle;
        public Text filterType;
        public GameObject position;
        public GameObject talent;
        public Toggle isSetMaxExEquip;
        private bool initialized = false;
        private bool initializationInProgress;
        private readonly List<Action> initializationCallbacks = new List<Action>();
        private sealed class InitialButtonInstance
        {
            public readonly int Id;
            public readonly GameObject GameObject;
            public Toggle Toggle;
            public CharacterPageButton Button;

            public InitialButtonInstance(int id, GameObject gameObject)
            {
                Id = id;
                GameObject = gameObject;
            }
        }
        [System.Serializable]
        public class SubItemData
        {
            public Dropdown typeOption;
            public Dropdown valueOption;
        }

        [System.Serializable]
        public class SubGroup
        {
            public SubItemData sub1 = new SubItemData();
            public SubItemData sub2 = new SubItemData();
            public SubItemData sub3 = new SubItemData();
            public SubItemData sub4 = new SubItemData();
        }

        public List<SubGroup> subs = new List<SubGroup>();
        public GameObject subGroupsContainer;
        private Dictionary<int, param_type> paramTypeDict => MainManager.Instance.ParamTypeDic;
        private Dictionary<string, int> nameToIdMap = new Dictionary<string, int>();

        private void Start()
        {
            Instance = this;
            if (uniqueEqPlusToggle_setting != null)
            {
                uniqueEqPlusToggle_setting.onValueChanged.AddListener(_ => OnSliderDraged());
            }
            if (uniqueEq2PlusToggle_setting != null)
            {
                uniqueEq2PlusToggle_setting.onValueChanged.AddListener(_ => OnSliderDraged());
            }
            StartCoroutine(SearchCharaInitialize());
            // StartCoroutine(WaitForLoadFinished());
            EnsureTwoLevelFilterRows();
            if (filterType != null)
                filterType.text = "属性+站位";
            for (int i = 0; i < ExEquip.Length; i++)
            {
                int index = i;
                ExEquip[i].onValueChanged.AddListener(delegate { OnExEquipChanged(index); });
            }
        }

        private IEnumerator WaitForLoadFinished(Action callback = null)
        {
            if (initialized)
            {
                callback?.Invoke();
                yield break;
            }

            if (callback != null)
            {
                initializationCallbacks.Add(callback);
            }

            if (initializationInProgress)
            {
                yield break;
            }

            initializationInProgress = true;
            WaitUI wait = null;
            var initializedButtons = new List<InitialButtonInstance>();
            try
            {
                while (!MainManager.Instance.LoadFinished)
                {
                    yield return null;
                }
                wait = MainManager.Instance.OpenWaitUI();

                parent.localPosition = Vector3.zero;
                parent.sizeDelta = new Vector2(114, original_hight);

                wait?.SetMessage("正在加载角色头像");

                var unitIds = MainManager.Instance.UnitRarityDic.Keys
                    .Where(MainManager.Instance.JudgeWeatherShowThisUnit)
                    .ToArray();

                // 先把要显示的头像 AB 包并行下载到本地缓存（网络这一块在后台线程做），
                // 免得后面逐个建按钮时在主线程里同步下载、整界面卡住。
                var iconIds = new List<int>(unitIds.Length);
                foreach (int unitId in unitIds)
                {
                    UnitData iconData = MainManager.Instance.unitDataDic.TryGetValue(unitId, out UnitData savedData)
                        ? savedData
                        : new UnitData(unitId, 1);
                    iconIds.Add(CharacterPageButton.GetCharacterIconId(iconData));
                }

                wait?.SetMessage("正在预下载角色头像资源");
                ABExTool.PrefetchSpriteBundles(ABExTool.SpriteType.角色图标, iconIds);
                wait?.ClearProgress();

                int created = 0;
                foreach (int id in unitIds)
                {
                    int id0 = id;
                    GameObject b = Instantiate(togglePerferb);
                    var initializedButton = new InitialButtonInstance(id0, b);
                    initializedButtons.Add(initializedButton);
                    b.transform.SetParent(parent, false); // 使用 false 避免本地坐标错乱
                    b.transform.localScale = Vector3.one;

                    initializedButton.Toggle = b.GetComponent<Toggle>();
                    initializedButton.Button = b.GetComponent<CharacterPageButton>();
                    initializedButton.Toggle.onValueChanged.AddListener(value => OnToggleSwitched(value, id0));
                    initializedButton.Button.SetButton(id);

                    togglePerferbs[id0] = initializedButton.Toggle;
                    buttons[id0] = initializedButton.Button;

                    created++;
                    if (created % 4 == 0)
                    {
                        wait?.SetProgress(created, unitIds.Length, "正在加载角色头像");
                        yield return null;
                    }
                }

                sortedUnitIds = null;

                initialized = true;

                var callbacks = initializationCallbacks.ToArray();
                initializationCallbacks.Clear();
                foreach (var pendingCallback in callbacks)
                {
                    pendingCallback?.Invoke();
                }
            }
            finally
            {
                try
                {
                    if (!initialized)
                    {
                        initializationCallbacks.Clear();
                        for (int i = initializedButtons.Count - 1; i >= 0; i--)
                        {
                            var initializedButton = initializedButtons[i];
                            if (togglePerferbs.TryGetValue(initializedButton.Id, out var toggle)
                                && toggle == initializedButton.Toggle)
                            {
                                togglePerferbs.Remove(initializedButton.Id);
                            }
                            if (buttons.TryGetValue(initializedButton.Id, out var button)
                                && button == initializedButton.Button)
                            {
                                buttons.Remove(initializedButton.Id);
                            }
                            if (initializedButton.GameObject != null)
                            {
                                Destroy(initializedButton.GameObject);
                            }
                        }
                    }
                }
                finally
                {
                    initializationInProgress = false;
                    wait?.Close();
                }
            }
        }



        // public void InitialButton(WaitUI wait)
        // {
        //     parent.localPosition = new Vector3();
        //     parent.sizeDelta = new Vector2(100, original_hight);
        //     int cnt = 0;
        //     foreach (int id in MainManager.Instance.UnitRarityDic.Keys)
        //     {
        //         /*if (type == 0 || MainManager.Instance.UnitRarityDic[id].unitPositionType == positionType)*/
        //         {
        //             try { wait?.SetMessage($"正在加载角色头像({cnt}/{MainManager.Instance.UnitRarityDic.Count})"); } catch { }
        //             if (MainManager.Instance.JudgeWeatherShowThisUnit(id)) // || (id>=400000&&id<=499999))
        //             {
        //                 GameObject b = Instantiate(togglePerferb);
        //                 b.transform.SetParent(parent);
        //                 b.transform.localScale = new Vector3(1, 1, 1);
        //                 int id0 = id;

        //                 b.GetComponent<Toggle>().onValueChanged.AddListener(value => OnToggleSwitched(value, id0));
        //                 b.GetComponent<CharacterPageButton>().SetButton(id);
        //                 togglePerferbs[id0] = b.GetComponent<Toggle>();
        //                 buttons[id0] = b.GetComponent<CharacterPageButton>();
        //                 //showUnitIDs.Add(id);
        //             }
        //         }
        //     }

        // }


        /// <summary>
        /// 调用选人面板的函数
        /// </summary>
        /// <param name="type">1-JJC开战选人，2-JJC添加敌方队伍,3-工会战出战选人,4-公会战更改配置,5-jjc修改敌方队伍</param>
        /// <param name="playerData">敌人队伍/会战要更改的队伍，为空则不显示</param>
        public void CallChooseBack(int type, AddedPlayerData player = null, int selectedId = 0)
        {
            if (type < 4 && !initialized)
            {
                StartCoroutine(WaitForLoadFinished(() => CallChooseBack_0(type, player, selectedId)));
                return;
            }
            CallChooseBack_0(type, player, selectedId);
        }
        private void CallChooseBack_0(int type, AddedPlayerData player = null, int selectedId = 0)
        {
            this.type = type;
            baseBack.SetActive(true);
            if (type == 4 || type == 5)
            {
                if (selectedId >= player.playrCharacters.Count)
                {
                    selectedId = player.playrCharacters.Count - 1;
                }
                selectedCharacterId_setting = selectedId;
                selectedCharId.Clear();
                for (int i = 0; i < 5; i++)
                {
                    if (i < player.playrCharacters.Count)
                    {
                        selectedCharId.Add(player.playrCharacters[i].unitId);
                    }
                }
            }
            else
            {
                chooseBack_A.SetActive(true);
                settingBack.SetActive(false);

                if (PlayerPrefs.HasKey("selectedCharId"))
                {
                    string id = PlayerPrefs.GetString("selectedCharId");
                    try
                    {
                        string[] ids = id.Split('-');
                        selectedCharId.Clear();
                        for (int i = 0; i < ids.Length; i++)
                        {
                            selectedCharId.Add(int.Parse(ids[i]));
                        }

                    }
                    catch
                    {
                        Debug.LogError("读取预设阵容失败！");
                        selectedCharId.Clear();
                    }
                }
                RefreshBasePage();
            }
            // if (player == null || type == 4)
            // {
            // enemyGroups.SetActive(false);
            // }
            // else
            // {
            // enemyGroups.SetActive(true);
            /*enemyTotalPointText.text = player.totalpoint + "";
            for (int i = 0; i < 5; i++)
            {
                if (player.playrCharacters.Count > i)
                {
                    enemyChars[i].SetButton(player.playrCharacters[i]);
                }
                else
                {
                    enemyChars[i].SetButton(-1);
                }
            }*/
            // }
            RefreshSelectedButtons();
            nextButtonText.text = "下一步";
#if UNITY_5_3_OR_NEWER
            ArenaSuggestionPanel.Bind(this, player, type == 1);
#endif
            if (type == 4 || type == 5)
            {
                playerData = player;
                playerDataForGuild = player;
                NextButton(player);
            }
        }
#if UNITY_5_3_OR_NEWER
        internal int[] GetArenaSuggestionRoster()
        {
            return buttons.Keys.Where(MainManager.Instance.JudgeWeatherShowThisUnit).OrderBy(id => id).ToArray();
        }

        internal bool ApplyArenaSuggestion(int[] team)
        {
            if (type != 1 || team.Length != 5 || team.Distinct().Count() != 5
                || team.Any(id => !buttons.ContainsKey(id) || !MainManager.Instance.UnitRarityDic.ContainsKey(id)))
                return false;
            selectedCharId.Clear();
            selectedCharId.AddRange(team);
            RefreshBasePage();
            RefreshSelectedButtons();
            return true;
        }
#endif

        public void OnToggleSwitched(bool k)
        {
            if (!isActiveAndEnabled) return;
            if (k)
            {
                RefreshBasePage();
            }
        }

        public void OpenProperty()
        {
            GuildManager.Instance.ActivateCharacterDetailPage(new Vector3(260, 0, 0), 0.6f); // 应该放到mainManager
        }
        public void CloseProperty()
        {
            GuildManager.Instance.HideCharacterDetailPage(); // 应该放到mainManager
        }
        public void CancalButton()
        {
            baseBack.SetActive(false);
            chooseBack_A.SetActive(false);
            settingBack.SetActive(false);
            CloseProperty();
        }
        public void NextButton()
        {
            NextButton(null);
        }
        public void NextButton(AddedPlayerData playerData0 = null)
        {
            if (selectedCharId.Count == 0)
            {
                MainManager.Instance.WindowMessage("请选择至少一个角色！");
                return;
            }
            this.OpenProperty();
            string saveID = "";
            for (int i = 0; i < selectedCharId.Count; i++)
            {
                saveID += selectedCharId[i];
                if (i < selectedCharId.Count - 1)
                {
                    saveID += "-";
                }
            }
            PlayerPrefs.SetString("selectedCharId", saveID);
            chooseBack_A.SetActive(false);
            settingBack.SetActive(true);
            isinstating = true;
            if ((type == 4 || type == 5) && playerData0 != null)
                playerData = playerData0;
            else if (type == 4 || type == 5)
            {
                playerData = playerDataForGuild;
                playerDataForGuild.playrCharacters.Clear();
                foreach (int unitid in selectedCharId)
                {
                    playerData.playrCharacters.Add(unitDataDic[unitid]);
                }
            }
            else
            {
                playerData = new AddedPlayerData();
                foreach (int unitid in selectedCharId)
                {
                    playerData.playrCharacters.Add(unitDataDic[unitid]);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                charToggles_setting[i].interactable = i < selectedCharId.Count;
                //charToggles_setting[i].isOn = i == 0;
            }
            if ((type == 4 || type == 5) && !charToggles_setting[selectedCharacterId_setting].isOn)
            {
                charToggles_setting[selectedCharacterId_setting].isOn = true; // auto refresh
            }
            else
            {
                RefreshSettingValues();
            }
            RefreshSettingPage();
            /*else if(type == 4)
            {
                chooseBack_A.SetActive(false);
                settingBack.SetActive(true);
                if (type == 4 && playerData == null)
                    playerData = playerData0;
                else
                    playerData = new AddedPlayerData();
                isinstating = true;
                for (int i = 0; i < 5; i++)
                {
                    charToggles_setting[i].interactable = i < selectedCharId.Count;
                    //charToggles_setting[i].isOn = i == 0;
                }
                RefreshSettingPage();
                RefreshSettingValues();

            }*/
        }
        public void BackButton()
        {
            if (!initialized)
            {
                StartCoroutine(WaitForLoadFinished(() => RealBackButton()));
                return;
            }
            RealBackButton();
        }

        private void RealBackButton()
        {
            CloseProperty();
            RefreshBasePage();
            chooseBack_A.SetActive(true);
            settingBack.SetActive(false);
        }

        public void FinishEditButton_setting()
        {
            CancalButton();
            foreach (var c in playerData.playrCharacters)
            {
                if (MainManager.Instance.unitDataDic.ContainsKey(c.unitId))
                    MainManager.Instance.unitDataDic[c.unitId] = c;
                MainManager.Instance.SaveUnitData();
            }
            if (type == 1)
            {
                JJCManager.Instance.ReadyAttack(selectedCharId);
            }
            else if (type == 2 || type == 5)
            {
                JJCManager.Instance.FinishAddingNewPlayer(playerData);
            }
            else if (type == 3)
            {
                GuildManager.Instance.FinishEditingPlayers(playerData);
            }
            else if (type == 4)
            {
                GuildManager.Instance.FinishEditCharacterdetail();
            }
        }
        public void OnToggleSwitched(bool k, int unitid)
        {
            if (selectedCharId.Contains(unitid) ^ !k) return;

            if (selectedCharId.Contains(unitid))
            {
                selectedCharId.Remove(unitid);
                if (!togglesEnable)
                {
                    TurnAllToggles(true);
                }
            }
            else if (selectedCharId.Count < 5)
            {
                selectedCharId.Add(unitid);
                if (selectedCharId.Count == 5)
                {
                    TurnAllToggles(false);
                }
            }
            else
            {
                togglePerferbs[unitid].isOn = false;
                MainManager.Instance.WindowMessage("最多选择5名角色！");
            }
            RefreshSelectedButtons();
        }
        public bool isSwitchingRole = false;
        public void OnToggleSwitched_setting(int id)
        {
            isSwitchingRole = true;
            if (charToggles_setting[id].isOn)
            {
                selectedCharacterId_setting = id;
                RefreshSettingValues();
            }
            isSwitchingRole = false;
        }
        public void OnButtonPressed(int buttonid)
        {
            if (selectedCharId.Count > buttonid)
            {
                int id = selectedCharId[buttonid];
                if (togglePerferbs.TryGetValue(id, out var toggle) && toggle != null && toggle.isOn)
                    toggle.isOn = false;
                else
                    OnToggleSwitched(false, id);
            }
            else
            {
                MainManager.Instance.WindowMessage("请选择角色");
            }
        }
        public void OnSliderDraged()
        {
            if (isinstating) { return; }
            //UnitData data = playerData.playrCharacters[selectedCharacterId_setting];
            UnitData oldData = playerData.playrCharacters[selectedCharacterId_setting];
            Dictionary<int, int> loveDic = oldData.playLoveDic;
            UnitData data = new UnitData(selectedCharId[selectedCharacterId_setting]);
            data.level = (int)detailSliders_setting[0].value;
            data.rarity = (int)detailSliders_setting[1].value;
            //data.love = (int)detailSliders_setting[2].value;
            for (int i = 3; i < 7; i++)
            {
                data.skillLevel[i - 3] = (int)detailSliders_setting[i].value;
            }
            data.rank = (int)detailSliders_setting[7].value;
            for (int i = 8; i < 14; i++)
            {
                data.equipLevel[i - 8] = (int)detailSliders_setting[i].value;
            }
            data.playLoveDic = loveDic;
            data.connectRankLimit = oldData.GetConnectRankLimit();
            data.connectRank = GetConnectRankSliderValue(oldData);
            data.ClampLevel(MainManager.Instance.GetLevelMax(GetCurrentBattleMode(), data.connectRank));
            data.uniqueEqPlus = uniqueEqPlusToggle_setting != null ? uniqueEqPlusToggle_setting.isOn : oldData.uniqueEqPlus;
            data.uniqueEq2Plus = uniqueEq2PlusToggle_setting != null ? uniqueEq2PlusToggle_setting.isOn : oldData.uniqueEq2Plus;
            playerData.playrCharacters[selectedCharacterId_setting] = data;
            if (MainManager.Instance.JudgeWeatherAllowUniqueEq(data.unitId))
            {
                data.uniqueEqLv = (int)detailSliders_setting[14].value;
            }
            if (MainManager.Instance.JudgeWeatherAllowUniqueEq2(data.unitId))
            {
                data.uniqueEq2Lv = (int)detailSliders_setting[15].value;
            }
            if (data.rank < 2) data.skillLevel[1] = 0;
            if (data.rank < 4) data.skillLevel[2] = 0;
            if (data.rank < 7)
            {
                data.skillLevel[3] = 0;
                data.uniqueEqLv = 0;
            }
            if (data.uniqueEqLv == 0)
            {
                data.uniqueEq2Lv = -1;
            }
            if (!data.CanEquipUniqueEqPlus())
            {
                data.uniqueEqPlus = false;
            }
            if (!MainManager.Instance.JudgeWeatherAllowUniqueEq2(data.unitId) || data.uniqueEq2Lv < 0)
            {
                data.uniqueEq2Plus = false;
            }
            if (MainManager.Instance.UnitExEquips.TryGetValue(data.unitId, out var temp))
            {
                for (int i = 0; i < 3; ++i)
                {
                    data.exEquip[i] = (ExEquip[i].options[ExEquip[i].value] as ExEquipOption).equip_id;
                    var equip = data.exEquip[i] == 0 ? null : temp[i][data.exEquip[i]];
                    int value = (int)detailSliders_setting[16 + i].value;
                    // The prefab calls OnSliderDraged before the dropdown listener. Never
                    // treat the previous item's enhancement level as a rank or vice versa.
                    if (oldData.exEquip[i] != data.exEquip[i] &&
                        (equip?.exceedStatus != null || oldData.ExceedRank(i) > 0)) value = 0;
                    data.exEquipLevel[i] = Math.Min(value, equip?.levelMax ?? 0);
                    data.exEquipExceedRank[i] = equip?.exceedStatus == null ? 0 : Math.Min(value, equip.SliderMax);
                    if (i < subs.Count)
                    {
                        var subGroup = subs[i];
                        var subItems = new[] { subGroup.sub1, subGroup.sub2, subGroup.sub3, subGroup.sub4 };

                        // 格式: [type0, value0, type1, value1, type2, value2, type3, value3]
                        int[] subItemValues = new int[8];

                        for (int j = 0; j < 4; j++)
                        {
                            if (j < subItems.Length)
                            {
                                var subItem = subItems[j];
                                // UI 的第 0 项为“无”，存档中使用 -1 表示未选择词条，
                                // 其余选项仍沿用原本从 0 开始的属性索引。
                                subItemValues[j * 2] = subItem.typeOption.value - 1;
                                subItemValues[j * 2 + 1] = subItem.valueOption.value; // valueOption值
                            }
                            else
                            {
                                subItemValues[j * 2] = -1;
                                subItemValues[j * 2 + 1] = -1;
                            }
                        }

                        data.exEquipSubs[i] = subItemValues;
                    }
                    else
                    {
                        data.exEquipSubs[i] = new int[] { -1, -1, -1, -1, -1, -1, -1, -1 };
                    }
                }
            }
            RefreshSettingPage();
            RefreshSettingValues();

        }
        public void AddButton_setting(int buttonid)
        {
            if (detailSliders_setting[buttonid].value < detailSliders_setting[buttonid].maxValue)
            {
                detailSliders_setting[buttonid].value++;
            }
            OnSliderDraged();
        }
        public void MinusButton_setting(int buttonid)
        {
            if (detailSliders_setting[buttonid].value > detailSliders_setting[buttonid].minValue)
            {
                detailSliders_setting[buttonid].value--;
            }
            OnSliderDraged();
        }
        public void AddConnectRankButton_setting()
        {
            AddOptionalSlider(connectRankSlider_setting);
        }
        public void MinusConnectRankButton_setting()
        {
            MinusOptionalSlider(connectRankSlider_setting);
        }
        private void AddOptionalSlider(Slider slider)
        {
            if (slider == null) return;
            if (slider.value < slider.maxValue)
            {
                slider.value++;
            }
            OnSliderDraged();
        }
        private void MinusOptionalSlider(Slider slider)
        {
            if (slider == null) return;
            if (slider.value > slider.minValue)
            {
                slider.value--;
            }
            OnSliderDraged();
        }
        private int GetConnectRankSliderValue(UnitData data)
        {
            int connectRank = connectRankSlider_setting != null
                ? Mathf.RoundToInt(connectRankSlider_setting.value)
                : data.connectRank;
            int limit = data.GetConnectRankLimit();
            return limit > 0 ? Math.Min(Math.Max(0, connectRank), limit) : Math.Max(0, connectRank);
        }
        private void RefreshConnectRankSlider(UnitData data)
        {
            if (connectRankSlider_setting == null) return;

            int limit = data.GetConnectRankLimit();
            int value = limit > 0
                ? Math.Min(Math.Max(0, data.connectRank), limit)
                : Math.Max(0, data.connectRank);
            data.connectRankLimit = limit;
            data.connectRank = value;

            RefreshOptionalIntSlider(
                connectRankSlider_setting,
                connectRankText_setting,
                connectRankMinusButton_setting,
                connectRankAddButton_setting,
                value,
                0,
                Math.Max(0, limit),
                limit > 0);
        }
        private void RefreshUniqueEqPlusToggle(UnitData data)
        {
            bool canEquipPlus = data.CanEquipUniqueEqPlus();
            data.uniqueEqPlus &= canEquipPlus;
            RefreshOptionalToggle(
                uniqueEqPlusToggle_setting,
                uniqueEqPlusText_setting,
                data.uniqueEqPlus,
                canEquipPlus);
        }
        private void RefreshUniqueEq2PlusToggle(UnitData data)
        {
            bool canEquipPlus = data.rank >= 7
                && MainManager.Instance.JudgeWeatherAllowUniqueEq(data.unitId)
                && MainManager.Instance.JudgeWeatherAllowUniqueEq2(data.unitId)
                && data.uniqueEqLv > 0
                && data.uniqueEq2Lv >= 0;
            data.uniqueEq2Plus &= canEquipPlus;
            RefreshOptionalToggle(
                uniqueEq2PlusToggle_setting,
                uniqueEq2PlusText_setting,
                data.uniqueEq2Plus,
                canEquipPlus);
        }
        private void RefreshOptionalIntSlider(
            Slider slider,
            TextMeshProUGUI text,
            Button minusButton,
            Button addButton,
            int value,
            int min,
            int max,
            bool interactable)
        {
            if (slider == null) return;

            slider.minValue = min;
            slider.maxValue = max;
            slider.value = Math.Min(Math.Max(value, min), max);
            slider.interactable = interactable;
            if (text != null)
            {
                text.text = interactable ? slider.value.ToString() : "null";
            }
            if (minusButton != null)
            {
                minusButton.interactable = interactable;
            }
            if (addButton != null)
            {
                addButton.interactable = interactable;
            }
        }
        private void RefreshOptionalToggle(
            Toggle toggle,
            TextMeshProUGUI text,
            bool isOn,
            bool interactable)
        {
            if (toggle == null) return;

            toggle.SetIsOnWithoutNotify(interactable && isOn);
            toggle.interactable = interactable;
            if (text != null)
            {
                text.text = interactable ? (isOn ? "已装备" : "未装备") : "null";
            }
        }
        public void SetSelectedUnitSecondMax()
        {
            int battleMode = GetCurrentBattleMode();
            playerData.playrCharacters[selectedCharacterId_setting].SetMax(battleMode, isSetMaxExEquip.isOn, equip_second_full: true);
            playerData.playrCharacters[selectedCharacterId_setting].SetMaxLove();
            RefreshSettingValues();
            RefreshSettingPage();
            MainManager.Instance.WindowMessage("成功！");
        }
        public void SetSelectedUnitMax()
        {
            int battleMode = GetCurrentBattleMode();
            playerData.playrCharacters[selectedCharacterId_setting].SetMax(battleMode, isSetMaxExEquip.isOn);
            playerData.playrCharacters[selectedCharacterId_setting].SetMaxLove();
            RefreshSettingValues();
            RefreshSettingPage();
            MainManager.Instance.WindowMessage("成功！");
        }
        public void SetAllUnitMax()
        {
            int battleMode = GetCurrentBattleMode();
            foreach (UnitData a in playerData.playrCharacters)
            {
                a.SetMax(battleMode, isSetMaxExEquip.isOn);
                a.SetMaxLove();
            }
            RefreshSettingValues();
            RefreshSettingPage();
            MainManager.Instance.WindowMessage("成功！");
        }
        public void OpenEXSettingPannel()
        {
            isSwitchingRole = true;
            UnitData unit = playerData.playrCharacters[selectedCharacterId_setting];
            List<int> effectUnitList = MainManager.Instance.UnitStoryEffectDic[unit.unitId];
            for (int i = 0; i < EXsettingSliders.Count; i++)
            {
                EXsettingSliders[i].SetActive(true);
                if (i < effectUnitList.Count)
                {
                    var unitRarityData = MainManager.Instance.UnitRarityDic[effectUnitList[i]];
                    string unitname = unitRarityData.unitName;
                    if (MainManager.Instance.UnitName_cn.TryGetValue(effectUnitList[i], out string name0))
                    {
                        unitname = name0;
                    }
                    unit.SetDefaultLoveDict();
                    int value = unit.playLoveDic.TryGetValue(effectUnitList[i], out var val) ? val : 0;
                    EXsettingSliders[i].SetSliderPrefab(
                        unitname,
                        value,
                        unitRarityData.GetMaxLoveLevel(),
                        0,
                        null);
                }
                else
                {
                    EXsettingSliders[i].SetSliderPrefab("???", 0, 0, 0, null);
                    EXsettingSliders[i].SetActive(false);
                }
            }
            isSwitchingRole = false;
        }
        public void OnFinishEXSettings()
        {
            List<int> effectUnitList = MainManager.Instance.UnitStoryEffectDic[playerData.playrCharacters[selectedCharacterId_setting].unitId];
            Dictionary<int, int> loveDic = new Dictionary<int, int>();
            for (int i = 0; i < EXsettingSliders.Count; i++)
            {
                if (i < effectUnitList.Count)
                {
                    loveDic.Add(effectUnitList[i], EXsettingSliders[i].GetValue());
                }
            }
            var unitdata = playerData.playrCharacters[selectedCharacterId_setting];
            unitdata.playLoveDic = loveDic;
            GuildManager.Instance.RefreshCharacterDetailPage(selectedCharacterId_setting, unitdata);
            RefreshSettingPage();
        }

        private void TurnAllToggles(bool k)
        {
            togglesEnable = k;
            foreach (Toggle toggle in togglePerferbs.Values)
            {
                if (!toggle.isOn && toggle != null)
                {
                    toggle.enabled = k;
                }
            }
        }

        public Dictionary<int, CharacterPageButton> buttons = new Dictionary<int, CharacterPageButton>();
        public Dictionary<int, CharacterPageButton> searchButtons = new Dictionary<int, CharacterPageButton>();

        private bool shouldDisplay(int unitid, UnitData unitData)
        {
            var pinyin = PinyinHelper.GetPinyin(Search.text, "").ToUpper();
            bool search = Search.text == "" 
                || (id2alias.ContainsKey(unitid) && id2alias[unitid]?.Contains(Search.text) == true) 
                || (id2pinyin.ContainsKey(unitid) && id2pinyin[unitid]?.Contains(pinyin) == true);
            if (!MainManager.Instance.UnitRarityDic.TryGetValue(unitid, out var rarityData) || rarityData == null)
                return false;
            // 两级筛选：属性（才能）和站位同时生效，各自都能选「全部」
            return search && MatchesTalentFilter(rarityData) && MatchesPositionFilter(rarityData);
        }

        /// <summary>
        /// 第一级筛选：属性（talent_id）。talentToggles[0] 是「全部」；一个都没勾也当「全部」。
        /// </summary>
        private bool MatchesTalentFilter(UnitRarityData rarityData)
        {
            if (talentToggles == null || talentToggles.Count == 0)
                return true;
            if (!HasAnySelection(talentToggles))
                return true;
            if (talentToggles[0] != null && talentToggles[0].isOn)
                return true;
            int talentId = rarityData.detailData?.talent_id?.FirstOrDefault() ?? 0;
            if (talentId <= 0)
                return false;
            return talentId < talentToggles.Count && talentToggles[talentId] != null && talentToggles[talentId].isOn;
        }

        /// <summary>
        /// 第二级筛选：站位（unitPositionType）。switchToggles[0] 是「全部」；一个都没勾也当「全部」。
        /// </summary>
        private bool MatchesPositionFilter(UnitRarityData rarityData)
        {
            if (switchToggles == null || switchToggles.Count == 0)
                return true;
            if (!HasAnySelection(switchToggles))
                return true;
            if (switchToggles[0] != null && switchToggles[0].isOn)
                return true;
            int index = (int)rarityData.unitPositionType + 1;
            return index > 0 && index < switchToggles.Count && switchToggles[index] != null && switchToggles[index].isOn;
        }

        /// <summary>
        /// 这一级筛选里是否有任何一项被勾选（没有就当「全部」，不做过滤）。
        /// </summary>
        private static bool HasAnySelection(List<Toggle> toggles)
        {
            for (int i = 0; i < toggles.Count; i++)
            {
                if (toggles[i] != null && toggles[i].isOn)
                    return true;
            }
            return false;
        }

        private int[] sortedUnitIds;

        /// <summary>
        /// 默认排列：按角色站位搜索宽度（search_area_width）从小到大，相同则 unit_id 小的在前。
        /// </summary>
        private int[] GetSortedUnitIds()
        {
            if (sortedUnitIds != null)
                return sortedUnitIds;
            sortedUnitIds = buttons.Keys
                .Where(id => MainManager.Instance.JudgeWeatherShowThisUnit(id))
                .OrderBy(GetSearchAreaWidth)
                .ThenBy(id => id)
                .ToArray();
            return sortedUnitIds;
        }

        private static int GetSearchAreaWidth(int unitId)
        {
            if (MainManager.Instance.UnitRarityDic.TryGetValue(unitId, out var rarityData) && rarityData?.detailData != null)
                return rarityData.detailData.searchAreaWidth;
            return int.MaxValue;
        }

        private int firstShowUnitId;

        private void RefreshBasePage()
        {
            const int ButtonsPerRow = 8;
            const int VisibleRows = 2;
            int count = 1;
            int displayCount = 0;
            firstShowUnitId = -1;

            foreach (int id in GetSortedUnitIds())
            {
                UnitData unitData;
                if (!MainManager.Instance.unitDataDic.TryGetValue(id, out unitData))
                {
                    unitData = new UnitData(id, 1);
                }

                if (shouldDisplay(id, unitData))
                {
                    buttons[id].RefreshData(unitData);
                    buttons[id].transform.localPosition = new Vector3(
                        baseRange.x + range.x * ((count - 1) % ButtonsPerRow),
                        -1 * (baseRange.y + range.y * Mathf.FloorToInt((count - 1) / ButtonsPerRow)), 0);
                    togglePerferbs[id].isOn = selectedCharId.Contains(id);
                    buttons[id].gameObject.SetActive(true);
                    if (count == 1)
                        firstShowUnitId = id;
                    count++;
                    displayCount++;
                }
                else
                {
                    buttons[id].gameObject.SetActive(false);
                }
            }
            int rowCount = Mathf.CeilToInt(displayCount / (float)ButtonsPerRow);
            float neededHeight = rowCount * range.y;
            parent.sizeDelta = new Vector2(parent.sizeDelta.x, neededHeight);

            float maxScrollPosition = Mathf.Max(0, rowCount - VisibleRows) * range.y;
            if (parent.localPosition.y > maxScrollPosition)
            {
                parent.SetLocalPosY(maxScrollPosition);
            }
            Canvas.ForceUpdateCanvases();
            TurnAllToggles(selectedCharId.Count != 5);
        }

        private void RefreshSelectedButtons()
        {
            if (selectedCharId.Any(x => !MainManager.Instance.UnitRarityDic.ContainsKey(x)))
                selectedCharId.Clear();
            selectedCharId.Sort((x, y) => MainManager.Instance.UnitRarityDic[x].CompareTo(MainManager.Instance.UnitRarityDic[y]));
            for (int i = 0; i < 5; i++)
            {
                if (selectedCharId.Count > i)
                {
                    selectedChars[i].SetButton(selectedCharId[i]);
                }
                else
                {
                    selectedChars[i].SetButton(-1, defaultSprite);
                }
            }
        }
        private void RefreshSettingPage()
        {
            for (int i = 0; i < 5; i++)
            {
                if (playerData.playrCharacters.Count > i)
                {
                    chars_setting[i].SetButton(playerData.playrCharacters[i]);
                }
                else
                {
                    chars_setting[i].SetButton(-1);
                }
            }

        }
        int lastRefreshedId = -1;
        public void RefreshSettingValues()
        {
            isinstating = true;
            if (selectedCharacterId_setting >= playerData.playrCharacters.Count)
            {
                selectedCharacterId_setting = playerData.playrCharacters.Count - 1;
            }
            UnitData data = playerData.playrCharacters[selectedCharacterId_setting];
            RefreshConnectRankSlider(data);
            int levelMax = MainManager.Instance.GetLevelMax(GetCurrentBattleMode(), data.connectRank);
            data.ClampLevel(levelMax);
            bool changingId = lastRefreshedId != data.unitId;
            lastRefreshedId = data.unitId;
            detailTexts_setting[0].text = data.level + "";
            detailSliders_setting[0].maxValue = levelMax;
            detailSliders_setting[0].value = data.level;
            detailTexts_setting[1].text = data.rarity + "";
            detailSliders_setting[1].maxValue = data.GetMaxRarity();
            detailSliders_setting[1].value = data.rarity;
            //detailTexts_setting[2].text = data.love + "";
            //detailSliders_setting[2].maxValue = data.GetMaxRarity() == 6 ? 12 : 8;
            //detailSliders_setting[2].value = data.love;
            for (int i = 3; i < 7; i++)
            {
                detailTexts_setting[i].text = data.skillLevel[i - 3] + "";
                detailSliders_setting[i].maxValue = data.level;
                detailSliders_setting[i].value = data.skillLevel[i - 3];

            }
            detailTexts_setting[7].text = data.rank + "";
            detailSliders_setting[7].maxValue = MainManager.Instance.PlayerSetting.GetMaxRank();
            detailSliders_setting[7].value = data.rank;
            for (int i = 8; i < 14; i++)
            {
                detailTexts_setting[i].text = data.equipLevel[i - 8] + "";
                detailSliders_setting[i].value = data.equipLevel[i - 8];

            }
            if (MainManager.Instance.JudgeWeatherAllowUniqueEq(data.unitId))
            {
                detailTexts_setting[14].text = data.uniqueEqLv + "";
                detailSliders_setting[14].maxValue = MainManager.Instance.PlayerSetting.maxUniqueEqLv;
                detailSliders_setting[14].value = data.uniqueEqLv;
                detailSliders_setting[14].interactable = true;
                detailButtons_setting[0].interactable = true;
                detailButtons_setting[1].interactable = true;
            }
            else
            {
                detailTexts_setting[14].text = "null";
                detailSliders_setting[14].maxValue = 0;
                detailSliders_setting[14].value = 0;
                detailSliders_setting[14].interactable = false;
                detailButtons_setting[0].interactable = false;
                detailButtons_setting[1].interactable = false;
            }

            if (MainManager.Instance.JudgeWeatherAllowUniqueEq2(data.unitId))
            {
                detailTexts_setting[15].text = data.uniqueEq2Lv + "";
                detailSliders_setting[15].maxValue = 5;
                detailSliders_setting[15].value = data.uniqueEq2Lv;
                detailSliders_setting[15].interactable = true;
                detailButtons_setting[2].interactable = true;
                detailButtons_setting[3].interactable = true;
            }
            else
            {
                detailTexts_setting[15].text = "null";
                detailSliders_setting[15].maxValue = -1;
                detailSliders_setting[15].value = -1;
                detailSliders_setting[15].interactable = false;
                detailButtons_setting[2].interactable = false;
                detailButtons_setting[3].interactable = false;
            }

            RefreshUniqueEqPlusToggle(data);
            RefreshUniqueEq2PlusToggle(data);

            // ex equip

            if (MainManager.Instance.UnitExEquips.TryGetValue(data.unitId, out var temp))
            {
                for (int i = 0; i < 3; ++i)
                {
                    if (changingId)
                    {
                        ExEquip[i].ClearOptions();
                        var optionsEx = temp[i].Values.ToList();
                        optionsEx.Sort((x, y) =>
                        {
                            int flagComparison = y.clan_battle_equip_flag.CompareTo(x.clan_battle_equip_flag);
                            if (flagComparison == 0)
                            {
                                return y.rarity.CompareTo(x.rarity);
                            }
                            return flagComparison;
                        });
                        ExEquip[i].AddOptions(optionsEx
                            .Select(x => new ExEquipOption(x)).Prepend(ExEquipOption.None)
                            .ToList<Dropdown.OptionData>());
                        OnExEquipChanged(i);
                    }
                    ExEquip[i].value = Math.Max(0, ExEquip[i].options.FindIndex(e => e is ExEquipOption e2 && e2.equip_id == data.exEquip[i]));
                    var subItems = new[] { subs[i].sub1, subs[i].sub2, subs[i].sub3, subs[i].sub4 };
                    if (ExEquip[i].value > 0 && data.exEquipSubs?.TryGetValue(i, out var savedSubs) == true && savedSubs?.Length >= 8)
                    {
                        for (int k = 0; k < 4; ++k)
                        {
                            int statusIndex = savedSubs[k * 2];
                            int statusLevel = savedSubs[k * 2 + 1];
                            subItems[k].typeOption.value = Mathf.Clamp(
                                statusIndex + 1, 0, subItems[k].typeOption.options.Count - 1);
                            subItems[k].valueOption.value = statusIndex < 0
                                ? 0
                                : Mathf.Clamp(statusLevel, 0, subItems[k].valueOption.options.Count - 1);
                        }
                    }
                    else
                    {
                        for (int k = 0; k < 4; ++k)
                        {
                            subItems[k].typeOption.SetActive(false);
                            subItems[k].valueOption.SetActive(false);
                        }
                    }
                    var equip = data.exEquip[i] == 0 ? null : temp[i][data.exEquip[i]];
                    var slider = detailSliders_setting[16 + i];
                    slider.maxValue = equip?.SliderMax ?? 0;
                    slider.minValue = 0;
                    bool breakthrough = equip?.exceedStatus != null;
                    slider.value = breakthrough ? data.ExceedRank(i) : data.exEquipLevel[i];
                    detailTexts_setting[16 + i].text = breakthrough ? $"R{(int)slider.value}" : slider.value.ToString();
                }
            }
            else
            {
                for (int i = 0; i < 3; ++i)
                {
                    ExEquip[i].ClearOptions();
                    ExEquip[i].AddOptions(new List<Dropdown.OptionData> { ExEquipOption.None });
                    detailSliders_setting[16 + i].maxValue = 0;
                    detailSliders_setting[16 + i].minValue = 0;
                    detailSliders_setting[16 + i].value = 0;
                    detailTexts_setting[16 + i].text = "0";
                }
            }

            int totalPower = 0;
            bool arenaOpponent = type == 2 || type == 5;
            foreach (UnitData character in playerData.playrCharacters)
            {
                var rarityData = MainManager.Instance.UnitRarityDic[character.unitId];
                totalPower += rarityData.GetPowerValue(character, jjc_otherside: arenaOpponent);
            }
            totalPointText_setting.text = totalPower.ToString();
            playerData.totalpoint = totalPower;
            isinstating = false;

            if (data.rank < 2) detailSliders_setting[4].maxValue = 0;
            if (data.rank < 4) detailSliders_setting[5].maxValue = 0;
            if (data.rank < 7)
            {
                detailSliders_setting[6].maxValue = 0;
                detailSliders_setting[14].maxValue = 0;
            }
            OpenEXSettingPannel();
            GuildManager.Instance?.RefreshCharacterDetailPage(selectedCharacterId_setting, data);
        }
        // 当ExEquip下拉框选项改变时调用
        public void OnExEquipChanged(int equipIndex)
        {
            UpdateTypeOptions(equipIndex);

            for (int i = 0; i < 4; i++)
            {
                UpdateValueOptions(equipIndex, i);
            }
        }

        // 更新typeOption选项
        private void UpdateTypeOptions(int equipIndex)
        {
            if (equipIndex < 0 || equipIndex >= ExEquip.Length || equipIndex >= subs.Count) return;

            var exEquipDropdown = ExEquip[equipIndex];
            var subGroup = subs[equipIndex];
            var subItems = new[] { subGroup.sub1, subGroup.sub2, subGroup.sub3, subGroup.sub4 };

            // 获取当前选中的装备选项
            var selectedOption = exEquipDropdown.options[exEquipDropdown.value] as ExEquipOption;
            if (selectedOption.equip_id == 0) // 未装备
            {
                // 清空所有typeOption和valueOption
                foreach (var subItem in subItems)
                {
                    subItem.typeOption.ClearOptions();
                    subItem.valueOption.ClearOptions();
                }
                return;
            }

            // 获取对应装备的数据
            if (MainManager.Instance.UnitExEquips.TryGetValue(
                playerData.playrCharacters[selectedCharacterId_setting].unitId,
                out var exEquipDict) && exEquipDict.Length > equipIndex)
            {
                if (exEquipDict[equipIndex].TryGetValue(selectedOption.equip_id, out var exEquipData))
                {
                    if (exEquipData.status.Count > 0)
                    {
                        // 为每个subItem更新typeOption
                        for (int i = 0; i < subItems.Length; i++)
                        {
                            var subItem = subItems[i];
                            int typeIndex = 0;
                            var statusKeys = exEquipData.status.Keys.Select((k, index) =>
                            {
                                if (k is eParamType enumKey)
                                {
                                    // 饰品默认攻击，其余装备默认贯通。
                                    bool isAtkType = enumKey == eParamType.MAGIC_ATK || enumKey == eParamType.ATK;
                                    bool isPenetrateType = enumKey == eParamType.PHYSICAL_PENETRATE || enumKey == eParamType.MAGIC_PENETRATE;

                                    if ((exEquipData.category > 300 && isAtkType) ||
                                        (exEquipData.category <= 300 && isPenetrateType))
                                    {
                                        typeIndex = index;
                                    }

                                    return enumKey.GetDescription();
                                }

                                return k.ToString();
                            }).ToList();
                            subItem.typeOption.SetActive(true);
                            subItem.valueOption.SetActive(true);
                            subItem.typeOption.ClearOptions();
                            statusKeys.Insert(0, "无");
                            subItem.typeOption.AddOptions(statusKeys);

                            // 添加typeOption变更监听
                            subItem.typeOption.onValueChanged.RemoveAllListeners();
                            int subItemIndex = i; // 闭包副本
                            subItem.typeOption.onValueChanged.AddListener(delegate
                            {
                                UpdateValueOptions(equipIndex, subItemIndex);
                            });
                            // 第 0 项为“无”，因此原属性索引需加一。
                            subItem.typeOption.value = typeIndex + 1;
                        }
                    }
                    else
                    {
                        // 没有status数据，清空选项
                        foreach (var subItem in subItems)
                        {
                            subItem.typeOption.ClearOptions();
                            subItem.valueOption.ClearOptions();
                            subItem.typeOption.SetActive(false);
                            subItem.valueOption.SetActive(false);
                        }
                    }
                }
            }
        }

        // 更新valueOption选项
        private void UpdateValueOptions(int equipIndex, int subItemIndex)
        {
            if (equipIndex < 0 || equipIndex >= ExEquip.Length ||
                equipIndex >= subs.Count || subItemIndex < 0 ||
                subItemIndex >= 4) return;

            var exEquipDropdown = ExEquip[equipIndex];
            var subGroup = subs[equipIndex];
            var subItem = subItemIndex switch
            {
                0 => subGroup.sub1,
                1 => subGroup.sub2,
                2 => subGroup.sub3,
                3 => subGroup.sub4,
                _ => null
            };

            if (subItem == null) return;

            // 获取当前选中的装备选项
            var selectedOption = exEquipDropdown.options[exEquipDropdown.value] as ExEquipOption;
            if (selectedOption.equip_id == 0) // 未装备
            {
                subItem.valueOption.ClearOptions();
                return;
            }

            // typeOption 的第 0 项为“无”。未选择词条时只提供数值 0。
            if (subItem.typeOption.value == 0)
            {
                subItem.valueOption.ClearOptions();
                subItem.valueOption.AddOptions(new List<string> { "0" });
                subItem.valueOption.value = 0;
                return;
            }

            // 获取对应装备的数据
            if (MainManager.Instance.UnitExEquips.TryGetValue(
                playerData.playrCharacters[selectedCharacterId_setting].unitId,
                out var exEquipDict) && exEquipDict.Length > equipIndex)
            {
                if (exEquipDict[equipIndex].TryGetValue(selectedOption.equip_id, out var exEquipData))
                {
                    if (exEquipData.status != null && exEquipData.status.Count > 0)
                    {
                        // 获取当前选中的typeOption键
                        var statusKeys = exEquipData.status.Keys.ToList();
                        int statusIndex = subItem.typeOption.value - 1;
                        if (statusIndex >= 0 && statusIndex < statusKeys.Count)
                        {
                            var selectedKey = statusKeys[statusIndex];
                            if (exEquipData.status.TryGetValue(selectedKey, out var values))
                            {
                                // 使用paramTypeDict来格式化值
                                var valueOptions = new List<string>();

                                for (int i = 0; i < values.Length; i++)
                                {
                                    int rawValue = values[i];
                                    string formattedValue = rawValue.ToString();

                                    // 获取参数配置并应用百分比格式
                                    if (paramTypeDict.TryGetValue((int)selectedKey, out var paramConfig))
                                    {
                                        float processedValue;
                                        if (paramConfig.ratio > 0)
                                            processedValue = (float)rawValue / paramConfig.ratio;
                                        else
                                            processedValue = rawValue;

                                        if (paramConfig.is_percentage == 1)
                                            formattedValue = $"{processedValue * 100}%";
                                        else
                                            formattedValue = processedValue.ToString("F0");
                                    }

                                    valueOptions.Add(formattedValue);
                                }

                                subItem.valueOption.ClearOptions();
                                subItem.valueOption.AddOptions(valueOptions);
                                subItem.valueOption.value = valueOptions.Count - 1;//默认最大值
                            }
                        }
                    }
                    else
                    {
                        subItem.valueOption.ClearOptions();
                    }
                }
            }
        }

        private Dictionary<int, string> id2alias;
        private Dictionary<int, string> id2pinyin;
        private IEnumerator SearchCharaInitialize()
        {
            id2alias = new Dictionary<int, string>();
            id2pinyin = new Dictionary<int, string>();
            nameToIdMap = new Dictionary<string, int>();

            string filePath = Path.Combine(Application.streamingAssetsPath, "Datas", "chara_name.json");

            string jsonString = null;

            if (filePath.Contains("jar:file:")) // Android
            {
#if UNITY_5_3_OR_NEWER
                using (UnityWebRequest www = UnityWebRequest.Get(filePath))
                {
                    yield return www.SendWebRequest();

                    if (www.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogError("Failed to load file: " + www.error);
                        yield break;
                    }

                    jsonString = www.downloadHandler.text;
                }
#else
                yield return null;
#endif
            }
            else //PC
            {
                jsonString = File.ReadAllText(filePath);
            }

            var data = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>(jsonString);
            foreach (var entry in data)
            {
                int parsedKey = int.Parse(entry.Key + "01");
                id2alias[parsedKey] = string.Join("|", entry.Value);
                id2pinyin[parsedKey] = string.Join("|", entry.Value.Select(x => PinyinHelper.GetPinyin(x, "").ToUpper()));
                foreach (var name in entry.Value)
                {
                    string normalizedName = name.Trim().ToLower();
                    if (!nameToIdMap.ContainsKey(normalizedName))
                    {
                        nameToIdMap[normalizedName] = parsedKey;
                    }

                    // 添加拼音映射
                    string pinyinName = PinyinHelper.GetPinyin(name, "").ToLower();
                    if (!nameToIdMap.ContainsKey(pinyinName))
                    {
                        nameToIdMap[pinyinName] = parsedKey;
                    }
                }
            }
        }

        private void SelectFirstUnit()
        {
            if (firstShowUnitId != -1)
            {
                OnToggleSwitched(!togglePerferbs[firstShowUnitId].isOn, firstShowUnitId);
            }
        }

        public void SearchChara()
        {
            if (Search.text.EndsWith(" "))
            {
                SelectFirstUnit();
                Search.text = Search.text.TrimEnd(' ');
            }
            else
            {
                RefreshBasePage();
            }
        }

        /// <summary>
        /// 解析多个角色的字符串
        /// </summary>
        public void ParseTeam()
        {
            selectedCharId.Clear();
            var namestr = Search.text.Trim().ToLower();
            List<int> team = new List<int>();
            string unknown = "";

            while (!string.IsNullOrEmpty(namestr))
            {
                // 寻找最长匹配的前缀
                string longestMatch = "";
                int matchedId = -1;

                // 遍历所有可能的前缀，从长到短
                for (int length = namestr.Length; length > 0; length--)
                {
                    string prefix = namestr.Substring(0, length);

                    // 检查是否有角色名匹配这个前缀
                    if (nameToIdMap.ContainsKey(prefix))
                    {
                        longestMatch = prefix;
                        matchedId = nameToIdMap[prefix];
                        break;
                    }
                }

                if (!string.IsNullOrEmpty(longestMatch))
                {
                    OnToggleSwitched(true, matchedId);
                    namestr = namestr.Substring(longestMatch.Length).TrimStart();
                }
                else
                {
                    // 没有找到匹配项，跳过第一个字符
                    unknown += namestr[0];
                    namestr = namestr[1..].TrimStart();
                }
            }
            Search.text = "";
        }

        public void SwitchFilterToggle()
        {
            // 两级筛选：属性行和站位行同时显示，按钮不再切换面板，只负责刷新一次列表
            EnsureTwoLevelFilterRows();
            if (filterType != null)
                filterType.text = "属性+站位";
            RefreshBasePage();
        }

        /// <summary>
        /// 把「属性」和「站位」两行筛选上下叠在一起同时显示（原来靠一个按钮在两者之间切换）。
        /// 两行都在选择栏里、原来位置重叠，这里把选择栏拉高一行、两行各占一半。
        /// </summary>
        private void EnsureTwoLevelFilterRows()
        {
            if (talent == null || position == null)
                return;
            if (talent == position)
                return;

            var talentRect = talent.transform as RectTransform;
            var positionRect = position.transform as RectTransform;
            var bar = talentRect != null ? talentRect.parent as RectTransform : null;
            if (talentRect == null || positionRect == null || bar == null)
                return;

            const float rowHeight = 46f;
            float y = talentRect.anchoredPosition.y;
            bar.sizeDelta = new Vector2(bar.sizeDelta.x, rowHeight * 2f);
            talentRect.anchoredPosition = new Vector2(talentRect.anchoredPosition.x, y + rowHeight * 0.5f);
            positionRect.anchoredPosition = new Vector2(positionRect.anchoredPosition.x, y - rowHeight * 0.5f);

            talent.SetActive(true);
            position.SetActive(true);

            // 两级筛选常显之后，「属性+站位」这个切换勾选框就没意义了，直接藏掉（它的文字是它的子节点，一起隐藏）
            if (filterToggle != null)
                filterToggle.gameObject.SetActive(false);

            // 两行原来共用一个 ToggleGroup（点属性会把站位取消），拆成各自独立的组才能真正做两级筛选
            AssignToggleGroup(talent, talentToggles);
            AssignToggleGroup(position, switchToggles);

            // 两级都要有默认值：某一级一个都没选时默认勾「全部」，否则两边都是空选择会把角色全过滤掉
            EnsureAllToggle(talentToggles);
            EnsureAllToggle(switchToggles);
        }

        /// <summary>
        /// 给一行筛选单独挂一个 ToggleGroup，并把这一行的开关都归到组里（允许多选关掉）。
        /// </summary>
        private static void AssignToggleGroup(GameObject row, List<Toggle> toggles)
        {
            if (row == null || toggles == null || toggles.Count == 0)
                return;
            var group = row.GetComponent<ToggleGroup>();
            if (group == null)
                group = row.AddComponent<ToggleGroup>();
            for (int i = 0; i < toggles.Count; i++)
            {
                if (toggles[i] != null)
                    toggles[i].group = group;
            }
        }

        /// <summary>
        /// 一级筛选里如果没有任何具体项被勾选，就默认勾上「全部」（索引 0）。
        /// </summary>
        private static void EnsureAllToggle(List<Toggle> toggles)
        {
            if (toggles == null || toggles.Count == 0 || toggles[0] == null)
                return;
            for (int i = 1; i < toggles.Count; i++)
            {
                if (toggles[i] != null && toggles[i].isOn)
                    return;
            }
            toggles[0].isOn = true;
        }

        private int GetCurrentBattleMode()
        {
            if (type == 3 || type == 4)
            {
                return GuildManager.Instance.IsGuildBoss ? 0 : 1;
            }

            return 2;
        }
    }
}
