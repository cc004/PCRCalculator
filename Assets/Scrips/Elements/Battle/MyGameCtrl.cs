using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.Battle;
using PCRCaculator.Guild;
using PCRCaculator.SQL;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;
using Debug = UnityEngine.Debug;

namespace Elements
{
    public class MyGameCtrl : MonoBehaviour
    {
#if ENABLE_THREADING
        [ThreadStatic]
#endif
        public static MyGameCtrl Instance;
        public Transform unitParent;
        public Transform enemyParent;
        public Transform effectParent;
        public GameObject prefab1;
        public GameObject prefab2;
        public GameObject battleUnitPrefab;
        public GameObject firearmPrefab;
#if UNITY_5_3_OR_NEWER
        private BattleSimulationServer battleServer;
#endif
        //public GameObject emptyObject;


        public bool IsUnitCreated;
        public TempData tempData;
        public List<UnitCtrl> playerUnitCtrl;
        public List<UnitCtrl> enemyUnitCtrl;
        public List<UnitCtrl> extraEffectEnemyUnitCtrl;
        public Dictionary<int, UnitCtrlData> allUnitCtrlDataDic = new Dictionary<int, UnitCtrlData>();

        public BattleStatistics BattleStats = new BattleStatistics();

        private int finishCount;
        private MainManager mainManager;
        private BattleManager staticBattleManager;
        public Dictionary<int, UnitCtrl> playerUnitCtrlDic = new Dictionary<int, UnitCtrl>();
        // public Dictionary<int, UnitCtrl> enemyUnitCtrlDic = new Dictionary<int, UnitCtrl>();

        public bool IsGAUbMode;
        public bool isGAEvaluateFinished;
        public bool IsAutoMode;
        public bool IsSetMode;
        public bool IsSemanMode;
        public bool ForceAutoMode;

        private bool hasPendingServerSetState;
        private bool pendingServerAllSet;
        private List<bool> pendingServerSetToggles = new List<bool>();

        public InputField stopFrameText;
        public int stopFrame = -1;
        public int CurrentSeedForSave { get; set; }
        //public bool ignoreEffects => false;//!tempData.SettingData.useSkillEffects;


        private const float SPINE_SCALE = 0.01f;
        private const int LABYRINTH_ID_MIN = 770000000;
        private const int LABYRINTH_ID_MAX = 771000000;
        private const int LABYRINTH_RELIC_EFFECT_ENEMY_ID = 770999901;

        public void Awake()
        {
            Instance = this;

            //System.IO.File.WriteAllText("fieldnames.txt",
            //    string.Join("\n", typeof(UnitCtrl).GetProperties().Select(p => p.Name)));
        }
#if UNITY_5_3_OR_NEWER
        private void OnStartServerButtonClick()
        {
            if (battleServer == null)
            {
                var serverObject = new GameObject("BattleSimulationServer");
                serverObject.transform.parent = transform;
                battleServer = serverObject.AddComponent<BattleSimulationServer>();
                Debug.Log("HTTP服务器已启动");
            }
            else
            {
                Destroy(battleServer.gameObject);
                battleServer = null;
                Debug.Log("HTTP服务器已停止");
            }
        }
#endif
        private static bool IsLabyrinthId(int id)
        {
            return id >= LABYRINTH_ID_MIN && id < LABYRINTH_ID_MAX;
        }

        public static void ConfigureLabyrinthContext(
            TempData battleTempData,
            int requestedQuestId = 0,
            int requestedDifficulty = 0)
        {
            if (battleTempData == null)
                return;

            var manager = MainManager.Instance;
            int selectedQuestId = requestedQuestId != 0 ? requestedQuestId : battleTempData.waveGroupId;
            labyrinth_quest_data questData = null;
            bool hasQuestData = selectedQuestId != 0
                && manager?.LabyrinthQuestDataDic != null
                && manager.LabyrinthQuestDataDic.TryGetValue(selectedQuestId, out questData);

            int labyrinthEnemyId = battleTempData.guildEnemy?
                .FirstOrDefault(enemy => enemy != null && (IsLabyrinthId(enemy.enemy_id)
                    || manager?.LabyrinthEnemyParameterDic?.ContainsKey(enemy.enemy_id) == true))?
                .enemy_id ?? 0;
            bool hasSelectedEnemies = battleTempData.guildEnemy?.Any(enemy => enemy != null) == true;
            // 已选敌人决定战斗类型，避免旧的任务或波次 ID 将普通战斗误判为黎明界。
            bool isLabyrinthBattle = labyrinthEnemyId != 0
                || (!hasSelectedEnemies && (hasQuestData
                    || IsLabyrinthId(selectedQuestId)
                    || IsLabyrinthId(battleTempData.waveGroupId)));

            battleTempData.IsLabyrinthBattle = isLabyrinthBattle;
            if (!isLabyrinthBattle)
            {
                battleTempData.LabyrinthQuestId = 0;
                battleTempData.LabyrinthDifficulty = 0;
                battleTempData.LabyrinthExtraEffectContentType = 0;
                if (IsLabyrinthId(battleTempData.waveGroupId)
                    || manager?.LabyrinthQuestDataDic?.ContainsKey(battleTempData.waveGroupId) == true)
                {
                    battleTempData.waveGroupId = 0;
                }
                return;
            }

            if (selectedQuestId == 0)
                selectedQuestId = labyrinthEnemyId;
            if (selectedQuestId == 0)
                throw new InvalidOperationException("Labyrinth战斗缺少LabyrinthQuestId或WaveGroupId。");

            if (battleTempData.waveGroupId == 0 && questData != null)
                battleTempData.waveGroupId = questData.wave_group_id;

            int questType = questData?.quest_type ?? ((selectedQuestId / 10000) % 10 == 3 ? 3 : 1);
            int difficulty = requestedDifficulty;

            if (difficulty <= 0)
            {
                throw new InvalidOperationException(
                    $"Labyrinth战斗缺少有效LabyrinthDifficulty: questId={selectedQuestId}, difficulty={difficulty}。");
            }

            if (manager?.LabyrinthDifficultyEnemyDataDic == null
                || !manager.LabyrinthDifficultyEnemyDataDic.ContainsKey(difficulty))
            {
                throw new InvalidOperationException(
                    $"Labyrinth难度数据不存在: questId={selectedQuestId}, difficulty={difficulty}。");
            }

            battleTempData.LabyrinthQuestId = selectedQuestId;
            battleTempData.LabyrinthDifficulty = difficulty;
            battleTempData.LabyrinthExtraEffectContentType = questType == 3
                ? (int)eBattleCategory.LABYRINTH_EX
                : (int)eBattleCategory.LABYRINTH;
        }

        private static (bool IsDimensionFault, int WaveGroupId) ResolveDimensionFault(TempData battleTempData,
            Dictionary<int, WaveGroupDataBase> waveGroups)
        {
            if (battleTempData == null || battleTempData.IsLabyrinthBattle)
                return default;
            if (battleTempData.waveGroupId != 0)
                return waveGroups.ContainsKey(battleTempData.waveGroupId) ? (true, battleTempData.waveGroupId) : default;

            // Multiple matching TDF waves identify the mode, but cannot select an effect.
            var enemies = battleTempData.guildEnemy;
            if (enemies == null || enemies.Count == 0)
                return default;

            int match = 0;
            foreach (var wave in waveGroups.Values)
            {
                if (wave.enemy_ids.Count != enemies.Count - battleTempData.extra_effect_cnt)
                    continue;

                int index = 0;
                while (index < wave.enemy_ids.Count && enemies[index]?.enemy_id == wave.enemy_ids[index])
                    index++;
                if (index != wave.enemy_ids.Count)
                    continue;
                if (match != 0)
                    return (true, 0);
                match = wave.wave_group_id;
            }

            return (match != 0, match);
        }

        // System IDs are returned by the corresponding client battle processors.
        internal static int GetBattleSystemId(TempData data)
        {
            if (data == null) return (int)eSystemId.ERROR;
            if (!data.isGuildBattle) return (int)eSystemId.NORMAL_ARENA;
            if (data.EventStage != null) return (int)data.EventStage.SystemId;
            if (data.IsTrialClanBattle) return (int)eSystemId.TRIAL_BATTLE;
            if (data.IsLabyrinthBattle) return (int)eSystemId.LABYRINTH;
            int id = data.guildEnemy?.FirstOrDefault()?.enemy_id ?? 0;
            var main = MainManager.Instance;
            if (main.AbyssEnemyParameterDic.ContainsKey(id)) return (int)eSystemId.ABYSS;
            if (main.TalentQuestEnemyParameterDic.ContainsKey(id)) return (int)eSystemId.TALENT_QUEST;
            if (main.MirageEnemyParameterDic.ContainsKey(id)) return (int)eSystemId.MIRAGE;
            if (main.TowerEnemyParameterDic.ContainsKey(id)) return (int)eSystemId.TOWER;
            if (id / 100000000 == 4) return (int)eSystemId.CLAN_BATTLE;
            if (ResolveDimensionFault(data, main.DimensionFaultWaveGroupDataDic).IsDimensionFault) return (int)eSystemId.DIMENSION_FAULT;
            return id / 100000000 == 5 ? (int)eSystemId.EXPEDITION_QUEST : (int)eSystemId.ERROR;
        }

        public static extra_effect_data GetExtraEffectEnemyData(TempData _tempData)
        {
            if (_tempData?.EventStage != null) return _tempData.EventStage.ExtraEffect;
            var mainManager = MainManager.Instance;
            Dictionary<int, extra_effect_data> extra_effect_enemy = mainManager.ExtraEffectDataDic;
            int enemy_id = _tempData?.guildEnemy?.FirstOrDefault()?.enemy_id ?? 0;
            int content_type = 0;
            var dimensionFault = ResolveDimensionFault(_tempData, mainManager.DimensionFaultWaveGroupDataDic);
            if (_tempData?.IsLabyrinthBattle == true)
            {
                content_type = _tempData.LabyrinthExtraEffectContentType;
                enemy_id = _tempData.LabyrinthQuestId;
            }
            else if (dimensionFault.IsDimensionFault)
            {
                if (dimensionFault.WaveGroupId == 0) return null;
                content_type = (int)eBattleCategory.DIMENSION_FAULT;
                enemy_id = dimensionFault.WaveGroupId;
            }
            else if (enemy_id >= 900000000)
            {
                var kind = enemy_id / 1000 % 10;
                content_type = kind == 0 ? (int)eBattleCategory.ABYSS_BATTLE : (int)eBattleCategory.ABYSS_BOSS_BATTLE;
                enemy_id = _tempData.waveGroupId; // TODO move in tempData
            }
            else if (enemy_id >= 800000000)
            {
                content_type = (int)eBattleCategory.TALENT_QUEST;
                enemy_id = _tempData.waveGroupId; // TODO move in tempData
            }
            else if (enemy_id >= 760000000)
            {
                content_type = (int)eBattleCategory.MIRAGE_NEMESIS;
            }
            else if (enemy_id >= 750000000)
            {
                content_type = (int)eBattleCategory.MIRAGE_FLOOR_QUEST;
            }
            else if (enemy_id >= 500000000)
            {
                content_type = (int)eBattleCategory.DUNGEON;
                // TODO use quest
            }
            else if (enemy_id >= 400000000)
            {
                content_type = (int)eBattleCategory.CLAN_BATTLE;
            }
            if (extra_effect_enemy == null)
                return null;

            foreach (var extraEffect in extra_effect_enemy.Values)
            {
                if (extraEffect == null
                    || extraEffect.target_value_2 != 0
                    || extraEffect.content_type != content_type)
                {
                    continue;
                }

                if (_tempData?.IsLabyrinthBattle == true || content_type == (int)eBattleCategory.DIMENSION_FAULT)
                {
                    if (extraEffect.target_value_1 == enemy_id)
                        return extraEffect;
                }
                else if (extraEffect.target_value_1 == enemy_id
                    || extraEffect.extra_effect_id == enemy_id
                    || extraEffect.extra_effect_id == _tempData.waveGroupId)
                {
                    return extraEffect;
                }
            }
            return null;
        }

