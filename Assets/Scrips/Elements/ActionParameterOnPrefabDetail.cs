using System;
using System.Collections.Generic;

namespace Elements
{
    [Serializable]
    public class ActionParameterOnPrefabDetail
    {
        public bool Visible;
        public List<ActionExecTime> ExecTimeForPrefab = new List<ActionExecTime>();
        public List<ActionExecTimeCombo> ExecTimeCombo = new List<ActionExecTimeCombo>();
        public int ActionId;
        public List<NormalSkillEffect> ActionEffectList = new List<NormalSkillEffect>();
        public List<ActionExecTime> ExecTime { set; get; }
        public List<NormalSkillEffect> ActionSubEffectList = new List<NormalSkillEffect>();
    }
}
