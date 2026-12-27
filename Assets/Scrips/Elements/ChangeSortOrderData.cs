using System;

namespace Elements
{
  [Serializable]
  public class ChangeSortOrderData
  {
    public eSortType SortType;
    public float Time;

    public enum eSortType
    {
      DEFAULT,
      FRONT,
      BACK,
    }
  }
}
