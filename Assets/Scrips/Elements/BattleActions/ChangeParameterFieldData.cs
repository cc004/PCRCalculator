using System.Collections.Generic;
using Elements.Battle;
using PCRCaculator.Battle;
using static UnityEngine.UI.GridLayoutGroup;

namespace Elements
{
    public class ChangeParameterFieldData : AbnormalStateDataBase
    {
        private const double PERCENT_DIGIT = 100d;

        public UnitCtrl.BuffParamKind BuffParamKind { get; set; }

        public eFieldEffectType EffectType { get; set; }

        public double Value { get; set; }

        public BuffDebuffAction.eChangeParameterType ValueType { get; set; }

        public bool IsBuff { get; set; }

        public Dictionary<UnitCtrl, int> AlreadyExecedTargetCount { get; set; }

        protected override int getClearedIndex(UnitCtrl _unit) => !IsBuff ? _unit.ClearedDebuffFieldIndex : _unit.ClearedBuffFieldIndex;
        public bool ShowsIcon = true;
        public bool TriggerCall = true;

        public void DispelImmediately(UnitCtrl _unit)
        {
            if (getClearedIndex(_unit) < base.fieldIndex)
            {
                return;
            }
            List<BasePartsData> list = new List<BasePartsData>();
            if (!_unit.IsPartsBoss)
            {
                list.Add(_unit.GetFirstParts());
            }
            else
            {
                for (int i = 0; i < _unit.BossPartsListForBattle.Count; i++)
                {
                    list.Add(_unit.BossPartsListForBattle[i]);
                }
            }
            for (int j = 0; j < list.Count; j++)
            {
                BasePartsData basePartsData = list[j];
                if (TargetSet.Contains(basePartsData))
                {
                    OnExit(basePartsData);
                }
            }
        }

        public override void StartField()
        {
            /*switch (this.EffectType)
            {
              case ChangeParameterFieldData.eFieldEffectType.DEBUFF:
                this.skillEffect = this.IPEGKPHMBBN.GetEffect(Singleton<LCEGKJFKOPD>.Instance.CBGICKAAHBB);
                this.initializeSkillEffect();
                break;
              case ChangeParameterFieldData.eFieldEffectType.UNIQUE:
                this.skillEffect = this.IPEGKPHMBBN.GetEffect(this.PPOJKIDHGNJ.IsLeftDir ? this.LALMMFAOJDP : this.HGMNJJBLJIO);
                this.initializeSkillEffect();
                break;
            }*/
#if UNITY_5_3_OR_NEWER
            BattleUIManager.Instance.StartFieldEffect(this);
#endif
            base.StartField();
        }

        public override void OnRepeat()
        {
        }

        public override void OnExit(BasePartsData _parts)
        {
            base.OnExit(_parts);
            AlreadyExecedTargetCount[_parts.Owner]--;
            if (AlreadyExecedTargetCount[_parts.Owner] != 0)
                return;
            Dictionary<BasePartsData, LongWithEx> dictionary = new Dictionary<BasePartsData, LongWithEx>();
            if (_parts.Owner.IsPartsBoss && BuffParamKind != UnitCtrl.BuffParamKind.ENERGY_RECOVER_RATE && (BuffParamKind != UnitCtrl.BuffParamKind.MOVE_SPEED && BuffParamKind != UnitCtrl.BuffParamKind.PHYSICAL_CRITICAL_DAMAGE_RATE) && BuffParamKind != UnitCtrl.BuffParamKind.MAGIC_CRITICAL_DAMAGE_RATE)
            {
                for (int index = 0; index < _parts.Owner.BossPartsListForBattle.Count; ++index)
                    dictionary.Add(_parts.Owner.BossPartsListForBattle[index], BuffDebuffAction.CalculateBuffDebuffParam(_parts.Owner.BossPartsListForBattle[index], Value, ValueType, BuffParamKind, !IsBuff));
            }
            else
                dictionary.Add(_parts.Owner.DummyPartsData, BuffDebuffAction.CalculateBuffDebuffParam(_parts, Value, ValueType, BuffParamKind, !IsBuff));
            _parts.Owner.EnableBuffParam(BuffParamKind, dictionary, _enable: false, Source, IsBuff, _additional: false, ShowsIcon, extraKey: this);
            _parts.Owner.DisableBuffDebuffField(node[_parts.Owner]);
        }

        private Dictionary<UnitCtrl, LinkedListNode<ChangeParameterFieldData>> node = new Dictionary<UnitCtrl, LinkedListNode<ChangeParameterFieldData>>();

        public override void OnEnter(BasePartsData _parts)
        {
            UnitCtrl owner = _parts.Owner;
            base.OnEnter(_parts);
            if (AlreadyExecedTargetCount.ContainsKey(_parts.Owner))
            {
                AlreadyExecedTargetCount[_parts.Owner]++;
                if (AlreadyExecedTargetCount[_parts.Owner] != 1)
                    return;
            }
            else
                AlreadyExecedTargetCount.Add(_parts.Owner, 1);
            Dictionary<BasePartsData, LongWithEx> dictionary = new Dictionary<BasePartsData, LongWithEx>();
            if (_parts.Owner.IsPartsBoss && BuffParamKind != UnitCtrl.BuffParamKind.ENERGY_RECOVER_RATE && (BuffParamKind != UnitCtrl.BuffParamKind.MOVE_SPEED && BuffParamKind != UnitCtrl.BuffParamKind.MAGIC_CRITICAL_DAMAGE_RATE) && BuffParamKind != UnitCtrl.BuffParamKind.PHYSICAL_CRITICAL_DAMAGE_RATE)
            {
                for (int index = 0; index < _parts.Owner.BossPartsListForBattle.Count; ++index)
                    dictionary.Add(_parts.Owner.BossPartsListForBattle[index], BuffDebuffAction.CalculateBuffDebuffParam(_parts.Owner.BossPartsListForBattle[index], Value, ValueType, BuffParamKind, !IsBuff));
            }
            else
                dictionary.Add(_parts.Owner.DummyPartsData, BuffDebuffAction.CalculateBuffDebuffParam(_parts, Value, ValueType, BuffParamKind, !IsBuff));

            owner.fieldTime = remaining;
            owner.SetBuffParam(UnitCtrl.BuffParamKind.NUM, BuffParamKind, dictionary, 0f, 0, Source, _despelable: true, Elements.eEffectType.COMMON, IsBuff, _additional: false, _isShowIcon: false);
            owner.EnableBuffParam(BuffParamKind, dictionary, _enable: true, Source, IsBuff, _additional: false, ShowsIcon, _triggerCall: TriggerCall, extraKey: this);
            node[owner] = owner.EnableBuffDebuffField(this);
    }

        public enum eValueType
        {
            FIXED = 1,
            PERCENTAGE = 2,
        }

        public enum eFieldEffectType
        {
            NONE,
            BUFF,
            DEBUFF,
            UNIQUE,
        }
    }
}
