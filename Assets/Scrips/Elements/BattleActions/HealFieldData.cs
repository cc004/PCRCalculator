using Elements.Battle;

namespace Elements
{
  public class HealFieldData : AbnormalStateDataBase
  {
    public eValueType ValueType { get; set; }

    public eEffectType EffectType { get; set; }

#if DONT_USE_EX
    public double Value { get; set; }
#else
    public DoubleWithEx Value { get; set; } = 0d;
#endif

    public bool IsMagic { get; set; }

    public override void StartField()
    {
      /*if (this.EffectType == HealFieldData.eEffectType.HEAL)
      {
        this.skillEffect = this.IPEGKPHMBBN.GetEffect(Singleton<LCEGKJFKOPD>.Instance.MFOOOGCBKGJ);
        this.skillEffect.transform.parent = ExceptNGUIRoot.Transform;
        this.skillEffect.transform.localPosition = new Vector3(this.FNFIJFAIPNE / 540f, (float) ((5000.0 + (double) this.BGAGEJBMAMH.GetRespawnPos(eUnitRespawnPos.MAIN_POS_3)) / 540.0), 0.0f);
        this.skillEffect.transform.localScale = Vector3.one * this.HIKKPKEKLDA / 350f;
        this.skillEffect.InitializeSort();
        if (this.BGAGEJBMAMH.GetBlackOutUnitLength() > 0)
          this.skillEffect.SetSortOrderFront();
        else
          this.skillEffect.SetSortOrderBack();
      }*/
      base.StartField();
    }

    public override void OnRepeat()
    {
      int index = 0;
      for (int count = TargetList.Count; index < count; ++index)
                TargetList[index].Owner.SetRecovery(BattleUtil.DoubleToLong(Value), 0, IsMagic ? UnitCtrl.eInhibitHealType.MAGIC : UnitCtrl.eInhibitHealType.PHYSICS, TargetList[index].Owner, _healDownValue: Source.GetHealDownValue(), _target: TargetList[index], _releaseToad: true);

            //this.TargetList[index].Owner.SetRecovery((int) this.Value, this.IsMagic ? UnitCtrl.eInhibitHealType.MAGIC : UnitCtrl.eInhibitHealType.PHYSICS, this.TargetList[index].Owner, _target: this.TargetList[index]);
    }

    public enum eValueType
    {
      FIXED = 1,
      PERCENTAGE = 2,
    }

    public enum eEffectType
    {
      NONE,
      HEAL,
    }
  }
}
