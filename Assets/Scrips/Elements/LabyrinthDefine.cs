namespace Elements
{
    public class LabyrinthDefine
    {
        public const int INVALID_RELIC_ID = 0;
        public const int RELIC_NO_MARK_ID = 0;
        public const int INVALID_NODE_ID = 0;
        public const int INVALID_TITLE_ID = 0;
        public const int INVALID_NODE_ICON_ID = 0;
        public const int INVALID_PAGE_NO = 0;
        public const int INVALID_GUILD_ID = 0;
        public const int MAX_NODE_NUM_OF_PAGE = 200;
        public const int MAX_REINFORCED_LEVEL = -1;
        public const int NODE_REINFORCEMENT_LEVEL_INIT = 0;
        public const int DIFFICULTY_MIN = 1;
        public const int FIRST_AREA_ID = 1;
        public const int FIRST_BLOCK_ID = 10101;
        public const int MAX_EX_WAVE_INDEX = 2;
        public const int FIRST_SECTOR_NUMBER = 1;
        public const int LABYRINTH_RELIC_COMMON_ID = 999999;
        public const int LABYRINTH_SUMMON_TICKET_COMMON_ID = 20000000;
        public const int OPENING_STORY_ID = 4013001;
        public const int NOT_CHALLENGE_ENTER_ID = 0;
        public const int LABYRINTH_TICKET_LIMIT_NUM = 999;
        public const int LABYRINTH_RELIC_LIMIT_NUM = 1;
        public const int LABYRINTH_SHOP_SOLDOUT_VALUE = 1;
        public const int DEFAULT_CURRENT_CHOICE_COUNT = 1;

        public enum eQuestType
        {
            NORMAL_QUEST = 1,
            HARD_QUEST = 2,
            BOSS_QUEST = 3,
            HELL_QUEST = 4,
            MAX = 5,
        }

        public enum eRelicEffectType
        {
            BATTLE_SKILL = 1,
            ADD_SUMMON_TICKET = 2,
            ADD_RELIC = 3,
            ADD_FIXED_LABYRINTH_COIN = 4,
            ADD_RATIO_LABYRINTH_COIN = 5,
            ADD_FIXED_LABYRINTH_COIN_QUEST_REWARD = 6,
            ADD_RATIO_LABYRINTH_COIN_QUEST_REWARD = 7,
            SHOP_PRICE_DISCOUNT_RATE = 8,
            ADD_UNIT_ACQUIRED_QUEST_REWARD = 9,
            ADD_SUMMON_UNIT_PANEL_ACQUIRED = 10,
            ADD_RELIC_PANEL_ACQUIRED = 11,
            EXEMPTION_QUEST_FAILED = 12,
            CHANGE_MAP_PANEL = 13,
            BATTLE_PASSIVE_PARAM = 14,
        }

        public enum eRelicAdditiveValueType
        {
            NONE = 0,
            OWN_ALL_UNIT_COUNT = 1,
            OWN_ROLE_UNIT_COUNT = 10,
            OWN_TALENT_UNIT_COUNT = 20,
            ALPHA_RUPEE_NUM = 30,
            RELIC_MARK_COUNT = 100,
        }
    }
}
