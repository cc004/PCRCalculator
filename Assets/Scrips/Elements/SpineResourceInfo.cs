namespace Elements
{
  public class SpineResourceInfo
  {
    public eSpineType spineType { get; private set; }

    public eBundleId bundleId { get; private set; }

    public eResourceId skelton { get; private set; }

    public eResourceId controller { get; private set; }

    public eResourceId animation { get; private set; }

    public float animationScale { get; private set; }

    public bool IsSkinId { get; private set; }

    public SpineResourceInfo(
      eSpineType _spineType,
      eBundleId _bundleId,
      eResourceId _skelton,
      eResourceId _controller,
      eResourceId _animation = eResourceId.NONE,
      float _animationScale = 1f,
      bool _isSkinId = false)
    {
      spineType = _spineType;
      bundleId = _bundleId;
      skelton = _skelton;
      controller = _controller;
      animation = _animation;
      animationScale = _animationScale;
      IsSkinId = _isSkinId;
    }
  }
}
