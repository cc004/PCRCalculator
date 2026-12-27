using System.Collections.Generic;

namespace Elements
{
    public class KnightGuardAction : ActionParameter
    {
        private BasePartsData parts;

        public override void ExecActionOnStart(
          Skill _skill,
          UnitCtrl _source,
          UnitActionController _sourceActionController)
        {
            base.ExecActionOnStart(_skill, _source, _sourceActionController);
            parts = _source.BossPartsListForBattle.Find(e => e.Index == _skill.ParameterTarget);
        }

        public override void ExecAction(
          UnitCtrl _source,
          BasePartsData _target,
          int _num,
          UnitActionController _sourceActionController,
          Skill _skill,
          float _starttime,
          Dictionary<int, bool> _enabledChildAction,
          ValueDictionary _valueDictionary,
          System.Action<string> action)
        {
            if ((long)_target.Owner.Hp <= 0L)
                return;
            eValueType eValueType = (eValueType)BattleUtil.DoubleToInt((double)_valueDictionary[eValueNumber.VALUE_1]);
            long stat = eValueType == eValueType.PHYSICS
                ? (_source.IsPartsBoss ? parts.GetAtkZero() : (long)_source.AtkZero)
                : (_source.IsPartsBoss ? parts.GetMagicStrZero() : (long)_source.MagicStrZero);
            KnightGuardData _knightGuardData = new KnightGuardData
            {
                Value = BattleUtil.DoubleToLong((double)_valueDictionary[eValueNumber.VALUE_2] + (double)_valueDictionary[eValueNumber.VALUE_4] * stat),
                LifeTime = (float)_valueDictionary[eValueNumber.VALUE_6],
                KnightGuardType = (eKnightGuardType)ActionDetail1,
                StateIconType = ActionDetail2 == 0 ? eStateIconType.INVALID_VALUE : (eStateIconType)ActionDetail2,
                InhibitHealType = eValueType == eValueType.PHYSICS ? UnitCtrl.eInhibitHealType.PHYSICS : UnitCtrl.eInhibitHealType.MAGIC,
                Skill = _skill,
                Source = _source
            };
            /*if (this.ActionEffectList.Count != 0)
            {
              NormalSkillEffect actionEffect = this.ActionEffectList[0];
              GameObject MDOJNMEMHLN = _target.Owner.IsLeftDir ? actionEffect.PrefabLeft : actionEffect.Prefab;
              SkillEffectCtrl skillEffectCtrl = _knightGuardData.Effect = this.battleEffectPool.GetEffect(MDOJNMEMHLN);
              skillEffectCtrl.transform.parent = ExceptNGUIRoot.Transform;
              skillEffectCtrl.SortTarget = _target.Owner;
              skillEffectCtrl.InitializeSort();
              skillEffectCtrl.SetPossitionAppearanceType(actionEffect, _target, _target.Owner, _skill);
              skillEffectCtrl.ExecAppendCoroutine();
            }*/
            //if (this.ActionEffectList.Count > 1)
            //  _knightGuardData.ExecEffectData = this.ActionEffectList[1];
            AppendIsAlreadyExeced(_target.Owner, _num);
            _target.Owner.AddKnightGuard(_knightGuardData);
            action($"为{_target.Owner.UnitNameEx}添加战续效果，在{_valueDictionary[eValueNumber.VALUE_6]}内死亡则恢复{_knightGuardData.Value}HP");
        }

        public override void SetLevel(float _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_2] = MasterData.action_value_2 + MasterData.action_value_3 * _level;
            Value[eValueNumber.VALUE_4] = MasterData.action_value_4 + MasterData.action_value_5 * _level;
            Value[eValueNumber.VALUE_6] = MasterData.action_value_6 + MasterData.action_value_7 * _level;
        }

        public enum eKnightGuardType
        {
            HEAL = 1,
        }

        public enum eValueType
        {
            PHYSICS = 1,
            MAGIC = 2,
        }
    }
}
