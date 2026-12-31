using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cute;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.Battle;
using PCRCaculator.Guild;
using Spine;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Elements
{
    public partial class UnitActionController : MonoBehaviour, ISingletonField
    {
        new public FixedTransformMonoBehavior.FixedTransform transform;
        public ActionParameterOnPrefabDetail AttackDetail;
        public bool UseDefaultDelay = true;
        public Skill Attack;
        public List<Skill> UnionBurstList;
        public List<Skill> MainSkillList;
        public List<Skill> SpecialSkillList;
        public List<Skill> SpecialSkillEvolutionList;
        public List<Skill> UnionBurstEvolutionList;
        public List<Skill> MainSkillEvolutionList;
        public List<Skill> SubUnionBurstList;
        public List<Skill> MainSkillRevolutionList;
        public List<Skill> SpecialSkillRevolutionList;

        public Skill Annihilation;
#if ENABLE_THREADING
        private BattleManager staticBattleManager;
#else
        //private static Yggdrasil<UnitActionController> staticSingletonTree;
        private static BattleManager staticBattleManager;
#endif

        private IBattleCameraEffectForUnitActionController battleCameraEffect;
        //private static BMIOELFOCPE staticBattleCameraEffect;
#if ENABLE_THREADING
        private BattleEffectPoolInterface staticBattleEffectPool;
#else
        private static BattleEffectPoolInterface staticBattleEffectPool;
#endif
        //private static JFJNEHKINFI staticBattleTimeScale;
        public const long ACTION_ID_OFFSET = 100;
        private const int ACTION_ID_OFFSET_FOR_CHARA_ID = 10000;
        private const int DEFAULT_MOTION_NUMBER = 0;
        private const int LOOP_MOTION_NUMBER = 1;
        private const int FIRST_TARGET_INDEX = 0;

        public UnitCtrl Owner { get; set; }

        public bool Skill1IsChargeTime { set; get; }

        public bool Skill1Charging { set; get; }
        public bool StopModeChangeEndEffectCalled
        {
            get;
            set;
        }

        public bool DisableUBByModeChange { set; get; }

        public bool ModeChanging { get; set; }

        public bool IsCancelModeChangeByTrigger { get; set; }

        public bool MoveEnd { get; set; }

        public Dictionary<int, Skill> skillDictionary { get; private set; }

        public bool ContinuousActionEndDone { get; set; }

        private bool isUnionBurstOnlyOwner { get; set; }

        private bool updateBranchMotionRunning { get; set; }

        private BattleManager battleManager => staticBattleManager;

        //private JFJNEHKINFI battleTimeScale => UnitstaticBattleTimeScale;
        public bool GetIsSkillPrincessForm(int _skillId) => skillDictionary[_skillId].IsPrincessForm;

        //private BMIOELFOCPE battleCameraEffect => UnitstaticBattleCameraEffect;

        private BattleEffectPoolInterface battleEffectPool => staticBattleEffectPool;

        public List<PrincessSkillMovieData> GetPrincessFormMovieData(int _skillId) => skillDictionary[_skillId].PrincessSkillMovieDataList;

        private void OnDestroy()
        {
            AttackDetail = null;
            Attack = null;
            UnionBurstList = null;
            MainSkillList = null;
            SpecialSkillList = null;
            SpecialSkillEvolutionList = null;
            MainSkillRevolutionList = null;
            SpecialSkillRevolutionList = null;
            Owner = null;
            skillDictionary = null;
        }

        public void Initialize(
          UnitCtrl _owner,
          UnitParameter _unitParameter,
          bool _initializeAttackOnly = false,
          UnitCtrl _seOwner = null)
        {
            /*if (UnitstaticSingletonTree == null)
            {
              UnitstaticSingletonTree = this.CreateSingletonTree<UnitActionController>();
              UnitstaticBattleManager = (GHPNJFDPICH) UnitstaticSingletonTree.Get<BattleManager>();
              UnitstaticBattleCameraEffect = (BMIOELFOCPE) UnitstaticSingletonTree.Get<CMMLKFHCEPD>();
              UnitstaticBattleEffectPool = (BattleEffectPoolInterface) UnitstaticSingletonTree.Get<BattleEffectPool>();
              UnitstaticBattleTimeScale = (JFJNEHKINFI) UnitstaticSingletonTree.Get<BattleSpeedManager>();
            }*/

            staticBattleManager = BattleManager.Instance;
            staticBattleEffectPool = BattleManager.Instance.battleEffectPool;
            battleCameraEffect = BattleManager.Instance.battleCameraEffect;
            Owner = _owner;
            transform = _owner.transform;
            //MyGameCtrl.ResetSkillEffects(this);
            skillDictionary = new Dictionary<int, Skill>();
            Attack.AnimId = eSpineCharacterAnimeId.ATTACK;
            Attack.WeaponType = _initializeAttackOnly ? _seOwner.WeaponSeType : Owner.WeaponSeType;
            Attack.skillAreaWidth = Owner.SearchAreaSize;
            Attack.SkillId = 1;
            Attack.SkillName = "普攻";
            AttackAction attackAction = new AttackAction();
            attackAction.Initialize();
            attackAction.TargetAssignment = eTargetAssignment.OTHER_SIDE;
            attackAction.TargetSort = PriorityPattern.NEAR;
            attackAction.TargetNth = 0;
            attackAction.TargetNum = 1;
            attackAction.TargetWidth = Owner.SearchAreaSize;
            attackAction.Direction = DirectionType.FRONT;
            attackAction.ActionType = eActionType.ATTACK;
            attackAction.Value = new ValueDictionary();
            attackAction.Value.Add(eValueNumber.VALUE_1, 0.0);
            attackAction.Value.Add(eValueNumber.VALUE_3, 1.0);
            attackAction.ActionDetail1 = _owner.AtkType;
            float num = 0.0f;
            if (UseDefaultDelay && BattleDefine.WEAPON_HIT_DELAY_DIC.TryGetValue(_initializeAttackOnly ? _seOwner.WeaponMotionType : Owner.WeaponMotionType, out num))
            {
                attackAction.ActionExecTimeList = new List<ActionExecTime>
                {
                    new ActionExecTime
                    {
                        Weight = 1f,
                        DamageNumType = eDamageEffectType.NORMAL
                    }
                };
                attackAction.ExecTime = new float[1] { num };
                attackAction.ActionWeightSum = 1f;
            }
            else
            {
                ActionParameterOnPrefabDetail attackDetail = AttackDetail;
                attackDetail.ExecTime = new List<ActionExecTime>(attackDetail.ExecTimeForPrefab);
                int index1 = 0;
                for (int count = attackDetail.ExecTimeCombo.Count; index1 < count; ++index1)
                {
                    ActionExecTimeCombo actionExecTimeCombo = attackDetail.ExecTimeCombo[index1];
                    for (int index2 = 0; index2 < actionExecTimeCombo.Count; ++index2)
                    {
                        switch (actionExecTimeCombo.InterporationType)
                        {
                            case eComboInterporationType.LINEAR:
                                attackDetail.ExecTime.Add(new ActionExecTime
                                {
                                    Time = actionExecTimeCombo.StartTime + index2 * actionExecTimeCombo.OffsetTime,
                                    DamageNumType = eDamageEffectType.COMBO
                                });
                                break;
                            case eComboInterporationType.CURVE:
                                attackDetail.ExecTime.Add(new ActionExecTime
                                {
                                    Time = actionExecTimeCombo.StartTime + actionExecTimeCombo.Curve.Evaluate(index2 / (float)actionExecTimeCombo.Count) * actionExecTimeCombo.Count * actionExecTimeCombo.OffsetTime,
                                    DamageNumType = eDamageEffectType.COMBO
                                });
                                break;
                        }
                    }
                }
                attackDetail.ExecTime.Sort((a, b) => a.Time.CompareTo(b.Time));
                attackAction.ActionExecTimeList = attackDetail.ExecTime;
                attackAction.ExecTime = new float[attackDetail.ExecTime.Count];
                for (int index2 = 0; index2 < attackDetail.ExecTime.Count; ++index2)
                {
                    attackAction.ActionWeightSum += attackDetail.ExecTime[index2].Weight;
                    attackAction.ExecTime[index2] = attackDetail.ExecTime[index2].Time;
                }
            }
            attackAction.ActionChildrenIndexes = new List<int>();
            attackAction.ActionId = UnitUtility.GetCharaId(_owner.UnitId) * 10000;
            attackAction.TargetList = new List<BasePartsData>();
            Attack.ActionParameters = new List<ActionParameter>();
            Attack.ActionParameters.Add(attackAction);
            skillDictionary.Add(1, Attack);
            dependActionSolve(Attack);
            ExecActionOnStart(Attack);
            if (_initializeAttackOnly)
                return;
            MasterUnitSkillData.UnitSkillData skillData = _unitParameter.SkillData;
            if (UnionBurstList.Count != 0)
            {
                List<int> unionBurstIds = skillData.UnionBurstIds;
                skillDictionary.Add(unionBurstIds[0], UnionBurstList[0]);
                isUnionBurstOnlyOwner = (uint)unionBurstIds[0] > 0U;
                UnionBurstList[0].SkillNum = 0;
            }
            if (UnionBurstEvolutionList.Count != 0)
            {
                skillDictionary.Add(skillData.UnionBurstEvolutionIds[0], UnionBurstEvolutionList[0]);
                UnionBurstEvolutionList[0].SkillNum = 0;
            }
            List<int> mainSkillIds = skillData.MainSkillIds;
            int index3 = 0;
            for (int count = mainSkillIds.Count; index3 < count; ++index3)
            {
                if (mainSkillIds[index3] != 0)
                {
                    if (MainSkillList.Count > index3)
                    {
                        MainSkillList[index3].SkillNum = index3 + 1;
                        skillDictionary.Add(mainSkillIds[index3], MainSkillList[index3]);
                    }
                    else if (index3 == MainSkillList.Count)
                    {
                        skillDictionary.Add(mainSkillIds[index3], Attack);

                        Debug.LogError("角色" + Owner.UnitId + "的技能" + mainSkillIds[index3] + "错误！");
                    }
                }
            }
            List<int> skillEvolutionIds1 = skillData.MainSkillEvolutionIds;
            for (int index1 = 0; index1 < skillEvolutionIds1.Count; ++index1)
            {
                if (skillEvolutionIds1[index1] != 0 && index1 < MainSkillEvolutionList.Count)
                {
                    MainSkillEvolutionList[index1].SkillNum = index1 + 1;
                    skillDictionary.Add(skillEvolutionIds1[index1], MainSkillEvolutionList[index1]);
                }
            }
            List<int> mainSkillRevolutionIds = skillData.MainSkillRevolutionIdList;
            for (int index1 = 0; index1 < mainSkillRevolutionIds.Count; ++index1)
            {
                if (MainSkillRevolutionList != null && index1 < MainSkillRevolutionList.Count)
                {
                    MainSkillRevolutionList[index1].SkillNum = index1 + 1;
                    skillDictionary.Add(mainSkillRevolutionIds[index1], MainSkillRevolutionList[index1]);
                }
            }
            List<int> spSkillIds = skillData.SpSkillIds;
            int index4 = 0;
            for (int count = spSkillIds.Count; index4 < count && spSkillIds[index4] != 0; ++index4)
            {
                SpecialSkillList[index4].SkillNum = index4 + 1;
                skillDictionary.Add(spSkillIds[index4], SpecialSkillList[index4]);
            }
            List<int> skillEvolutionIds2 = skillData.SpSkillEvolutionIds;
            for (int index1 = 0; index1 < skillEvolutionIds2.Count; ++index1)
            {
                int key = skillEvolutionIds2[index1];
                if (key != 0)
                {
                    SpecialSkillEvolutionList[index1].SkillNum = index1 + 1;
                    skillDictionary.Add(key, SpecialSkillEvolutionList[index1]);
                }
                else
                    break;
            }
            List<int> spSkillRevolutionIds = skillData.SpecialSkillRevolutionIdList;
            for (int index1 = 0; index1 < spSkillRevolutionIds.Count; ++index1)
            {
                int key = spSkillRevolutionIds[index1];
                if (key != 0)
                {
                    SpecialSkillRevolutionList[index1].SkillNum = index1 + 1;
                    skillDictionary.Add(key, SpecialSkillRevolutionList[index1]);
                }
                else
                    break;
            }
            List<int> subUnionBurstIds = skillData.SubUnionBurstIds;
            for (int num3 = 0; num3 < subUnionBurstIds.Count; num3++)
            {
                int num4 = subUnionBurstIds[num3];
                if (num4 == 0)
                {
                    break;
                }
                SubUnionBurstList[num3].SkillNum = num3;
                skillDictionary.Add(num4, SubUnionBurstList[num3]);
                Owner.SkillLevels[num4] = Owner.Level;
            }
            Dictionary<int, int> dictionary = new Dictionary<int, int>();
            foreach (KeyValuePair<int, Skill> skill in skillDictionary)
            {
                Skill _skill = skill.Value;
                int key = skill.Key;
                switch (key)
                {
                    case 0:
                    case 1:
                        continue;
                    default:
                        int lv = Owner.SkillLevels[key];
                        if (lv != 0)
                        {
                            SkillData data = MainManager.Instance.SkillDataDic[key];
                            MasterSkillData.SkillData _skillParameter = new MasterSkillData.SkillData(data);
                            try
                            {
                                setSkillParameter(_skill, _skillParameter);
                                _skill.SetLevel(lv);
                                List<MasterUnitSkillDataRf.UnitSkillDataRf> list = MainManager.Instance.MasterUnitSkillDataRf.GetListWithSkillId(key).OrderBy((Func<MasterUnitSkillDataRf.UnitSkillDataRf, int>)((MasterUnitSkillDataRf.UnitSkillDataRf e) => e.min_lv)).ToList();
                                for (int num6 = 0; num6 < list.Count; num6++)
                                {
                                    MasterUnitSkillDataRf.UnitSkillDataRf unitSkillDataRf = list[num6];
                                    if (lv < (int)unitSkillDataRf.min_lv)
                                    {
                                        if (num6 != 0)
                                        {
                                            dictionary.Add(_skill.SkillId, num6 - 1);
                                        }
                                        break;
                                    }
                                    if (list.Count == num6 + 1)
                                    {
                                        dictionary.Add(_skill.SkillId, num6);
                                    }
                                }

                            }
                            catch (Exception e)
                            {
                                Debug.LogError(e);
                                MainManager.Instance.WindowMessage($"技能: {_skill.SkillName}({_skill.SkillId})含有超前动作，已被重置为普攻");
                                Owner.SkillLevels[key] = 0;
                            }
                        }
                        continue;
                }
            }
            if (!MainManager.Instance.Enemy_ignore_skill_rf.Contains(Owner.UnitId))//ManagerSingleton<MasterDataManager>.Instance.masterEnemyIgnoreSkillRf.Get(Owner.UnitId) == null)
            {
                foreach (KeyValuePair<int, int> item2 in dictionary)
                {
                    skillDictionary[item2.Key] = skillDictionary[item2.Key].OverrideSkillList[item2.Value];
                }
            }
            if (UnionBurstList.Count != 0)
                setCutInSkipTimeForPrincessForm(skillData.UnionBurstIds[0]);
            if (UnionBurstEvolutionList.Count == 0)
                return;
            setCutInSkipTimeForPrincessForm(skillData.UnionBurstEvolutionIds[0]);
        }

        private void setSkillParameter(Skill _skill, MasterSkillData.SkillData _skillParameter,int _parentSkillId = -1)
        {
            Dictionary<eActionType, int> actionCounter = new Dictionary<eActionType, int>(new eActionType_DictComparer());
            _skill.ActionParameters = new List<ActionParameter>();
            if (_skillParameter == null)
                return;
            if (_skillParameter.SkillId == Owner.UnionBurstSkillId)
            {
                //eUbResponceVoiceType responceVoiceType = eUbResponceVoiceType.APPLOUD;
                //if (!SkillDefine.UbResponceVoiceDictionary.TryGetValue((int) _skillParameter.icon_type, out responceVoiceType))
                //  responceVoiceType = eUbResponceVoiceType.APPLOUD;
                //this.Owner.UbResponceVoiceType = responceVoiceType;
            }
            if (_parentSkillId != -1)
            {
                _skill.SkillId = _parentSkillId;
            }
            else
            {
                _skill.SkillId = _skillParameter.SkillId;
            }
            _skill.skillAreaWidth = _skillParameter.skill_area_width == 0 ? Owner.SearchAreaSize : _skillParameter.skill_area_width;
            for (int index = 0; index < _skillParameter.ActionDataList.Count; ++index)
            {
                MasterSkillAction.SkillAction actionData = _skillParameter.ActionDataList[index];
                var baseActionType = (eActionType)actionData.action_type;
                createActionValue(_skillParameter, resolveSkillAction(actionData), baseActionType, _skill, actionCounter);
            }
            _skill.CastTime = (float)(double)_skillParameter.skill_cast_time;
            _skill.UnionBurstCoolDownTime = (float)(double)_skillParameter.boss_ub_cool_time;
            _skill.SkillName = _skillParameter.Name;
            //add scripts
            if (MainManager.Instance.SkillNameAndDescribe_cn.TryGetValue(_skill.SkillId, out string[] names))
            {
                _skill.SkillName = names[0];
            }
            switch (_skill.SkillMotionType)
            {
                case SkillMotionType.DEFAULT:
                    _skill.AnimId = Owner.animeIdDictionary[_skill.SkillId];
                    break;
                case SkillMotionType.AWAKE:
                    _skill.AnimId = eSpineCharacterAnimeId.AWAKE;
                    break;
                case SkillMotionType.ATTACK:
                    _skill.AnimId = eSpineCharacterAnimeId.ATTACK;
                    break;
                case SkillMotionType.EVOLUTION:
                    _skill.AnimId = eSpineCharacterAnimeId.SKILL_EVOLUTION;
                    break;
                case SkillMotionType.SP_EVOLUTION:
                    _skill.AnimId = eSpineCharacterAnimeId.SPECIAL_SKILL_EVOLUTION;
                    break;
            }
            dependActionSolve(_skill);
            initializeAction(_skill);
            /*foreach (NormalSkillEffect skillEffect in _skill.SkillEffects)
            {
                if (!((UnityEngine.Object)skillEffect.PrefabLeft == (UnityEngine.Object)null) && !((UnityEngine.Object)skillEffect.Prefab == (UnityEngine.Object)null) && (bool)(UnityEngine.Object)skillEffect.PrefabLeft.GetComponentInChildren<MeshRenderer>())
                {
                    SkillEffectCtrl left = this.battleEffectPool.GetEffect(skillEffect.PrefabLeft);
                    left.SetTimeToDie(true);
                    left.IsPlaying = false;
                    //left.transform.parent = ExceptNGUIRoot.Transform;
                    left.transform.SetParent(ExceptNGUIRoot.Transform,false);
                    this.Timer((System.Action)(() => left.gameObject.SetActive(false)));
                    SkillEffectCtrl right = this.battleEffectPool.GetEffect(skillEffect.Prefab);
                    right.SetTimeToDie(true);
                    right.IsPlaying = false;
                    //right.transform.parent = ExceptNGUIRoot.Transform;
                    right.transform.SetParent(ExceptNGUIRoot.Transform,false);
                    this.Timer((System.Action)(() => right.gameObject.SetActive(false)));
                }
            }*/
            List<MasterUnitSkillDataRf.UnitSkillDataRf> listWithSkillId = MainManager.Instance.MasterUnitSkillDataRf.GetListWithSkillId(_skillParameter.SkillId);

            for (int j = 0; j < _skill.OverrideSkillList.Count; j++)
            {
                if (listWithSkillId.Count > j)
                {
                    _skill.OverrideSkillList[j].SkillNum = _skill.SkillNum;
                    SkillData data = MainManager.Instance.SkillDataDic[listWithSkillId[j].rf_skill_id];
                    MasterSkillData.SkillData temp0 = new MasterSkillData.SkillData(data);

                    setSkillParameter(_skill.OverrideSkillList[j], temp0, _skillParameter.SkillId);
                    _skill.OverrideSkillList[j].SetLevel(Owner.SkillLevels[_skillParameter.SkillId]);
                }
            }
        }

        public Skill CreateLabyrinthRelicSkill(int skillId, int level)
        {
            var manager = MainManager.Instance;
            if (manager == null || !manager.SkillDataDic.TryGetValue(skillId, out var data))
            {
                Debug.LogError($"遗物技能{skillId}不存在");
                return null;
            }

            var skill = new Skill();
            var skillParameter = new MasterSkillData.SkillData(data);
            skill.SkillId = skillParameter.SkillId;
            foreach (var actionData in skillParameter.ActionDataList)
                skill.ActionParameters.Add(createLabyrinthRelicActionParameter(actionData));

            dependActionSolve(skill);
            initializeAction(skill);
            ExecActionOnStart(skill);
            skill.SetLevel(level);
            return skill;
        }

        private ActionParameter createLabyrinthRelicActionParameter(MasterSkillAction.SkillAction actionParam)
        {
            if (!SkillDefine.SkillActionTypeDictionary.ContainsKey((eActionType)actionParam.action_type))
                throw new Exception($"动作{actionParam.action_id}类型{actionParam.action_type}未实现");

            var actionParameter = Activator.CreateInstance(SkillDefine.SkillActionTypeDictionary[(eActionType)actionParam.action_type]) as ActionParameter;
            actionParameter.TargetSort = (PriorityPattern)actionParam.target_type;
            actionParameter.TargetNth = actionParam.target_number;
            actionParameter.TargetNum = actionParam.target_count;
            actionParameter.TargetWidth = actionParam.target_range <= 0 ? Owner.SearchAreaSize : actionParam.target_range;
            actionParameter.ActionType = (eActionType)actionParam.action_type;
            actionParameter.ActionDetail1 = actionParam.action_detail_1;
            actionParameter.ActionDetail2 = actionParam.action_detail_2;
            actionParameter.ActionDetail3 = actionParam.action_detail_3;
            actionParameter.Value = new ValueDictionary();
            actionParameter.Value.Add(eValueNumber.VALUE_1, actionParam.action_value_1);
            actionParameter.Value.Add(eValueNumber.VALUE_2, actionParam.action_value_2);
            actionParameter.Value.Add(eValueNumber.VALUE_3, actionParam.action_value_3);
            actionParameter.Value.Add(eValueNumber.VALUE_4, actionParam.action_value_4);
            actionParameter.Value.Add(eValueNumber.VALUE_5, actionParam.action_value_5);
            actionParameter.Value.Add(eValueNumber.VALUE_6, actionParam.action_value_6);
            actionParameter.Value.Add(eValueNumber.VALUE_7, actionParam.action_value_7);
            actionParameter.MasterData = actionParam;

            actionParameter.ActionEffectList = new List<NormalSkillEffect>();
            actionParameter.ExecTime = GetLabyrinthRelicActionExecTimes(actionParam.action_id);
            int count = actionParameter.ExecTime.Length;
            actionParameter.ActionWeightSum = (double)count;
            actionParameter.ActionExecTimeList = Enumerable.Repeat(new ActionExecTime(), count).ToList();
            actionParameter.ActionSubEffectList = new List<NormalSkillEffect>();
            actionParameter.DepenedActionId = actionParam.DependActionId;
            actionParameter.ActionId = actionParam.action_id;
            actionParameter.TargetList = new List<BasePartsData>();
            actionParameter.ActionChildrenIndexes = new List<int>();
            actionParameter.TargetAssignment = (eTargetAssignment)actionParam.target_assignment;
            actionParameter.Direction = (DirectionType)actionParam.target_area;
            return actionParameter;
        }

        private static float[] GetLabyrinthRelicActionExecTimes(int actionId)
        {
            var actionExecTimeDictionary = MainManager.Instance?.RelicActionExecTimeDic;
            if (actionExecTimeDictionary != null &&
                actionExecTimeDictionary.TryGetValue(actionId, out var execTimes) &&
                execTimes != null)
            {
                return execTimes.Select(x => (float)x.exec_time).ToArray();
            }

            return Array.Empty<float>();
        }

        private void dependActionSolve(Skill skill)
        {
            for (int index1 = 0; index1 < skill.ActionParameters.Count; ++index1)
            {
                if (skill.ActionParameters[index1].DepenedActionId != 0)
                {
                    int index2 = 0;
                    for (int count = skill.ActionParameters.Count; index2 < count; ++index2)
                    {
                        ActionParameter actionParameter = skill.ActionParameters[index2];
                        if (skill.ActionParameters[index1].DepenedActionId == actionParameter.ActionId)
                            actionParameter.ActionChildrenIndexes.Add(index1);
                    }
                }
            }
            skill.HasParentIndexes = new List<int>();
            int index3 = 0;
            for (int count1 = skill.ActionParameters.Count; index3 < count1; ++index3)
            {
                ActionParameter actionParameter = skill.ActionParameters[index3];
                skill.HasParentIndexes = skill.HasParentIndexes.Union(actionParameter.ActionChildrenIndexes).ToList();
                if (actionParameter.ActionType == eActionType.REFLEXIVE)
                {
                    int index1 = 0;
                    for (int count2 = actionParameter.ActionChildrenIndexes.Count; index1 < count2; ++index1)
                        skill.ActionParameters[actionParameter.ActionChildrenIndexes[index1]].ReferencedByReflection = true;
                }
            }
            UpdateEffectRunTimeData(skill, skill.SkillEffects);
            foreach (var effect in skill.SkillEffects)
            {
                if (effect.Prefab != null)
                    effect.IgnoreUbSkip = effect.Prefab.GetComponent<IgnoreUbSkipEffect>() != null;
            }
        }

        public void UpdateEffectRunTimeData(
          Skill _skill,
          List<NormalSkillEffect> _skillList,
          bool _resetflag = true)
        {
            if (_resetflag)
            {
                int index = 0;
                for (int count = _skill.ActionParameters.Count; index < count; ++index)
                    _skill.ActionParameters[index].ReferencedByEffect = false;
            }
            int index1 = 0;
            for (int count = _skillList.Count; index1 < count; ++index1)
            {
                NormalSkillEffect effect = _skillList[index1];
                effect.TargetAction = _skill.ActionParameters.Find(e => e.ActionId == effect.TargetActionId || (e.ActionId - 1000) == effect.TargetActionId);
                if (effect.TargetAction == null)
                    effect.TargetAction = _skill.ActionParameters[0];
                UpdateEffectRunTimeData(_skill, effect.FireArmEndEffects, false);
                switch (effect.EffectBehavior)
                {
                    case eEffectBehavior.FIREARM:
                    case eEffectBehavior.SERIES:
                    case eEffectBehavior.SERIES_FIREARM:
                        if (_skill.SkillId == 1)
                        {
                            effect.FireAction = _skill.ActionParameters[0];
                            effect.FireAction.ReferencedByEffect = true;
                            break;
                        }
                        if (effect.FireActionId != -1)
                        {
                            effect.FireAction = _skill.ActionParameters.Find(e => e.ActionId == effect.FireActionId || (e.ActionId - 1000) == effect.FireActionId);
                            if (effect.FireAction != null)
                                effect.FireAction.ReferencedByEffect = true;
                        }
                        break;
                }
            }
        }

        public void ExecActionOnStart(Skill _skill)
        {
            for (int index = 0; index < _skill.ActionParameters.Count; ++index)
            {
                ActionParameter actionParameter = _skill.ActionParameters[index];
                if (actionParameter is AttackActionBase)
                    _skill.HasAttack = true;
                actionParameter.ExecActionOnStart(_skill, Owner, this);
            }
            for (int index = 0; index < _skill.SkillEffects.Count; ++index)
            {
                _skill.SkillEffects[index].AlreadyFireArmExecedData = new Dictionary<UnitCtrl, bool>();
                _skill.SkillEffects[index].AlreadyFireArmExecedKeys = new List<UnitCtrl>();
            }
            _skill.DamagedPartsList.Clear();
        }

        private void execActionOnWaveStart(Skill _skill)
        {
            for (int index = 0; index < _skill.ActionParameters.Count; ++index)
                _skill.ActionParameters[index].ExecActionOnWaveStart(_skill, Owner, this);
        }

        private void initializeAction(Skill _skill)
        {
            for (int index = 0; index < _skill.ActionParameters.Count; ++index)
                _skill.ActionParameters[index].Initialize(Owner);
        }
        private void actionStartFirstProcess(Skill _skill, out bool _hasNoTarget, bool _resetActionTriggerOnly, bool _resetCancel = true)
        {
            //IL_0064: Unknown result type (might be due to invalid IL or missing references)
            //IL_017a: Unknown result type (might be due to invalid IL or missing references)
            //IL_019b: Unknown result type (might be due to invalid IL or missing references)
            //IL_01d7: Unknown result type (might be due to invalid IL or missing references)
            //IL_0206: Unknown result type (might be due to invalid IL or missing references)
            //IL_020b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0210: Unknown result type (might be due to invalid IL or missing references)
            //IL_022f: Unknown result type (might be due to invalid IL or missing references)
            //IL_0234: Unknown result type (might be due to invalid IL or missing references)
            //IL_023d: Unknown result type (might be due to invalid IL or missing references)
            //IL_0242: Unknown result type (might be due to invalid IL or missing references)
            //IL_0286: Unknown result type (might be due to invalid IL or missing references)
            //IL_028b: Unknown result type (might be due to invalid IL or missing references)
            //IL_02c8: Unknown result type (might be due to invalid IL or missing references)
            if (_skill.UnionBurstCoolDownTime > 0f)
            {
                Owner.UnionBurstCoolDownTime = _skill.UnionBurstCoolDownTime;
            }
            _skill.DefeatEnemyCount = 0;
            _skill.DefeatByThisSkill = false;
            _skill.AlreadyAddAttackSelfSeal = false;
            _skill.AlreadyExexActionByHit = false;
            _skill.AlreadyAddAttackSealForAllEnemy = false;
            _skill.LifeSteal = 0;
            if (_resetCancel)
                _skill.Cancel = false;
            _skill.EffectBranchId = 0;
            _skill.LoopEffectAlreadyDone = false;
            ContinuousActionEndDone = false;
            _skill.OwnerReturnPosition = transform.localPosition;
            _skill.CountBlind = false;
            _skill.AbsorberValue = battleManager.AbsorberValue;
            if (_skill.HasAttack && _skill.IsLifeStealEnabled)
            {
                for (int num = Owner.LifeStealQueueList.Count - 1; num >= 0; num--)
                {
                    _skill.LifeSteal += Owner.LifeStealQueueList[num].Dequeue();
                    if (Owner.LifeStealQueueList[num].Count == 0)
                    {
                        Owner.LifeStealQueueList.RemoveAt(num);
                        Owner.OnChangeState.Call(Owner, eStateIconType.BUFF_ADD_LIFE_STEAL, false);
                    }
                }
            }
            _hasNoTarget = true;
            for (int i = 0; i < _skill.ActionParameters.Count; i++)
            {
                ActionParameter actionParameter = _skill.ActionParameters[i];

                if (_resetActionTriggerOnly && !actionParameter.NoDelayExecByTriggerOnly)
                {
                    continue;
                }
                actionParameter.IdOffsetDictionary = new Dictionary<BasePartsData, long>();
                actionParameter.CancelByIfForAll = false;
                actionParameter.AdditionalValue = null;
                actionParameter.MultipleValue = null;
                actionParameter.DivideValue = null;
                actionParameter.UsedChargeEnergyByReceiveDamage.Clear();
                if (actionParameter.ReferencedByReflection)
                {
                    continue;
                }
                if (!actionParameter.IsSearchAndSorted)
                {
                    searchAndSortTarget(_skill, actionParameter, transform.position);
                }
                actionParameter.IsSearchAndSorted = false;
                if (actionParameter.ActionType == eActionType.REFLEXIVE)
                {
                    Vector3 basePosition = default(Vector3);
                    bool considerBodyWidth = true;
                    float position = 0f;
                    bool flightTarget = false;
                    switch (actionParameter.ActionDetail1)
                    {
                        case 2:
                            basePosition = transform.position + new Vector3((float)((float)((!Owner.IsLeftDir) ? 1 : (-1)) * actionParameter.Value[eValueNumber.VALUE_1] / 540f), 0f);
                            break;
                        case 1:
                            if (actionParameter.TargetList.Count == 0)
                            {
                                clearChildrenTarget(actionParameter, _skill);
                                continue;
                            }
                            basePosition = actionParameter.TargetList[0].GetPosition();
                            flightTarget = actionParameter.TargetList[0].Owner.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT);
                            break;
                        case 3:
                            basePosition = transform.position;
                            position = (float)((Owner.IsLeftDir ? (-1f) : 1f) * actionParameter.Value[eValueNumber.VALUE_1]);
                            break;
                        case 4:
                            if (actionParameter.TargetList.Count == 0)
                            {
                                clearChildrenTarget(actionParameter, _skill);
                                continue;
                            }
                            basePosition = actionParameter.TargetList[0].GetPosition();
                            flightTarget = actionParameter.TargetList[0].Owner.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT);
                            considerBodyWidth = false;
                            break;
                    }
                    int j = 0;
                    for (int count = actionParameter.ActionChildrenIndexes.Count; j < count; j++)
                    {
                        ActionParameter actionParameter2 = _skill.ActionParameters[actionParameter.ActionChildrenIndexes[j]];
                        actionParameter2.Position = position;
                        actionParameter2.IsFlightStateTargetByReflection = flightTarget;
                        searchAndSortTarget(_skill, actionParameter2, basePosition, false, considerBodyWidth);
                    }
                }
                if (actionParameter.TargetList.Count != 0)
                {
                    _hasNoTarget = false;
                }
            }
        }

        private void clearChildrenTarget(ActionParameter actionParameter, Skill skill)
        {
            foreach (int index in actionParameter.ActionChildrenIndexes)
            {
                skill.ActionParameters[index].TargetList.Clear();
            }
        }

        // RVA: 0x21A9054 Offset: 0x21A9054 VA: 0x21A9054
        public void SetAttackValue(long _additionalAttackEnhance)
        {
            if (Attack == null || Attack.ActionParameters == null)
            {
                return;
            }

            foreach (ActionParameter actionParameter in Attack.ActionParameters)
            {
                if (actionParameter != null && actionParameter.Value != null)
                {
                    actionParameter.Value[eValueNumber.VALUE_3] = _additionalAttackEnhance / 10000.0 + 1.0;
                    // TODO strange of overwriting this value find the reason
                }
            }
        }

        public void ExecExSkill(Skill _skill)
        {
            actionStartFirstProcess(_skill, out var _, false);
            _skill.ReadySkill();
            _skill.AweValue = Owner.CalcAweValue(false, false);
            for (int i = 0; i < _skill.ActionParameters.Count; i++)
            {
                ActionParameter actionParameter = _skill.ActionParameters[i];
                actionParameter.ReadyAction(Owner, this, _skill);
                if ((_skill.HasParentIndexes.Contains(i) && !actionParameter.ReferencedByReflection) || actionParameter.ReferencedByEffect)
                {
                    continue;
                }
                foreach (BasePartsData target in actionParameter.TargetList)
                {
                    actionParameter.AppendTargetNum(target.Owner, 0);
                    ExecAction(actionParameter, _skill, target, 0, 0f, true);
                }
            }
        }

        // RVA: 0x35B5C08 Offset: 0x35B5C08 VA: 0x35B5C08
        public void ExecSkillWithTargetId(Skill _skill, int _actionId)
        {
            bool hasNoTarget = false;
            actionStartFirstProcess(_skill, out hasNoTarget, true, _resetCancel: false);
            _skill.ReadySkill();
            _skill.AweValue = Owner.CalcAweValue(false, false);
            for (int i = 0; i < _skill.ActionParameters.Count; i++)
            {
                ActionParameter actionParameter = _skill.ActionParameters[i];
                actionParameter.ReadyAction(Owner, this, _skill);
                if ((!_skill.HasParentIndexes.Contains(i) || actionParameter.ReferencedByReflection)
                    && !actionParameter.ReferencedByEffect && actionParameter.ActionId == _actionId)
                {
                    execActionConsiderTargetNum(_skill, actionParameter);
                }
            }
        }

        private void execActionConsiderTargetNum(Skill _skill, ActionParameter _action)
        {
            for (int i = 0; i < _action.TargetList.Count && i < (_action.TargetNum == 0 ? 1 : _action.TargetNum); i++)
            {
                BasePartsData target = _action.TargetList[i];
                _action.AppendTargetNum(target.Owner, 0);
                ExecAction(_action, _skill, target, 0, 0f, true);
            }
        }

        // RVA: 0x35B5F28 Offset: 0x35B5F28 VA: 0x35B5F28
        public void ExecSkillWithTargetPartsAndActionList(
            Skill _skill,
            BasePartsData _targetParts,
            List<ActionParameter> _actionList,
            bool _considerTargetAssignment)
        {
            bool hasNoTarget = false;
            actionStartFirstProcess(_skill, out hasNoTarget, true);
            _skill.ReadySkill();
            _skill.AweValue = Owner.CalcAweValue(false, false);

            for (int i = 0; i < _actionList.Count; i++)
            {
                ActionParameter actionParameter = _actionList[i];
                actionParameter.ReadyAction(Owner, this, _skill);
                if ((_skill.HasParentIndexes.Contains(i) && !actionParameter.ReferencedByReflection) || actionParameter.ReferencedByEffect)
                {
                    continue;
                }
                if (!_considerTargetAssignment || actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE)
                {
                    if (!_targetParts.Owner.IsStealth
                        && (actionParameter.TargetAssignment != eTargetAssignment.OTHER_SIDE
                            || !_targetParts.Owner.IsSpyOrEtherialization(Owner)))
                    {
                        actionParameter.AppendTargetNum(_targetParts.Owner, 0);
                        ExecAction(actionParameter, _skill, _targetParts, 0, 0f, true);
                    }
                }
                else
                {
                    foreach (var target in actionParameter.TargetList)
                    {
                        actionParameter.AppendTargetNum(target.Owner, 0);
                        ExecAction(actionParameter, _skill, target, 0, 0f, true);
                    }
                }
            }
        }

        // RVA: 0x35B62E0 Offset: 0x35B62E0 VA: 0x35B62E0
        public void ExecSkillWithTargetParts(Skill _skill, BasePartsData _parts)
        {
            bool hasNoTarget = false;
            actionStartFirstProcess(_skill, out hasNoTarget, false);

            if (_skill == null)
                return;
                
            _skill.ReadySkill();

            _skill.AweValue = _parts.Owner.CalcAweValue(false, false);
            
            foreach (var actionParam in _skill.ActionParameters)
            {
                actionParam.ReadyAction(_parts.Owner, this, _skill);
                
                if (actionParam.ActionType == eActionType.IF_FOR_ALL) 
                {
                    if (actionParam.TargetAssignment == eTargetAssignment.OTHER_SIDE) 
                    {
                        var owner = _parts.Owner;
                        actionParam.AppendTargetNum(owner, 0);
                        ExecAction(actionParam, _skill, _parts, 0, 0f, true);
                    }
                    else
                    {
                        foreach (var targetPart in actionParam.TargetList)
                        {
                            var targetOwner = targetPart.Owner;
                            actionParam.AppendTargetNum(targetOwner, 0);
                            ExecAction(actionParam, _skill, targetPart, 0, 0f, true);
                        }
                    }
                }
            }
            
            for (int i = 0; i < _skill.ActionParameters.Count; i++)
            {
                var actionParam = _skill.ActionParameters[i];
                
                if (actionParam.ActionType == eActionType.IF_FOR_ALL || actionParam.CancelByIfForAll)
                    continue;
                    
                bool isParentAction = _skill.HasParentIndexes?.Contains(i) ?? false;
                
                if (!isParentAction && !actionParam.ReferencedByReflection && !actionParam.ReferencedByEffect)
                {
                    if (actionParam.TargetAssignment == eTargetAssignment.OTHER_SIDE)
                    {
                        var targetAbnormal = _parts.Owner;
                        if (!_parts.Owner.IsStealth && !targetAbnormal.IsSpyOrEtherialization(Owner))
                        {
                            actionParam.AppendTargetNum(_parts.Owner, 0);
                            ExecAction(actionParam, _skill, _parts, 0, 0f, true);
                        }
                    }
                    else
                    {
                        foreach (var targetPart in actionParam.TargetList)
                        {
                            var targetOwner = targetPart.Owner;
                            actionParam.AppendTargetNum(targetOwner, 0);
                            ExecAction(actionParam, _skill, targetPart, 0, 0f, true);
                        }
                    }
                }
            }
        }        

        private MasterSkillAction.SkillAction resolveSkillAction(MasterSkillAction.SkillAction original)
        {
            if (battleManager.IsLabyrinth && !Owner.IsOther &&
                MainManager.Instance.LabyrinthSkillActionReplaceDic.TryGetValue(original.action_id, out var replacement))
                return new MasterSkillAction.SkillAction(replacement) { DependActionId = original.DependActionId };
            return original;
        }

        private void createActionValue(
          MasterSkillData.SkillData skillParameter,
          MasterSkillAction.SkillAction actionParam,
          eActionType _baseActionType,
          Skill skill,
          Dictionary<eActionType, int> actionCounter)
        {
            if (!SkillDefine.SkillActionTypeDictionary.ContainsKey((eActionType)actionParam.action_type))
            {
                throw new Exception($"动作{actionParam.action_id}类型{actionParam.action_type}未实现");
            }
            ActionParameter actionParameter = Activator.CreateInstance(SkillDefine.SkillActionTypeDictionary[(eActionType)actionParam.action_type]) as ActionParameter;
            actionParameter.TargetSort = (PriorityPattern)(int)actionParam.target_type;
            actionParameter.TargetNth = actionParam.target_number;
            actionParameter.TargetNum = actionParam.target_count;
            actionParameter.TargetWidth = actionParam.target_range <= 0 ? Owner.SearchAreaSize : actionParam.target_range;
            actionParameter.ActionType = (eActionType)actionParam.action_type;
            actionParameter.ActionDetail1 = actionParam.action_detail_1;
            actionParameter.ActionDetail2 = actionParam.action_detail_2;
            actionParameter.ActionDetail3 = actionParam.action_detail_3;
            actionParameter.Value = new ValueDictionary();
            actionParameter.Value.Add(eValueNumber.VALUE_1, (double)actionParam.action_value_1);
            actionParameter.Value.Add(eValueNumber.VALUE_2, (double)actionParam.action_value_2);
            actionParameter.Value.Add(eValueNumber.VALUE_3, (double)actionParam.action_value_3);
            actionParameter.Value.Add(eValueNumber.VALUE_4, (double)actionParam.action_value_4);
            actionParameter.Value.Add(eValueNumber.VALUE_5, (double)actionParam.action_value_5);
            actionParameter.Value.Add(eValueNumber.VALUE_6, (double)actionParam.action_value_6);
            actionParameter.Value.Add(eValueNumber.VALUE_7, (double)actionParam.action_value_7);
            actionParameter.MasterData = actionParam;
            int index1 = 0;
            if (actionCounter.ContainsKey(_baseActionType))
            {
                index1 = actionCounter[_baseActionType];
                actionCounter[_baseActionType]++;
            }
            else
                actionCounter.Add(_baseActionType, 1);
            ActionParameterOnPrefab parameterOnPrefab = skill.ActionParametersOnPrefab.Find(e => e.ActionType == _baseActionType);
            if (parameterOnPrefab == null)
            {
                parameterOnPrefab = new ActionParameterOnPrefab
                {
                    ActionType = actionParameter.ActionType
                };
                skill.ActionParametersOnPrefab.Add(parameterOnPrefab);
            }
            ActionParameterOnPrefabDetail parameterOnPrefabDetail;
            if (index1 >= parameterOnPrefab.Details.Count)
            {
                parameterOnPrefabDetail = new ActionParameterOnPrefabDetail
                {
                    ExecTime = new List<ActionExecTime>()
                };
                parameterOnPrefab.Details.Add(parameterOnPrefabDetail);
            }
            else
            {
                parameterOnPrefabDetail = parameterOnPrefab.Details[index1];
                parameterOnPrefabDetail.ExecTime = new List<ActionExecTime>(parameterOnPrefabDetail.ExecTimeForPrefab);
                int index2 = 0;
                for (int count = parameterOnPrefabDetail.ExecTimeCombo.Count; index2 < count; ++index2)
                {
                    ActionExecTimeCombo actionExecTimeCombo = parameterOnPrefabDetail.ExecTimeCombo[index2];
                    for (int index3 = 0; index3 < actionExecTimeCombo.Count; ++index3)
                    {
                        switch (actionExecTimeCombo.InterporationType)
                        {
                            case eComboInterporationType.LINEAR:
                                parameterOnPrefabDetail.ExecTime.Add(new ActionExecTime
                                {
                                    Time = actionExecTimeCombo.StartTime + index3 * actionExecTimeCombo.OffsetTime,
                                    DamageNumType = eDamageEffectType.COMBO
                                });
                                break;
                            case eComboInterporationType.CURVE:
                                parameterOnPrefabDetail.ExecTime.Add(new ActionExecTime
                                {
                                    Time = actionExecTimeCombo.StartTime + actionExecTimeCombo.Curve.Evaluate(index3 / (float)actionExecTimeCombo.Count) * actionExecTimeCombo.Count * actionExecTimeCombo.OffsetTime,
                                    DamageNumType = eDamageEffectType.COMBO
                                });
                                break;
                        }
                    }
                }
                parameterOnPrefabDetail.ExecTime.Sort((a, b) => a.Time.CompareTo(b.Time));
            }
            actionParameter.ActionExecTimeList = parameterOnPrefabDetail.ExecTime;
            actionParameter.ExecTime = new float[parameterOnPrefabDetail.ExecTime.Count];
            actionParameter.KnockAnimationCurve = parameterOnPrefab.KnockAnimationCurve;
            actionParameter.KnockDownAnimationCurve = parameterOnPrefab.KnockDownAnimationCurve;
            actionParameter.EffectType = parameterOnPrefab.EffectType;
            actionParameter.ActionEffectList = parameterOnPrefabDetail.ActionEffectList;
            actionParameter.ActionSubEffectList = parameterOnPrefabDetail.ActionSubEffectList;
            int index4 = 0;
            for (int count = parameterOnPrefabDetail.ExecTime.Count; index4 < count; ++index4)
            {
                actionParameter.ActionWeightSum += parameterOnPrefabDetail.ExecTime[index4].Weight;
                actionParameter.ExecTime[index4] = parameterOnPrefabDetail.ExecTime[index4].Time;
            }

//            if (MainManager.Instance.execTimePatch.TryGetValue(actionParam.action_id, out var time))
//                actionParameter.ExecTime = time;

            actionParameter.DepenedActionId = actionParam.DependActionId;
            actionParameter.ActionId = actionParam.action_id;
            actionParameter.TargetList = new List<BasePartsData>();
            actionParameter.ActionChildrenIndexes = new List<int>();
            actionParameter.TargetAssignment = (eTargetAssignment)(int)actionParam.target_assignment;
            actionParameter.Direction = (DirectionType)(int)actionParam.target_area;
            skill.ActionParameters.Add(actionParameter);
        }

        public bool StartAction(int skillId)
        {
            if (!skillDictionary.ContainsKey(skillId))
            {
                MainManager.Instance.WindowConfigMessage("角色" + Owner.UnitId + "的技能" + skillId + "错误！", null);
                return false;
            }

            return StartAction(skillId, skillDictionary[skillId]);
        }

        public bool StartAction(int skillId, Skill skill)
        {
            if (skill == null)
            {
                MainManager.Instance.WindowConfigMessage("角色" + Owner.UnitId + "的技能" + skillId + "错误！", null);
                return false;
            }

            skillDictionary[skillId] = skill;
            actionStartFirstProcess(skill, out var _hasNoTarget, false);
            bool flag = false;
            List<int> hasParentIndexes = skill.HasParentIndexes;
            if (skill.BlackOutTime > 0f)
            {
                for (int i = 0; i < skill.ActionParameters.Count; i++)
                {
                    ActionParameter actionParameter = skill.ActionParameters[i];
                    if (hasParentIndexes.Contains(i) && !actionParameter.ReferencedByReflection)
                    {
                        continue;
                    }
                    int j = 0;
                    for (int count = actionParameter.TargetList.Count; j < count && (j < actionParameter.TargetNum || actionParameter.TargetNum == 0 || j == 0); j++)
                    {
                        UnitCtrl owner = actionParameter.TargetList[j].Owner;
                        if (actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE)
                        {
                            owner.IsScaleChangeTarget = true;
                        }
                        battleManager.AddBlackOutTarget(Owner, owner, actionParameter.TargetList[j]);
                        if (Owner != owner && skill.DisableOtherCharaOnStart)
                        {
                            owner.GetCurrentSpineCtrl().CurColor = new Color(1f, 1f, 1f, 0f);
                        }
                    }
                }
                battleManager.StartChangeScale(skill, skill.CutInSkipTime);
            }
            if (skillId == Owner.UnionBurstSkillId)
            {
                battleManager.SetSkillExeScreen(Owner, skill.BlackOutTime, skill.BlackoutColor, skill.BlackoutEndWithMotion || skill.IsPrincessForm);
                if (Owner.IsPlayerUnit)
                {
                    flag = true;
                }
            }
            bool flag2 = flag || Owner.IsBoss;
            BattleSpineController currentSpineCtrl = Owner.GetCurrentSpineCtrl();
            if (skill.ForcePlayNoTarget)
            {
                _hasNoTarget = false;
            }
            if (_hasNoTarget || (Owner.IsSilenceOrBerserk() && !Owner.AttackWhenSilence))
            {
                if (Owner.IsBoss && !Owner.IsConfusionOrConvert() && !skill.IsPrincessForm && currentSpineCtrl.IsAnimation(skill.AnimId, skill.SkillNum, -1, Owner.MotionPrefix))
                {
                    Owner.PlayAnime(skill.AnimId, skill.SkillNum, -1, Owner.MotionPrefix, _isLoop: false);
                    CreateNormalPrefabWithTargetMotion(skill, 0, _first: true);
                }
                return false;
            }
            if (!flag2)
            {
                Owner.IndicateSkillName(skill.SkillName);
            }
            for (int k = 0; k < skill.ShakeEffects.Count; k++)
            {
                if (skill.ShakeEffects[k].TargetMotion == 0)
                {
                    AppendCoroutine(StartShakeWithDelay(skill.ShakeEffects[k], skill, _first: true), ePauseType.VISUAL, (skill.BlackOutTime > 0f) ? Owner : null);
                }
            }
            if (skill.AnimId != 0 && !skill.IsPrincessForm && currentSpineCtrl.IsAnimation(skill.AnimId, skill.SkillNum, -1, Owner.MotionPrefix))
            {
                if (Owner.IsCutInSkip)
                {
                    Owner.IsCutInSkip = false;
                    Owner.RestartPlayAnimeCoroutine(skill.CutInSkipTime, skill.AnimId, skill.SkillNum, Owner.MotionPrefix);
                }
                else
                {
                    Owner.PlayAnime(skill.AnimId, skill.SkillNum, -1, Owner.MotionPrefix, _isLoop: false, null, _quiet: false, skill.CutInSkipTime);
                }
            }
            skill.ReadySkill();
            skill.AweValue = Owner.CalcAweValue(skillId == Owner.UnionBurstSkillId, skillId == 1);
            for (int l = 0; l < skill.ActionParameters.Count; l++)
            {
                ActionParameter actionParameter2 = skill.ActionParameters[l];
                actionParameter2.ReadyAction(Owner, this, skill);
                if ((!hasParentIndexes.Contains(l) || actionParameter2.ReferencedByReflection) && !actionParameter2.ReferencedByEffect && !actionParameter2.IgnoreTriggerCausedByTrigger) // TODO temp fix find real logic
                {
                    ExecUnitActionWithDelay(actionParameter2, skill, _first: true, _boneCount: true);
                }
            }
            foreach (var unit in battleManager.BlackoutUnitTargetList)
            {
                unit.DisableSortOrderFrontOnBlackoutTarget = false;
            }
            CreateNormalPrefabWithTargetMotion(skill, 0, _first: true);

            Owner.StartChangeSortOrder(skill.ChangeSortDatas, skill.CutInSkipTime);

            //added Scripts
            UnitSkillExecData skillExecData = new UnitSkillExecData();
            skillExecData.skillID = skillId;
            skillExecData.skillName = skill.SkillName;
            skillExecData.skillState = UnitSkillExecData.SkillState.NORMAL;
            skillExecData.startTime = BattleHeaderController.CurrentFrameCount;
            skillExecData.unitid = Owner.UnitId;
            skillExecData.UnitName = Owner.UnitName;
            if (skillId == Owner.UnionBurstSkillId)
            {
                skillExecData.energy = Owner.lastEnergyBeforeUB;
#if !NO_PROB_EVENT
                var e = Owner.lastEnergyBeforeUB;
                GuildCalculator.Instance.dmglist.Add(new ProbEvent
                {
                    unit = Owner.UnitNameEx,
                    predict = hash => !BattleUtil.LessThanOrApproximately(1000d, e.Emulate(hash)),
                    exp = hash => $"{e.ToExpression(hash)} < 1000",
                    description = $"({BattleHeaderController.CurrentFrameCount}){Owner.UnitNameEx}的UB没开出"
                });
#endif
            }
            else
            {
                skillExecData.energy = Owner.Energy;
            }
            Owner.SemanOnStartAction?.Invoke(Owner.UnitId, skillExecData.skillID);
            if (!Owner.battleManager.skipping)
                Owner.NoSkipOnStartAction?.Invoke(Owner.UnitId, skillExecData);
            MyGameCtrl.Instance.BattleStats.RecordSkillExecStart(
                Owner,
                skillExecData.skillID,
                skillExecData.skillName,
                skill.ActionParameters.FirstOrDefault()?.ActionId ?? 0);
            Owner.AppendStartSkill(skillId);
            //end added Scripts
#if !REDUCE_ANALYSE
            Owner.lastCritPoint = new UnitCtrl.CritPoint
            {
                description = $"{skill.SkillName}唱名",
                description2 = $"{skill.SkillName}唱名",
                priority = UnitCtrl.eCritPointPriority.StartSkill,
            };
#endif
            return true;
        }
        private void searchAndSortTarget(
          Skill _skill,
          ActionParameter _action,
          Vector3 _basePosition,
          bool _quiet = false,
          bool _considerBodyWidth = true)
        {
            searchTargetUnit(_action, _basePosition, _skill, _considerBodyWidth);
            sortTargetListByTargetPattern(_action, Owner.BottomTransform, _action.Value[eValueNumber.VALUE_1], _quiet, _skill);
            bool flag = false;
            for (int index = 0; index < _action.TargetList.Count - _action.TargetNth; ++index)
            {
                flag = true;
                _action.TargetList[index] = _action.TargetList[_action.TargetNth + index];
            }
            if (flag)
            {
                int count = _action.TargetList.Count;
                for (int index = count - 1; index >= count - _action.TargetNth; --index)
                    _action.TargetList.RemoveAt(index);
            }
            if (!flag && _action.TargetNth != 0 && _action.TargetList.Count != 0)
            {
                BasePartsData target = _action.TargetList[_action.TargetList.Count - 1];
                _action.TargetList.Clear();
                _action.TargetList.Add(target);
            }
            BasePartsData basePartsData = null;
            if (_action.TargetAssignment == eTargetAssignment.OTHER_SIDE && _action.TargetNum == 1 && !_action.IgnoreDecoy)
            {
                if (Owner.IsOther)
                {
                    if (Owner.IsConfusionOrConvert())
                    {
                        if (battleManager.DecoyEnemy != null)
                            basePartsData = battleManager.DecoyEnemy.GetFirstParts(_basePos: Owner.transform.position.x);
                    }
                    else if (battleManager.DecoyUnit != null)
                        basePartsData = battleManager.DecoyUnit.GetFirstParts(_basePos: Owner.transform.position.x);
                }
                else if (Owner.IsConfusionOrConvert())
                {
                    if (battleManager.DecoyUnit != null)
                        basePartsData = battleManager.DecoyUnit.GetFirstParts(_basePos: Owner.transform.position.x);
                }
                else if (battleManager.DecoyEnemy != null)
                    basePartsData = battleManager.DecoyEnemy.GetFirstParts(_basePos: Owner.transform.position.x);
                if (Owner.IsTauntState() && !Owner.IsConfusionOrConvert())
                {
                    basePartsData = Owner.TauntSource;
                }
                //2022/09/05改
                if (basePartsData != null && !basePartsData.Owner.IsDead && !basePartsData.Owner.IsSpyOrEtherialization(this.Owner) && isInActionTargetArea(_skill, _action, _basePosition, _considerBodyWidth, basePartsData))
                {
                    //if ((double)Mathf.Abs(basePartsData.GetLocalPosition().x - this.transform.localPosition.x) <= (double)_action.TargetWidth + (double)basePartsData.GetBodyWidth() / 2.0 + (double)this.Owner.BodyWidth / 2.0)
                    //if (Mathf.Abs(basePartsData.GetLocalPosition().x - transform.localPosition.x) <= _action.TargetWidth + basePartsData.GetBodyWidth() / 2.0 + Owner.BodyWidth / 2.0)
                    //{
                        _action.TargetList.Clear();
                        _action.TargetList.Add(basePartsData);
                    //}
                }
            }
            _action.IsSearchAndSorted = true;
        }

        private void setCutInSkipTimeForPrincessForm(int _skillId)
        {
            Skill skill = skillDictionary[_skillId];
            if (!skill.IsPrincessForm)
                return;
            skill.CutInSkipTime = 0.0f;
        }

        public IEnumerator StartActionWithOutCutIn(
          UnitCtrl _unit,
          int _skillId,
          Action _callback)
        {
            //UnitActionController actionController = this;
            //battleTimeScale.StopSlowEffect();
            Skill skill = skillDictionary[_skillId];
            BattleSpineController unitSpineController = Owner.GetCurrentSpineCtrl();
            TrackEntry entry = unitSpineController.state.GetCurrent(0);
            float deltaTimeAccumulated = 0.0f;
            //BattleHeaderController battleHeaderController = SingletonMonoBehaviour<BattleHeaderController>.Instance;
            battleManager.SetSkillExeScreenActive(_unit, Color.black);
            Owner.SetSortOrderFront();
            AddBlackoutTarget(_skillId);
            if (skill.IsPrincessForm)
            {
                yield return null;
                _callback.Call();
            }
            else
            {
                Owner.PlayAnime(skill.AnimId, skill.SkillNum, _index3: Owner.MotionPrefix, _isLoop: false);
                for (int index = 0; index < skill.SkillEffects.Count; ++index)
                {
                    NormalSkillEffect skillEffect = skill.SkillEffects[index];
                    if (skillEffect.TargetMotionIndex == 0)
                    {
                        skill.Cancel = false;
                        //StartCoroutine(updateCoroutineWithOutCutIn(createNormalPrefabWithDelay(skillEffect, skill, _skipCutIn: true)));
                    }
                }
                //if (skill.ZoomEffect.Enable)
                //  battleCameraEffect.StartZoomEffect(skill.ZoomEffect, Owner, 0.0f, true, false, false);
                if (skill.SkillId == Owner.UnionBurstSkillId)
                    Owner.StartChangeSortOrder(skill.ChangeSortDatas, 0.0f);
                while (!battleManager.CoroutineManager.VisualPause)
                    yield return null;
                this.Timer(() => battleManager.SetSkillExeScreenActive(_unit, skill.BlackoutColor));
                Owner.GetCurrentSpineCtrl().state.TimeScale = 1f;
                Owner.IsCutInSkip = true;
                entry = unitSpineController.state.GetCurrent(0);
                while (true)
                {
                    if (!BattleHeaderController.Instance.IsPaused)
                        deltaTimeAccumulated += Time.deltaTime;
                    for (; deltaTimeAccumulated > 0.0; deltaTimeAccumulated -= BattleManager.DeltaTime_60fps)
                    {
                        if (!battleManager.BlackoutUnitTargetList.Contains(Owner))
                        {
                            unitSpineController.RealUpdate();
                            unitSpineController.RealLateUpdate();
                        }
                        foreach (var unit in battleManager.BlackoutUnitTargetList)
                        {
                            var spine = unit.GetCurrentSpineCtrl();
                            spine.RealUpdate(); spine.RealLateUpdate();
                        }
                        foreach (var ctrl in Owner.EffectSpineControllerList)
                        {
                            ctrl.RealUpdate();
                            ctrl.RealLateUpdate();
                        }
                    }
                    if (entry.TrackTime < (double)skill.CutInSkipTime)//TrackTime为修改过的
                        yield return null;
                    else
                        break;
                }
                Owner.EffectSpineControllerList.Clear();
                _callback.Call();
            }
        }
        /*
        public IEnumerator StartAnnihilationSkillAnimation(int _annihilationId)
        {
            //UnitActionController actionController = this;
            Owner.Pause = false;
            //battleTimeScale.StopSlowEffect();
            Skill annihilation = Annihilation;
            BattleSpineController unitSpineController = Owner.GetCurrentSpineCtrl();
            //BattleHeaderController instance = SingletonMonoBehaviour<BattleHeaderController>.Instance;
            unitSpineController.AnimationName = unitSpineController.ConvertAnimeIdToAnimeName(eSpineCharacterAnimeId.ANNIHILATION, _index3: Owner.MotionPrefix);
            for (int index = 0; index < annihilation.SkillEffects.Count; ++index)
            {
                NormalSkillEffect skillEffect = annihilation.SkillEffects[index];
                if (skillEffect.TargetMotionIndex == 0)
                {
                    annihilation.Cancel = false;
                    //StartCoroutine(updateCoroutineWithOutCutIn(createNormalPrefabWithDelay(skillEffect, annihilation)));
                }
            }
            battleCameraEffect.ClearShake();
            if (annihilation.ZoomEffect.Enable)
            {
              ++Owner.UbCounter;
              battleCameraEffect.StartZoomEffect(annihilation.ZoomEffect, Owner, 0.0f, true, true);
            }
            foreach (ShakeEffect shakeEffect in annihilation.ShakeEffects)
              Owner.StartCoroutine(updateCoroutineWithOutCutIn(StartShakeWithDelay(shakeEffect, annihilation)));
            //if (annihilation.SlowEffect.Enable)
            //battleTimeScale.StartSlowEffect(annihilation.SlowEffect, Owner, 0.0f, true);
            if (annihilation.BlackOutTime > 0.0)
            {
                battleManager.SetForegroundEnable(false);
                StartCoroutine(updateCoroutineWithOutCutIn(foregroundActiveWithDelay(annihilation.BlackOutTime)));
            }
            Owner.GetCurrentSpineCtrl().state.TimeScale = 1f;
            while (_annihilationId == Owner.AnnihilationId)
            {
                for (float num = 0.0f + Time.deltaTime; num > 0.0; num -= BattleManager.DeltaTime_60fps)
                {
                    battleCameraEffect.UpdateShake();
                    if (!unitSpineController.IsPlayAnime)
                    {
                        unitSpineController.AnimationName = unitSpineController.ConvertAnimeIdToAnimeName(eSpineCharacterAnimeId.IDLE);
                        unitSpineController.loop = true;
                    }
                }
                yield return null;
            }
        }*/

        private IEnumerator foregroundActiveWithDelay(float _time)
        {
            yield return new WaitForSeconds(_time);
            battleManager.SetForegroundEnable(true);
        }

        public void AddBlackoutTarget(int _skillId)
        {
            Skill skill = skillDictionary[_skillId];
            int index1 = 0;
            for (int count1 = skill.ActionParameters.Count; index1 < count1; ++index1)
            {
                ActionParameter actionParameter1 = skill.ActionParameters[index1];
                if (!actionParameter1.ReferencedByReflection)
                {
                    searchAndSortTarget(skill, actionParameter1, transform.position, true);
                    for (int index2 = 0; index2 < actionParameter1.TargetNum; ++index2)
                    {
                        if (actionParameter1.TargetList.Count > index2)
                        {
                            UnitCtrl owner1 = actionParameter1.TargetList[index2].Owner;
                            if (actionParameter1.TargetAssignment == eTargetAssignment.OTHER_SIDE)
                                owner1.IsScaleChangeTarget = true;
                            battleManager.AddBlackOutTarget(Owner, owner1, actionParameter1.TargetList[index2]);
                            if (actionParameter1.ActionType == eActionType.REFLEXIVE)
                            {
                                Vector3 _basePosition = new Vector3();
                                bool _considerBodyWidth = true;
                                bool flightTarget = false;
                                switch (actionParameter1.ActionDetail1)
                                {
                                    case 1:
                                        _basePosition = actionParameter1.TargetList[0].GetPosition();
                                        flightTarget = actionParameter1.TargetList[0].Owner.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT);
                                        break;
                                    case 2:
                                        _basePosition = transform.position + new Vector3((Owner.IsLeftDir ? -1f : 1f) * (float)actionParameter1.Value[eValueNumber.VALUE_1] / 540f, 0.0f);
                                        break;
                                    case 3:
                                        _basePosition = transform.position;
                                        break;
                                    case 4:
                                        _basePosition = actionParameter1.TargetList[0].GetPosition();
                                        flightTarget = actionParameter1.TargetList[0].Owner.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT);
                                        _considerBodyWidth = false;
                                        break;
                                }
                                int index3 = 0;
                                for (int count2 = actionParameter1.ActionChildrenIndexes.Count; index3 < count2; ++index3)
                                {
                                    ActionParameter actionParameter2 = skill.ActionParameters[actionParameter1.ActionChildrenIndexes[index3]];
                                    actionParameter2.IsFlightStateTargetByReflection = flightTarget;
                                    searchAndSortTarget(skill, actionParameter2, _basePosition, _considerBodyWidth: _considerBodyWidth);
                                    for (int index4 = 0; index4 < actionParameter2.TargetNum && index4 != actionParameter2.TargetList.Count; ++index4)
                                    {
                                        UnitCtrl owner2 = actionParameter2.TargetList[index4].Owner;
                                        if (actionParameter1.TargetAssignment == eTargetAssignment.OTHER_SIDE)
                                            owner2.IsScaleChangeTarget = true;
                                        battleManager.AddBlackOutTarget(Owner, owner2, actionParameter2.TargetList[index4]);
                                    }
                                }
                            }
                        }
                    }
                    battleManager.StartChangeScale(skill, 0.0f);
                }
            }
        }

        public void SearchTargetByAction(int _skillId)
        {
            Skill skill = skillDictionary[_skillId];
            int index1 = 0;
            for (int count1 = skill.ActionParameters.Count; index1 < count1; ++index1)
            {
                ActionParameter actionParameter1 = skill.ActionParameters[index1];
                if (!actionParameter1.ReferencedByReflection)
                {
                    searchAndSortTarget(skill, actionParameter1, transform.position, true);
                    actionParameter1.IsSearchAndSorted = false;
                    for (int index2 = 0; index2 < actionParameter1.TargetNum; ++index2)
                    {
                        if (actionParameter1.TargetList.Count > index2 && actionParameter1.ActionType == eActionType.REFLEXIVE)
                        {
                            Vector3 _basePosition = new Vector3();
                            bool _considerBodyWidth = true;
                            bool flightTarget = false;
                            switch (actionParameter1.ActionDetail1)
                            {
                                case 1:
                                    _basePosition = actionParameter1.TargetList[0].GetPosition();
                                    flightTarget = actionParameter1.TargetList[0].Owner.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT);
                                    break;
                                case 2:
                                    _basePosition = transform.position + new Vector3((Owner.IsLeftDir ? -1f : 1f) * (float)actionParameter1.Value[eValueNumber.VALUE_1] / 540f, 0.0f);
                                    break;
                                case 3:
                                    _basePosition = transform.position;
                                    break;
                                case 4:
                                    _basePosition = actionParameter1.TargetList[0].GetPosition();
                                    flightTarget = actionParameter1.TargetList[0].Owner.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT);
                                    _considerBodyWidth = false;
                                    break;
                            }
                            int index3 = 0;
                            for (int count2 = actionParameter1.ActionChildrenIndexes.Count; index3 < count2; ++index3)
                            {
                                ActionParameter actionParameter2 = skill.ActionParameters[actionParameter1.ActionChildrenIndexes[index3]];
                                actionParameter2.IsFlightStateTargetByReflection = flightTarget;
                                searchAndSortTarget(skill, actionParameter2, _basePosition, _considerBodyWidth: _considerBodyWidth);
                                actionParameter2.IsSearchAndSorted = false;
                            }
                        }
                    }
                }
            }
        }

        private IEnumerator updateCoroutineWithOutCutIn(IEnumerator _coroutine)
        {
            float deltaTimeAccumulated = 0.0f;
        label_2:
            yield return null;
            //if (!SingletonMonoBehaviour<BattleHeaderController>.Instance.IsPaused)
            deltaTimeAccumulated += Time.deltaTime;
            for (; deltaTimeAccumulated > 0.0; deltaTimeAccumulated -= BattleManager.DeltaTime_60fps)
            {
                if (!_coroutine.MoveNext())
                    yield break;
            }
            goto label_2;
        }

        public void CreateNormalPrefabWithTargetMotion(
          Skill _skill,
          int _targetmotion,
          bool _first,
          bool _useStartCoroutine = false,
          bool _modechangeEndEffect = false)
        {
            CreateNormalPrefabWithTargetMotion2(_skill, _targetmotion, _first, _useStartCoroutine, _modechangeEndEffect);
            return;
            int index = 0;
            for (int count = _skill.SkillEffects.Count; index < count; ++index)
            {
                NormalSkillEffect skillEffect = _skill.SkillEffects[index];
                if (skillEffect.TargetMotionIndex == _targetmotion)
                {
                    bool flag = skillEffect.EffectBehavior == eEffectBehavior.NORMAL || skillEffect.EffectBehavior == eEffectBehavior.SKILL_AREA_RANDOM || skillEffect.EffectBehavior == eEffectBehavior.TARGET_CENTER || skillEffect.EffectBehavior == eEffectBehavior.WORLD_POS_CENTER;
                    if (_useStartCoroutine)
                    {
                        battleManager.StartCoroutine(createNormalPrefabWithDelay(skillEffect, _skill, _first));
                    }
                    else
                    {
                        ePauseType pauseType = flag ? ePauseType.VISUAL : ePauseType.SYSTEM;
                        UnitCtrl unit = _skill.BlackOutTime > 0.0 ? Owner : null;
                        AppendCoroutine(createNormalPrefabWithDelay(skillEffect, _skill, _first, _isFirearmEndEffect: _modechangeEndEffect, _modeChangeEndEffect: _modechangeEndEffect), pauseType, unit);
                    }
                }
            }
        }

        public void ExecUnitActionWithDelay(
          ActionParameter _action,
          Skill _skill,
          bool _first,
          bool _boneCount,
          bool _ignoreCancel = false)
        {
            if (_action == null|| _action.TargetList == null)
                return;
            if (_action.TargetList.Count == 0)
            {
                initWhenNoTarget(_action, _skill);
            }
            if (_action.ActionType == eActionType.CONTINUOUS_ATTACK)
            {
                if (Owner.GetCurrentSpineCtrl().IsAnimation(_skill.AnimId, _skill.SkillNum, 1))
                    AppendCoroutine(((ContinuousAttackAction)_action).UpdateMotionRoopForContinuousDamage(_skill, Owner, this),
                        ePauseType.SYSTEM, _skill.BlackOutTime > 0f ? Owner : null);
                _action.ContinuousTargetCount = 0;
            }
            for (int index = 0; index < _action.TargetList.Count && (index < _action.TargetNum || _action.TargetNum == 0 || index == 0); ++index)
            {
                BasePartsData target = _action.TargetList[index];
                AppendCoroutine(ExecActionWithDelayAndTarget(_action, _skill, target, 0.0f, _first, _boneCount, _ignoreCancel), ePauseType.SYSTEM, _skill.BlackOutTime > 0.0 ? Owner : null);
            }
        }

        public void ExecUnitActionNoDelay(ActionParameter _action, Skill _skill)
        {
            if (_action.TargetList.Count == 0)
            {
                initWhenNoTarget(_action, _skill);
            }
            for (int index = 0; index < _action.TargetList.Count && (index < _action.TargetNum || _action.TargetNum == 0 || index == 0); ++index)
            {
                BasePartsData target = _action.TargetList[index];
                if (!_action.AlreadyExecedData.ContainsKey(target.Owner))
                {
                    _action.AppendTargetNum(target.Owner, 0);
                }
                ExecAction(_action, _skill, target, 0, 0.0f);
            }
        }

        public IEnumerator ExecActionWithDelayAndTarget(
          ActionParameter _action,
          Skill _skill,
          BasePartsData _target,
          float _starttime,
          bool _first = false,
          bool _boneCount = true,
          bool _ignoreCancel = false,
          BasePartsData _protectedTarget = null 
          )
        {
            if (_action.NoDelayExecByTriggerOnly)
                yield break;

            if (_target.Owner.ProtectionTargetData != null)
                _target.Owner.ProtectionTargetData.DisableIfOwnerDead();
            // temporary fix for log barrier skill
            if (_action is LogBarrierAction)
                _action.ExecTime = new[] { 0f };
            if (_boneCount)
                for (int _num = 0; _num < _action.ExecTime.Length; ++_num)
                {
                        _action.AppendTargetNum(_target.Owner, _num);
                }
            float time = _first ? _starttime + _skill.CutInSkipTime : _starttime;
            long[] ids = new long[_action.ExecTime.Length];
            for (int i = 0; i < _action.ExecTime.Length; ++i)
            {
                ids[i] = 0L;
                long int64 = Convert.ToInt64(_action.ActionId);
                while (battleManager.activeActionIds.Contains(int64 * 100L + ids[i]))
                    ++ids[i];
                long actionIndivisualId = int64 * 100L + ids[i];
                _target.Owner.ActionsTargetOnMe.Add(actionIndivisualId);
                battleManager.activeActionIds.Add(actionIndivisualId);
                float waitTime = _action.ExecTime[i];
                while (true)
                {
                    time += BattleManager.DeltaTime_60fps;
                    if (_ignoreCancel || !_skill.Cancel && !_action.CancelByIfForAll)
                    {
                        if (waitTime > (double)time && (_action.ActionType != eActionType.TRIGER || _action.ActionDetail1 != 4))
                            yield return null;
                        else
                            goto label_17;
                    }
                    else
                        break;
                }
                if (_action.OnActionEnd != null)
                    _action.OnActionEnd();
                _target.Owner.ActionsTargetOnMe.Remove(actionIndivisualId);
                battleManager.CallbackActionEnd(actionIndivisualId);
                break;
            label_17:
                ExecAction(_action, _skill, _target, i, time, false, _protectedTarget, false);
                if ((_action.ActionType != eActionType.CONTINUOUS_ATTACK || _action.ActionDetail1 != 3) &&
                    (_action.ActionType != eActionType.MODE_CHANGE || _action.ActionDetail1 == 3))
                {
                    _target.Owner.ActionsTargetOnMe.Remove(actionIndivisualId);
                    battleManager.CallbackActionEnd(actionIndivisualId);

                }
                else
                    _action.IdOffsetDictionary[_target] = ids[i];

                if (i == _action.ExecTime.Length - 1 && _action.OnActionEnd != null && (_action.ActionType != eActionType.CONTINUOUS_ATTACK && _action.ActionType != eActionType.MOVE))
                    _action.OnActionEnd();
            }
        }

        public void ExecAction(
          ActionParameter action,
          Skill skill,
          BasePartsData target,
          int num,
          float starttime, 
          bool _execChildNoFrame = false,
          BasePartsData _protectedTarget = null, 
          bool _ignoreProtect = false) 
        {
            Dictionary<int, bool> dictionary = new Dictionary<int, bool>();

            if ((object) action.oppositeActionProb != null)
            {
                if (action.oppositeAction == null)
                    action.oppositeValue.Clear();
                else
                    action.oppositeValue = action.oppositeAction.PrepareActionValue(Owner);
            }
            
            var _valueDictionary = action.PrepareActionValue(Owner); // TODO may be right: source

            bool _last = action.JudgeLastAndNotExeced(target.Owner, num);
            bool _targetOneParts = action.AlreadyExecedData[target.Owner][num].TargetPartsNumber == 1;
            /*if (!target.ResistStatus(action.ActionType, action.ActionDetail1, this.Owner, _last, _targetOneParts, target) && action.JudgeIsAlreadyExeced(target.Owner, num))
            {
                int index = skill.ActionParameters.FindIndex(a => a == action) + 1;
                int index2 = skill.ActionParameters.Count;
                Owner.UIManager.LogMessage("执行技能" + skill.SkillName + "(" + index + "/" + index2 + ")" + ",目标" + target.Owner.UnitName, PCRCaculator.Battle.eLogMessageType.EXEC_ACTION, this.Owner);
                action.ExecAction(this.Owner, target, num, this, skill, starttime, dictionary, _valueDictionary);
            }*/
            //change start
            BasePartsData currentTarget = target;
            BasePartsData finalProtectedTarget = _protectedTarget;
            int actionDetail = (action.ActionType != eActionType.BLIND) ?  action.ActionDetail1 : action.ActionDetail2;

            bool hasProtected = _protectedTarget != null;
            bool isResisted = target.ResistStatus(action.ActionType, actionDetail, Owner, _last, _targetOneParts, target, skill);
            bool exec = !isResisted && (hasProtected || action.JudgeIsAlreadyExeced(target.Owner, num));
#if !REDUCE_ANALYSE
            UnitActionExecData actionExecData = new UnitActionExecData();
            actionExecData.execTime = BattleHeaderController.CurrentFrameCount;
            actionExecData.describe = action.sortinfo;//"执行失败，原因：" + (isResisted?"<color=#FF0000>被抵抗</color>": "<color=#FF0000>已经执行过了</color>");
            actionExecData.actionID = action.ActionId;
            actionExecData.unitid = Owner.UnitId;
            actionExecData.actionType = action.ActionType.GetDescription();
            actionExecData.targetNames = new List<string> { currentTarget.Owner.UnitName };
#endif
            if (exec)
            {
                bool redirectedByProtect = false;
                if (_protectedTarget != null)
                {
                    action.SkipAppendIsAlreadyExeced = true;
                }

                if (SkillDefine.ProtectEnableDic[action.ActionType] && (int)action.TargetAssignment == 1 && !_ignoreProtect && !action.IgnoreProtect && currentTarget != null)
                {
                    if (skill.ProtectParts.ContainsKey(currentTarget))
                    {
                        var protectedValue = skill.ProtectParts[currentTarget];
                        var ownerUnit = currentTarget.Owner;
                        if (ownerUnit != null && ownerUnit.ProtectionTargetData != null)
                        {
                            // var battleEffectPool = GetBattleEffectPool();
                            // var battleManager = GetBattleManager();
                            // ownerUnit.ProtectionTargetData.StartEffect(
                            // ownerUnit, 
                            // battleEffectPool, 
                            // battleManager, 
                            // action.ActionType);
                        }
                        action.ProtectedParts = currentTarget;
                        action.SkipAppendIsAlreadyExeced = true;
                        if (protectedValue != null)
                        {
                            hasProtected = false;
                            finalProtectedTarget = currentTarget;
                            currentTarget = protectedValue;
                            redirectedByProtect = true;
                        }
                        else
                        {
                            finalProtectedTarget = null;
                        }
                    }
                    else
                    {
                        var ownerUnit = currentTarget.Owner;
                        // A count or removal callback may install a new protection during TryExec.
                        var protection = ownerUnit != null ? ownerUnit.ProtectionTargetData : null;
                        if (protection != null)
                        {
                            if (protection.TryExec())
                            {
                                // var battleEffectPool = GetBattleEffectPool();
                                // var battleManager = GetBattleManager();
                                // protection.StartEffect(
                                // ownerUnit, 
                                // battleEffectPool, 
                                // battleManager, 
                                // action.ActionType);

                                currentTarget = protection.ProtectionParts;
                                skill.ProtectParts[target] = currentTarget;
                                action.ProtectedParts = target;
                                action.SkipAppendIsAlreadyExeced = true;
                                hasProtected = false;
                                finalProtectedTarget = target;
                                redirectedByProtect = true;

                                // if (target.Owner != null && target.Owner.ProtectionSourceData != null)
                                // {
                                // target.Owner.ProtectionSourceData.StartEffect(
                                // actualTarget.Owner,
                                // battleEffectPool,
                                // battleManager,
                                // action.ActionType);
                                // }
                            }
                            else
                            {
                                finalProtectedTarget = null;
                            }
                        }
                    }
                }

                if (currentTarget != null && action.AlreadyExecedData != null)
                {
                    if (!action.AlreadyExecedData.ContainsKey(currentTarget.Owner) ||
                        !action.AlreadyExecedData[currentTarget.Owner].ContainsKey(num))
                    {
                        action.AppendTargetNum(currentTarget.Owner, num);
                    }
                    else
                    {
                    }
                }
                if (redirectedByProtect && currentTarget != null)
                {
                    isResisted = currentTarget.ResistStatus(action.ActionType, actionDetail, currentTarget.Owner, _last, true, currentTarget, skill);
                    if (isResisted)
                    {
                        exec = false;
                    }
                }
                if (exec)
                {
#if !REDUCE_ANALYSE
                    actionExecData.targetNames = new List<string> { currentTarget.Owner.UnitName };
#endif

                    int index = skill.ActionParameters.FindIndex(a => a == action) + 1;
                    int index2 = skill.ActionParameters.Count;
                    if (!battleManager.skipping)
                    {
                        var skillName = string.IsNullOrEmpty(skill.SkillName) ? skill.SkillId.ToString() : skill.SkillName;
                        var targetName = currentTarget.Owner.UnitName;
                        if (finalProtectedTarget != null)
                        {
                            targetName = "由" + finalProtectedTarget.Owner.UnitName + " -> " + targetName;
                        }
                        Owner.UIManager.LogMessage("执行技能" + skillName + "(" + index + "/" + index2 + ")" + ",目标" + targetName, eLogMessageType.EXEC_ACTION, Owner);
                    }

#if !REDUCE_ANALYSE
                    var detail = action.GetSkillDetail(Owner, skill);
                    if (!string.IsNullOrEmpty(detail))
                        actionExecData.describe += $"<color=#c080ff><size=10>{detail}\n</size></color>";
#endif
                    action.PreExecAction();
                    action.ExecAction(Owner, currentTarget, num, this, skill, starttime, dictionary,
                        _valueDictionary,a=>
                        {
#if !REDUCE_ANALYSE
                        actionExecData.describe += a;
                        //if (b > 0)
                        //    actionExecData.damageList.Add(b);
#endif
                    });
                    action.SkipAppendIsAlreadyExeced = false;
                }
            }
            if (!exec)
            {
                action.SkipAppendIsAlreadyExeced = false;
#if !REDUCE_ANALYSE
                actionExecData.describe = "执行失败，原因：" + (isResisted?"<color=#FF0000>被抵抗</color>": "<color=#FF0000>已经执行过了</color>");
#endif
            }
#if !REDUCE_ANALYSE
            actionExecData.result = isResisted ? UnitActionExecData.ActionState.MISS : UnitActionExecData.ActionState.NORMAL;
#endif
            Owner.SemanOnExecAction?.Invoke(Owner.UnitId, skill.SkillId);
#if !REDUCE_ANALYSE
            if (!Owner.battleManager.skipping)
                Owner.NoSkipOnExecAction?.Invoke(Owner.UnitId, skill.SkillId, actionExecData);
            var a = skill.ActionParameters.Count(ap => ap.ActionType == action.ActionType);
            var b = skill.ActionParameters.Where(ap => ap.ActionType == action.ActionType).TakeWhile(ap => ap != action).Count();

            Owner.lastCritPoint = new UnitCtrl.CritPoint
            {
                description = $"{skill.SkillName}的{(a == 1 ? "" : $"第{b}个")}{action.ActionType.GetDescription()}执行",
                description2 = (skill.SkillId == 1 ? Owner.UnitNameEx : string.Empty) + (string.IsNullOrEmpty(skill.SkillName) ? skill.SkillId.ToString() : skill.SkillName),
                priority = UnitCtrl.eCritPointPriority.ExecAction
            };
#endif
            //change end
            if (action.ActionType == eActionType.REFLEXIVE)
                return;
            if (!action.HitOnceDic.ContainsKey(currentTarget))
            {
                ExecChildrenAction(action, skill, currentTarget, num, starttime, dictionary, _execChildNoFrame, finalProtectedTarget);
            }
            else
            {
                if (num != action.ExecTime.Length - 1)
                    return;

#if !REDUCE_ANALYSE
                if (action.ActionChildrenIndexes.Count > 0 &&
                    action.HitOnceProbDic.TryGetValue(currentTarget, out var val) && val != null)
                {
                    var children = string.Join(",",
                        action.ActionChildrenIndexes.Select(id => skill.ActionParameters[id]));
                    val.description += $"(可能影响到技能{children}的执行，原定{(action.HitOnceDic[currentTarget] ? "执行" : "未执行")})";
                }
#endif
                if (action.HitOnceDic[currentTarget])
                {
                    ExecChildrenAction(action, skill, currentTarget, num, starttime, dictionary, _execChildNoFrame, finalProtectedTarget);
                }
                else
                {
                    for (int index = 0; index < action.ActionChildrenIndexes.Count; ++index)
                    {
                        ActionParameter actionParameter = skill.ActionParameters[action.ActionChildrenIndexes[index]];
                        if (actionParameter.OnActionEnd != null)
                            actionParameter.OnActionEnd();
                    }
                }
            }
        }

        public void ExecChildrenAction(
          ActionParameter action,
          Skill skill,
          BasePartsData target,
          int num,
          float starttime,
          Dictionary<int, bool> enabledChildAction, 
          bool _execNoFrame,
          BasePartsData protectedTarget)
        {
            int index = 0;
            for (int count = action.ActionChildrenIndexes.Count; index < count; ++index)
            {
                //int actionChildrenIndex = action.ActionChildrenIndexes[index];
                //if ((skill.ActionParameters[actionChildrenIndex].ActionType != eActionType.MODE_CHANGE || skill.ActionParameters[actionChildrenIndex].ActionDetail1 != 3) && (!enabledChildAction.ContainsKey(skill.ActionParameters[actionChildrenIndex].ActionId) || enabledChildAction[skill.ActionParameters[actionChildrenIndex].ActionId]) && (action.ActionType != eActionType.ATTACK || num == action.ExecTime.Length - 1))
                //    AppendCoroutine(ExecActionWithDelayAndTarget(skill.ActionParameters[actionChildrenIndex], skill, target, starttime), ePauseType.SYSTEM, skill.BlackOutTime > 0.0 ? Owner : null);
                ActionParameter actionParameter = skill.ActionParameters[action.ActionChildrenIndexes[index]];

                BasePartsData childProtectedTarget = null;
                if (protectedTarget != null)
                {
                    if (SkillDefine.ProtectEnableDic[actionParameter.ActionType] && !actionParameter.IgnoreProtect)
                        childProtectedTarget = protectedTarget;
                    else
                        target = protectedTarget;
                }
                if ((actionParameter.ActionType == eActionType.MODE_CHANGE && actionParameter.ActionDetail1 == 3) || (enabledChildAction.ContainsKey(actionParameter.ActionId) && !enabledChildAction[actionParameter.ActionId]) || (action.ActionType == eActionType.ATTACK && num != action.ExecTime.Length - 1) || (action.ActionType == eActionType.ENVIRONMENT)) // TODO fix real logic
                {
                    continue;
                }
                if (actionParameter.TargetSort != PriorityPattern.PARENT_TARGET_PARTS)
                {

                    if (!_execNoFrame)
                    {
                        AppendCoroutine(ExecActionWithDelayAndTarget(actionParameter, skill, target, starttime, false, true, false, childProtectedTarget), ePauseType.SYSTEM, (skill.BlackOutTime > 0f) ? Owner : null);
                        continue;
                    }
                    actionParameter.AppendTargetNum(target.Owner, 0);
                    ExecAction(actionParameter, skill, target, 0, starttime, true, childProtectedTarget);

                    //AppendCoroutine(ExecActionWithDelayAndTarget(actionParameter, skill, target, starttime), ePauseType.SYSTEM, (skill.BlackOutTime > 0f) ? Owner : null);
                }
                else
                {
                    if (!target.Owner.IsPartsBoss || actionParameter.ExecedMultiBossList.Contains(target.Owner))
                    {
                        continue;
                    }
                    foreach (PartsData item in target.Owner.BossPartsListForBattle)
                    {
                        if (item.GetTargetable())
                        {
                            if (!_execNoFrame)
                            {
                                AppendCoroutine(ExecActionWithDelayAndTarget(actionParameter, skill, item, starttime, false, true, false, childProtectedTarget), ePauseType.SYSTEM, (skill.BlackOutTime > 0f) ? Owner : null);
                                continue;
                            }
                            actionParameter.AppendTargetNum(target.Owner, 0);
                            ExecAction(actionParameter, skill, target, 0, starttime, true, childProtectedTarget);
                            // AppendCoroutine(ExecActionWithDelayAndTarget(actionParameter, skill, item, starttime), ePauseType.SYSTEM, (skill.BlackOutTime > 0f) ? Owner : null);
                        }
                    }
                    actionParameter.ExecedMultiBossList.Add(target.Owner);
                }
            }
        }
        private void initWhenNoTarget(ActionParameter _action, Skill _skill)
        {
            _action.OnInitWhenNoTarget.Call();
            Queue<int> queue = new Queue<int>(_action.ActionChildrenIndexes);
            while (queue.Count > 0)
            {
                ActionParameter actionParameter = _skill.ActionParameters[queue.Dequeue()];
                actionParameter.OnInitWhenNoTarget.Call();
                for (int i = 0; i < actionParameter.ActionChildrenIndexes.Count; i++)
                {
                    queue.Enqueue(actionParameter.ActionChildrenIndexes[i]);
                }
            }
        }

        private IEnumerator createNormalPrefabWithDelay(
          NormalSkillEffect _skilleffect,
          Skill _skill,
          bool _first = false,
          bool _skipCutIn = false,
          bool _isFirearmEndEffect = false,
          bool _modeChangeEndEffect = false)
        {
            float time = _first ? _skill.CutInSkipTime : 0.0f;
            string key = Owner.IsLeftDir || Owner.IsForceLeftDirOrPartsBoss ? _skilleffect.PrefabLeft.name : _skilleffect.Prefab.name;
            if (battleManager.DAIFDPFABCM.ContainsKey(key))
            {
              GameObject gameObject = battleManager.DAIFDPFABCM[key];
              if (gameObject == null)
              {
                yield break;
              }

              battleManager.DAIFDPFABCM.Remove(key);
              Destroy(gameObject);
            }
            else if (_skilleffect.IsReaction)
              battleManager.DAIFDPFABCM.Add(key, null);
            int generateEffectCount = 0;
            float[] execTime = _skilleffect.ExecTime;
            switch (_skilleffect.EffectBehavior)
            {
                case eEffectBehavior.NORMAL:
                case eEffectBehavior.FIREARM:
                case eEffectBehavior.WORLD_POS_CENTER:
                case eEffectBehavior.TARGET_CENTER:
                case eEffectBehavior.SKILL_AREA_RANDOM:
                    generateEffectCount = execTime.Length;
                    break;
                case eEffectBehavior.SERIES:
                case eEffectBehavior.SERIES_FIREARM:
                    generateEffectCount = _skilleffect.TargetAction.TargetList.Count;
                    break;
            }
            bool[] execed = new bool[generateEffectCount];
            for (int execTimeIndex = 0; execTimeIndex < generateEffectCount; ++execTimeIndex)
            {
                float waitTime = 0.0f;
                if (_skill.AnimId != eSpineCharacterAnimeId.ATTACK || !UseDefaultDelay || (_skilleffect.EffectBehavior != eEffectBehavior.FIREARM || !BattleDefine.WEAPON_EFFECT_DELAY_DIC.TryGetValue(Owner.WeaponMotionType, out waitTime)))
                    waitTime = execTime.Length - 1 >= execTimeIndex ? execTime[execTimeIndex] : (execTime.Length < 2 ? execTime[0] : (execTime[execTime.Length - 1] - execTime[execTime.Length - 2]) * (execTimeIndex - execTime.Length + 1) + execTime[execTime.Length - 1]);
                if (!execed[execTimeIndex])
                {
                    float startTime = 0.0f;
                    if (!_skipCutIn || waitTime <= (double)_skill.CutInSkipTime && !BattleUtil.Approximately(waitTime, _skill.CutInSkipTime))
                    {
                        if (!_skipCutIn && waitTime < (double)_skill.CutInSkipTime && !_isFirearmEndEffect)
                        {
                            if (_skilleffect.PlayWithCutIn && Owner.PlayCutInFlag && Owner.MovieId != 0)
                                startTime = _skill.CutInSkipTime - waitTime;
                            else
                                continue;
                        }
                        do
                        {
                            yield return null;
                            time += BattleManager.DeltaTime_60fps;
                            if (_skill.Cancel || !Owner.gameObject.activeSelf || _modeChangeEndEffect && Owner.IsUnableActionState())
                                yield break;
                        }
                        while (waitTime > (double)time);
                        execed[execTimeIndex] = true;
                        BasePartsData _firearmEndTarget = null;
                        if (_skilleffect.EffectBehavior == eEffectBehavior.FIREARM || _skilleffect.EffectBehavior == eEffectBehavior.SERIES_FIREARM)
                        {
                            switch (_skilleffect.FireArmEndTarget)
                            {
                                case eEffectTarget.OWNER:
                                    _firearmEndTarget = Owner.GetFirstParts(true);
                                    break;
                                case eEffectTarget.ALL_TARGET:
                                    _firearmEndTarget = _skilleffect.TargetAction.TargetList[execTimeIndex];
                                    break;
                                case eEffectTarget.FORWARD_TARGET:
                                case eEffectTarget.BACK_TARGET:
                                    bool flag1 = _skilleffect.FireArmEndTarget == eEffectTarget.FORWARD_TARGET == !Owner.IsOther;
                                    List<BasePartsData> basePartsDataList1 = new List<BasePartsData>(_skilleffect.TargetAction.TargetList.GetRange(0, Mathf.Min(_skilleffect.TargetAction.TargetNum, _skilleffect.TargetAction.TargetList.Count)));
                                    basePartsDataList1.Sort((a, b) => a.GetPosition().x.CompareTo(b.GetPosition().x));
                                    if (basePartsDataList1.Count == 0)
                                    {
                                        yield break;
                                    }
                                    else
                                    {
                                        _firearmEndTarget = basePartsDataList1[flag1 ? 0 : basePartsDataList1.Count - 1];
                                        break;
                                    }
                            }
                        }
                        //if (UseSkillEffect)
                        //{
                            switch (_skilleffect.EffectTarget)
                            {
                                case eEffectTarget.OWNER:
                                    createNormalEffectPrefab(_skilleffect, _skill, Owner.GetFirstParts(true), _firearmEndTarget, true, startTime, _skipCutIn, execTimeIndex, _modeChangeEndEffect);
                                    continue;
                                case eEffectTarget.ALL_TARGET:
                                    switch (_skilleffect.EffectBehavior)
                                    {
                                        case eEffectBehavior.SERIES:
                                        case eEffectBehavior.SERIES_FIREARM:
                                            createNormalEffectPrefab(_skilleffect, _skill, _skilleffect.TargetAction.TargetList[execTimeIndex], _firearmEndTarget, true, startTime, _skipCutIn, execTimeIndex);
                                            continue;
                                        default:
                                            int index1 = 0;
                                            for (int count = _skilleffect.TargetAction.TargetList.Count; index1 < count && index1 < _skilleffect.TargetAction.TargetNum; ++index1)
                                                createNormalEffectPrefab(_skilleffect, _skill, _skilleffect.TargetAction.TargetList[index1], _firearmEndTarget, index1 == 0, startTime, _skipCutIn, execTimeIndex);
                                            continue;
                                    }
                                case eEffectTarget.FORWARD_TARGET:
                                case eEffectTarget.BACK_TARGET:
                                    bool flag2 = _skilleffect.EffectTarget == eEffectTarget.FORWARD_TARGET == !Owner.IsOther;
                                    List<BasePartsData> basePartsDataList2 = new List<BasePartsData>(_skilleffect.TargetAction.TargetList.GetRange(0, Mathf.Min(_skilleffect.TargetAction.TargetNum, _skilleffect.TargetAction.TargetList.Count)));
                                    basePartsDataList2.Sort((a, b) => a.GetPosition().x.CompareTo(b.GetPosition().x));
                                    if (basePartsDataList2.Count != 0)
                                    {
                                        createNormalEffectPrefab(_skilleffect, _skill, basePartsDataList2[flag2 ? 0 : basePartsDataList2.Count - 1], _firearmEndTarget, true, startTime, _skipCutIn, execTimeIndex);
                                    }
                                    continue;
                                case eEffectTarget.ALL_OTHER:
                                    List<UnitCtrl> unitCtrlList1 = Owner.IsOther ? battleManager.UnitList : battleManager.EnemyList;
                                    for (int index2 = 0; index2 < unitCtrlList1.Count; ++index2)
                                    {
                                        if ((long)unitCtrlList1[index2].Hp > 0L && !unitCtrlList1[index2].JudgeIsEtherialization(Owner))
                                            createNormalEffectPrefab(_skilleffect, _skill, unitCtrlList1[index2].GetFirstParts(true), _firearmEndTarget, true, startTime, _skipCutIn, execTimeIndex);
                                    }
                                    continue;
                                case eEffectTarget.ALL_UNIT_EXCEPT_OWNER:
                                    List<UnitCtrl> unitCtrlList2 = Owner.IsOther ? battleManager.EnemyList : battleManager.UnitList;
                                    for (int index2 = 0; index2 < unitCtrlList2.Count; ++index2)
                                    {
                                        if (unitCtrlList2[index2] != Owner && !unitCtrlList2[index2].IsDead && !unitCtrlList2[index2].JudgeIsEtherialization(Owner))
                                            createNormalEffectPrefab(_skilleffect, _skill, unitCtrlList2[index2].GetFirstParts(true), _firearmEndTarget, true, startTime, _skipCutIn, execTimeIndex);
                                    }
                                    continue;
                                default:
                                    continue;
                            }
                        //}
                    }
                }
            }
        }

        private IEnumerator createNormalPrefabWithDelayAndTarget(
          NormalSkillEffect _skilleffect,
          Skill _skill,
          float _delay,
          BasePartsData _target,
          bool _first)
        {
          float time = _first ? _skill.CutInSkipTime : 0.0f;
          if (_delay >= (double) time)
          {
            while (true)
            {
              time += BattleManager.DeltaTime_60fps;
              if (!_skill.Cancel)
              {
                if (_delay > (double) time)
                  yield return null;
                else
                  goto label_6;
              }
              else
                break;
            }
            yield break;
    label_6:
            if (_skilleffect.EffectTarget == eEffectTarget.OWNER)
              createNormalEffectPrefab(_skilleffect, _skill, Owner.GetFirstParts(true), null, false, 0.0f, false);
            else
              createNormalEffectPrefab(_skilleffect, _skill, _target, null, false, 0.0f, false);
          }
        }

        private void createNormalEffectPrefab(
          NormalSkillEffect _skillEffect,
          Skill _skill,
          BasePartsData _target,
          BasePartsData _firearmEndTarget,
          bool actionStart,
          float _starttime,
          bool _skipCutIn,
          int execTimeIndex = 0,
          bool _modeChangeEndEffect = false)
        {
          if (_skillEffect.EffectBehavior == eEffectBehavior.SERIES_FIREARM && !(_skillEffect.FireAction is AttackAction) && (!(_skillEffect.FireAction is RatioDamageAction) && !(_skillEffect.FireAction is UpperLimitAttackAction)) && (!(_skillEffect.FireAction is HealAction) && _skillEffect.AppendAndJudgeAlreadyExeced(_firearmEndTarget.Owner)) || (_skillEffect.TargetBranchId != 0 && _skillEffect.TargetBranchId != _skill.EffectBranchId || _skillEffect.TargetMotionIndex == 1 && _skill.LoopEffectAlreadyDone) || (_modeChangeEndEffect && StopModeChangeEndEffectCalled))
            return;
          GameObject prefab1 = null;
          SkillEffectCtrl prefab2 = createPrefab(_skillEffect, _skill, _target, ref prefab1);
          prefab2.InitializeSort();
          prefab2.SetStartTime(_starttime);
          //prefab2.PlaySe(this.Owner.SoundUnitId, this.Owner.IsLeftDir);
          prefab2.SetPossitionAppearanceType(_skillEffect, _target, Owner, _skill);
          prefab2.ExecAppendCoroutine(_skill.BlackOutTime > 0.0 ? Owner : null, prefab2 is AwakeUbNoneStopEffect);
          prefab2.SetTimeToDieByStartHp(Owner.StartHpPercent);
          if (_modeChangeEndEffect)
            Owner.ModeChangeEndEffectList.Add(prefab2);
          if (_skipCutIn)
            prefab2.OnAwakeWhenSkipCutIn();
          switch (_skillEffect.EffectBehavior)
          {
            case eEffectBehavior.FIREARM:
            case eEffectBehavior.SERIES_FIREARM:
              FirearmCtrl firearmCtrl = prefab2 as FirearmCtrl;
              List<ActionParameter> _actions = new List<ActionParameter>();
              if (_skillEffect.FireActionId != -1 & actionStart)
                _actions.Add(_skillEffect.FireAction);
              firearmCtrl.Initialize(_firearmEndTarget, _actions, _skill, actionStart ? _skillEffect.FireArmEndEffects : new List<NormalSkillEffect>(), Owner, _skillEffect.Height, _skill.BlackOutTime > 0.0, _skillEffect.IsAbsoluteFireArm, transform.position + (Owner.IsLeftDir ? -1f : 1f) * new Vector3(_skillEffect.AbsoluteFireDistance, 0.0f), _skillEffect.ShakeEffects, _skillEffect.FireArmEndTargetBone);
              firearmCtrl.OnHitAction = _skillEffect.EffectBehavior != eEffectBehavior.FIREARM ? fctrl =>
              { for (int index1 = 0; index1 < fctrl.ShakeEffects.Count; ++index1)
                {
                  if (fctrl.ShakeEffects[index1].TargetMotion == 0)
                    this.AppendCoroutine(this.StartShakeWithDelay(fctrl.ShakeEffects[index1], fctrl.Skill), ePauseType.VISUAL, (double) fctrl.Skill.BlackOutTime > 0.0 ? this.Owner : (UnitCtrl) null);
                }
                  if (_skillEffect.FireActionId != -1)
                      AppendCoroutine(ExecActionWithDelayAndTarget(_skillEffect.FireAction, _skill, _firearmEndTarget, 0.0f), ePauseType.SYSTEM, _skill.BlackOutTime > 0.0 ? Owner : null);
                  int index3 = 0;
                  for (int count = _skillEffect.FireArmEndEffects.Count; index3 < count; ++index3)
                      AppendCoroutine(createNormalPrefabWithDelayAndTarget(_skillEffect.FireArmEndEffects[index3], _skill, 0.0f, _firearmEndTarget, false), ePauseType.VISUAL, _skill.BlackOutTime > 0.0 ? Owner : null);
              } : new Action<FirearmCtrl>(onFirearmHit);
              break;
            case eEffectBehavior.WORLD_POS_CENTER:
              switch (_skillEffect.TrackDimension)
              {
                case eTrackDimension.X:
                  prefab2.SetWorldPosY(9.259259f);
                  break;
                case eTrackDimension.Y:
                  prefab2.SetWorldPosX(0.0f);
                  break;
                case eTrackDimension.NONE:
                  prefab2.transform.position = new Vector3(0.0f, 9.259259f, 0.0f);
                  break;
              }
              break;
            case eEffectBehavior.TARGET_CENTER:
              Vector3 vector3_1 = new Vector3();
              int index2 = 0;
              for (int count = _skillEffect.TargetAction.TargetList.Count; index2 < count; ++index2)
                vector3_1 += _skillEffect.TargetAction.TargetList[index2].GetPosition() / count;
              prefab2.transform.position = vector3_1;
              break;
            case eEffectBehavior.SKILL_AREA_RANDOM:
              Vector3 vector3_2 = new Vector3();
              int attackSide = GetAttackSide(_skillEffect.TargetAction.Direction, Owner);
              float num1 = attackSide < 1 ? -_skillEffect.TargetAction.TargetWidth : 0.0f;
              float num2 = attackSide > -1 ? _skillEffect.TargetAction.TargetWidth : 0.0f;
              float num3 = _skillEffect.TargetAction.ActionType == eActionType.REFLEXIVE ? _skillEffect.TargetAction.TargetList[0].GetPosition().x : transform.position.x;
              float num4 = num1 + num3;
              float num5 = num2 + num3;
              if (num4 < -(double) BattleDefine.BATTLE_FIELD_SIZE)
                num4 = -BattleDefine.BATTLE_FIELD_SIZE;
              if (num5 > (double) BattleDefine.BATTLE_FIELD_SIZE)
                num5 = BattleDefine.BATTLE_FIELD_SIZE;
              var xRandomData = new RandomData(Owner,_target.Owner,_skill.SkillId,8,0);
              vector3_2.x = (float) ((num4 + (num5 - (double) num4) * BattleManager.Random(0.0f, 1f, ref xRandomData)) / 540.0);
              var yRandomData = new RandomData(Owner, _target.Owner, _skill.SkillId, 8, 0);
              vector3_2.y += (float) (_skillEffect.CenterY + _skillEffect.DeltaY * (double) BattleManager.Random(-1f, 1f, ref yRandomData) + 9.25925922393799);
              prefab2.transform.position = vector3_2;
              break;
            case eEffectBehavior.SERIES:
              if (_skillEffect.FireActionId != -1)
              {
                AppendCoroutine(ExecActionWithDelayAndTarget(_skillEffect.FireAction, _skill, _target, 0.0f), ePauseType.SYSTEM, _skill.BlackOutTime > 0.0 ? Owner : null);
              }
              break;
          }
          prefab2.RestartTween();
        }

        private SkillEffectCtrl createPrefab(
          NormalSkillEffect skillEffect,
          Skill skill,
          BasePartsData target,
          ref GameObject prefab)
        {
          prefab = Owner.IsLeftDir || Owner.IsForceLeftDirOrPartsBoss ? skillEffect.PrefabLeft : skillEffect.Prefab;
          string name = prefab.name;
          SkillEffectCtrl effect = battleEffectPool.GetEffect(prefab,skillEffect.PrefabData, Owner);
          effect.transform.parent = ExceptNGUIRoot.Transform;
          skill.EffectObjs.Add(effect);
          if (skillEffect.TargetMotionIndex == 1)
          {
            skill.LoopEffectObjs.Add(effect);
            effect.OnEffectEnd += obj => skill.LoopEffectObjs.Remove(obj);
          }
          if (effect.IsRepeat && !(effect is FirearmCtrl))
          {
            target.Owner.RepeatEffectList.Add(effect);
            effect.OnEffectEnd += obj => target.Owner.RepeatEffectList.Remove(obj);
          }
          effect.OnEffectEnd += destroyedEffect => skill.EffectObjs.Remove(destroyedEffect);
          if (skillEffect.IsReaction)
            battleManager.DAIFDPFABCM[name] = effect.gameObject;
          return effect;
        }

        private void onFirearmHit(FirearmCtrl firearmCtrl)
        {
          if (firearmCtrl == null || firearmCtrl.FireTarget == null || firearmCtrl.Skill == null)
            return;
          for (int index = 0; index < firearmCtrl.ShakeEffects.Count; ++index)
          {
            if (firearmCtrl.ShakeEffects[index].TargetMotion == 0)
              this.AppendCoroutine(this.StartShakeWithDelay(firearmCtrl.ShakeEffects[index], firearmCtrl.Skill), ePauseType.VISUAL, (double) firearmCtrl.Skill.BlackOutTime > 0.0 ? this.Owner : (UnitCtrl) null);
          }
          int index1 = 0;
          for (int count = firearmCtrl.EndActions.Count; index1 < count; ++index1)
            ExecUnitActionWithDelay(firearmCtrl.EndActions[index1], firearmCtrl.Skill, false, true);
          int index2 = 0;
          for (int count = firearmCtrl.SkillHitEffects.Count; index2 < count; ++index2)
            AppendCoroutine(createNormalPrefabWithDelay(firearmCtrl.SkillHitEffects[index2], firearmCtrl.Skill, _isFirearmEndEffect: true), ePauseType.VISUAL, firearmCtrl.Skill.BlackOutTime > 0.0 ? Owner : null);
        }

        private void searchTargetUnit(
          ActionParameter actionParameter,
          Vector3 basePosition,
          Skill skill,
          bool _considerBodyWidth)
        {
            float x = Owner.lossyx;
            //float x = transform.parent.lossyScale.x;

            actionParameter.TargetList.Clear();
            bool isOther = Owner.IsOther;
            List<UnitCtrl> unitCtrlList1 = !Owner.IsConfusionOrConvert() ? (isOther ? battleManager.UnitList : battleManager.EnemyList) : (!isOther ? battleManager.UnitList : battleManager.EnemyList);
            List<UnitCtrl> unitCtrlList2 = isOther ? battleManager.EnemyList : battleManager.UnitList;
            List<UnitCtrl> unitCtrlList3 = null;
            switch (actionParameter.TargetAssignment)
            {
                case eTargetAssignment.OTHER_SIDE:
                    unitCtrlList3 = unitCtrlList1;
                    break;
                case eTargetAssignment.OLD_OWNER_SIDE:
                case eTargetAssignment.OWNER_SITE:
                    unitCtrlList3 = unitCtrlList2;
                    break;
                case eTargetAssignment.ALL:
                    unitCtrlList3 = new List<UnitCtrl>(battleManager.EnemyList);
                    unitCtrlList3.AddRange(battleManager.UnitList);
                    break;
            }
            switch (actionParameter.TargetSort)
            {
                case PriorityPattern.SUMMON:
                case PriorityPattern.ALL_SUMMON_RANDOM:
                    unitCtrlList3 = unitCtrlList3.FindAll(e => e.IsSummonOrPhantom);
                    break;
                case PriorityPattern.ATK_PHYSICS:
                    unitCtrlList3 = unitCtrlList3.FindAll(e => e.AtkType == 1);
                    break;
                case PriorityPattern.ATK_MAGIC:
                    unitCtrlList3 = unitCtrlList3.FindAll(e => e.AtkType == 2);
                    break;
                case PriorityPattern.OWN_SUMMON_RANDOM:
                    unitCtrlList3 = Owner.SummonUnitDictionary.Values.ToList().FindAll(e => !e.IdleOnly && !e.IsDead);
                    break;
                case PriorityPattern.NEAR_MY_TEAM_WITHOUT_OWNER:
                case PriorityPattern.ENERGY_ASC_BACK_WITHOUT_OWNER:
                case PriorityPattern.ATK_DEC_FORWARD_WITHOUT_OWNER:
                case PriorityPattern.HP_ASC_WITHOUT_OWNER:
                case PriorityPattern.MAGIC_STR_DEC_WITHOUT_OWNER_FORWARD:
                    unitCtrlList3 = unitCtrlList3.FindAll(e => e != Owner);
                    break;
                case PriorityPattern.ATK_DEC_FORWARD_WITHOUT_OWNER_AND_MAGIC_CHARA:
                    unitCtrlList3 = unitCtrlList3.FindAll(e => e != Owner && e.AtkType == 1);
                    break;
                case PriorityPattern.FLIGHT_ONLY:
                    unitCtrlList3 = unitCtrlList3.FindAll(e => e.IsAbnormalState(UnitCtrl.eAbnormalState.FLIGHT));
                    break;
                default:
                    var target_type = (PriorityPattern)((int)actionParameter.TargetSort / 1000 * 1000);
                    switch (target_type)
                    {
                        case PriorityPattern.NEAR_WITHOUT_TARGET_ABNORMAL_STATE:
                        case PriorityPattern.FAR_WITHOUT_TARGET_ABNORMAL_STATE:
                            unitCtrlList3 = unitCtrlList3.FindAll(
                                e => e.IsAbnormalState((UnitCtrl.eAbnormalState)((int)actionParameter.TargetSort % 1000)));
                            break;
                        case PriorityPattern.NEAR_SEAL_ENCHANTED:
                            eStateIconType seal_icon = (eStateIconType)((int)actionParameter.TargetSort % 1000);
                            unitCtrlList3 = unitCtrlList3.FindAll(
                                e => e.SealDictionary != null &&
                                e.SealDictionary.ContainsKey(seal_icon) && 
                                e.SealDictionary[seal_icon].GetCurrentCount() > 0);
                            break;
                        case PriorityPattern.NEAR_TALENT:
                            unitCtrlList3 = unitCtrlList3.FindAll(e => e.TalentIds != null && 
                            e.TalentIds.Contains((int)actionParameter.TargetSort % 1000));
                            break;
                        case PriorityPattern.NEAR_TALENT_WITHOUT_OWNER:
                            unitCtrlList3 = unitCtrlList3.FindAll(e => e.TalentIds != null && 
                            e.TalentIds.Contains((int)actionParameter.TargetSort % 1000) && 
                            e != Owner);
                            break;
                        default:
                            // Debug.LogWarning((object)("Unknown TargetSort: " + actionParameter.TargetSort.ToString()));
                            break;
                    }
                    break;
            }
            float num = actionParameter.TargetWidth;
            BasePartsData basePartsData1 = null;
            if (actionParameter.TargetSort == PriorityPattern.BACK || actionParameter.TargetSort == PriorityPattern.FORWARD)
            {
                int index1 = 0;
                for (int count = unitCtrlList3.Count; index1 < count; ++index1)
                {
                    UnitCtrl _unitCtrl = unitCtrlList3[index1];
                    if (judgeIsTarget(_unitCtrl, actionParameter))
                    {
                        if (_unitCtrl.IsPartsBoss)
                        {
                            for (int index2 = 0; index2 < _unitCtrl.BossPartsListForBattle.Count; ++index2)
                            {
                                PartsData partsData = _unitCtrl.BossPartsListForBattle[index2];
                                if (partsData.GetTargetable())
                                    actionParameter.TargetList.Add(partsData);
                            }
                        }
                        else
                            actionParameter.TargetList.Add(_unitCtrl.GetFirstParts());
                    }
                }
            }
            else
            {
                int attackSide = GetAttackSide(actionParameter.Direction, Owner);
                if (num <= 0.0)
                    num = skill.SkillId == 1 ? Owner.SearchAreaSize : skill.skillAreaWidth;
                float _start = attackSide < 1 ? -num : 0.0f;
                float _end = attackSide > -1 ? num : 0.0f;
                int index1 = 0;
                for (int count = unitCtrlList3.Count; index1 < count; ++index1)
                {
                    UnitCtrl _unitCtrl = unitCtrlList3[index1];
                    if (!_unitCtrl.IsPartsBoss)
                    {
                        if (judgeIsInTargetArea(actionParameter, basePosition, _considerBodyWidth, x, _start, _end, _unitCtrl.GetFirstParts()))
                        {
                            if (judgeIsTarget(_unitCtrl, actionParameter))
                                actionParameter.TargetList.Add(_unitCtrl.GetFirstParts());
                            else if ((long)_unitCtrl.Hp <= 0L)
                                basePartsData1 = _unitCtrl.GetFirstParts();
                        }
                    }
                    else
                    {
                        bool flag = actionParameter.TargetSort == PriorityPattern.HP_ASC || actionParameter.TargetSort == PriorityPattern.HP_DEC || (actionParameter.TargetSort == PriorityPattern.ENERGY_ASC || actionParameter.TargetSort == PriorityPattern.ENERGY_DEC) || actionParameter.TargetSort == PriorityPattern.ENERGY_REDUCING;
                        BasePartsData basePartsData2 = null;
                        for (int index2 = 0; index2 < _unitCtrl.BossPartsListForBattle.Count; ++index2)
                        {
                            PartsData partsData = _unitCtrl.BossPartsListForBattle[index2];
                            if (judgeIsInTargetArea(actionParameter, basePosition, _considerBodyWidth, x, _start, _end, partsData) && judgeIsTarget(_unitCtrl, actionParameter))
                            {
                                if (flag)
                                {
                                    if (basePartsData2 == null)
                                    {
                                        basePartsData2 = partsData;
                                    }
                                    else
                                    {
                                        float _a = Mathf.Abs(basePartsData2.GetPosition().x - Owner.transform.position.x);
                                        float _b = Mathf.Abs(partsData.GetPosition().x - Owner.transform.position.x);
                                        if (_a > (double)_b || BattleUtil.Approximately(_a, _b))
                                            basePartsData2 = partsData;
                                    }
                                }
                                else
                                    actionParameter.TargetList.Add(partsData);
                            }
                        }
                        if (basePartsData2 != null)
                            actionParameter.TargetList.Add(basePartsData2);
                    }
                }
            }
            filterTargetByFlight(actionParameter);
            if (!(actionParameter.TargetSort != PriorityPattern.NEAR || actionParameter.TargetList.Count != 0 || (basePartsData1 == null || Owner.IsConfusionOrConvert()))){
                actionParameter.TargetList.Add(basePartsData1);
            }
        }
        private bool isInActionTargetArea(Skill _skill, ActionParameter _action, Vector3 _basePosition, bool _considerBodyWidth, BasePartsData _checkUnitCtrl)
        {
            int attackSide = GetAttackSide(_action.Direction, Owner);
            float num = _action.TargetWidth;
            if (num <= 0f)
            {
                num = ((_skill.SkillId == 1) ? Owner.SearchAreaSize : _skill.skillAreaWidth);
            }
            float start = ((attackSide != 1) ? (0f - num) : 0f);
            float end = ((attackSide != -1) ? num : 0f);
            return judgeIsInTargetArea(_action, _basePosition, _considerBodyWidth, transform.parent.lossyScale.x, start, end, _checkUnitCtrl);
        }
        private bool judgeIsInTargetArea(
          ActionParameter _actionParameter,
          Vector3 _basePosition,
          bool _considerBodyWidth,
          float _parentLossyScale,
          float _start,
          float _end,
          BasePartsData _unitCtrl)
        {
            /* if (!_unitCtrl.GetTargetable())
                 return false;
             float _a = (float)(_unitCtrl.GetPosition().x / (double)_parentLossyScale - _basePosition.x / (double)_parentLossyScale);
             float bodyWidth = _unitCtrl.GetBodyWidth();
             if (_considerBodyWidth)            
                 bodyWidth += Owner.BodyWidth;

             float _b1 = _start - bodyWidth * 0.5f;
             float _b2 = _end + bodyWidth * 0.5f;
             return _a >= (double)_b1 && _a <= (double)_b2 || (BattleUtil.Approximately(_a, _b1) || BattleUtil.Approximately(_a, _b2)) || _actionParameter.Direction == DirectionType.ALL;
         */
            if (_actionParameter.Direction == DirectionType.FRONT_WITHOUT_SUMMON
            || _actionParameter.Direction == DirectionType.FRONT_AND_BACK_WITHOUT_SUMMON
            || _actionParameter.Direction == DirectionType.ALL_WITHOUT_SUMMON)
            {
                if (_unitCtrl.Owner.IsPhantom || _unitCtrl.Owner.IsSummon)
                {
                    return false;
                }
            }
            if (!_unitCtrl.GetTargetable())
            {
                return false;
            }
            float num = _unitCtrl.GetPosition().x / _parentLossyScale - _basePosition.x / _parentLossyScale;
            float num2 = _unitCtrl.GetBodyWidth();
            if (_considerBodyWidth)
            {
                num2 += Owner.BodyWidth;
            }
            float num3 = _start - num2 * 0.5f;
            float num4 = _end + num2 * 0.5f;
            if ((!(num >= num3) || !(num <= num4)) && !BattleUtil.Approximately(num, num3) && !BattleUtil.Approximately(num, num4))
            {
                return _actionParameter.Direction == DirectionType.ALL || _actionParameter.Direction == DirectionType.ALL_INCLUDE_FLIGHT || _actionParameter.Direction == DirectionType.ALL_WITHOUT_SUMMON;
            }
            return true;
        }

        /*private bool judgeIsTarget(UnitCtrl _unitCtrl, ActionParameter _actionParameter)
        {
            if (_unitCtrl.IsStealth || _unitCtrl.IsPhantom && _actionParameter.TargetSort != PriorityPattern.OWN_SUMMON_RANDOM || (_unitCtrl.IsDead || (long)_unitCtrl.Hp <= 0L) && !_unitCtrl.HasUnDeadTime)
                return false;
            return _actionParameter.TargetAssignment != eTargetAssignment.OTHER_SIDE || Owner != _unitCtrl;
        }*/
        private bool judgeIsTarget(UnitCtrl _unitCtrl, ActionParameter _actionParameter)
        {
            if (!_unitCtrl.JudgeIsEtherializationConsiderDebuffImmune(this.Owner, _actionParameter) && !_unitCtrl.IsStealth && (!_unitCtrl.IsPhantom || _actionParameter.TargetSort == PriorityPattern.OWN_SUMMON_RANDOM) && ((!_unitCtrl.IsDead && (long)_unitCtrl.Hp > 0) || _unitCtrl.HasUnDeadTime) && (_actionParameter.TargetAssignment != eTargetAssignment.OTHER_SIDE || Owner != _unitCtrl))
            {
                if (_actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE && _actionParameter.TargetNum == 1)
                {
                    return !_unitCtrl.IsAbnormalState(UnitCtrl.eAbnormalState.SPY);
                }
                return true;
            }
            return false;
        }

        public static int GetAttackSide(DirectionType _direction, UnitCtrl _owner)
        {
            switch (_direction)
            {
                case DirectionType.FRONT:
                case DirectionType.FRONT_INCLUDE_FLIGHT:
                case DirectionType.FRONT_WITHOUT_SUMMON:
                    return _owner.IsLeftDir ? -1 : 1;
                default:
                    return 0;
            }
        }

        private void sortTargetListByTargetPattern(
          ActionParameter _actionParameter,
          Transform _baseTransform,
          double _value,
          bool _quiet,
          Skill skill)
        {
            Func<BasePartsData, string> selector;
            switch (_actionParameter.TargetSort)
            {
                case PriorityPattern.HP_ASC:
                case PriorityPattern.HP_DEC:
                case PriorityPattern.HP_ASC_NEAR:
                case PriorityPattern.HP_DEC_NEAR:
                    selector = parts => $"{parts.Owner.UnitName}({(double)parts.Owner.Hp / parts.Owner.MaxHp:P2})";
                    break;
                case PriorityPattern.ENERGY_ASC:
                case PriorityPattern.ENERGY_DEC:
                case PriorityPattern.ENERGY_REDUCING:
                case PriorityPattern.ENERGY_ASC_NEAR:
                case PriorityPattern.ENERGY_DEC_NEAR:
                case PriorityPattern.ENERGY_DEC_NEAR_MAX_FORWARD:
                    selector = parts => $"{parts.Owner.UnitName}({(double)parts.Owner.Energy / UnitDefine.MAX_ENERGY:P2})";
                    break;
                case PriorityPattern.ATK_ASC:
                case PriorityPattern.ATK_DEC:
                case PriorityPattern.ATK_ASC_NEAR:
                case PriorityPattern.ATK_DEC_NEAR:
                    selector = parts => $"{parts.Owner.UnitName}({parts.GetAtkZero()})";
                    break;
                case PriorityPattern.MAGIC_STR_ASC:
                case PriorityPattern.MAGIC_STR_DEC:
                case PriorityPattern.MAGIC_STR_ASC_NEAR:
                case PriorityPattern.MAGIC_STR_DEC_NEAR:
                    selector = parts => $"{parts.Owner.UnitName}({parts.GetMagicStrZero()})";
                    break;
                case PriorityPattern.PHYSICS_OR_MAGIC_HIGH_ATTACK_DEC:
                case PriorityPattern.PHYSICS_OR_MAGIC_HIGH_ATTACK_ASC:
                    selector = parts => $"{parts.Owner.UnitName}({parts.GetAtkZero()}|{parts.GetMagicStrZero()})";
                    break;
                default:
                    selector = parts => $"{parts.Owner.UnitName}";
                    break;
            }

            void QuickSort(List<BasePartsData> _array, Func<BasePartsData, BasePartsData, int> _compare)
            {
#if REDUCE_ANALYSE
                if (_array.Count == 0)
                    return;
                UnitCtrl.FunctionalComparer<BasePartsData> instance = UnitCtrl.FunctionalComparer<BasePartsData>.Instance;
                instance.SetComparer(_compare);
                UnitCtrl.quickSortImpl(_array, 0, _array.Count - 1, instance);
#else
                _actionParameter.sortinfo = "";
                var str = $"对{skill.SkillName}({_actionParameter.ActionId % 100 + 1}/{skill.ActionParameters.Count})进行排序：\n" +
                    $"{string.Join("\n", _array.Select(p => p == null ? "null" : selector(p)).ToArray())}";
                _actionParameter.sortinfo += str + "\n";
                if (_array.Count == 0)
                    return;
                UnitCtrl.FunctionalComparer<BasePartsData> instance = UnitCtrl.FunctionalComparer<BasePartsData>.Instance;
                instance.SetComparer(_compare);
                UnitCtrl.quickSortImpl(_array, 0, _array.Count - 1, instance);
                var str2 = $"{Owner.UnitName}对{skill.SkillName}({_actionParameter.ActionId % 100 + 1}/{skill.ActionParameters.Count})排序结果\n" +
                    $"{string.Join("\n", _array.Select(p => p == null ? "null" : selector(p)).ToArray())}";
                _actionParameter.sortinfo += str2 + "\n";

                if (!battleManager.skipping)
                {
                    Owner.UIManager.LogMessage(str, eLogMessageType.EXEC_ACTION, Owner);
                    Owner.UIManager.LogMessage(str2, eLogMessageType.EXEC_ACTION, Owner);
                }
#endif
            }

            List<BasePartsData> targetList = _actionParameter.TargetList;
#if !NO_PROB_EVENT
            var lst = targetList.Select(part => new BasePartsDataEx
            {
                Energy = part.Owner.Energy,
                Hp = part.Owner.Hp,
                MaxHp = part.Owner.MaxHp,
                GetMagicStrZeroEx = (DoubleWithEx)part.GetMagicStrZeroEx(),
                GetAtkZeroEx = (DoubleWithEx)part.GetAtkZeroEx(),
                UnitName = part.Owner.UnitNameEx,
                hash = part.GetHashCode()
            }).ToList();
#endif

            void AddProbEvent(Func<BasePartsDataEx, BasePartsDataEx, int, int> _compare,
                Func<BasePartsDataEx, DoubleWithEx> getter)
            {
#if !NO_PROB_EVENT
                if (_actionParameter.TargetNum != 1) return;
                if (_actionParameter.TargetList.Count == 0) return;
                var nth = _actionParameter.TargetNth;
                var tgt = targetList[Math.Min(lst.Count - 1, nth)];
                var tgth = tgt.GetHashCode();
                var evt = new ProbEvent
                {
                    unit = Owner.UnitNameEx,
                    predict = hash =>
                    {
                        var lst2 = new List<BasePartsDataEx>(lst);
                        var instance = UnitCtrl.FunctionalComparer<BasePartsDataEx>.Instance;
                        instance.SetComparer((a, b) => _compare(a, b, hash));
                        UnitCtrl.quickSortImpl(lst2, 0, lst2.Count - 1, instance);
                        return lst2[Math.Min(lst2.Count - 1, nth)].hash != tgth;
                    },
                    exp = hash =>
                    {
                        var rnd = new System.Random(hash);
                        return $"\n qsort = {tgt.Owner.UnitNameEx}:\n{string.Join("\n", lst.Select(u => getter(u).ToExpression(rnd.Next())).Prepend($"{tgt.Owner.UnitNameEx}:"))}";
                    },
                    enabled = false,
                    description =
                        $"({BattleHeaderController.CurrentFrameCount}){Owner.UnitNameEx}的{(Owner.CurrentSkillId == 1 ? "普攻" : $"{skillDictionary[Owner.CurrentSkillId].SkillName}技能({Owner.CurrentSkillId})")}打歪(原定目标: {tgt.Owner.UnitNameEx})"
                };
                _actionParameter.relatedEvent = evt;
                GuildCalculator.Instance.dmglist.Add(evt);
#endif
            }

            switch (_actionParameter.TargetSort)
            {
                case PriorityPattern.RANDOM:
                case PriorityPattern.RANDOM_ONCE:
                case PriorityPattern.ALL_SUMMON_RANDOM:
                case PriorityPattern.OWN_SUMMON_RANDOM:
                    int count = targetList.Count;
                    while (count > 1)
                    {
                        var randomData = new RandomData(null,null,_actionParameter.ActionId,10,count);
                        int index = BattleManager.Random(0, count, ref randomData);
                        --count;
                        BasePartsData basePartsData = targetList[index];
                        targetList[index] = targetList[count];
                        targetList[count] = basePartsData;
                    }
                    break;
                case PriorityPattern.NEAR:
                case PriorityPattern.NEAR_MY_TEAM_WITHOUT_OWNER:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareDistanceAsc);
                    break;
                case PriorityPattern.FAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareDistanceDec);
                    break;
                case PriorityPattern.HP_ASC:
                    QuickSort(targetList, UnitCtrl.CompareLifeAsc);
                    AddProbEvent(UnitCtrl.CompareLifeAsc, u => (DoubleWithEx)u.Hp / u.MaxHp);
                    break;
                case PriorityPattern.HP_DEC:
                    QuickSort(targetList, UnitCtrl.CompareLifeDec);
                    AddProbEvent(UnitCtrl.CompareLifeDec, u => (DoubleWithEx)u.Hp / u.MaxHp);
                    break;
                case PriorityPattern.OWNER:
                    targetList.Clear();
                    targetList.Add(Owner.GetFirstParts(_basePos: (-BattleDefine.BATTLE_FIELD_SIZE)));
                    break;
                case PriorityPattern.FORWARD:
                case PriorityPattern.BACK:
                    bool _isForwardPattern = _actionParameter.TargetSort == PriorityPattern.FORWARD;
                    sortTargetPosition(targetList, _isForwardPattern, Owner.CompareLeft, Owner.CompareRight);
                    break;
                case PriorityPattern.ABSOLUTE_POSITION:
                    targetList.Clear();
                    targetList.Add(Owner.GetFirstParts(true));
                    break;
                case PriorityPattern.ENERGY_DEC:
                    QuickSort(targetList, UnitCtrl.CompareEnergyDec);
                    AddProbEvent(UnitCtrl.CompareEnergyDec, u => u.Energy);
                    break;
                case PriorityPattern.ENERGY_ASC:
                case PriorityPattern.ENERGY_REDUCING:
                    QuickSort(targetList, UnitCtrl.CompareEnergyAsc);
                    AddProbEvent(UnitCtrl.CompareEnergyAsc, u => u.Energy);
                    break;
                case PriorityPattern.ATK_DEC:
                    QuickSort(targetList, UnitCtrl.CompareAtkDec);
                    AddProbEvent(UnitCtrl.CompareAtkDec, u => u.GetAtkZeroEx);
                    break;
                case PriorityPattern.ATK_ASC:
                    QuickSort(targetList, UnitCtrl.CompareAtkAsc);
                    AddProbEvent(UnitCtrl.CompareAtkAsc, u => u.GetAtkZeroEx);
                    break;
                case PriorityPattern.MAGIC_STR_DEC:
                    QuickSort(targetList, UnitCtrl.CompareMagicStrDec);
                    AddProbEvent(UnitCtrl.CompareMagicStrDec, u => u.GetMagicStrZeroEx);
                    break;
                case PriorityPattern.MAGIC_STR_ASC:
                    QuickSort(targetList, UnitCtrl.CompareMagicStrAsc);
                    AddProbEvent(UnitCtrl.CompareMagicStrAsc, u => u.GetMagicStrZeroEx);
                    break;
                case PriorityPattern.BOSS:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareBoss);
                    break;
                case PriorityPattern.HP_ASC_NEAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareLifeAscNear);
                    break;
                case PriorityPattern.HP_DEC_NEAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareLifeDecNear);
                    break;
                case PriorityPattern.ENERGY_DEC_NEAR:                
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareEnergyDecNear);
                    break;
                case PriorityPattern.ENERGY_DEC_NEAR_MAX_FORWARD:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareEnergyDecNearForward);
                    break;
                case PriorityPattern.ENERGY_ASC_NEAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareEnergyAscNear);
                    break;
                case PriorityPattern.ATK_DEC_NEAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareAtkDecNear);
                    break;
                case PriorityPattern.ATK_ASC_NEAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareAtkAscNear);
                    break;
                case PriorityPattern.MAGIC_STR_DEC_NEAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareMagicStrDecNear);
                    break;
                case PriorityPattern.MAGIC_STR_ASC_NEAR:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareMagicStrAscNear);
                    break;
                case PriorityPattern.SHADOW:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareShadow);
                    break;
                case PriorityPattern.HP_VALUE_DEC_NEAR_FORWARD:
                    Owner.BaseX = _baseTransform.position.x;
                    sortTargetPosition(targetList, true, Owner.CompareLifeValueDecSameLeft, Owner.CompareLifeValueDecSameRight);
                    break;
                case PriorityPattern.HP_VALUE_ASC_NEAR_FORWARD:
                    Owner.BaseX = _baseTransform.position.x;
                    sortTargetPosition(targetList, true, Owner.CompareLifeValueAscSameLeft, Owner.CompareLifeValueAscSameRight);
                    break;
                case PriorityPattern.PHYSICS_OR_MAGIC_HIGH_ATTACK_DEC:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareHigherAtkOrMagicStrDecSameNear);
                    break;
                case PriorityPattern.PHYSICS_OR_MAGIC_HIGH_ATTACK_ASC:
                    Owner.BaseX = _baseTransform.position.x;
                    targetList.Sort(Owner.CompareHigherAtkOrMagicStrAscSameNear);
                    break;
                case PriorityPattern.ALL_ENEMY_INCLUDE_STEALTH:
                    targetList.Clear();
                    using (List<UnitCtrl>.Enumerator enumerator = (this.Owner.IsOther ? this.battleManager.UnitList : this.battleManager.EnemyList).GetEnumerator())
                    {
                        while (enumerator.MoveNext())
                        {
                            UnitCtrl unitCtrl = enumerator.Current;
                            if (!unitCtrl.IsPartsBoss)
                            {
                                targetList.Add(unitCtrl.GetFirstParts(false, 0f));
                            }
                            else
                            {
                                foreach (PartsData partsData in unitCtrl.BossPartsListForBattle)
                                {
                                    if (partsData.GetTargetable())
                                    {
                                        targetList.Add(partsData);
                                    }
                                }
                            }
                        }
                        break;
                    }
                    bool isForwardPattern = _actionParameter.TargetSort == PriorityPattern.FORWARD;
                    this.sortTargetPosition(targetList, isForwardPattern, new Comparison<BasePartsData>(this.Owner.CompareLeft), new Comparison<BasePartsData>(this.Owner.CompareRight));
                case PriorityPattern.ENERGY_ASC_BACK_WITHOUT_OWNER:
                    this.sortTargetPosition(targetList, false, new Comparison<BasePartsData>(this.Owner.CompareEnergyAscSameLeft), new Comparison<BasePartsData>(this.Owner.CompareEnergyAscSameRight));
                    break;
                case PriorityPattern.ATK_DEC_FORWARD_WITHOUT_OWNER:
                case PriorityPattern.ATK_DEC_FORWARD_WITHOUT_OWNER_AND_MAGIC_CHARA:
                    this.sortTargetPosition(targetList, _actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE, new Comparison<BasePartsData>(this.Owner.CompareAtkDecSameLeft), new Comparison<BasePartsData>(this.Owner.CompareAtkDecSameRight));
                    break;
                case PriorityPattern.HP_ASC_WITHOUT_OWNER:
                    this.sortTargetPosition(targetList,
                        _actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE,
                        new Comparison<BasePartsData>(this.Owner.CompareHpAscSameLeft),
                        new Comparison<BasePartsData>(this.Owner.CompareHpAscSameRight));
                    break;
                case PriorityPattern.ATK_DEF_ASC_FORWARD:
                    this.sortTargetPosition(targetList,
                        _actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE,
                        new Comparison<BasePartsData>(this.Owner.CompareAtkDefAscSameLeft),
                        new Comparison<BasePartsData>(this.Owner.CompareAtkDefAscSameRight));
                    break;
                case PriorityPattern.MAGIC_DEF_ASC_FORWARD:
                    this.sortTargetPosition(targetList,
                        _actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE,
                        new Comparison<BasePartsData>(this.Owner.CompareMagicDefAscSameLeft),
                        new Comparison<BasePartsData>(this.Owner.CompareMagicDefAscSameRight));
                    break;
                case PriorityPattern.FLIGHT_ONLY:
                    this.sortTargetPosition(targetList,
                        _actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE,
                        new Comparison<BasePartsData>(this.Owner.CompareLeft),
                        new Comparison<BasePartsData>(this.Owner.CompareRight));
                    break;
                case PriorityPattern.MAGIC_STR_DEC_WITHOUT_OWNER_FORWARD:
                    this.sortTargetPosition(targetList,
                        _actionParameter.TargetAssignment == eTargetAssignment.OTHER_SIDE,
                        new Comparison<BasePartsData>(this.Owner.CompareMagicStrDecSameLeft),
                        new Comparison<BasePartsData>(this.Owner.CompareMagicStrDecSameRight));
                    break;
                default:
                    var target_sort = (PriorityPattern)((int)_actionParameter.TargetSort / 1000 * 1000);
                    switch (target_sort)
                    {
                        case PriorityPattern.NEAR_WITHOUT_TARGET_ABNORMAL_STATE:
                        case PriorityPattern.NEAR_SEAL_ENCHANTED:
                        case PriorityPattern.NEAR_TALENT:
                        case PriorityPattern.NEAR_TALENT_WITHOUT_OWNER:
                            Owner.BaseX = _baseTransform.position.x;
                            targetList.Sort(Owner.CompareDistanceAsc);
                            break;
                        case PriorityPattern.FAR_WITHOUT_TARGET_ABNORMAL_STATE:
                            Owner.BaseX = _baseTransform.position.x;
                            targetList.Sort(Owner.CompareDistanceDec);
                            break;
                        default:
                            targetList.Sort(Owner.CompareDistanceAsc);
                            // Debug.LogWarning((object)("Unknown TargetSort: " + _actionParameter.TargetSort.ToString()));
                            break;
                    }
                    break;
            }
            switch (_actionParameter.TargetSort)
            {
                case PriorityPattern.ENERGY_DEC:
                case PriorityPattern.ENERGY_DEC_NEAR:
                    List<BasePartsData> basePartsDataList1 = new List<BasePartsData>();
                    List<BasePartsData> basePartsDataList2 = new List<BasePartsData>();
                    for (int index = 0; index < targetList.Count; ++index)
                    {
                        if (BattleUtil.Approximately((double)targetList[index].Owner.Energy, 1000d))
                            basePartsDataList1.Add(targetList[index]);
                        else
                            basePartsDataList2.Add(targetList[index]);
                    }
                    basePartsDataList2.AddRange(basePartsDataList1);
                    _actionParameter.TargetList = basePartsDataList2;
                    break;
                case PriorityPattern.ENERGY_REDUCING:
                    List<BasePartsData> basePartsDataList3 = new List<BasePartsData>();
                    List<BasePartsData> basePartsDataList4 = new List<BasePartsData>();
                    for (int index = 0; index < targetList.Count; ++index)
                    {
                        if (targetList[index].Owner.GetIsReduceEnergy())
                            basePartsDataList3.Add(targetList[index]);
                        else
                            basePartsDataList4.Add(targetList[index]);
                    }
                    basePartsDataList3.AddRange(basePartsDataList4);
                    _actionParameter.TargetList = basePartsDataList3;
                    break;
            }
        }

        private void sortTargetPosition(
          List<BasePartsData> _targetList,
          bool _isForwardPattern,
          Comparison<BasePartsData> _forwardComparison,
          Comparison<BasePartsData> _backComparison)
        {
            if (Owner.IsOther)
                _isForwardPattern = !_isForwardPattern;
            if (Owner.IsConfusionOrConvert())
                _isForwardPattern = !_isForwardPattern;
            if (_isForwardPattern)
                _targetList.Sort(_forwardComparison);
            else
                _targetList.Sort(_backComparison);
        }

        public void CancelAction(int skillId)
        {
            Skill skill = skillDictionary[skillId];
            for (int index = skill.EffectObjs.Count - 1; index >= 0; --index)
            {
              if (skill.EffectObjs[index] != null && !(skill.EffectObjs[index] is FirearmCtrl) && !skill.EffectObjs[index].IsRepeat)
              {
                skill.EffectObjs[index].SetTimeToDie(true);
                skill.EffectObjs[index].OnEffectEnd(skill.EffectObjs[index]);
              }
            }
            skill.Cancel = true;
        }

        public IEnumerator StartShakeWithDelay(
          ShakeEffect _shake,
          Skill _skill,
          bool _first = false)
        {
          if (!_first || (double) _shake.StartTime >= (double) _skill.CutInSkipTime)
          {
            float time = _first ? _skill.CutInSkipTime : 0.0f;
            while (true)
            {
              time += this.Owner.DeltaTimeForPause;
              if (!_skill.Cancel)
              {
                if ((double) time <= (double) _shake.StartTime)
                  yield return (object) null;
                else
                  goto label_6;
              }
              else
                break;
            }
            yield break;
    label_6:
            this.battleCameraEffect.StartShake(_shake, _skill, this.Owner);
          }
        }

        /*private void startBlurEffects(Skill _skill, bool _first = false)
        {
          int index = 0;
          for (int count = _skill.BlurEffects.Count; index < count; ++index)
            this.AppendCoroutine(this.startBlurWithDelay(_skill.BlurEffects[index], _skill, _first), ePauseType.VISUAL, (double) _skill.BlackOutTime > 0.0 ? this.Owner : (UnitCtrl) null);
        }*/

        /*private IEnumerator startBlurWithDelay(
          BlurEffect.BlurEffectData _blurData,
          Skill _skill,
          bool _first)
        {
          if (!_first || (double) _blurData.StartTime >= (double) _skill.CutInSkipTime)
          {
            float time = _first ? _skill.CutInSkipTime : 0.0f;
            while (true)
            {
              time += this.Owner.DeltaTimeForPause;
              if (!_skill.Cancel)
              {
                if ((double) time <= (double) _blurData.StartTime)
                  yield return (object) null;
                else
                  goto label_6;
              }
              else
                break;
            }
            yield break;
    label_6:
            this.battleCameraEffect.StartBlurEffect(_blurData);
          }
        }*/

        public void AppendCoroutine(IEnumerator cr, ePauseType pauseType, UnitCtrl unit = null) => battleManager.AppendCoroutine(cr, pauseType, unit);

        public bool HasNextAnime(int skillId)
        {
            //Skill skill = skillDictionary[skillId];
            //if (skill.IsPrincessForm)
            //    return true;
            //return (skill.AnimId == eSpineCharacterAnimeId.SKILL || skill.AnimId == eSpineCharacterAnimeId.SKILL_EVOLUTION || skill.AnimId == eSpineCharacterAnimeId.SPECIAL_SKILL_EVOLUTION) && Owner.GetCurrentSpineCtrl().IsAnimation(skill.AnimId, skill.SkillNum, 1);
            Skill skill = skillDictionary[skillId];
            if (skill.IsPrincessForm)
            {
                return true;
            }
            if (skill.AnimId == eSpineCharacterAnimeId.SKILL || skill.AnimId == eSpineCharacterAnimeId.SKILL_EVOLUTION || skill.AnimId == eSpineCharacterAnimeId.SPECIAL_SKILL_EVOLUTION || skill.AnimId == eSpineCharacterAnimeId.SUB_UNION_BURST)
            {
                return Owner.GetCurrentSpineCtrl().IsAnimation(skill.AnimId, skill.SkillNum, 1);
            }
            return false;
        }

        public bool IsLoopMotionPlaying(int _skillId)
        {
            Skill skill = skillDictionary[_skillId];
            return Owner.GetCurrentSpineCtrl().AnimationName == Owner.GetCurrentSpineCtrl().ConvertAnimeIdToAnimeName(skill.AnimId, skill.SkillNum, 1);
        }

        public SkillMotionType GetSkillMotionType(int _skillId) => skillDictionary[_skillId].SkillMotionType;

        public int GetSkillNum(int _skillId) => skillDictionary[_skillId].SkillNum;
        public eSpineCharacterAnimeId GetAnimeId(int _skillId)
        {
            return skillDictionary[_skillId].AnimId;
        }

        public bool IsModeChange(int _skillId) => skillDictionary[_skillId].IsModeChange;
        public void SetBonusId(int _skillId, int _bonusId)
        {
            skillDictionary[_skillId].BonusId = _bonusId;
        }

        public void ExecActionOnStart()
        {
            foreach (KeyValuePair<int, Skill> skill in skillDictionary)
                ExecActionOnStart(skill.Value);
        }

        public void ExecActionOnWaveStart()
        {
            foreach (KeyValuePair<int, Skill> skill in skillDictionary)
                execActionOnWaveStart(skill.Value);
        }

        public IEnumerator UpdateBranchMotion(ActionParameter _action, Skill _skill)
        {
            if (_skill.AnimId != eSpineCharacterAnimeId.NONE && !updateBranchMotionRunning)
            {
                updateBranchMotionRunning = true;
                BattleSpineController unitSpineController = Owner.GetCurrentSpineCtrl();
                if (!unitSpineController.IsAnimation(_skill.AnimId, _skill.SkillNum, 1))
                {
                    updateBranchMotionRunning = false;
                }
                else
                {
                    while (!actionCancelAndGetCancel(_skill.SkillId))
                    {
                        if (unitSpineController.IsPlayAnimeBattle)
                            yield return null;
                        else if (_skill.EffectBranchId == 0)
                        {
                            updateBranchMotionRunning = false;
                            yield break;
                        }
                        else
                        {
                            Owner.PlayAnime(_skill.AnimId, _skill.SkillNum, _skill.EffectBranchId, _isLoop: false);
                            if (_skill.SkillId == Owner.UnionBurstSkillId)
                                Owner.UnionBurstAnimeEndForIfAction = true;
                            while (!actionCancelAndGetCancel(_skill.SkillId))
                            {
                                if (!unitSpineController.IsPlayAnimeBattle)
                                {
                                    Owner.SetState(UnitCtrl.ActionState.IDLE);
                                    updateBranchMotionRunning = false;
                                    yield break;
                                }

                                yield return null;
                            }
                            updateBranchMotionRunning = false;
                            yield break;
                        }
                    }
                    updateBranchMotionRunning = false;
                }
            }
        }

        private bool actionCancelAndGetCancel(int _skillId)
        {
            if (!Owner.IsUnableActionState() && !Owner.IsCancelActionState(_skillId == Owner.UnionBurstSkillId))
                return false;
            Owner.CancelByAwake = false;
            Owner.CancelByConvert = false;
            CancelAction(_skillId);
            return true;
        }
        public bool GetForceCutinOff(int _skillId)
        {
            return skillDictionary[_skillId].ForceCutinOff;
        }

        private enum eRefrexiveType
        {
            REFLEXIVE_NORMAL = 1,
            REFLEXIVE_ABSOLUTE_SEARCH = 2,
            REFLEXIVE_ABSOLUTE_POSITION = 3,
            REFLEXIVE_NORMAL_NOT_CONSIDER_BODY_WIDTH = 4,
        }
    }
}
