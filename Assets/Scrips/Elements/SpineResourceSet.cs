using Spine.Unity;
using UnityEngine;

namespace Elements
{
  public class SpineResourceSet
  {
    public SkeletonDataAsset Skelton;
    public TextAsset Animation;
    public GameObject Controller;

    public SpineResourceInfo SpineResourceInfo { get; private set; }

    //public long ResourceIndex { get; private set; }

    public int SkinId { get; private set; }

    public int UnitId { get; private set; }

    public int TrgIdx0 { get; private set; }

    public int TrgIdx1 { get; private set; }

    public SpineResourceSet(
      SpineResourceInfo _spineResourceInfo,
      int _skinId,
      int _trgIdx0,
      int _trgIdx1)
    {
      SpineResourceInfo = _spineResourceInfo;
      SkinId = _skinId;
      UnitId = UnitUtility.SkinIdToUnitId(_skinId);
      TrgIdx0 = _trgIdx0;
      TrgIdx1 = _trgIdx1;
      //this.ResourceIndex = ResourceManager.CreateIndex((long) _trgIdx0, (long) _trgIdx1);
    }
  }
}
