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
            // 移除进入时加上的数值。停留期间属性或抗性变化时，重新计算会留下差额。
            var values = GetFieldValues(_parts, entering: false);
            _parts.Owner.EnableBuffParam(BuffParamKind, values, _enable: false, null, IsBuff, _additional: false,
                ShowsIcon, _triggerCall: TriggerCall, extraKey: this, _statsSource: Source);
            _parts.Owner.DisableBuffDebuffField(node[_parts.Owner]);
        }

        private Dictionary<UnitCtrl, LinkedListNode<ChangeParameterFieldData>> node = new Dictionary<UnitCtrl, LinkedListNode<ChangeParameterFieldData>>();
        private readonly Dictionary<BasePartsData, LongWithEx> appliedValues = new Dictionary<BasePartsData, LongWithEx>();

        private Dictionary<BasePartsData, LongWithEx> GetFieldValues(BasePartsData target, bool entering)
        {
            var values = new Dictionary<BasePartsData, LongWithEx>();
            void AddPart(BasePartsData key, BasePartsData basis)
            {
                if (entering)
                    appliedValues[key] = BuffDebuffAction.CalculateBuffDebuffParam(basis, Value, ValueType, BuffParamKind, !IsBuff);
                values.Add(key, appliedValues[key]);
            }

            // 退出时按当前的部位列表查找进入时保存的数值。本体效果用触碰领域的部位计算。
            UnitCtrl owner = target.Owner;
            if (owner.IsPartsBoss && !AbnormalStateDefine.IS_EFFECT_BOSS_BODY_ONLY[BuffParamKind])
            {
                foreach (var part in owner.BossPartsListForBattle)
                    AddPart(part, part);
            }
            else
                AddPart(owner.DummyPartsData, target);
            return values;
        }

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
            var dictionary = GetFieldValues(_parts, entering: true);
            owner.fieldTime = remaining;
            owner.SetBuffParam(UnitCtrl.BuffParamKind.NUM, BuffParamKind, dictionary, 0f, 0, null, _despelable: true, Elements.eEffectType.COMMON, IsBuff, _additional: false, _isShowIcon: false, _statsSource: Source);
            owner.EnableBuffParam(BuffParamKind, dictionary, _enable: true, null, IsBuff, _additional: false, ShowsIcon, _triggerCall: TriggerCall, extraKey: this, _statsSource: Source);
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
