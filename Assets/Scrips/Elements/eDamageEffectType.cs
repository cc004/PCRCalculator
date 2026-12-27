using System.ComponentModel;

namespace Elements
{
    public enum eDamageEffectType
    {
        INVALID_VALUE = -1, // 0xFFFFFFFF
        [Description("普通")]
        NORMAL = 0,
        [Description("连击")]
        COMBO = 1,
        [Description("巨大")]
        LARGE = 2,
    }
}
