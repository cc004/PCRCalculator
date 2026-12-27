using Elements.Battle;
using UnityEngine;

namespace Elements
{
  public static class TransformUtility
  {
    public static void ResetLocal(this Transform _transform)
    {
      _transform.localPosition = Vector3.zero;
      _transform.localRotation = Quaternion.identity;
      _transform.localScale = Vector3.one;
    }

    public static void ResetLocal(
      this FixedTransformMonoBehavior.FixedTransform _transform)
    {
      _transform.localPosition = Vector3.zero;
      _transform.TargetTransform.localRotation = Quaternion.identity;
      _transform.TargetTransform.localScale = Vector3.one;
      BattleManager.Instance.QueueUpdateSkillTarget();
    }
  }
}
