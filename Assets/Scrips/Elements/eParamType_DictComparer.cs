using System.Collections.Generic;

namespace Elements
{
  public class eParamType_DictComparer : IEqualityComparer<eParamType>
  {
    public bool Equals(eParamType _x, eParamType _y) => _x == _y;

    public int GetHashCode(eParamType _obj) => (int) _obj;
  }
}
