namespace Elements
{
    public static class ConnectRankDefine
    {
        public enum eBonusType
        {
            NONE = 0,
            TALENT_BONUS_UP = 1,
            TRANSCEND_DAMAGE = 2,
            UNIT_LEVEL_LIMIT_EXCEED = 3,
            UNLOCK_EX_UNIQUE_EQUIPMENT_1 = 4
        }

        public static eParamType GetParamTypeFromRankBonusType(eBonusType _type)
        {
            switch (_type)
            {
                case eBonusType.TALENT_BONUS_UP: return eParamType.TALENT_BONUS;
                case eBonusType.TRANSCEND_DAMAGE: return eParamType.TRANSCEND_DAMAGE;
                default: return eParamType.NONE;
            }
        }
    }
}