        public static List<ExtraEffectEnemySlot> BuildExtraEffectEnemySlots(TempData battleTempData)
        {
            var result = new List<ExtraEffectEnemySlot>();
            var extraEffectData = GetExtraEffectEnemyData(battleTempData);
            if (extraEffectData != null)
            {
                foreach (var slot in extraEffectData.EnemySlots)
                {
                    result.Add(new ExtraEffectEnemySlot(
                        slot.enemyId,
                        slot.execTiming,
                        ExtraEffectEnemySource.ExtraEffectData,
                        extraEffectData.extra_effect_id));
                }
            }

            if (battleTempData?.EventStage?.InvasionDifficulty is { } invasion)
            {
                foreach (var slot in invasion.EnemySlots)
                    result.Add(new ExtraEffectEnemySlot(slot.enemyId, slot.execTiming,
                        ExtraEffectEnemySource.InvasionDifficulty, invasion.difficulty));
            }

            if (battleTempData?.IsLabyrinthBattle == true)
            {
                if (!MainManager.Instance.LabyrinthDifficultyEnemyDataDic.TryGetValue(
                        battleTempData.LabyrinthDifficulty,
                        out var difficultyData))
                {
                    throw new InvalidOperationException(
                        $"Labyrinth难度环境数据不存在: questId={battleTempData.LabyrinthQuestId}, "
                        + $"difficulty={battleTempData.LabyrinthDifficulty}。");
                }

                foreach (var slot in difficultyData.EnemySlots)
                {
                    result.Add(new ExtraEffectEnemySlot(
                        slot.enemyId,
                        slot.execTiming,
                        ExtraEffectEnemySource.LabyrinthDifficulty,
                        difficultyData.difficulty));
                }
            }

            return result;
        }

        private static void AppendExtraEffectEnemies(TempData battleTempData)
        {
            var bossId = battleTempData.guildEnemy.FirstOrDefault()?.enemy_id ?? 0;
            battleTempData.EventStage = MainManager.Instance.databaseCache.EventBattles.Find(bossId);
            if (battleTempData.EventStage != null)
                battleTempData.waveGroupId = battleTempData.EventStage.WaveGroupId;
            var slots = BuildExtraEffectEnemySlots(battleTempData);
            var resolvedSlots = new List<ExtraEffectEnemySlot>(slots.Count);
            battleTempData.extra_effect_cnt = 0;
            battleTempData.LabyrinthRelicSkillEnemyId = 0;

            if (battleTempData.EventStage?.BurstEnemyIds is { } burstEnemies)
            {
                battleTempData.guildEnemy.RemoveAll(enemy => burstEnemies.Contains(enemy.enemy_id));
                var events = MainManager.Instance.databaseCache.EventBattles;
                foreach (int id in burstEnemies)
                {
                    if (events.MissingUnitMessage(id) is string reason) throw new InvalidOperationException(reason);
                    battleTempData.guildEnemy.Add(events.Enemies[id]);
                    battleTempData.extra_effect_cnt++;
                }
            }

            foreach (var slot in slots)
            {
                if (!TryResolveExtraEffectEnemy(slot.EnemyId, out var enemyData))
                {
                    string message = $"找不到环境Buff敌人: enemyId={slot.EnemyId}, source={slot.Source}, "
                        + $"sourceId={slot.SourceId}, questId={battleTempData.LabyrinthQuestId}, "
                        + $"difficulty={battleTempData.LabyrinthDifficulty}";
                    if (battleTempData.IsLabyrinthBattle || battleTempData.EventStage != null)
                        throw new InvalidOperationException(message);

                    Debug.LogError(message);
                    continue;
                }

                battleTempData.guildEnemy.Add(enemyData);
                resolvedSlots.Add(slot);
                battleTempData.extra_effect_cnt++;
            }

            // The stage category is resolved before BattleManager initializes the hidden units.
            var category = battleTempData.EventStage?.Category
                ?? (eBattleCategory)battleTempData.LabyrinthExtraEffectContentType;
            var relicType = BattleDefine.ConvertBattleCategoryToRelicContentType(category);
            if (relicType == eRelicContentType.INVASION)
            {
                if (battleTempData.InvasionPartyIndex < 0 || battleTempData.InvasionPartyIndex >= InvasionTempData.MAX_PARTY_COUNT)
                    throw new ArgumentOutOfRangeException(nameof(battleTempData.InvasionPartyIndex));
                var relics = MainManager.Instance.databaseCache.EventBattles.InvasionRelics;
                if (relics.LoadoutError(battleTempData.EventStage?.InvasionScheduleId ?? 0, battleTempData.InvasionRelicIds) is string error)
                    throw new ArgumentException(error, nameof(battleTempData.InvasionRelicIds));
                battleTempData.Invasion = new InvasionTempData(relics, battleTempData.InvasionRelicIds);
                battleTempData.ContentEnhanceParameter = new ContentEnhanceParameter(battleTempData.Invasion.CalcRelicPassiveParam());
            }
            if (relicType != eRelicContentType.INVALID_VALUE)
            {
                if (!TryResolveExtraEffectEnemy(LABYRINTH_RELIC_EFFECT_ENEMY_ID, out var relicEnemyData))
                {
                    throw new InvalidOperationException(
                        $"找不到遗物效果敌人: enemyId={LABYRINTH_RELIC_EFFECT_ENEMY_ID}, "
                        + $"questId={battleTempData.LabyrinthQuestId}, "
                        + $"difficulty={battleTempData.LabyrinthDifficulty}");
                }

                battleTempData.guildEnemy.Add(relicEnemyData);
                battleTempData.extra_effect_cnt++;
                battleTempData.LabyrinthRelicSkillEnemyId = LABYRINTH_RELIC_EFFECT_ENEMY_ID;
            }

            battleTempData.ExtraEffectEnemySlots = resolvedSlots;
        }

        private static bool TryResolveExtraEffectEnemy(int enemyId, out EnemyData enemyData)
        {
            var manager = MainManager.Instance;
            return manager.LabyrinthEnemyParameterDic.TryGetValue(enemyId, out enemyData)
                || manager.databaseCache.EventBattles.Enemies.TryGetValue(enemyId, out enemyData)
                || manager.EnemyDataDic.TryGetValue(enemyId, out enemyData)
                || manager.TalentQuestEnemyParameterDic.TryGetValue(enemyId, out enemyData)
                || manager.AbyssEnemyParameterDic.TryGetValue(enemyId, out enemyData)
                || manager.MirageEnemyParameterDic.TryGetValue(enemyId, out enemyData);
        }


        public void Start()
        {
            isBattleFinish = false;
            staticBattleManager = BattleManager.Instance;
            mainManager = MainManager.Instance;
            tempData = new TempData();
#if UNITY_5_3_OR_NEWER
            if (CommandLineServer.serverMode)
            {
                return;
            }
#else
                return;
#endif
            if (MainManager.Instance == null)
            {
                return;
            }
            IsAutoMode = mainManager.isAutoMode;
            IsSetMode = mainManager.isSetMode;
            IsSemanMode = mainManager.isSemanMode;
            tempData.playerList = mainManager.PlayerDataForBattle;
            if (mainManager.IsGuildBattle)
            {
                var playerGroup = mainManager.GuildBattleData.SettingData.GetCurrentPlayerGroup();
                tempData.guildEnemy = new List<EnemyData>(mainManager.GuildBattleData.enemyData);
                if (playerGroup.bossHpByEnemyId != null)
                    tempData.bossHpOverrides = new Dictionary<int, long>(playerGroup.bossHpByEnemyId);
                tempData.waveGroupId = playerGroup.waveGroupId;
                tempData.SreBurstDown = playerGroup.sreBurstDown ?? Array.Empty<StoryRaidEventBurstDownParameter>();
                tempData.SreSupportUnitId = playerGroup.sreSupportUnitId;
                tempData.SreBurstEnd = playerGroup.sreBurstEnd ?? Array.Empty<int>();
                tempData.TrialClanBattleInfinityHpModeKey = playerGroup.trialClanBattleInfinityHpModeKey;
                tempData.TrialBattleInfinityHpActiveQuestIds = playerGroup.trialBattleInfinityHpActiveQuestIds ?? Array.Empty<int>();
                tempData.SekaiCurrentBossHp = playerGroup.sekaiCurrentBossHp;
                tempData.InvasionPartyIndex = playerGroup.invasionPartyIndex;
                tempData.InvasionRelicIds = playerGroup.invasionRelicIds ?? Array.Empty<int>();
                ConfigureLabyrinthContext(
                    tempData,
                    playerGroup.labyrinthQuestId,
                    playerGroup.labyrinthDifficulty);
                if (tempData.IsLabyrinthBattle)
                {
                    tempData.LabyrinthOwnedUnits = LabyrinthRelicTempData.Instance.CreateOwnedUnitList(
                        playerGroup.labyrinthOwnedUnitsCount, playerGroup.labyrinthOwnedUnitRoleCounts,
                        playerGroup.labyrinthOwnedUnitTalentCounts);
                    tempData.LabyrinthAlphaRupee = playerGroup.labyrinthAlphaRupee;
                    tempData.LabyrinthRelicBattleSkillGroups = LabyrinthRelicTempData.Instance.CreateBattleSkillGroups(
                        playerGroup.labyrinthRelicIds);
                    tempData.LabyrinthRelicMarkCounts = LabyrinthRelicTempData.Instance.CreateRelicMarkCountDictionary(
                        playerGroup.labyrinthRelicIds);
                    tempData.ContentEnhanceParameter = new ContentEnhanceParameter(
                        LabyrinthEnhanceTempData.Instance.CreateBuffParameterDictionary(
                            playerGroup.labyrinthEnhancedNodeIds),
                        LabyrinthRelicTempData.Instance.CreatePassiveParameterDictionary(
                            playerGroup.labyrinthRelicIds,
                            tempData.LabyrinthOwnedUnits, tempData.LabyrinthAlphaRupee));
                }
                AppendExtraEffectEnemies(tempData);

                tempData.MPartsDataDic = mainManager.GuildBattleData.MPartsDataDic;
                tempData.mParts = mainManager.GuildBattleData.mParts;
                tempData.enemyList = tempData.guildEnemy.Select(x => x.CreateUnitData()).ToList();
                tempData.UBExecTimeList = mainManager.GuildBattleData.UBExecTimeList;
                tempData.SemanUBExecTimeList = mainManager.GuildBattleData.SemanUBExecTimeList;
                tempData.SemanUBSequenceData = mainManager.GuildBattleData.SemanUBSequenceData;
                tempData.useSequenceUB = mainManager.GuildBattleData.useSequenceUB;
                tempData.isGuildBattle = true;
                tempData.isGuildEnemyViolent = mainManager.GuildBattleData.SettingData.GetCurrentPlayerGroup().isViolent;
                tempData.tryCount = mainManager.GuildBattleData.SettingData.UBTryingCount;
                tempData.SettingData = mainManager.GuildBattleData.SettingData;
                tempData.randomData = tempData.SettingData.GetCurrentRandomData();
                tempData.skipping = mainManager.GuildBattleData.skipping;
                stopFrame = mainManager.GuildBattleData.stopFrame;
                tempData.CreateAllUnitParameters(playerGroup.useLogBarrierNew);
            }
            else
            {
                tempData.enemyList = mainManager.EnemyDataForBattle;
                tempData.CreateAllUnitParameters();
                // tempData.SettingData = GuildManager.StaticsettingData; // TODO fix setting
            }
            unitCount.Clear();
            BattleManager.Instance.Init(this);
            BattleManager.Instance.semanubmanager.Disable();

            if (mainManager.IsGuildBattle)
            {
                if (IsSemanMode)
                {
                    BattleManager.Instance.semanubmanager.SetUbExec(tempData.SemanUBExecTimeList, tempData.useSequenceUB ? tempData.SemanUBSequenceData : null);
                    BattleManager.Instance.ubmanager.SetUbExec(null, tempData.tryCount);
                }
                else
                {
                    BattleManager.Instance.semanubmanager.SetUbExec(null, null, tempData.useSequenceUB);
                    BattleManager.Instance.ubmanager.SetUbExec(tempData.UBExecTimeList, tempData.tryCount);
                }
            }
            else
            {
                BattleManager.Instance.semanubmanager.Disable();
                BattleManager.Instance.ubmanager.SetUbExec(null, 0);
            }
        }

