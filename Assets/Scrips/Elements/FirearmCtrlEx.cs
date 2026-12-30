using UnityEngine;

namespace Elements
{
  [ExecuteAlways]
  public class FirearmCtrlEx : FirearmCtrl
  {
    protected internal override Vector3 getHeadBonePos(BasePartsData _target) => BattleUnitBaseSpineController.BoneWorldToGlobalPosConsiderRotate(_target.GetStateBone(), _target.Owner.RotateCenter, _target.GetBottomLossyScale());
  }
}
