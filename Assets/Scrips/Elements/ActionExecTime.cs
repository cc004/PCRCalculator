using System;

namespace Elements
{
    [Serializable]
    public class ActionExecTime
    {
        public float Time;
        public eDamageEffectType DamageNumType;
        public double Weight = 1d;
        public float DamageNumScale = 1f;
    }
}
