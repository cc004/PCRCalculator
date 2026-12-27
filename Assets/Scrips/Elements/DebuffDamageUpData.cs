namespace Elements
{
  public class DebuffDamageUpData
  {
    public double DebuffDamageUpValue { get; set; }

    public double DebuffDamageUpLimitValue { get; set; }

    public float DebuffDamageUpTimer { get; set; }

    public eEffectType EffectType { get; set; }

    public enum eEffectType
    {
      ADD = 1,
      SUBTRACT = 2,
    }
  }
}