        public void ReStart(bool rebuild = true)
        {
            isBattleFinish = false;
            if (rebuild)
            {
                IsAutoMode = mainManager.isAutoMode;
                IsSetMode = mainManager.isSetMode;
                IsSemanMode = mainManager.isSemanMode;
                tempData = new TempData();
                tempData.playerList = mainManager.PlayerDataForBattle;
                if (mainManager.IsGuildBattle)
                {
                    var playerGroup = mainManager.GuildBattleData.SettingData.GetCurrentPlayerGroup();
                    tempData.guildEnemy = new List<EnemyData>(mainManager.GuildBattleData.enemyData);
                    if (playerGroup.bossHpByEnemyId != null)
                        tempData.bossHpOverrides = new Dictionary<int, long>(playerGroup.bossHpByEnemyId);
                    tempData.waveGroupId = playerGroup.waveGroupId;
                    tempData.SreBurstDown = playerGroup.sreBurstDown ?? Array.Empty<StoryRaidEventBurstDownParameter>();
                    tempData.SreSupportUnitId = playerGroup.sreSupportUnitId;
                    tempData.SreBurstEnd = playerGroup.sreBurstEnd ?? Array.Empty<int>();
                    tempData.TrialClanBattleInfinityHpModeKey = playerGroup.trialClanBattleInfinityHpModeKey;
                    tempData.TrialBattleInfinityHpActiveQuestIds = playerGroup.trialBattleInfinityHpActiveQuestIds ?? Array.Empty<int>();
                    tempData.SekaiCurrentBossHp = playerGroup.sekaiCurrentBossHp;
                    tempData.InvasionPartyIndex = playerGroup.invasionPartyIndex;
                    tempData.InvasionRelicIds = playerGroup.invasionRelicIds ?? Array.Empty<int>();
                    ConfigureLabyrinthContext(
                        tempData,
                        playerGroup.labyrinthQuestId,
                        playerGroup.labyrinthDifficulty);
                    if (tempData.IsLabyrinthBattle)
                    {
                        tempData.LabyrinthOwnedUnits = LabyrinthRelicTempData.Instance.CreateOwnedUnitList(
                            playerGroup.labyrinthOwnedUnitsCount, playerGroup.labyrinthOwnedUnitRoleCounts,
                            playerGroup.labyrinthOwnedUnitTalentCounts);
                        tempData.LabyrinthAlphaRupee = playerGroup.labyrinthAlphaRupee;
                        tempData.LabyrinthRelicBattleSkillGroups = LabyrinthRelicTempData.Instance.CreateBattleSkillGroups(
                            playerGroup.labyrinthRelicIds);
                        tempData.LabyrinthRelicMarkCounts = LabyrinthRelicTempData.Instance.CreateRelicMarkCountDictionary(
                            playerGroup.labyrinthRelicIds);
                        tempData.ContentEnhanceParameter = new ContentEnhanceParameter(
                            LabyrinthEnhanceTempData.Instance.CreateBuffParameterDictionary(
                                playerGroup.labyrinthEnhancedNodeIds),
                            LabyrinthRelicTempData.Instance.CreatePassiveParameterDictionary(
                                playerGroup.labyrinthRelicIds,
                                tempData.LabyrinthOwnedUnits, tempData.LabyrinthAlphaRupee));
                    }
                    AppendExtraEffectEnemies(tempData);

                    tempData.MPartsDataDic = mainManager.GuildBattleData.MPartsDataDic;
                    tempData.mParts = mainManager.GuildBattleData.mParts;
                    tempData.enemyList = tempData.guildEnemy.Select(x => x.CreateUnitData()).ToList();
                    tempData.UBExecTimeList = mainManager.GuildBattleData.UBExecTimeList;
                    tempData.SemanUBExecTimeList = mainManager.GuildBattleData.SemanUBExecTimeList;
                    tempData.SemanUBSequenceData = mainManager.GuildBattleData.SemanUBSequenceData;
                    tempData.useSequenceUB = mainManager.GuildBattleData.useSequenceUB;
                    tempData.isGuildBattle = true;
                    tempData.isGuildEnemyViolent = mainManager.GuildBattleData.SettingData.GetCurrentPlayerGroup().isViolent;
                    tempData.tryCount = mainManager.GuildBattleData.SettingData.UBTryingCount;
                    tempData.SettingData = mainManager.GuildBattleData.SettingData;
                    tempData.randomData = tempData.SettingData.GetCurrentRandomData();
                    tempData.skipping = mainManager.GuildBattleData.skipping;
                    stopFrame = stopFrameText.text == "" ? -1 : int.Parse(stopFrameText.text);
                    tempData.CreateAllUnitParameters(playerGroup.useLogBarrierNew);
                }
                else
                {
                    tempData.enemyList = mainManager.EnemyDataForBattle;
                    tempData.CreateAllUnitParameters();
                    // tempData.SettingData = GuildManager.StaticsettingData;
                }
            }
            foreach (Transform child in unitParent)
            {
                Destroy(child.gameObject);
            }
            foreach (Transform child in enemyParent)
            {
                Destroy(child.gameObject);
            }
            playerUnitCtrl.Clear();
            enemyUnitCtrl.Clear();
            playerUnitCtrlDic.Clear();

            BattleStats.Reset();
            // enemyUnitCtrlDic.Clear();
            allUnitCtrlDataDic.Clear();
            IsUnitCreated = false;
            finishCount = 0;
            unitCount.Clear();
            BattleHeaderController.Instance.ReStart();
            BattleUIManager.Instance.ReStart();
            staticBattleManager.Init(this);
            BattleManager.Instance.semanubmanager.Disable();
            if (!tempData.isGuildBattle)
            {
                BattleManager.Instance.ubmanager.SetUbExec(null, 0);
                return;
            }
            if (IsSemanMode)
            {
                BattleManager.Instance.semanubmanager.SetUbExec(tempData.SemanUBExecTimeList, tempData.useSequenceUB ? tempData.SemanUBSequenceData : null);
                BattleManager.Instance.ubmanager.SetUbExec(null, tempData.tryCount);
            }
            else
            {
                BattleManager.Instance.semanubmanager.SetUbExec(null, null, tempData.useSequenceUB);
                BattleManager.Instance.ubmanager.SetUbExec(tempData.UBExecTimeList, tempData.tryCount);
            }
        }

