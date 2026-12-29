using PCRCaculator;

namespace Elements.Utility
{
    public static class BattleEffectUtility
    {
        private static PlayerSetting effectSettingCache => MainManager.Instance.PlayerSetting;

        public static bool IsEffectSettingEnable(eBattleCategory _battleCategory) =>
            _battleCategory != eBattleCategory.STORY;

        public static int GetDamageNumEffectSize(bool _isUb, eBattleCategory _battleCategory)
        {
            if (!IsEffectSettingEnable(_battleCategory))
                return 100;
            var enable = _isUb ? effectSettingCache.BattleSettingDamageNumEnableTypeUb
                : effectSettingCache.BattleSettingDamageNumEnableTypeNormal;
            if (enable != BattleDefine.eDamageNumEnableType.ALL && enable != BattleDefine.eDamageNumEnableType.DAMAGE_ONLY)
                return 0;
            return BattleDefine.DAMAGE_NUM_SIZE_DICTIONARY.TryGetValue(effectSettingCache.BattleSettingDamageNumSizeType, out int value)
                ? value : 100;
        }

        public static int GetHealNumEffectSize(bool _isUb, eBattleCategory _battleCategory)
        {
            if (!IsEffectSettingEnable(_battleCategory))
                return 100;
            var enable = _isUb ? effectSettingCache.BattleSettingDamageNumEnableTypeUb
                : effectSettingCache.BattleSettingDamageNumEnableTypeNormal;
            if (enable != BattleDefine.eDamageNumEnableType.ALL && enable != BattleDefine.eDamageNumEnableType.HEAL_ONLY)
                return 0;
            return BattleDefine.DAMAGE_NUM_SIZE_DICTIONARY.TryGetValue(effectSettingCache.BattleSettingHealNumSizeType, out int value)
                ? value : 100;
        }
    }
}
