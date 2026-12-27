using System.Collections.Generic;

namespace Elements
{
  public class ePauseType_DictComparer : IEqualityComparer<ePauseType>
  {
    public bool Equals(ePauseType _x, ePauseType _y) => _x == _y;

    public int GetHashCode(ePauseType _obj) => (int) _obj;
  }
}