        // Start battle using parameters from server request, do not rely on MainManager
        public void StartByServer(Elements.Battle.BattleSimulationRequest req)
        {
            if (req?.PlayerList == null || req.PlayerList.Count == 0)
                throw new ArgumentException("战斗请求必须包含至少一名我方角色。", nameof(req));

            BattleManager.Instance.semanubmanager.Disable();
            stopFrame = -1;
            isBattleFinish = false;
            BattleStats.LogLevel = BattleStatistics.NormalizeLogLevel(req.CalcStats);
            BattleStats.Reset();
            BattleStats.ConfigureActionProgressSnapshots(req.ActionProgressFrames,
                req.IsGuildBattle ? req.BattleTime : BattleManager.DefaultBattleTimeSeconds);
            // Only use the minimal parameters provided by the HTTP request
            IsAutoMode = req.IsAutoMode;
            IsSetMode = req.IsSetMode;
            IsSemanMode = req.IsSemanMode;
            tempData = new TempData
            {
                RequestEnhancements = new SimulationEnhancements(req)
            };

            // Players: assume request provides PCRCaculator.UnitData list
            tempData.playerList = req.PlayerList ?? new List<PCRCaculator.UnitData>();
            tempData.isGuildBattle = req.IsGuildBattle;
            tempData.bossHpOverrides = req.BossHpByEnemyId != null ? new Dictionary<int, long>(req.BossHpByEnemyId) : new Dictionary<int, long>();
            tempData.ShieldEffectList = req.ShieldEffectList;
            tempData.waveGroupId = req.WaveGroupId;
            tempData.SreBurstDown = req.SreBurstDown ?? Array.Empty<StoryRaidEventBurstDownParameter>();
            tempData.SreSupportUnitId = req.SreSupportUnitId;
            tempData.SreBurstEnd = req.SreBurstEnd ?? Array.Empty<int>();
            tempData.TrialBattleInfinityHpActiveQuestIds = req.TrialBattleInfinityHpActiveQuestIds ?? Array.Empty<int>();
            tempData.TrialClanBattleInfinityHpModeKey = req.TrialClanBattleInfinityHpModeKey;
            tempData.SekaiCurrentBossHp = req.SekaiCurrentBossHp;
            tempData.InvasionPartyIndex = req.InvasionPartyIndex;
            tempData.InvasionRelicIds = req.InvasionRelicIds ?? Array.Empty<int>();

            tempData.playerList = tempData.playerList
                .OrderBy(u => mainManager.UnitRarityDic[u.unitId].detailData.searchAreaWidth)
                .ThenBy(u => u.unitId)
                .ToList();

            if (req.ToMaxUnitAttr)
            {
                foreach (var player in tempData.playerList)
                {
                    player.SetMax(battle_mode: req.IsGuildBattle ? GuildManager.Instance.IsGuildBossId(req.GuildEnemyList[0]) ? 0 : 1 : 2);
                    player.SetMaxLove();
                }
            }

            tempData.skipping = req.IsSkipping;
            tempData.IsUbSkipMode = req.IsUbSkipMode;

            if (req.IsGuildBattle)
            {
                tempData.guildEnemy = new List<EnemyData>();
                // GuildManager.Instance.setSelectedBossEnemyids(req.GuildEnemyList);
                int enemyid_0 = req.GuildEnemyList.Count > 0 ? req.GuildEnemyList[0] : 0;
                foreach (var selectedBossEnemyid in req.GuildEnemyList)
                {
                    EnemyData enemyData = GuildManager.Instance.GetEnemyDataByID(selectedBossEnemyid, boss_id: enemyid_0);
                    if(GuildManager.Instance.EnemyMPartsDic.TryGetValue(enemyData.enemy_id,out var value))
                    {
                        tempData.mParts = value;
                        tempData.MPartsDataDic = new Dictionary<int, EnemyData>();
                        Action<int> action = a =>
                        {
                            if (a != 0)
                            {
                                tempData.MPartsDataDic.Add(a, GuildManager.Instance.GetEnemyDataByID(a, boss_id: enemyid_0));
                            }
                        };
                        action(value.child_enemy_parameter_1);
                        action(value.child_enemy_parameter_2);
                        action(value.child_enemy_parameter_3);
                        action(value.child_enemy_parameter_4);
                        action(value.child_enemy_parameter_5);

                    }
                    tempData.guildEnemy.Add(enemyData);
                }
                ConfigureLabyrinthContext(tempData, req.LabyrinthQuestId, req.LabyrinthDifficulty);
                if (tempData.IsLabyrinthBattle)
                {
                    tempData.LabyrinthOwnedUnits = req.GetLabyrinthOwnedUnits(tempData.playerList);
                    tempData.LabyrinthAlphaRupee = req.LabyrinthAlphaRupee;
                    tempData.ContentEnhanceParameter = new ContentEnhanceParameter(
                        LabyrinthEnhanceTempData.Instance.CreateBuffParameterDictionary(
                            req.LabyrinthEnhancedNodeIds),
                        LabyrinthRelicTempData.Instance.CreatePassiveParameterDictionary(
                            req.LabyrinthRelicIds,
                            tempData.LabyrinthOwnedUnits, tempData.LabyrinthAlphaRupee));
                    tempData.LabyrinthRelicBattleSkillGroups = LabyrinthRelicTempData.Instance.CreateBattleSkillGroups(
                        req.LabyrinthRelicIds);
                    tempData.LabyrinthRelicMarkCounts = LabyrinthRelicTempData.Instance.CreateRelicMarkCountDictionary(
                        req.LabyrinthRelicIds);
                }
                AppendExtraEffectEnemies(tempData);
                tempData.enemyList = tempData.guildEnemy.Select(x => x.CreateUnitData()).ToList();
                tempData.UBExecTimeList = req.UBExecTimeList;
                tempData.SemanUBExecTimeList = req.SemanUBExecTimeList;
                tempData.SemanUBSequenceData = req.SemanUBSequenceData;
                tempData.useSequenceUB = req.UseSequenceUB;
                // tempData.isGuildEnemyViolent = mainManager.GuildBattleData.SettingData.GetCurrentPlayerGroup().isViolent;
                tempData.tryCount = 9999;
                tempData.SettingData = new();
                tempData.SettingData.limitTime = req.BattleTime;
                tempData.CreateAllUnitParameters(GuildPlayerGroupData.LogBarrierType.FullBarrier);
            }
            else
            {
                // Non guild: directly use provided enemy list
                tempData.enemyList = req.EnemyList ?? new List<PCRCaculator.UnitData>();

                tempData.enemyList = tempData.enemyList
                    .OrderBy(u => mainManager.UnitRarityDic[u.unitId].detailData.searchAreaWidth)
                    .ThenBy(u => u.unitId)
                    .ToList();

                if (req.ToMaxUnitAttr)
                {
                    foreach (var enemy in tempData.enemyList)
                    {
                        enemy.SetMax(battle_mode: 2); // only in jjc
                        enemy.SetMaxLove();
                    }
                }

                tempData.CreateAllUnitParameters();
            }

            tempData.randomData = req.Settings;

            foreach (Transform child in unitParent)
            {
                Destroy(child.gameObject);
            }
            foreach (Transform child in enemyParent)
            {
                Destroy(child.gameObject);
            }
            playerUnitCtrl.Clear();
            enemyUnitCtrl.Clear();
            playerUnitCtrlDic.Clear();
            allUnitCtrlDataDic.Clear();
            IsUnitCreated = false;
            finishCount = 0;
            unitCount.Clear();
            BattleHeaderController.Instance.ReStart();
            BattleUIManager.Instance.ReStart();
            StageServerSetState(req.IsGuildBattle, req.IsSetMode, req.SetToggles);
            staticBattleManager.Init(this);

            if (req.IsGuildBattle)
            {
                if (req.IsSemanMode)
                {
                    BattleManager.Instance.semanubmanager.SetUbExec(tempData.SemanUBExecTimeList, tempData.useSequenceUB ? tempData.SemanUBSequenceData : null);
                    BattleManager.Instance.ubmanager.SetUbExec(null, tempData.tryCount);
                }
                else
                {
                    if (tempData.useSequenceUB || BattleStats.NeedsAutoSemanTeacherTrace())
                    {
                        BattleManager.Instance.semanubmanager.SetUbExec(null, null, tempData.useSequenceUB);
                    }
                    else
                    {
                        // BattleManager.Instance.semanubmanager.SetUbExec(null);
                        BattleManager.Instance.semanubmanager.Disable();
                    }
                    BattleManager.Instance.ubmanager.SetUbExec(tempData.UBExecTimeList, tempData.tryCount);
                }
            }
            else
            {
                BattleManager.Instance.semanubmanager.Disable();
                BattleManager.Instance.ubmanager.SetUbExec(null, 0);
            }
        }

        private void StageServerSetState(
            bool isGuildBattle,
            bool isSetMode,
            IReadOnlyList<bool> setToggles)
        {
            hasPendingServerSetState = isGuildBattle;
            pendingServerAllSet = isGuildBattle && isSetMode;
            pendingServerSetToggles = isGuildBattle && setToggles != null
                ? setToggles.ToList()
                : new List<bool>();
        }

        public void ApplyPendingServerSetState()
        {
            if (!hasPendingServerSetState)
                return;

            bool allSet = pendingServerAllSet;
            var setToggles = pendingServerSetToggles;
            hasPendingServerSetState = false;
            pendingServerAllSet = false;
            pendingServerSetToggles = new List<bool>();

            if (playerUnitCtrl == null || playerUnitCtrl.Count == 0)
                throw new InvalidOperationException("无法在玩家角色初始化前应用服务器SET状态。");

            for (int i = 0; i < playerUnitCtrl.Count; i++)
            {
                playerUnitCtrl[i].pressing = allSet ||
                    (i < setToggles.Count && setToggles[i]);
            }
        }

        public void Initialize()//由GameManager的init调用，生成己方战斗小人
        {
            finishCount = 0;
            int idx = 0;
            foreach (PCRCaculator.UnitData unit in tempData.playerList)
            {
                LoadCharacter(unit, idx, true, () =>
                {
                    finishCount++;
                    if (finishCount >= tempData.playerList.Count)
                    {
                        IsUnitCreated = true;
                    }
                });
                idx++;
            }
        }
        public void LoadEnemy(Action action)
        {
            finishCount = 0;
            int idx = 0;
            extraEffectEnemyUnitCtrl.Clear();
            if (tempData.isGuildBattle)
            {
                foreach (var enemy in tempData.guildEnemy)
                {
                    var unitData = enemy.CreateUnitData();
                    LoadCharacter(unitData, idx, false, action);
                    idx++;
                }

                int ed = enemyUnitCtrl.Count - tempData.extra_effect_cnt;
                for (int i = enemyUnitCtrl.Count - 1; i >= ed; i--)
                {
                    var hiddenEnemy = enemyUnitCtrl[i];
                    hiddenEnemy.UnitName = hiddenEnemy.enemyId == tempData.LabyrinthRelicSkillEnemyId
                        ? "遗物效果"
                        : $"环境Buff{extraEffectEnemyUnitCtrl.Count + 1}";
                    extraEffectEnemyUnitCtrl.Add(hiddenEnemy);
                    enemyUnitCtrl.RemoveAt(i);
                }
            }
            else
            {
                foreach (PCRCaculator.UnitData unit in tempData.enemyList)
                {
                    LoadCharacter(unit, idx, false, action);
                    idx++;
                }
            }
        }
        public void LoadCharacter(PCRCaculator.UnitData unitData,int idx,bool isPlayer, Action action,bool immediate = true)
        {
            if (immediate)
            {
                LoadCharacterPrefabImmediately(unitData, idx, isPlayer, action);
            }
            else
            {
                StartCoroutine(LoadCharacterPrefab(unitData, idx, isPlayer, action));
            }
        }

        internal TeamEnhanceParameter PlayerTeamEnhanceForCurrentBattle =>
            tempData?.RequestEnhancements?.Player ?? MainManager.Instance.TeamEnhanceData;

