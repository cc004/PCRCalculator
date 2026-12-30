namespace Elements
{
    public class UnitDetailFilterDefine
    {
        public const int TOGGLE_GROUP_ATTACK_TYPE = 1;
        public const int TOGGLE_GROUP_ATTACK_QUALITY = 0;
        public const int TOGGLE_GROUP_UNIT_ROLE = 3;
        public const int TOGGLE_GROUP_POSITION_TYPE = 4;
        public const int TOGGLE_GROUP_SKILL = 0;
        public const int ENEMY_TAG_VALUE = 10000;
        public const string ICON_SPRITE_NAME_ALL = "icon_unit_sort_all";
        public const int ALL_RANGE_VALUE = 2160;
        public const int ALL_TARGET_COUNT_VALUE = 99;
        public const int SINGLE_TARGET_COUNT_VALUE = 1;

        public enum eUnitDetailFilterType
        {
            NONE = 0,
            UNIT_TYPE_PHYSICS = 1,
            UNIT_TYPE_MAGIC = 2,
            UNIT_ROLE_ATTACKER = 100,
            UNIT_ROLE_BREAKER = 101,
            UNIT_ROLE_BUFFER = 102,
            UNIT_ROLE_DEBUFFER = 103,
            UNIT_ROLE_BOOSTER = 104,
            UNIT_ROLE_HEALER = 105,
            UNIT_ROLE_TANK = 106,
            UNIT_ROLE_JAMMER = 107,
            SINGLE_ATTACK = 200,
            RANGE_ATTACK = 201,
            SLIP_DAMAGE_ATTACK = 203,
            DEBUFF_PHYSICS_ATTACK = 301,
            DEBUFF_MAGIC_ATTACK = 302,
            DEBUFF_PHYSICS_DEFENSE = 311,
            DEBUFF_MAGIC_DEFENSE = 312,
            DEBUFF_SPEED_DOWN = 321,
            DEBUFF_CHARGE_ENERGY = 331,
            DEBUFF_ENERGY_DOWN = 332,
            BARRIER_PHYSICS = 401,
            BARRIER_MAGIC = 402,
            BARRIER_PHYSICS_DRAIN = 403,
            BARRIER_MAGIC_DRAIN = 404,
            BARRIER_BOTH = 405,
            BARRIER_BOTH_DRAIN = 406,
            BUFF_PHYSICS_ATTACK = 501,
            BUFF_MAGIC_ATTACK = 502,
            BUFF_PHYSICS_DEFENSE = 511,
            BUFF_MAGIC_DEFENSE = 512,
            BUFF_SPEED_UP = 521,
            BUFF_ADD_SPEED_UP = 522,
            BUFF_PHYSICS_CRITICAL = 531,
            BUFF_MAGIC_CRITICAL = 532,
            BUFF_PHYSICS_CRITICAL_DAMAGE = 533,
            BUFF_MAGIC_CRITICAL_DAMAGE = 534,
            BUFF_CHARGE_ENERGY = 541,
            SLIP_DAMAGE = 601,
            POSITION_TYPE_FRONT = 700,
            POSITION_TYPE_MIDDLE = 701,
            POSITION_TYPE_BACK = 702,
            HEAL_HP = 800,
            HEAL_ENERGY = 801,
            HEAL_REGENERATE_HP = 802,
            HEAL_REGENERATE_ENERGY = 803,
            UNIT_STATE_UNABLE = 901,
            UNIT_STATE_CONFUSION = 902,
            UNIT_STATE_DECOY = 903,
            UNIT_STATE_FLIGHT = 904,
            UNIT_STATE_HARMONY = 905,
            UNIT_STATE_DAMAGE_CUT = 906,
            UNIT_STATE_DISABLE_UNABLE = 907,
            ENEMY_TAG_UNIT_ROLE_TANK = 10001,
            ENEMY_TAG_UNIT_POSITION_TYPE_FRONT = 10002,
            ENEMY_TAG_UNIT_POSITION_TYPE_MIDDLE = 10003,
            ENEMY_TAG_UNIT_POSITION_TYPE_BACK = 10004,
            ENEMY_TAG_UNIT_ATTACK_TYPE_PHYSICS = 10005,
            ENEMY_TAG_UNIT_ATTACK_TYPE_MAGIC = 10006,
            ENEMY_TAG_UNIT_RANGE_ATTACK = 10007,
            ENEMY_TAG_UNIT_SLIP_DAMAGE = 10008,
            ENEMY_TAG_DEBUFF_PHYSICS_DEFENSE = 10009,
            ENEMY_TAG_DEBUFF_MAGIC_DEFENSE = 10010,
            ENEMY_TAG_DEBUFF_PHYSICS_ATTACK = 10011,
            ENEMY_TAG_DEBUFF_MAGIC_ATTACK = 10012,
            ENEMY_TAG_BUFF_PHYSICS_DEFENSE = 10013,
            ENEMY_TAG_BUFF_MAGIC_DEFENSE = 10014,
            ENEMY_TAG_DEBUFF_ENERGY_DOWN = 10015,
            ENEMY_TAG_HEAL = 10016,
            ENEMY_TAG_BARRIER = 10017,
            ENEMY_TAG_UNIT_STATE_DECOY = 10018,
            ENEMY_TAG_UNIT_STATE_UNABLE = 10019,
            ENEMY_TAG_UNIT_SUMMON = 10020,
            BLANK = 99998,
            ALL = 99999,
        }
    }
}
