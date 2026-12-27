namespace Elements
{
  public struct ResultMotionInfo
  {
    public int MotionId;
    public int Depth;

    public ResultMotionInfo(int _motionId, int _depth)
    {
      MotionId = _motionId;
      Depth = _depth;
    }
  }
}
