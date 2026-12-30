namespace Elements
{
    // These declarations cover the client IDs used by the data and effect types.
    // Runtime loaders, rank-up operations and rendering are outside the simulator.
    public partial class InvasionTempData
    {
        public const int MAX_PARTY_COUNT = 3;
    }

    public partial class MasterInvasionDifficultyLabel : AbstractMasterData
    {
        public partial class InvasionDifficultyLabel
        {
            private const string DIFFICULTY_TEXTICON_SPRITE_BASE_NAME = "common_texticon_difficulty_";
        }
    }

    public partial class MasterInvasionDifficultyScore : AbstractMasterData
    {
        public partial class InvasionDifficultyScore
        {
            private const float SCORE_RATE_DIV = 100f;
        }
    }

    public partial class UnitPromotionUtility
    {
        public partial class BulkMultiRankUpCondition
        {
            public const int USE_ALTERNATIVE_FLAG = 1;
        }
    }

    public partial class BackgroundBoneFollowEffect : SkillEffectCtrl
    {
        public enum eBackgroundSpineType
        {
            INVALID = 0,
            MIDDLE1 = 1,
            MIDDLE2 = 2,
            FORE = 3,
        }
    }

    public partial class SolidSortSkillEffectCtrl : SkillEffectCtrl
    {
        public enum eSortType
        {
            SORT_650 = 650,
            SORT_670 = 670,
            SORT_11100 = 11100,
        }
    }
}
