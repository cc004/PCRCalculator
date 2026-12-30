namespace Elements
{
    public static class HuntDefine
    {
        public const int INVALID_ACCEPTABLE_MISSION_COUNT = -1;
        public const int INVALID_CHALLENGE_ID = -1;
        public const int CHALLENGE_CLEAR_VALUE = 1;
        public const int QUEST_CHALLENGE_NUM = 3;
        public const string REWARD_CLEAR_TEXT_ICON_NAME = "hunt_challengereward_txt_clear";
        public const string REWARD_CHALLENGE_TEXT_ICON_NAME = "hunt_challengereward_txt_next";

        public enum eChallengeStatus
        {
            NOT_CLEAR = 0,
            JUST_CLEARED = 1,
            CLEARED = 2,
            INVALID = -1,
        }

        public enum eChallengeMissionRewardShowState
        {
            NONE = 0,
            SHOW_NEXT = 1,
            SHOW_CLEAR = 2,
        }
    }
}
