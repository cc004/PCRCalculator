// Decompiled with JetBrains decompiler
// Type: Elements.Skill
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Elements
{
    [Serializable]
    public class Skill
    {
        public bool IsPrincessForm;
        public List<PrincessSkillMovieData> PrincessSkillMovieDataList;
        [JsonIgnore]
        private List<ActionParameter> actionParameters = new List<ActionParameter>();
        public List<ActionParameterOnPrefab> ActionParametersOnPrefab = new List<ActionParameterOnPrefab>();
        public List<NormalSkillEffect> SkillEffects = new List<NormalSkillEffect>();
        [JsonIgnore]
        public List<ShakeEffect> ShakeEffects = new List<ShakeEffect>();
        //public List<BlurEffect.BlurEffectData> BlurEffects = new List<BlurEffect.BlurEffectData>();
        //public BattleDefine.ZoomEffect ZoomEffect = new BattleDefine.ZoomEffect();
        //public BattleDefine.SlowEffect SlowEffect = new BattleDefine.SlowEffect();
        public bool ForcePlayNoTarget;
        public int ParameterTarget;
        public List<ChangeSortOrderData> ChangeSortDatas = new List<ChangeSortOrderData>();
        [JsonIgnore]
        public List<ScaleChanger> ScaleChangers = new List<ScaleChanger>();
        [NonSerialized]
        [JsonIgnore]
        public int SkillId;
        [NonSerialized]
        [JsonIgnore]
        public float skillAreaWidth;
        [NonSerialized]
        [JsonIgnore]
        public eSpineCharacterAnimeId AnimId;
        [NonSerialized]
        [JsonIgnore]
        public bool Cancel;
        public bool DisableOtherCharaOnStart;
        [JsonIgnore]
        private List<SkillEffectCtrl> effectObjs = new List<SkillEffectCtrl>();
        [JsonIgnore]
        private List<SkillEffectCtrl> loopEffectObjs = new List<SkillEffectCtrl>();
        public float BlackOutTime;
        public bool BlackoutEndWithMotion;
        public bool ForceComboDamage;
        [JsonIgnore]
        public Color BlackoutColor = new Color32(0, 0, 0, 245);
        public float CutInMovieFadeStartTime = 1.9f;
        public float CutInMovieFadeDurationTime = 0.1f;
        public float CutInSkipTime;
        public bool ForceCutinOff;
        [NonSerialized]
        [JsonIgnore]
        public int Level;
        [NonSerialized]
        [JsonIgnore]
        public string SkillName;
        public SkillMotionType SkillMotionType;
        public bool TrackDamageNum = true;
        [NonSerialized]
        [JsonIgnore]
        public SystemIdDefine.eWeaponSeType WeaponType;
        public bool PauseStopState;
        public List<int> BranchIds = new List<int>();
        [JsonIgnore]
        public List<Skill> OverrideSkillList = new List<Skill>();
        [JsonIgnore]
        public List<ActionParameter> ActionParameters
        {
            get => actionParameters;
            set => actionParameters = value;
        }
        [JsonIgnore]
        public float CastTime { get; set; }
        [JsonIgnore]
        public float UnionBurstCoolDownTime
        {
            get;
            set;
        }
        [JsonIgnore]
        public Dictionary<BasePartsData, BasePartsData> ProtectParts = new Dictionary<BasePartsData, BasePartsData>();
        [JsonIgnore]
        public int SkillNum { get; set; }
        [JsonIgnore]
        public List<SkillEffectCtrl> EffectObjs => effectObjs;
        [JsonIgnore]
        public List<SkillEffectCtrl> LoopEffectObjs => loopEffectObjs;
        [JsonIgnore]
        public List<int> HasParentIndexes { get; set; }
        [JsonIgnore]
        public Vector3 OwnerReturnPosition { get; set; }
        [JsonIgnore]
        public bool IsModeChange { set; get; }
        [JsonIgnore]
        public int DefeatEnemyCount { get; set; }
        [JsonIgnore]
        public bool DefeatByThisSkill { get; set; }
        [JsonIgnore]
        public bool AlreadyAddAttackSelfSeal { get; set; }
        [JsonIgnore]
        public bool AlreadyExexActionByHit { get; set; }
        [JsonIgnore]
        public int LifeSteal { get; set; }
        [JsonIgnore]
        public bool CountBlind { get; set; }
        [JsonIgnore]
        public AttackActionBase.eAttackType CountBlindType { get; set; }
        [JsonIgnore]
        public int EffectBranchId { get; set; }
        [JsonIgnore]
        public bool HasAttack { get; set; }
        [JsonIgnore]
        public bool LoopEffectAlreadyDone { get; set; }
        [JsonIgnore]
        public List<BasePartsData> DamagedPartsList { get; set; } = new List<BasePartsData>();
        [JsonIgnore]
        public List<BasePartsData> CriticalPartsList { get; set; }
        [JsonIgnore]
        public LongWithEx TotalDamage { get; set; }
        [JsonIgnore]
        public double AweValue { get; set; }
        [JsonIgnore]
        public bool IsLifeStealEnabled { get; set; } = true;
        [JsonIgnore]
        public long AbsorberValue { get; set; }
        public int BonusId
        {
            get;
            set;
        }
        public void SetLevel(int _level)
        {
            Level = _level;
            for (int index = 0; index < actionParameters.Count; ++index)
                actionParameters[index].SetLevel(_level);
        }

        [JsonIgnore] public bool UseAccumulatedDamage { get; set; } = true;
        private Dictionary<UnitCtrl, DoubleWithEx> accumulatedTp;
        private LongWithEx accumulatedDrain = 0;

        internal DoubleWithEx PreviousTp(UnitCtrl target, DoubleWithEx amount)
        {
            if (!UseAccumulatedDamage) return 0d;
            accumulatedTp ??= new Dictionary<UnitCtrl, DoubleWithEx>();
            if (!accumulatedTp.TryGetValue(target, out var previous)) previous = 0d;
            accumulatedTp[target] = previous + amount;
            return previous;
        }

        internal LongWithEx PreviousDrain(LongWithEx amount)
        {
            if (!UseAccumulatedDamage) return 0;
            var previous = accumulatedDrain;
            accumulatedDrain += amount;
            return previous;
        }

        public void ReadySkill()
        {
            TotalDamage = 0;
            // CN 11.7.2 resets the Skill in place. A delayed hit accepted after
            // reuse still holds this Skill and sees the counters at hit time.
            accumulatedTp?.Clear();
            accumulatedDrain = 0;
            DamagedPartsList.Clear();
            ProtectParts.Clear();
            for (int index1 = 0; index1 < SkillEffects.Count; ++index1)
            {
                NormalSkillEffect skillEffect = SkillEffects[index1];
                for (int index2 = 0; index2 < skillEffect.AlreadyFireArmExecedKeys.Count; ++index2)
                    skillEffect.AlreadyFireArmExecedData[skillEffect.AlreadyFireArmExecedKeys[index2]] = false;
            }
        }
    }
}
