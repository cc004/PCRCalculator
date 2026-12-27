namespace Elements.SpineConvert
{
  public class UnitData
  {
    public int UnitId { get; private set; }

    public string UnitName { get; private set; }

    public int MotionType { get; private set; }

    public UnitData(string[] _csvParam)
    {
      UnitId = int.Parse(_csvParam[0]);
      UnitName = _csvParam[1];
      MotionType = int.Parse(_csvParam[6]);
    }
  }
}
