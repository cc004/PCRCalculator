using System;

namespace Elements
{
  [Serializable]
  public class ScaleChanger
  {
    public float Time;
    public float Scale = 1f;
    public float Duration;
    public CustomEasing.eType Easing = CustomEasing.eType.outQuad;
  }
}
