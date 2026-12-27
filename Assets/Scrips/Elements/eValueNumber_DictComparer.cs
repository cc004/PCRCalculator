using System.Collections.Generic;

namespace Elements
{
  public class eValueNumber_DictComparer : IEqualityComparer<eValueNumber>
  {
    public bool Equals(eValueNumber _x, eValueNumber _y) => _x == _y;

    public int GetHashCode(eValueNumber _obj) => (int) _obj;
  }
}
