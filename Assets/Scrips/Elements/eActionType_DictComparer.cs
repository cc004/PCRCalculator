using System.Collections.Generic;

namespace Elements
{
  public class eActionType_DictComparer : IEqualityComparer<eActionType>
  {
    public bool Equals(eActionType _x, eActionType _y) => _x == _y;

    public int GetHashCode(eActionType _obj) => (int) _obj;
  }
}