        /// <summary>
        /// Only arena battles may replace the opponent's enhancement configuration.
        /// All other battle types retain the previous shared-configuration behavior.
        /// </summary>
        public TeamEnhanceParameter EnemyTeamEnhanceForCurrentBattle
        {
            get
            {
                if (tempData?.isGuildBattle != false)
                    return null;

                var category = BattleManager.Instance?.BattleCategory;
                bool isArena = category == eBattleCategory.ARENA ||
                               category == eBattleCategory.ARENA_REPLAY ||
                               category == eBattleCategory.GRAND_ARENA ||
                               category == eBattleCategory.GRAND_ARENA_REPLAY;
                // An omitted enemy configuration means "use this request's player",
                // even if the interactive team has a separate opponent preset.
                if (tempData.RequestEnhancements is { } request)
                    return isArena ? request.ArenaEnemy ?? request.Player : request.Player;

                return isArena
                    ? MainManager.Instance.ArenaEnemyTeamEnhanceData ?? MainManager.Instance.TeamEnhanceData
                    : MainManager.Instance.TeamEnhanceData;
            }
        }
        public void TryingExecUB(int playerIdx)
        {
            if (playerIdx < playerUnitCtrl.Count)
            {
                playerUnitCtrl[playerIdx].IsUbExecTrying = true;
            }
        }
        public void SetUI()
        {
            BattleUIManager.Instance.SetUI_2(this);
            if (tempData.isGuildBattle && GuildCalculator.Instance != null)
            {
                GuildCalculator.Instance.Initialize(playerUnitCtrl.ToList(), enemyUnitCtrl.ToList());
            }
            if (tempData.isGuildBattle)
                SetBattleSpeed(tempData.SettingData.calSpeed);
            else
                SetBattleSpeed(GuildManager.StaticsettingData.calSpeed);
            BattleUIManager.Instance.SetTalentBonus();
        }
        public static void SetSummonUI(UnitCtrl summon)
        {
            BattleUIManager.Instance.SetSummonUI(summon);
        }
        public void PauseButton()
        {
            BattleHeaderController.Instance.OnClickPauseButton();
        }
        public void SetTimeCount(float LastTimeFloat)
        {
#if !REDUCE_ANALYSE
            BattleUIManager.Instance.UpdateTimeCount(LastTimeFloat);
#endif
        }
        public void SetBattleSpeed(float speed)
        {
            BattleSpeedInterface battleSpeed = BattleManager.Instance.battleTimeScale;
            if (speed == 1)
            {
                battleSpeed.SpeedUpFlag = false;
            }
            else
            {
                battleSpeed.SpeedUpRate = speed;
                battleSpeed.SpeedUpFlag = true;
            }
        }
        internal static SpineResourceSet ResolveBattleSpine(PCRCaculator.UnitData data)
        {
            int skinId;
            if (data.unitId == PCRCaculator.UnitData.JitaUnitId && data.rarity == 6)
                skinId = UnitUtility.GetSkinId(PCRCaculator.UnitData.JitaSixStarBattlePrefabId, data.rarity);
            else if (data.unitId > 300000 && data.unitId < 400000)
                skinId = ABExTool.GetPrefabId(data.unitId);
            else
                skinId = UnitUtility.GetSkinId(data.PrefabId, data.rarity);

            // Shared skeletons name their animations after the loaded resource.
            // The original unit ID still selects battle parameters and skills.
            return new SpineResourceSet(ResourceDefineSpine.GetResource(eSpineType.SD_NORMAL_BOUND), skinId, 0, 0);
        }

        private void CreateUnitSpine(PCRCaculator.UnitData data,int idx, bool isplayer,eUnitRespawnPos respawnPos, Action callBack)
        {
            int unitid = data.unitId;
            var resourceSet = ResolveBattleSpine(data);
            var dataAsset = SpineCreator.Instance.Createskeletondata(resourceSet.SkinId, SPINE_SCALE, true);
            if(dataAsset == null)
            {
                MainManager.Instance.WindowConfigMessage("角色" + unitid + "的骨骼动画数据丢失！",null);
                return;
            }
            //var sa = SkeletonAnimation.NewSkeletonAnimationGameObject(dataAsset); // Spawn a new SkeletonAnimation GameObject.
            BattleSpineController battleSpineController = BattleSpineController.LoadNewSkeletonAnimationGameObject(dataAsset);
            //Elements.BattleUnitBaseSpineController sa = SkeletonAnimation.NewSpineGameObject<Elements.BattleUnitBaseSpineController>(dataAsset);
            //sa.gameObject.name = unitid.ToString();
            battleSpineController.Initialize(false);
            UnitCtrl unitCtrl = isplayer ? playerUnitCtrlDic[unitid] : enemyUnitCtrl[idx];
            UnitParameter unitParameter = isplayer ? tempData.PlayerParameters[idx] : tempData.EnemyParameters[idx];
            unitCtrl.IsShadow = !isplayer &&
                ((UnitUtility.IsPersonUnit(unitParameter.MasterData.UnitId) && !staticBattleManager.IsDefenceReplayMode) ||
                 unitParameter.MasterData.VisualChangeFlag == 1);
            unitCtrl.unitData = data;
            battleSpineController.gameObject.transform.SetParent(unitCtrl.transform.TargetTransform, false);
            //battleSpineController.gameObject.name = "rotate_center";
            battleSpineController.gameObject.name = "" + data.unitId+"-"+data.GetNicName();
            resourceSet.Skelton = dataAsset;

            battleSpineController.Create(resourceSet);

            unitCtrl.UnitSpineCtrl = battleSpineController;
            battleSpineController.Owner = unitCtrl;

            unitCtrl.CenterBone = battleSpineController.skeleton.FindBone("Center");
            unitCtrl.StateBone = battleSpineController.skeleton.FindBone("State");
            battleSpineController.SetAnimeEventDelegateForBattle(() => { battleSpineController.IsStopState = true; });
            //unitCtrl.transform.parent = unitParentTransform;
            unitCtrl.transform.ResetLocal();
            unitCtrl.transform.localPosition = new Vector3(-1400f, staticBattleManager.GetRespawnPos(respawnPos), 0);
            //battleProcessor.AddUnitSkillUseCount(ref unitCtrl.SkillUseCount, pPararm.MasterData.PrefabId);
            PCRCaculator.UnitData unitData = isplayer ? tempData.playerList[idx] : tempData.enemyList[idx];

            var extra = new ExtraEnhanceParameterContainer(
                isplayer ? PlayerTeamEnhanceForCurrentBattle : EnemyTeamEnhanceForCurrentBattle,
                isplayer ? tempData.ContentEnhanceParameter : null);
            unitCtrl.Initialize(unitParameter, !isplayer, true, false, extra, unitData);
            unitCtrl.BattleStartProcess(respawnPos);
            //callBack.Call<UnitCtrl>(unitCtrl);
            //if (!IsAutoMode && isplayer)
            //{
            //unitCtrl.SetUBExecTime(tempData.UBExecTimeList[idx], tempData.tryCount);
            //}

        }
        private IEnumerator LoadCharacterPrefab(PCRCaculator.UnitData data,int idx,bool isplayer,Action finishAction)
        {
            //yield return new WaitForSeconds(5f);
            int unitid = data.unitId;
            WWW www = new WWW("file:///" + Application.dataPath + "/AB/all_battleunitprefab_" + unitid + ".unity3d");
            yield return www;
            var ab = www.assetBundle;
            foreach (string path_0 in ab.GetAllAssetNames())
            {
                //try
                //{
                    if (path_0.Contains(".prefab"))
                    {
                        GameObject b = Instantiate(ab.LoadAsset<GameObject>(path_0));
                        //GameObject b = www.assetBundle.LoadAsset<GameObject>(path_0);

                        //b.SetActive(false);
                        b.transform.SetParent(unitParent);
                        UnitCtrl unitCtrl = b.GetComponent<UnitCtrl>();
                        if (isplayer)
                        {
                            playerUnitCtrl.Add(unitCtrl);
                            playerUnitCtrlDic.Add(unitid, unitCtrl);
                        }
                        else
                        {
                            enemyUnitCtrl.Add(unitCtrl);
                            // enemyUnitCtrlDic.Add(unitid, unitCtrl);
                        }
                        CreateUnitSpine(data,idx, isplayer, BattleDefine.GetUnitRespawnPos(idx, !isplayer), null);
                    }
               // }
                //catch (System.Exception e)
                //{
                //    Debug.LogError("load " + path_0 + " failed beacuse " + e.Message);
                //}
            }
            ab.Unload(false);
            finishAction?.Invoke();

        }
        public void LoadCharacterPrefabImmediately(PCRCaculator.UnitData data, int idx, bool isplayer, Action finishAction)
        {
            int prefabId = data.PrefabId;
            var unitId = data.unitId;
            bool useSkillEffects = false;


            //if (!ignoreEffects)
            //{
            //    useSkillEffects = LoadSkillEffectPrefabs(unitid);
            //}
            //GameObject b = Instantiate(battleUnitPrefab);
            GameObject prefab = ABExTool.LoadUnitPrefab(prefabId);
            GameObject b;
            if (prefab != null)
                b = Instantiate(prefab);
            else
            {
                b = Instantiate(battleUnitPrefab);
            }
            b.transform.SetParent(isplayer?unitParent:enemyParent);
            b.name = "rotate_center";
            UnitCtrl unitCtrl = b.GetComponent<UnitCtrl>();

#if !UNITY_5_3_OR_NEWER
            unitCtrl.Awake();
#endif
            //gameObject.name = "rotate_center";
            // ISSUE: reference to a compiler-generated field
            unitCtrl.RotateCenter = b.transform;
            unitCtrl.enemyId = data.enemyid;
            if (isplayer)
            {
                playerUnitCtrl.Add(unitCtrl);
                playerUnitCtrlDic.Add(unitId, unitCtrl);
            }
            else
            {
                enemyUnitCtrl.Add(unitCtrl);
                // if (!enemyUnitCtrlDic.ContainsKey(unitId))
                    // enemyUnitCtrlDic.Add(unitId, unitCtrl);
                // else
                    // Debug.LogWarning($"敌人单位ID重复添加：{unitId} 可能是环境buff");
            }
            if (tempData.isGuildBattle && !isplayer)
            {
                unitCtrl.UnitName = tempData.guildEnemy.FirstOrDefault(e => e.enemy_id == unitCtrl.enemyId)?.name ??
                                    "BOSS";
            }
            else
            {
                /*if (PCRCaculator.MainManager.Instance.UnitName_cn.TryGetValue(unitid, out string name_cn))
                {
                    unitCtrl.UnitName = name_cn;
                }
                else if (PCRCaculator.MainManager.Instance.UnitRarityDic.TryGetValue(unitid, out var rarityData))
                {
                    unitCtrl.UnitName = rarityData.unitName;
                }*/
                unitCtrl.UnitName = MainManager.Instance.GetUnitNickName(data.unitId);
            }
            unitCtrl.UnitNameEx = unitCtrl.UnitName;
            unitCtrl.UnitName = (isplayer ? "<color=#FF0000>" : "<color=#0024FF>") + unitCtrl.UnitName + "</color>";
            unitCtrl.posIdx = idx;
            var actionController = b.GetComponent<UnitActionController>();
            actionController.LoadActionControllerData(prefabId,prefab!=null);
           //  actionController.UseSkillEffect = useSkillEffects;
            CreateUnitSpine(data, idx, isplayer, BattleDefine.GetUnitRespawnPos(idx, !isplayer), null);
            finishAction?.Invoke();

        }

