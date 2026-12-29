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

    // Only the simulation data from the shield prefab is needed by the calculator.
    public sealed class SpBattleShieldEffect
    {
        [Serializable]
        public class ShieldEffectData
        {
            public float StartValue;
            public int AbsorberValue;
        }

        private readonly BattleManager battleManager;
        private readonly List<ShieldEffectData> shieldEffectList;
        private int currentIndex;

        internal SpBattleShieldEffect(BattleManager manager, List<ShieldEffectData> effects)
        {
            battleManager = manager;
            shieldEffectList = effects;
        }

        public void SetEnemyPoint(long _num, UnitCtrl _source, bool _init, float _purposeCount)
        {
            int index = getCurrentIndex(Mathf.CeilToInt((_purposeCount - (float)_num) / _purposeCount * 100f));
            if (!_init && index == currentIndex)
                return;
            battleManager.AbsorberValue = shieldEffectList[index].AbsorberValue;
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
