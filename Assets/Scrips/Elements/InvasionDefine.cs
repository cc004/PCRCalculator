using System.Collections.Generic;

namespace Elements
{
    public class InvasionDefine
    {
        public const int POSITION_ID_MIN = 1;
        public const int POSITION_ID_MAX = 5;
        public const int DIFFICULTY_MIN = 1;
        public const int SUPPORT_LIMIT_NUM = 1;
        public const int LAP_NUM_MIN = 1;
        public const int RELIC_COMMON_ID = 999999;
        public const long SCORE_MAX = 999999999L;
        public const string ICON_DIFFICULTY_EFFECT_SPRITE_BASE_NAME = "invasion_icon_effects_";
        public static readonly int INTRODUCTION_STORY_ID = 4015001;
        public static readonly Dictionary<int, ePartyType> SINGLE_BATTLE_PARTY_TYPE_DICTIONARY =
            new Dictionary<int, ePartyType>
            {
                { 1, ePartyType.INVASION_SINGLE_1 },
                { 2, ePartyType.INVASION_SINGLE_2 },
                { 3, ePartyType.INVASION_SINGLE_3 },
                { 4, ePartyType.INVASION_SINGLE_4 },
            };

        public enum eInvasionRewardType
        {
            CLEAR_BONUS = 0,
            DROP_REWARD = 1,
            SCORE_BONUS = 2,
        }

        public enum eChallengeResultDisplayType
        {
            NORMAL = 0,
            SKIP_SINGLE = 1,
            SKIP_MULTIPLE = 2,
        }
    }
}