        private Dictionary<int, int> unitCount = new Dictionary<int, int>();
        public UnitCtrl LoadSummonPrefabImmediately(SummonData summonData)
        {
            int unitid = summonData.SummonId;
            int prefab = UnitUtility.GetSummonResourceId(unitid);
            if (unitid >= 1000000 && MainManager.Instance.TryGetEnemyParameter(unitid, out var summonEnemyData))
            {
                unitid = summonEnemyData.unit_id;
            }
            var a = summonData.Prefab != null ? summonData.Prefab : ABExTool.LoadUnitPrefab(prefab);
            if (a == null)
            {
                throw new InvalidOperationException(
                    $"召唤物预制体丢失：summonId={summonData.SummonId}, unitId={unitid}, prefabId={prefab}");
            }
            GameObject b = Instantiate(a);
            b.transform.SetParent(unitParent);
            b.name = unitid + "(clone)";
            UnitCtrl unitCtrl = b.GetComponent<UnitCtrl>();
#if !UNITY_5_3_OR_NEWER
            unitCtrl.Awake();
#endif
            unitCount.TryGetValue(unitid, out var val);
            unitCount[unitid] = val + 1;
            unitCtrl.UnitName = mainManager.GetUnitNickName(unitid) + $"[召唤物{val+1}]";
            unitCtrl.UnitName = ("<color=#C080FF>") + unitCtrl.UnitName + "</color>";
            unitCtrl.UnitNameEx = unitCtrl.UnitName;
            unitCtrl.unitData.PrefabId = prefab;
            var actionController = b.GetComponent<UnitActionController>();
            actionController.LoadActionControllerData(unitid);
            bool useSkillEffects = false;
            //if (!ignoreEffects)
            //{
           //     useSkillEffects = LoadSkillEffectPrefabs(unitid);
           // }
            //actionController.UseSkillEffect = useSkillEffects;
            return unitCtrl;
        }
        public static void CreateSummonSpine(SummonData summonData,UnitCtrl summonUnitCtrl, GameObject exitObj,
          Action<BattleSpineController> _callback = null)
        {
            int prefabID = UnitUtility.GetSummonResourceId(summonData.SummonId);
            //SkeletonDataAsset dataAsset = ScriptableObject.CreateInstance<SkeletonDataAsset>();
            //dataAsset = Resources.Load<SkeletonDataAsset>("Unit/" + prefabID + "/" + prefabID + "_SkeletonData");
            //if (dataAsset == null)
            //{
            var dataAsset = SpineCreator.Instance.Createskeletondata(UnitUtility.GetSkinId(prefabID, summonData.ConsiderEquipmentAndBonus ? 3 : 0), SPINE_SCALE, true);
            //}
            //var sa = SkeletonAnimation.NewSkeletonAnimationGameObject(dataAsset); // Spawn a new SkeletonAnimation GameObject.
            BattleSpineController battleSpineController = BattleSpineController.LoadAddedSkeletonAnimation(dataAsset,exitObj);
            battleSpineController.Initialize(false);
            SpineResourceInfo info = ResourceDefineSpine.GetResource(eSpineType.SD_NORMAL_BOUND);
            SpineResourceSet resourceSet = new SpineResourceSet(info, prefabID, 0, 0);
            resourceSet.Skelton = dataAsset;
            battleSpineController.Create(resourceSet);
#if UNITY_5_3_OR_NEWER
            if (!BattleManager.Instance.skipping)
                SetSummonUI(summonUnitCtrl);
#endif
            _callback?.Invoke(battleSpineController);
#if UNITY_5_3_OR_NEWER
            if (!BattleManager.Instance.skipping)
                GuildCalculator.Instance.AddSummonUnit(summonUnitCtrl);
#endif

        }
        public static void CreateModeChangeSpine(eSpineType _spineType,
          int _unitId,
          int _rarity,
          Transform _transform,
          Action<BattleSpineController> _callback = null)
        {
            int skinId = UnitUtility.GetSkinId(_spineType, _unitId, _rarity);

            if (_unitId > 200000)
                skinId = _unitId;
            int num = 0;

            //GameObject a = Instantiate(Instance.emptyObject);
            //a.transform.SetParent(_transform, false);
            //SkeletonDataAsset dataAsset = ScriptableObject.CreateInstance<SkeletonDataAsset>();
            int unitid = _unitId;
            if (unitid >= 999999)
                unitid = GuildManager.EnemyDataDic[unitid].unit_id;
            int prefabID = ABExTool.GetPrefabId(unitid);
            //dataAsset = Resources.Load<SkeletonDataAsset>("Unit/" + _unitId + "_1/" + (_unitId+30) + "_1_SkeletonData");
            //if (dataAsset == null)
            //{
            var dataAsset = SpineCreator.Instance.Createskeletondata(prefabID, SPINE_SCALE, true, $"spine_sdmodechange_{skinId}_1.unity3d", $"{skinId}_1");
            //}
            //var sa = SkeletonAnimation.NewSkeletonAnimationGameObject(dataAsset); // Spawn a new SkeletonAnimation GameObject.
            BattleSpineController battleSpineController = BattleSpineController.LoadNewSkeletonAnimationGameObject(dataAsset);
            battleSpineController.Initialize(false);
            SpineResourceInfo info = ResourceDefineSpine.GetResource(eSpineType.SD_NORMAL_BOUND);
            SpineResourceSet resourceSet = new SpineResourceSet(info, _unitId, 0, 0);
            resourceSet.Skelton = dataAsset;
            battleSpineController.Create(resourceSet);
            battleSpineController.gameObject.transform.SetParent(_transform, false);
            _callback?.Invoke(battleSpineController);
            /*int skinId = UnitUtility.GetSkinId(_spineType, _unitId, _rarity);
            SpineResourceLoader.Load(_spineType, skinId, skinId, _enemyColor, _transform, (Action<SpineResourceSet>) (_resourceSpineSet =>
            {
              BattleSpineController component = _resourceSpineSet.Controller.GetComponent<BattleSpineController>();
              component.Create(_resourceSpineSet);
              _callback.Call<BattleSpineController>(component);
            }));*/
        }
        private bool LoadSkillEffectPrefabs(int unitid)
        {
            List<string> neededPrefab = new List<string>();
            bool flag = mainManager.FirearmData.GetAddLoadPrefabNames(unitid, neededPrefab);
            if (flag)
            {
                foreach (string name in neededPrefab)
                {
                    List<GameObject> ins = ABExTool.GetAllAssetBundleByName<GameObject>("all_" + name + ".unity3d", "prefab");
                    if (ins != null || ins.Count == 0)
                    {
                        //GameObject a = Instantiate(ins);
                        //a.SetActive(false);
                    }
                    else
                    {
                        flag = false;
                        Debug.LogError(unitid + "的通用弹道数据丢失！");
                    }
                }
                GameObject ins2 = ABExTool.GetAssetBundleByName<GameObject>("all_battleunit_" + unitid + ".unity3d", "prefab", unitid > 200000);
                if (ins2 == null && unitid > 200000)
                {
                    ins2 = ABExTool.GetAssetBundleByName<GameObject>("all_battleunit_" + (unitid / 100 * 100 + 99) + ".unity3d", "prefab", true);
                }
                if (ins2 != null)
                {
                    //GameObject b = Instantiate(ins2);
                    //b.SetActive(false);
                }
                else
                {
                    flag = false;
                    Debug.LogError(unitid + "的特效数据丢失！");
                }
            }
            return flag;
        }
        /*
        public static void ResetSkillEffects(UnitActionController actionController)
        {
            int unitid = actionController.Owner.unitData.unitId;
            TextAsset text_0 = Resources.Load<TextAsset>("unitPrefabDatas/UNIT_" + unitid);
            if (text_0 != null && text_0.text != "")
            {
                string json_0 = text_0.text;
                PCRCaculator.UnitPrefabData prefabData = JsonConvert.DeserializeObject<PCRCaculator.UnitPrefabData>(json_0);
                //UseDefaultDelay = prefabData.UnitActionControllerData.UseDefaultDelay;
                //AttackDetail = prefabData.UnitActionControllerData.AttackDetail;
                Action<List<NormalSkillEffect>, string> action = (a, b) => {
                    if (prefabData.unitFirearmDatas.ContainsKey(b))
                    {
                        List<FirearmCtrlData> firearmCtrlDatas = prefabData.unitFirearmDatas[b];
                        for (int i = 0; i < a.Count; i++)
                        {
                            if (i < firearmCtrlDatas.Count)
                            {
                                a[i].Prefab = Instance.prefab2;
                                a[i].PrefabLeft = Instance.prefab2;
                                a[i].PrefabData = firearmCtrlDatas[i];
                            }
                            else
                            {
                                a[i].Prefab = Instance.prefab1;
                                a[i].PrefabLeft = Instance.prefab1;
                            }
                        }
                    }
                    else
                    {
                        foreach(var p in a)
                        {
                            p.Prefab = Instance.prefab1;
                            p.PrefabLeft = Instance.prefab1;
                        }
                    }

                };
                action(actionController.Attack.SkillEffects, "attack");
                action(actionController.UnionBurstList[0].SkillEffects, "skill0");
                if (actionController.MainSkillList.Count >= 1)
                {
                    action(actionController.MainSkillList[0].SkillEffects, "skill1");
                }
                if (actionController.MainSkillList.Count >= 2)
                {
                    action(actionController.MainSkillList[1].SkillEffects, "skill2");
                }

            }

        }*/

