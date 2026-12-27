using System.Collections.Generic;

namespace Elements
{
  public class StrikeBackDataSet
  {
    public List<StrikeBackData> DataList { get; set; }

    public SkillEffectCtrl SkillEffect { get; set; }

        public void SetTimeToDie() { }// => this.SkillEffect.SetTimeToDie(true);
  }
}
