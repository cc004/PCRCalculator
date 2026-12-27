using System;
using Newtonsoft.Json;
using UnityEngine;

namespace Elements
{
    [Serializable]
    public class ActionExecTimeCombo
    {
        public float StartTime;
        public float OffsetTime;
        public float Weight = 1f;
        public int Count;
        public eComboInterporationType InterporationType;
        [JsonIgnore]
        public AnimationCurve Curve = new AnimationCurve();
    }
}
