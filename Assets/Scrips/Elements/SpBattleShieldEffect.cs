using System;
using System.Collections.Generic;
using Elements.Battle;
using UnityEngine;

namespace Elements
{
    public enum eSpecialBattlePurpose
    {
        DEFEAT = 1, DEFEAT_OTHERS, GET_POINT, SHIELD, ABSORBER, INVALID_VALUE = -1
    }

    [Serializable]
    public class PrefabWithTime
    {
        public enum eEffectDifficulty { ALL, NORMAL, HARD, VERY_HARD, ALL_FOR_CHARA, PRISELE_ONLY }

        public GameObject Prefab;
        public GameObject PrefabLeft;
        public float Time;
        public int SummonSkillIndex;
        public string TargetBoneName = "";
        public eEffectDifficulty EffectDifficlty;
        public bool IsTrackRotation;
    }

    public sealed class SpBattleShieldEffect : SkillEffectCtrl
    {
        [Serializable]
        public class ShieldEffectData
        {
            public float StartValue;
            public int AbsorberValue;
        }

        [SerializeField] private List<ShieldEffectData> shieldEffectList;
        internal List<ShieldEffectData> Stages => shieldEffectList;
        private BattleManager owner;
        private int currentIndex;

        internal void Initialize(BattleManager manager, List<ShieldEffectData> effects)
        {
            owner = manager;
            shieldEffectList = effects;
        }

        public void SetEnemyPoint(long _num, UnitCtrl _source, bool _init, float _purposeCount)
        {
            int index = getCurrentIndex(Mathf.CeilToInt((_purposeCount - (float)_num) / _purposeCount * 100f));
            if (!_init && index == currentIndex)
                return;
            owner.AbsorberValue = shieldEffectList[index].AbsorberValue;
            currentIndex = index;
        }

        private int getCurrentIndex(long _num)
        {
            for (int i = 0; i < shieldEffectList.Count; ++i)
                if ((float)_num > shieldEffectList[i].StartValue)
                    return i - 1;
            return shieldEffectList.Count - 1;
        }
    }
}
