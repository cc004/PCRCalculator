namespace Elements
{
  public class KnightGuardData
  {
    public long Value;
    public float LifeTime;
    public KnightGuardAction.eKnightGuardType KnightGuardType = KnightGuardAction.eKnightGuardType.HEAL;
    public SkillEffectCtrl Effect;
    public NormalSkillEffect ExecEffectData;
    public eStateIconType StateIconType = eStateIconType.INVALID_VALUE;
    public UnitCtrl.eInhibitHealType InhibitHealType = UnitCtrl.eInhibitHealType.NO_EFFECT;
    public Skill Skill;
    public UnitCtrl Source;
  }
}
