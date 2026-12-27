namespace Elements.SpineFormat
{
  public struct BinaryBodyAddress
  {
    public const int SIZE = 32;
    private long _bufferPosStart;
    private long _bufferSize;
    private int _binaryFormat;
    private int __dummy_size__1;
    private int __dummy_size__2;
    private int __dummy_size__3;

    public int binaryFormat
    {
      get => _binaryFormat;
      set => _binaryFormat = value;
    }

    public long bufferPosStart
    {
      get => _bufferPosStart;
      set => _bufferPosStart = value;
    }

    public long bufferSize
    {
      get => _bufferSize;
      set => _bufferSize = value;
    }
  }
}