        public bool isBattleFinish = false;
        public void OnBattleFinished(int result)//1-lose,2-timeover
        {
            if (IsGAUbMode)
            {
                isGAEvaluateFinished = true;
            }
            else if (mainManager.AutoCalculatorData.isCalculating)
            {
                mainManager.AutoCalculatorData.resultDatas.Add(
                GuildCalculator.Instance.GetOnceResultData( mainManager.AutoCalculatorData.execedTime + 1));
                if (!mainManager.AutoCalculatorData.isFinish)
                {
                    ReStart();
                }
                else
                {
                    StartCoroutine(BackToTitle());
                }
            }
            else if (tempData.isGuildBattle)
            {
#if UNITY_5_3_OR_NEWER
                GuildCalculator.Instance.OnBattleFinished(result, BattleHeaderController.CurrentFrameCount);
#endif
            }
            isBattleFinish = true;
        }
        private IEnumerator BackToTitle()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            BattleUIManager.Instance.ExitButton2();
        }

    }
    public class ExceptNGUIRoot
    {
        public static Transform Transform => MyGameCtrl.Instance.effectParent;

    }

    public enum ExtraEffectEnemySource
    {
        ExtraEffectData,
        LabyrinthDifficulty,
        InvasionDifficulty
    }

    public sealed class ExtraEffectEnemySlot
    {
        public int EnemyId { get; }
        public int ExecTiming { get; }
        public ExtraEffectEnemySource Source { get; }
        public int SourceId { get; }

        public ExtraEffectEnemySlot(
            int enemyId,
            int execTiming,
            ExtraEffectEnemySource source,
            int sourceId)
        {
            EnemyId = enemyId;
            ExecTiming = execTiming;
            Source = source;
            SourceId = sourceId;
        }
    }

    public class TempData
    {
        internal SimulationEnhancements RequestEnhancements;
        public List<List<UnitParameter>> AllUnitParameters;
        public List<UnitParameter> PlayerParameters;
        public List<UnitParameter> EnemyParameters;
        public List<List<int>> SemanUBExecTimeList;
        public List<int> SemanUBSequenceData;
        public List<List<float>> UBExecTimeList;
        public int tryCount = 30;
        public bool isGuildBattle;
        public Dictionary<int, long> bossHpOverrides = new Dictionary<int, long>();
        public bool isGuildEnemyViolent;

        internal (long current, long maximum, bool defeated) GetOpeningHp(int enemyId, int unitId, BaseData stats)
        {
            long maximum = stats.RealHp;
            if (isGuildBattle && enemyId > 0 && bossHpOverrides != null &&
                bossHpOverrides.TryGetValue(enemyId, out long requested))
            {
                if (requested < 0)
                    throw new InvalidOperationException($"BossHpByEnemyId[{enemyId}] 不能小于 0。");
                // An explicit zero marks a defeated enemy in a multi-enemy simulation.
                return (requested, Math.Max(maximum, requested), requested == 0);
            }
            if (EventStage?.Category == eBattleCategory.GLOBAL_RAID && enemyId == EventStage.WaveGroupId &&
                SekaiCurrentBossHp is long currentBossHp)
            {
                if (currentBossHp < 0)
                    throw new ArgumentOutOfRangeException(nameof(SekaiCurrentBossHp));
                return (currentBossHp == 0 ? 1L : currentBossHp, maximum, false);
            }
            if (unitId < 300000 || unitId > 399999)
                return (maximum, maximum, false);
            if (isGuildEnemyViolent)
                return (maximum / 2 - 1, maximum, false);

            var group = SettingData.GetCurrentPlayerGroup();
            if (isGuildBattle && group.usePlayerSettingHP && group.playerSetingHP > 0)
                return (group.playerSetingHP, maximum, false);
            long current = stats.GetTruncatedParameter(eParamType.HP);
            return (isGuildBattle && current == 0 ? maximum : current, maximum, false);
        }

        public bool useSequenceUB;
        public List<PCRCaculator.UnitData> playerList;
        public List<PCRCaculator.UnitData> enemyList;
        public List<EnemyData> guildEnemy;
        public int extra_effect_cnt = 0;
        public List<ExtraEffectEnemySlot> ExtraEffectEnemySlots = new List<ExtraEffectEnemySlot>();
        public Dictionary<int, EnemyData> MPartsDataDic;
        public MasterEnemyMParts.EnemyMParts mParts;
        //public bool UseFixedRandomSeed;
        //public int RandomSeed;
        public GuildSettingData SettingData;
        public GuildPlayerGroupData.LogBarrierType useLogBarrier = GuildPlayerGroupData.LogBarrierType.NoBarrier;
        public Dictionary<int, BaseData> playerUnitBaseDataDic;
        public GuildRandomData randomData;
        public bool skipping;
        public bool IsUbSkipMode;
        public List<SpBattleShieldEffect.ShieldEffectData> ShieldEffectList;
        public int waveGroupId;
        public EventBattleStage EventStage;
        public IReadOnlyList<StoryRaidEventBurstDownParameter> SreBurstDown = Array.Empty<StoryRaidEventBurstDownParameter>();
        public IReadOnlyList<int> SreBurstEnd = Array.Empty<int>();
        public int SreSupportUnitId;
        public int[] TrialBattleInfinityHpActiveQuestIds = Array.Empty<int>();
        public int? TrialClanBattleInfinityHpModeKey;
        public long? SekaiCurrentBossHp;

        internal bool IsTrialClanBattle => isGuildBattle && TrialClanBattleInfinityHpModeKey.HasValue &&
            EventStage == null && guildEnemy?.FirstOrDefault()?.enemy_id / 100000000 == 4;

        internal sre_effect GetSreEffect(int unitId)
        {
            if (EventStage?.EffectiveUnits == null || !EventStage.EffectiveUnits.TryGetValue(unitId, out var unit))
                return null;

            int effectId = unitId == SreSupportUnitId ? unit.support_effect_id : unit.effect_id;
            return MainManager.Instance.databaseCache.EventBattles.SreEffects[effectId];
        }
        public int InvasionPartyIndex;
        public int[] InvasionRelicIds = Array.Empty<int>();
        public InvasionTempData Invasion;
        public bool ShouldStartWithIdleMotion =>
            (EventStage?.Category is eBattleCategory.INVASION_TRIPLE or eBattleCategory.INVASION_TRIPLE_REHEARSAL)
            && InvasionPartyIndex > 0;
        public bool IsLabyrinthBattle;
        public int LabyrinthQuestId;
        public int LabyrinthDifficulty;
        public int LabyrinthExtraEffectContentType;
        public ContentEnhanceParameter ContentEnhanceParameter;
        public IReadOnlyList<IReadOnlyList<LabyrinthRelicBattleSkillSpec>> LabyrinthRelicBattleSkillGroups = Array.Empty<IReadOnlyList<LabyrinthRelicBattleSkillSpec>>();
        public IReadOnlyDictionary<int, int> LabyrinthRelicMarkCounts = new Dictionary<int, int>();
        public IReadOnlyList<PCRCaculator.UnitData> LabyrinthOwnedUnits = Array.Empty<PCRCaculator.UnitData>();
        public int LabyrinthAlphaRupee;
        public int LabyrinthRelicSkillEnemyId;

        public int GetTargetValueForGiveValueAdditiveAction(int type)
        {
            if (Invasion != null) return Invasion.GetTargetValueForGiveValueAdditiveAction(type);
            if ((type < 10 && type != 1) || (type > 30 && type < 100))
                throw new InvalidOperationException($"不支持的迷宫遗物计数类型 {type}");
            return LabyrinthRelicTempData.GetTargetValueForAdditiveType(
                type, LabyrinthOwnedUnits, LabyrinthRelicMarkCounts, LabyrinthAlphaRupee);
        }

        public void CreateAllUnitParameters(GuildPlayerGroupData.LogBarrierType useLogBarrier = GuildPlayerGroupData.LogBarrierType.NoBarrier)
        {
            this.useLogBarrier = useLogBarrier;
            AllUnitParameters = new List<List<UnitParameter>>();
            PlayerParameters = new List<UnitParameter>();
            EnemyParameters = new List<UnitParameter>();
            foreach (PCRCaculator.UnitData unitData in playerList)
            {
                UnitParameter parameter = CreateUnitParameter(unitData);
                // Only the new battle parameter is modified. Saved units and summons keep their own skills.
                GetSreEffect(unitData.unitId)?.ApplySkillBonuses(parameter.UniqueData);
                PlayerParameters.Add(parameter);
            }
            if (!isGuildBattle)
            {
                foreach (PCRCaculator.UnitData unitData in enemyList)
                {
                    UnitParameter parameter = CreateUnitParameter(unitData);
                    EnemyParameters.Add(parameter);
                }
            }
            else
            {
                foreach (var enemy in guildEnemy)
                {
                    UnitParameter parameter = CreateUnitParameter(enemy, useLogBarrier);
                    EnemyParameters.Add(parameter);
                }
            }
            AllUnitParameters.Add(PlayerParameters);
            AllUnitParameters.Add(EnemyParameters);
        }

        private const int ExSkillUnlockRank = 7;

        public static UnitParameter CreateUnitParameter(PCRCaculator.UnitData unitData)
        {
            var rarityData = MainManager.Instance.UnitRarityDic[unitData.unitId];
            UnitSkillData skillData = rarityData.GetSkillData(unitData.rarity);
            int level = unitData.rank < ExSkillUnlockRank ? 0 : unitData.skillLevel[3];
            if (skillData == rarityData.conversionSkillData)
            {
                // Conversion rewrites the original slots, without creating equipment-level copies.
                var original = rarityData.skillData;
                return CreateCharacterParameter(unitData, rarityData,
                    new List<SkillLevelInfo> { new SkillLevelInfo(original.UB, unitData.skillLevel[0], 0) },
                    new List<SkillLevelInfo>
                    {
                        new SkillLevelInfo(original.skill_1, unitData.rank < 2 ? 0 : unitData.skillLevel[1], 0),
                        new SkillLevelInfo(original.skill_2, unitData.rank < 4 ? 0 : unitData.skillLevel[2], 1)
                    },
                    new List<SkillLevelInfo> { new SkillLevelInfo(original.EXskill, level, 0) }, skillData);
            }
            int id = skillData.GetSkillList(unitData)[3];
            int[] skillLvEv = unitData.GetEvlotionSkillLv();
            int[] skillLvEv2 = unitData.GetRevlotionSkillLv();
            return CreateCharacterParameter(unitData, rarityData,
                new List<SkillLevelInfo> {
                    new SkillLevelInfo(skillData.UB, unitData.skillLevel[0], 0),
                    new SkillLevelInfo(skillData.UB_ev, skillLvEv[0], 0)
                },
                new List<SkillLevelInfo> {
                    new SkillLevelInfo(skillData.skill_1, unitData.rank < 2 ? 0 : unitData.skillLevel[1], 0),
                    new SkillLevelInfo(skillData.skill_2, unitData.rank < 4 ? 0 : unitData.skillLevel[2], 0) ,
                    new SkillLevelInfo(skillData.skill_1_ev, skillLvEv[1], 0),
                    new SkillLevelInfo(skillData.skill_2_ev, skillLvEv[2], 0),
                    new SkillLevelInfo(skillData.skill_1_rev, skillLvEv2[1], 0),
                    new SkillLevelInfo(skillData.skill_2_rev, skillLvEv2[2], 0)
                },
                new List<SkillLevelInfo> { new SkillLevelInfo(id, level, 0) });
        }

        public static UnitParameter CreateSummonUnitParameter(PCRCaculator.UnitData unitData,
            bool considerEquipmentAndBonus, SkillDefine.eSkillEvolutionType mainSkill1EvolutionType,
            SkillDefine.eSkillEvolutionType mainSkill2EvolutionType)
        {
            var rarityData = MainManager.Instance.UnitRarityDic[unitData.unitId];
            var parameter = CreateCharacterParameter(unitData, rarityData,
                new List<SkillLevelInfo>(), new List<SkillLevelInfo>(), new List<SkillLevelInfo>());
            UnitUtility.calcurateSkillLevelInfo(parameter, unitData.rank, unitData.level,
                considerEquipmentAndBonus, mainSkill1EvolutionType, mainSkill2EvolutionType, unitData.rarity >= 5);
            return parameter;
        }

        private static UnitParameter CreateCharacterParameter(PCRCaculator.UnitData unitData, UnitRarityData rarityData,
            List<SkillLevelInfo> unionBurst, List<SkillLevelInfo> mainSkills, List<SkillLevelInfo> exSkills,
            UnitSkillData conversion = null)
        {
            UnitSkillData skillData = rarityData.GetSkillData(unitData.rarity);
            UnitDetailData detailData = rarityData.detailData;
            var uniqueData = new UnitData(
                    unitData.unitId,
                    new DateTime(),
                    1,
                    unitData.rarity,
                    unitData.rarity,
                    unitData.level,
                    0,
                    ePromotionLevel.LEVEL_1,
                unionBurst, mainSkills, exSkills,
                new List<SkillLevelInfo>(), 0, 0);
            if (conversion != null)
                UnitUtility.SetConversionSkill(ref uniqueData, conversion, unitData);
            int connectRankLimit = unitData.connectRankLimit > 0
                ? unitData.connectRankLimit
                : ConnectRankTempData.Instance.GetDefaultConnectRankLimit(); // TODO may be 15 always
            uniqueData.ConnectRankLimit = connectRankLimit;
            uniqueData.ConnectRank = connectRankLimit > 0
                ? Math.Min(Math.Max(0, unitData.connectRank), connectRankLimit)
                : Math.Max(0, unitData.connectRank);

            return new UnitParameter(
                uniqueData,
                new UnitDataForView(),
                new MasterUnitData.UnitData(unitData.unitId, detailData.name, "?", unitData.unitId, 0, detailData.minrarity, detailData.motionType, detailData.seType,
                detailData.moveSpeed, detailData.searchAreaWidth, detailData.atkType, detailData.normalAtkCastTime, 0, 0, 0, 0, detailData.guildId),
                new MasterUnitSkillData.UnitSkillData(
                    unit_id: unitData.unitId,
                    union_burst: skillData.UB,
                    main_skill_1: skillData.skill_1,
                    main_skill_2: skillData.skill_2,
                    main_skill_3: skillData.skill_3,
                    main_skill_4: skillData.skill_4,
                    main_skill_5: skillData.skill_5,
                    main_skill_6: skillData.skill_6,
                    main_skill_7: skillData.skill_7,
                    main_skill_8: skillData.skill_8,
                    main_skill_9: skillData.skill_9,
                    main_skill_10: skillData.skill_10,
                    ex_skill_1: skillData.EXskill,
                    ex_skill_2: skillData.EXskill_2,
                    ex_skill_3: skillData.EXskill_3,
                    ex_skill_4: skillData.EXskill_4,
                    ex_skill_5: skillData.EXskill_5,
                    sp_skill_1: skillData.SPskill_1,
                    sp_skill_2: skillData.SPskill_2,
                    sp_skill_3: skillData.SPskill_3,
                    sp_skill_4: skillData.SPskill_4,
                    sp_skill_5: skillData.SPskill_5,
                    sp_skill_evolution_1:skillData.SPskill_1_ev,
                    sp_skill_revolution_1: skillData.SPskill_1_rev,
                    sp_skill_evolution_2:skillData.SPskill_2_ev,
                    sp_skill_revolution_2: skillData.SPskill_2_rev,
                    union_burst_evolution: skillData.UB_ev,
                    main_skill_evolution_1: skillData.skill_1_ev,
                    main_skill_revolution_1: skillData.skill_1_rev,
                    main_skill_evolution_2: skillData.skill_2_ev,
                    main_skill_revolution_2: skillData.skill_2_rev,
                    ex_skill_evolution_1: skillData.EXskill_ev,
                    sp_union_burst:skillData.SPUB)

                ) ;
        }
        public static UnitParameter CreateUnitParameter(EnemyData enemyData, GuildPlayerGroupData.LogBarrierType useLogBarrier)
        {
            List<SkillLevelInfo> mainSkillLevelInfo = new List<SkillLevelInfo>();
            List<SkillLevelInfo> exSkillLevelInfo = new List<SkillLevelInfo>();
            for(int i = 0; i < enemyData.main_skill_lvs.Count; i++)
            {
                mainSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.MainSkills[i], enemyData.main_skill_lvs[i], 0));
            }
            mainSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.main_skill_evolution_1, enemyData.unique_equipment_flag_1 >= 1 ? enemyData.main_skill_lvs[0] : 0, 0));

            mainSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.main_skill_evolution_2, enemyData.unique_equipment_flag_1 >= 2 ? enemyData.main_skill_lvs[1] : 0, 0));

            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_1, enemyData.ex_skill_lvs[0], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_2, enemyData.ex_skill_lvs[1], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_3, enemyData.ex_skill_lvs[2], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_4, enemyData.ex_skill_lvs[3], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_5, enemyData.ex_skill_lvs[4], 0));

            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_evolution_1, enemyData.ex_skill_lvs[0], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_evolution_2, enemyData.ex_skill_lvs[1], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_evolution_3, enemyData.ex_skill_lvs[2], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_evolution_4, enemyData.ex_skill_lvs[3], 0));
            exSkillLevelInfo.Add(new SkillLevelInfo(enemyData.skillData.raw_data.ex_skill_evolution_5, enemyData.ex_skill_lvs[4], 0));

            return new UnitParameter(
                new UnitData(
                    enemyData.unit_id,
                    new DateTime(),
                    1,
                    enemyData.rarity,
                    enemyData.rarity,
                    enemyData.level,
                    0,
                    ePromotionLevel.LEVEL_1,
                    new List<SkillLevelInfo> {
                        new SkillLevelInfo(enemyData.skillData.UB, enemyData.union_burst_level, 0),
                        new SkillLevelInfo(enemyData.skillData.raw_data.union_burst_evolution, enemyData.union_burst_level, 0)
                    },
                    mainSkillLevelInfo,
                    exSkillLevelInfo,
                    new List<SkillLevelInfo>(),
                    enemyData.resist_status_id,
                    enemyData.resist_variation_id
                ),
                new UnitDataForView(),
                new MasterUnitData.UnitData(enemyData.unit_id, enemyData.detailData.unit_name, "?", enemyData.detailData.prefab_id > 0 ? enemyData.detailData.prefab_id : enemyData.unit_id, 0, 1, enemyData.detailData.motion_type, enemyData.detailData.se_type,
                enemyData.detailData.move_speed, enemyData.detailData.search_area_width, enemyData.detailData.atk_type, enemyData.detailData.normal_atk_cast_time,
                VisualChangeFlag: enemyData.detailData.visual_change_flag),
                new MasterUnitSkillData.UnitSkillData(
                    unit_id: enemyData.unit_id,
                    union_burst: enemyData.skillData.UB,
                    main_skill_1: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[0], useLogBarrier),
                    main_skill_2: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[1], useLogBarrier),
                    main_skill_3: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[2], useLogBarrier),
                    main_skill_4: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[3], useLogBarrier),
                    main_skill_5: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[4], useLogBarrier),
                    main_skill_6: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[5], useLogBarrier),
                    main_skill_7: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[6], useLogBarrier),
                    main_skill_8: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[7], useLogBarrier),
                    main_skill_9: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[8], useLogBarrier),
                    main_skill_10: JudgeAndSetSkillByID(enemyData.skillData.MainSkills[9], useLogBarrier),
                    ex_skill_1: enemyData.skillData.raw_data.ex_skill_1,
                    ex_skill_2: enemyData.skillData.raw_data.ex_skill_2,
                    ex_skill_3: enemyData.skillData.raw_data.ex_skill_3,
                    ex_skill_4: enemyData.skillData.raw_data.ex_skill_4,
                    ex_skill_5: enemyData.skillData.raw_data.ex_skill_5,
                    sp_skill_1: enemyData.skillData.raw_data.sp_skill_1,
                    sp_skill_2: enemyData.skillData.raw_data.sp_skill_2,
                    sp_skill_3: enemyData.skillData.raw_data.sp_skill_3,
                    sp_skill_4: enemyData.skillData.raw_data.sp_skill_4,
                    sp_skill_5: enemyData.skillData.raw_data.sp_skill_5,
                    sp_skill_evolution_1: enemyData.skillData.raw_data.sp_skill_evolution_1,
                    sp_skill_revolution_1: enemyData.skillData.raw_data.sp_skill_revolution_1,
                    sp_skill_evolution_2: enemyData.skillData.raw_data.sp_skill_evolution_2,
                    sp_skill_revolution_2: enemyData.skillData.raw_data.sp_skill_revolution_2,
                    union_burst_evolution: enemyData.skillData.raw_data.union_burst_evolution,
                    main_skill_evolution_1: enemyData.skillData.raw_data.main_skill_evolution_1,
                    main_skill_revolution_1: enemyData.skillData.raw_data.main_skill_revolution_1,
                    main_skill_evolution_2: enemyData.skillData.raw_data.main_skill_evolution_2,
                    main_skill_revolution_2: enemyData.skillData.raw_data.main_skill_revolution_2,
                    ex_skill_evolution_1: enemyData.skillData.raw_data.ex_skill_evolution_1,
                    sp_union_burst: enemyData.skillData.raw_data.sp_union_burst)
                , enemyData);
        }
        private static int JudgeAndSetSkillByID(int skillid, GuildPlayerGroupData.LogBarrierType enableLogBarrier)
        {
            if (skillid == 0 || enableLogBarrier != GuildPlayerGroupData.LogBarrierType.NoBarrier)
                return skillid;
            var skillData = MainManager.Instance.SkillDataDic[skillid];
            foreach(int actionid in skillData.skillactions)
            {
                if (actionid > 0)
                {
                    var actionData = MainManager.Instance.SkillActionDic[actionid];
                    if (actionData.type == 73)
                        return 0;
                }
            }
            return skillid;
        }

    }
    [Serializable]
    public class UnitCtrlData
    {
        public int unitid;
        public float ShowTitleDelay = 0.5f;
        public float UnitAppearDelay = 3f;
        public float BossAppearDelay = 0.8f;
        public float BattleCameraSize = 1f;
        public float Scale = 1.35f;
        public float BossDeltaX;
        public float BossDeltaY;
        public float AllUnitCenter;
        public float BossBodyWidthOffset;
        public string SummonTargetAttachmentName = "";
        public string SummonAppliedAttachmentName = "";
        public bool IsGameStartDepthBack;
        public bool BossSortIsBack;
        public bool DisableFlash;
        public bool IsForceLeftDir;
        public List<PartsData> BossPartsList = new List<PartsData>();
        public bool UseTargetCursorOver;


        public UnitCtrlData() { }
        public UnitCtrlData(int unitid, float showTitleDelay, float unitAppearDelay, float bossAppearDelay, float battleCameraSize, float scale, float bossDeltaX, float bossDeltaY, float allUnitCenter, float bossBodyWidthOffset, string summonTargetAttachmentName, string summonAppliedAttachmentName, bool isGameStartDepthBack, bool bossSortIsBack, bool disableFlash, bool isForceLeftDir, List<PartsData> bossPartsList, bool useTargetCursorOver)
        {
            this.unitid = unitid;
            ShowTitleDelay = showTitleDelay;
            UnitAppearDelay = unitAppearDelay;
            BossAppearDelay = bossAppearDelay;
            BattleCameraSize = battleCameraSize;
            Scale = scale;
            BossDeltaX = bossDeltaX;
            BossDeltaY = bossDeltaY;
            AllUnitCenter = allUnitCenter;
            BossBodyWidthOffset = bossBodyWidthOffset;
            SummonTargetAttachmentName = summonTargetAttachmentName;
            SummonAppliedAttachmentName = summonAppliedAttachmentName;
            IsGameStartDepthBack = isGameStartDepthBack;
            BossSortIsBack = bossSortIsBack;
            DisableFlash = disableFlash;
            IsForceLeftDir = isForceLeftDir;
            BossPartsList = bossPartsList;
            UseTargetCursorOver = useTargetCursorOver;
        }
    }


}
