using UnityEngine;

namespace Elements.Battle
{
  public class SummonData
  {
    public int SummonId { get; set; }

    public Vector3 TargetPosition { get; set; }

    public Vector3 FromPosition { get; set; }

    public UnitCtrl Owner { get; set; }

    public Skill Skill { get; set; }

    public GameObject Prefab { get; set; }

    public float MoveSpeed { get; set; }

    public SummonAction.eSummonSide SummonSide { get; set; }

    public SummonAction.eSummonType SummonType { get; set; }

    public bool UseRespawnPos { get; set; }

    public eUnitRespawnPos RespawnPos { get; set; }

    public bool ConsiderEquipmentAndBonus { get; set; }
  }
}
