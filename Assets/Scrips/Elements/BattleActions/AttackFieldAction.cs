// Decompiled with JetBrains decompiler
// Type: Elements.AttackFieldAction
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elements
{
    public class AttackFieldAction : ActionParameter
    {
        private const int REPEAT_NUMBER = 2;
        private BasePartsData parts;

        public override void Initialize()
        {
            base.Initialize();
            //Singleton<LCEGKJFKOPD>.Instance.LoadAttackFieldEffect(this.ActionDetail2);
        }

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
          Action<string> action)
        {
            base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
            if (ActionDetail3 != 0)
                EnergyChargeMultiple = 1.0 - ActionDetail3 / 100.0;
            DamageData.eDamageType eDamageType;
            DoubleWithEx num;
            if (ActionDetail1 == 5)
            {
                eDamageType = (DamageData.eDamageType)_source.AtkType;
                if (eDamageType == DamageData.eDamageType.ATK)
                    num = _valueDictionary[eValueNumber.VALUE_1] + _valueDictionary[eValueNumber.VALUE_3] * (_source.IsPartsBoss ? parts.GetAtkZero() : _source.AtkZero);
                else
                    num = _valueDictionary[eValueNumber.VALUE_1] + _valueDictionary[eValueNumber.VALUE_3] * (_source.IsPartsBoss ? parts.GetMagicStrZero() : _source.MagicStrZero);
            }
            else if (ActionDetail1 % 2 == 0)
            {
                eDamageType = DamageData.eDamageType.MGC;
                num = _valueDictionary[eValueNumber.VALUE_1] + _valueDictionary[eValueNumber.VALUE_3] * (_source.IsPartsBoss ? parts.GetMagicStrZero() : _source.MagicStrZero);
            }
            else
            {
                eDamageType = DamageData.eDamageType.ATK;
                num = _valueDictionary[eValueNumber.VALUE_1] + _valueDictionary[eValueNumber.VALUE_3] * (_source.IsPartsBoss ? parts.GetAtkZero() : _source.AtkZero);
            }
            GameObject gameObject1 = null;
            GameObject gameObject2 = null;
            if (ActionEffectList.Count > 0)
            {
                gameObject1 = ActionEffectList[0].Prefab;
                gameObject2 = ActionEffectList[0].PrefabLeft;
            }
            AttackFieldData attackFieldData = new AttackFieldData();
            attackFieldData.FildType = eFieldType.HEAL;
            attackFieldData.ExecType = ActionDetail1 > 2 ? eFieldExecType.REPEAT : eFieldExecType.NORMAL;
            attackFieldData.StayTime = (float)_valueDictionary[eValueNumber.VALUE_5];
            attackFieldData.CenterX = _target.GetLocalPosition().x + Position;
            attackFieldData.Size = (float)_valueDictionary[eValueNumber.VALUE_7];
            attackFieldData.FieldTargetType = _source.IsOther ? eFieldTargetType.PLAYER : eFieldTargetType.ENEMY;
            attackFieldData.PauseTarget = _skill.BlackOutTime > 0.0 ? _source : null;
            attackFieldData.EffectId = ActionDetail2;
            attackFieldData.TargetList = new List<BasePartsData>();
            attackFieldData.TargetSet = new HashSet<BasePartsData>();
            attackFieldData.Value = num * _source.GetSkillDamageRateMultiplier(_skill);
            attackFieldData.DamageType = eDamageType;
            attackFieldData.ActionId = ActionId;
            attackFieldData.Skill = _skill;
            attackFieldData.Source = _source;
            attackFieldData.UniqueEffectPrefab = gameObject1;
            attackFieldData.UniqueEffectPrefabLeft = gameObject2;
            attackFieldData.EnergyChargeMultiple = EnergyChargeMultiple;
            attackFieldData.AbsorberValue = battleManager.KIHOGJBONDH;
            attackFieldData.IsWeakTypeDamage = ActionDetail1 == 5;
            attackFieldData.IsEnvironmentAbnormalState = IsEnvironmentAbnormalState;
            attackFieldData.onExec = action;
            attackFieldData.Cache();
            action?.Invoke("领域中心：" + attackFieldData.CenterX + "范围：" + attackFieldData.Size + "攻击: " + attackFieldData.Value + "\n");
            battleManager.ExecField(attackFieldData, ActionId);
        }

        public override void SetLevel(float _level)
        {
            base.SetLevel(_level);
            Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
            Value[eValueNumber.VALUE_3] = MasterData.action_value_3 + MasterData.action_value_4 * _level;
            Value[eValueNumber.VALUE_5] = MasterData.action_value_5 + MasterData.action_value_6 * _level;
        }
    }
}
