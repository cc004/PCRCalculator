using UnityEngine;

namespace Elements
{
  public class AbnormalStateEffectPrefabData
  {
    public GameObject RightEffectPrefab { get; set; }

    public GameObject LeftEffectPrefab { get; set; }

    public bool IsHead { get; set; }

    public eTargetBone TargetBone { get; set; }

    public eTrackType TrackType { get; set; }
  }
}
