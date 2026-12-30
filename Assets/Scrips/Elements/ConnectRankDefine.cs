namespace Elements
{
    public static class ConnectRankDefine
    {
        public const string CONNECT_RANK_LABEL_BG_SMALL_NAME_FORMAT = "connect_texticon_connectrank_{0}";
        public const string CONNECT_RANK_LABEL_BG_LARGE_NAME_FORMAT = "connect_texticon_connectrank_{0}_l";
        public const int INVALID_TARGET_CONNECT_RANK = -1;

        public enum eStatusType
        {
            NONE = 0,
            HP = 1,
            ATTACK = 2,
            DEF = 3,
            MAGIC_DEF = 4,
            DAMAGE_UP = 5,
            DAMAGE_CUT = 6,
        }

        public enum eBonusType
        {
            NONE = 0,
            TALENT_BONUS_UP = 1,
            TRANSCEND_DAMAGE = 2,
            UNIT_LEVEL_LIMIT_EXCEED = 3,
            UNLOCK_EX_UNIQUE_EQUIPMENT_1 = 4
        }

        public enum eBonusDescriptionType
        {
            NONE = 0,
            USE_PRIMARY = 1,
            USE_PRIMARY_PERCENT = 2,
            USE_AS_IS = 3,
        }

        public enum eRankUpLimitType
        {
            NONE = 0,
            PROMOTION_LEVEL = 1,
            CONNECT_RANK_LIMIT = 2,
            MAX = 3,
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
