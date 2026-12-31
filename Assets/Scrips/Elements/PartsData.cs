// Decompiled with JetBrains decompiler
// Type: Elements.PartsData
// Assembly: Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 81CDCA9F-D99D-4BB7-B092-3FE4B4616CF6
// Assembly location: D:\PCRCalculator\解包数据\逆向dll\Assembly-CSharp.dll

using System;
using System.Collections;
using System.Collections.Generic;

using Cute;
using Elements.Battle;
using PCRCaculator;
using PCRCaculator.Guild;
using Spine;
using UnityEngine;
using PCRCaculator.Battle;
//using Elements.Data;

namespace Elements
{
    [Serializable]
    public class PartsData : BasePartsData, ISingletonField
    {
        private const string CENER_BONE = "Center_{0:D2}";
        private const string STATE_BONE = "State_{0:D2}";
        //private BattleEffectPoolInterface battleEffectPool;

        public Action OnBreak { get; set; }

        public Action OnBreakEnd { get; set; }

        public bool IsBreak { get; set; }

        public UnitCtrl BreakSource { get; set; }

        //public MultiTargetCursor MultiTargetCursor { private get; set; }

        private Bone centerBone { get; set; }

        private Bone stateBone { get; set; }

        private Vector3 fixedCenterPos { get; set; }

        public int Level { get; protected set; }

        public LongWithEx Atk { get; protected set; }

        public LongWithEx MagicStr { get; protected set; }

        public LongWithEx Def { get; protected set; }

        public LongWithEx MagicDef { get; protected set; }

        public long Dodge { get; protected set; }

        public long Accuracy { get; protected set; }

        public long PhysicalCritical { get; protected set; }

        public long MagicCritical { get; protected set; }

        public long LifeSteal { get; private set; }

        public long HpRecoveryRate { get; private set; }

        public long StartAtk { get; protected set; }

        public long StartMagicStr { get; protected set; }

        public long StartDef { get; protected set; }

        public long StartMagicDef { get; protected set; }

        public long StartDodge { get; protected set; }

        public long StartPhysicalCritical { get; protected set; }

        public long StartMagicCritical { get; protected set; }

        public long StartLifeSteal { get; private set; }

        public LongWithEx BreakPoint { get; set; }

        public float BreakTime { get; set; }

        public float RecoverTime = 1.12f;//添加
        public long MaxBreakPoint { get; private set; }

        private Dictionary<UnitCtrl.BuffParamKind, LongWithEx> additionalBuffDictionary { get; set; } = new Dictionary<UnitCtrl.BuffParamKind, LongWithEx>();

        private LongWithEx getAdditionalBuffEx(UnitCtrl.BuffParamKind _kind)
        {
            LongWithEx num;
            return (!additionalBuffDictionary.TryGetValue(_kind, out num) ? 0 : num);
        }

        public override bool GetTargetable() => !IsBreak || AttachmentNamePairList.Count <= 0;

        // => this.battleEffectPool = (BattleEffectPoolInterface)SingletonTreeTreeFunc.CreateSingletonTree<PartsData>().Get<BattleEffectPool>();

        public void Initialize(MasterEnemyMParts.EnemyMParts _enemyMParts)
        {
            BattleSpineController currentSpineCtrl = Owner.GetCurrentSpineCtrl();
            foreach (AttachmentNamePair attachmentNamePair in AttachmentNamePairList)
            {
                AttachmentNamePair pair = attachmentNamePair;
                pair.TargetIndex = currentSpineCtrl.skeleton.slots.FindIndex(e => e.data.Name == pair.TargetSlotName);
                pair.TargetAttachment = currentSpineCtrl.skeleton.GetAttachment(pair.TargetIndex, pair.TargetAttachmentName);
                int index = currentSpineCtrl.skeleton.slots.FindIndex(e => e.data.Name == pair.AppliedSlotName);
                pair.AppliedAttachment = currentSpineCtrl.skeleton.GetAttachment(index, pair.AppliedAttachmentName);
            }
            string boneName = string.Format("Center_{0:D2}", Index);
            centerBone = currentSpineCtrl.skeleton.FindBone(boneName);
            stateBone = currentSpineCtrl.skeleton.FindBone(string.Format("State_{0:D2}", Index));
            fixedCenterPos = Vector3.Scale(new Vector3(centerBone.worldX, centerBone.worldY, 0.0f), Owner.UnitSpineCtrl.transform.lossyScale);
            int unit_id = EnemyId;
            if (_enemyMParts != null)
            {
                switch (Index)
                {
                    case 1:
                        unit_id = _enemyMParts.child_enemy_parameter_1;
                        break;
                    case 2:
                        unit_id = _enemyMParts.child_enemy_parameter_2;
                        break;
                    case 3:
                        unit_id = _enemyMParts.child_enemy_parameter_3;
                        break;
                    case 4:
                        unit_id = _enemyMParts.child_enemy_parameter_4;
                        break;
                    case 5:
                        unit_id = _enemyMParts.child_enemy_parameter_5;
                        break;
                }
            }
            // MasterEnemyParameter.EnemyParameter fromAllKind = ManagerSingleton<MasterDataManager>.Instance.masterEnemyParameter.GetFromAllKind(unit_id);
            var data = MyGameCtrl.Instance.tempData.MPartsDataDic == null ? GuildManager.EnemyDataDic[EnemyId == 100000001 ? Index + 400000000 : EnemyId]
                : MyGameCtrl.Instance.tempData.MPartsDataDic[unit_id]; 
            Dodge = StartDodge = data.baseData.GetTruncatedParameter(eParamType.DODGE);
            LifeSteal = StartLifeSteal = data.baseData.GetTruncatedParameter(eParamType.LIFE_STEAL);
            HpRecoveryRate = data.baseData.GetTruncatedParameter(eParamType.HP_RECOVERY_RATE);
            SetAbnormalResistId(data.resist_status_id, _isInit: true);
            SetDebuffResistId(data.resist_variation_id, _isInit: true);
            EnemyId = unit_id;
            /*if (Singleton<EHPLBCOOOPK>.Instance.PHDACAOAOMA.CLCOKFOINCL == eBattleCategory.CLAN_BATTLE)
            {
              ClanBattleTopInfo clanBattleTopInfo = Singleton<ClanBattleTempData>.Instance.ClanBattleTopInfo;
              int clanBattleId = clanBattleTopInfo.ClanBattleId;
              int lapNum = clanBattleTopInfo.LapNum;
              this.Atk = this.StartAtk = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.atk, eEnemyAdjustParamType.ATK);
              this.Def = this.StartDef = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.def, eEnemyAdjustParamType.DEF);
              this.MagicStr = this.StartMagicStr = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.magic_str, eEnemyAdjustParamType.MAGIC_ATK);
              this.MagicDef = this.StartMagicDef = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.magic_def, eEnemyAdjustParamType.MAGIC_DEF);
              this.PhysicalCritical = this.StartPhysicalCritical = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.physical_critical, eEnemyAdjustParamType.PHYSICAL_CRITICAL);
              this.MagicCritical = this.StartMagicCritical = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.magic_critical, eEnemyAdjustParamType.MAGIC_CRITICAL);
              this.Accuracy = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.accuracy, eEnemyAdjustParamType.ACCURACY);
              this.Level = (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.level, eEnemyAdjustParamType.LEVEL);
              this.BreakPoint = this.MaxBreakPoint = (int) (int) ClanBattleUtil.CalcParamAdjustStatus(clanBattleId, lapNum, (long) (int) fromAllKind.hp, eEnemyAdjustParamType.HP);
            }
            else
            {*/
            Atk = StartAtk = data.baseData.GetTruncatedParameter(eParamType.ATK);
            Def = StartDef = data.baseData.GetTruncatedParameter(eParamType.DEF);
            DefForDamagedEnergy = Def;
            MagicStr = StartMagicStr = data.baseData.GetTruncatedParameter(eParamType.MAGIC_ATK);
            MagicDef = StartMagicDef = data.baseData.GetTruncatedParameter(eParamType.MAGIC_DEF);
            MagicDefForDamagedEnergy = MagicDef;
            PhysicalCritical = StartPhysicalCritical = data.baseData.GetTruncatedParameter(eParamType.PHYSICAL_CRITICAL);
            MagicCritical = StartMagicCritical = data.baseData.GetTruncatedParameter(eParamType.MAGIC_CRITICAL);
            Accuracy = data.baseData.GetTruncatedParameter(eParamType.ACCURACY);
            Level = data.level;
            BreakPoint = MaxBreakPoint = data.baseData.RealHp;
            //}

            BattleManager.Instance.SetPartsTalentWeakness(unit_id, this);

        }

        public override Bone GetStateBone() => stateBone;

        public override Bone GetCenterBone() => centerBone;

        public override Vector3 GetBottomTransformPosition() => Owner.BottomTransform.position + new Vector3(PositionX / 540f, 0.0f);

        public override Vector3 GetFixedCenterPos()
        {
            bool flag = Owner.IsLeftDir || Owner.IsForceLeftDirOrPartsBoss;
            float num = InitialPositionX / 540f;
            return new Vector3(flag ? -fixedCenterPos.x : fixedCenterPos.x, fixedCenterPos.y, fixedCenterPos.z) + new Vector3(flag ? -num : num, 0.0f);
        }

        public override Vector3 GetPosition() => Owner.transform.position + new Vector3(PositionX / 540f, 0.0f);

        public override Vector3 GetLocalPosition() => Owner.transform.localPosition + new Vector3(PositionX, 0.0f, 0.0f);
        public override float GetLocalPositionX() => Owner.transform.positionX / FixedTransformMonoBehavior.FixedTransform.DIGID + PositionX;

        public override float GetBodyWidth() => BodyWidthValue;

        public override Vector3 GetColliderCenter() => new Vector3((Owner.IsLeftDir ? 1 : (Owner.IsForceLeftDirOrPartsBoss ? 1 : 0)) != 0 ? -fixedCenterPos.x : fixedCenterPos.x, fixedCenterPos.y, fixedCenterPos.z);

        public override Vector3 GetColliderSize() => new Vector3(BodyWidthValue / 540f, 0.0f, 0.0f);

        public override LongWithEx GetDefZero() => BattleUtil.GetEffectiveParameter(Def, getAdditionalBuffEx(UnitCtrl.BuffParamKind.DEF));

        public override LongWithEx GetMagicDefZero() => BattleUtil.GetEffectiveParameter(MagicDef, getAdditionalBuffEx(UnitCtrl.BuffParamKind.MAGIC_DEF));

        private long getDodgeZero() => BattleUtil.GetEffectiveParameter(Dodge, getAdditionalBuffEx(UnitCtrl.BuffParamKind.DODGE));

        public override long GetAtkZero() => GetAtkZeroEx();

        public override long GetMagicStrZero() => GetMagicStrZeroEx();

        public override LongWithEx GetAtkZeroEx() => BattleUtil.GetEffectiveParameter(Atk, getAdditionalBuffEx(UnitCtrl.BuffParamKind.ATK));

        public override LongWithEx GetMagicStrZeroEx() => BattleUtil.GetEffectiveParameter(MagicStr, getAdditionalBuffEx(UnitCtrl.BuffParamKind.MAGIC_STR));

        public override long GetAccuracyZero() => BattleUtil.GetEffectiveParameter(Accuracy, getAdditionalBuffEx(UnitCtrl.BuffParamKind.ACCURACY));

        public override long GetPhysicalCriticalZero() => BattleUtil.GetEffectiveParameter(PhysicalCritical, getAdditionalBuffEx(UnitCtrl.BuffParamKind.PHYSICAL_CRITICAL));

        public override long GetMagicCriticalZero() => BattleUtil.GetEffectiveParameter(MagicCritical, getAdditionalBuffEx(UnitCtrl.BuffParamKind.MAGIC_CRITICAL));

        public override long GetLifeStealZero() => BattleUtil.GetEffectiveParameter(LifeSteal, getAdditionalBuffEx(UnitCtrl.BuffParamKind.LIFE_STEAL));

        public override long GetHpRecoverRateZero() => Math.Min(BattleUtil.MaxBattleParameter, Math.Max(0, HpRecoveryRate));

        public override int GetLevel() => Level;

        public override float GetDodgeRate(long _accuracy)
        {
            long num = Math.Max(getDodgeZero() - _accuracy, 0);
            return num / (num + 100f);
        }

        public override long GetStartAtk() => StartAtk;

        public override long GetStartDef() => StartDef;

        public override long GetStartMagicStr() => StartMagicStr;

        public override long GetStartMagicDef() => StartMagicDef;

        public override long GetStartDodge() => StartDodge;

        public override long GetStartPhysicalCritical() => StartPhysicalCritical;

        public override long GetStartMagicCritical() => StartMagicCritical;

        public override long GetStartLifeSteal() => StartLifeSteal;

        public override void SetMissAtk(
          UnitCtrl _source,
          eMissLogType _missLogType,
          eDamageEffectType _damageEffectType,
          float _scale) => Owner.SetMissAtk(_source, _missLogType, _damageEffectType, this, _scale);

        public override void SetBuffDebuff(
          bool _enable,
          LongWithEx _value,
          UnitCtrl.BuffParamKind _kind,
          UnitCtrl _source,
          BattleLogIntreface _battleLog,
          bool _additional)
        {
            if (!_enable)
                _value = _value * -1;
            if (_additional)
            {
                if (additionalBuffDictionary.ContainsKey(_kind))
                    additionalBuffDictionary[_kind] += _value;
                else
                    additionalBuffDictionary.Add(_kind, _value);
            }
            else
            {
                BattleLogIntreface mlegmhaocon = _battleLog;
                UnitCtrl unitCtrl = _source;
                UnitCtrl owner = Owner;
                int HLIKLPNIOKJ = (int)((_enable ? 1 : 2) * 10 + _kind);
                long KGNFLOPBOMB = (long)_value;
                UnitCtrl JELADBAMFKH = unitCtrl;
                UnitCtrl LIMEKPEENOB = owner;
                mlegmhaocon.AppendBattleLog(eBattleLogType.SET_BUFF_DEBUFF, HLIKLPNIOKJ, KGNFLOPBOMB, 0L, 0, 0, JELADBAMFKH: JELADBAMFKH, LIMEKPEENOB: LIMEKPEENOB);
                switch (_kind)
                {
                    case UnitCtrl.BuffParamKind.ATK:
                        Atk += _value;
                        break;
                    case UnitCtrl.BuffParamKind.DEF:
                        Def = (Def + _value);
                        DefForDamagedEnergy = (DefForDamagedEnergy + _value);
                        string des = (_source == null ? "???" : _source.UnitName) + "的技能" + (_enable ? "开始" : "结束") + "变更" + _value;
                        Owner.NoSkipOnBaseValueChanged?.Invoke(Owner.UnitId + 10 * Index, 1, Def, BattleHeaderController.CurrentFrameCount, des);
                        break;
                    case UnitCtrl.BuffParamKind.MAGIC_STR:
                        MagicStr += _value;
                        break;
                    case UnitCtrl.BuffParamKind.MAGIC_DEF:
                        MagicDef = (MagicDef + _value);
                        MagicDefForDamagedEnergy = (MagicDefForDamagedEnergy + _value);
                        string des2 = (_source == null ? "???" : _source.UnitName) + "的技能" + (_enable ? "开始" : "结束") + "变更" + _value;
                        Owner.NoSkipOnBaseValueChanged?.Invoke(Owner.UnitId + 10 * Index, 2, MagicDef, BattleHeaderController.CurrentFrameCount, des2);
                        break;
                    case UnitCtrl.BuffParamKind.DODGE:
                        Dodge += (long)_value;
                        break;
                    case UnitCtrl.BuffParamKind.PHYSICAL_CRITICAL:
                        PhysicalCritical += (long)_value;
                        break;
                    case UnitCtrl.BuffParamKind.MAGIC_CRITICAL:
                        MagicCritical += (long)_value;
                        break;
                    case UnitCtrl.BuffParamKind.LIFE_STEAL:
                        LifeSteal += (long)_value;
                        break;
                    case UnitCtrl.BuffParamKind.ACCURACY:
                        Accuracy += (long)_value;
                        break;
                    case UnitCtrl.BuffParamKind.ENERGY_RECOVER_RATE:
                    case UnitCtrl.BuffParamKind.MOVE_SPEED:
                    case UnitCtrl.BuffParamKind.PHYSICAL_CRITICAL_DAMAGE_RATE:
                    case UnitCtrl.BuffParamKind.MAGIC_CRITICAL_DAMAGE_RATE:
                        break;
                }
            }
        }

        /*public IEnumerator TrackBottom()
        {
            PartsData partsData = this;
            while (true)
            {
                if ((UnityEngine.Object)partsData.MultiTargetCursor != (UnityEngine.Object)null && (UnityEngine.Object)partsData.MultiTargetCursor.Panel != (UnityEngine.Object)null)
                {
                    if ((int)partsData.BreakPoint == 0 && partsData.IsBreak)
                        partsData.MultiTargetCursor.RedUi.alpha = 0.0f;
                    else
                        partsData.MultiTargetCursor.RedUi.alpha = Mathf.Lerp(1f, 0.0f, (float)(int)partsData.BreakPoint / (float)(int)partsData.MaxBreakPoint);
                }
                if (!partsData.Owner.IsFront)
                    partsData.MultiTargetCursor.Panel.sortingOrder = partsData.Owner.GetCurrentSpineCtrl().Depth + (partsData.Owner.UseTargetCursorOver ? 100 : -100);
                partsData.MultiTargetCursor.Panel.transform.position = partsData.GetBottomTransformPosition() + new Vector3(0.0f, partsData.PositionY, 0.0f);
                yield return (object)null;
            }
        }*/

        public void SetDamage(LongWithEx _damage, UnitCtrl _source)
        {
          if (Owner.IsAbnormalState(UnitCtrl.eAbnormalState.PARTS_NO_DAMAGE))
            return;
          BreakPoint = BreakPoint - _damage;
          if (BreakPoint < 0)
          {
            BreakSource = _source;
          }

          BreakPoint = BreakPoint.ZeroCapForHp();
          /*if (!((UnityEngine.Object) this.MultiTargetCursor != (UnityEngine.Object) null))
            return;
          if ((int) this.BreakPoint == 0 && this.IsBreak)
            this.MultiTargetCursor.RedUi.alpha = 0.0f;
          else
            this.MultiTargetCursor.RedUi.alpha = Mathf.Lerp(1f, 0.0f, (float) (int) this.BreakPoint / (float) (int) this.MaxBreakPoint);*/
        }

        public void SetBreak(bool _enable, Transform _unitUiCtrl)
        {
            //if (!((UnityEngine.Object) this.MultiTargetCursor != (UnityEngine.Object) null))
            //  return;
            if (_enable)
            {
                //if (!Owner.BossPartsListForBattle.Exists(e => !e.IsBreak))
                //  Owner.OnBreakAll.Call();

                if (!base.Owner.BossPartsListForBattle.Exists((PartsData e) => !e.IsBreak))
                {
                    if (base.Owner.IsBoss && !base.Owner.GameStartDone)
                    {
                        base.Owner.IsOnBreakAllCallWhenGameStartDone = true;
                    }
                    else
                    {
                        base.Owner.OnBreakAll.Call();
                    }
                }
                //ManagerSingleton<ResourceManager>.Instance.InstantiateAndGetComponent<Animator>(eResourceId.ANIM_MULTI_TARGET_BREAK, _unitUiCtrl).transform.position = this.GetBottomTransformPosition() + this.GetFixedCenterPos();
                //this.MultiTargetCursor.RedUi.alpha = 0.0f;
                //this.MultiTargetCursor.Animator.Play("BattleMultiTargetsCursor_breaked");
                //ManagerSingleton<SoundManager>.Instance.PlaySeByOuterSource(this.MultiTargetCursor.SeSource, eSE.MULTI_TARGETS_BREAK);
                //this.createBreakEffect(0);
                Owner.AppendCoroutine(updateChangeAttachment(ChangeAttachmentStartTime, true), ePauseType.SYSTEM, Owner);
              if (AttachmentNamePairList.Count <= 0)
                return;
              //this.MultiTargetCursor.gameObject.SetActive(false);
            }
            else
            {
              //ManagerSingleton<SoundManager>.Instance.PlaySeByOuterSource(this.MultiTargetCursor.SeSource, eSE.MULTI_TARGETS_REVIVAL);
              //this.MultiTargetCursor.Animator.Play("BattleMultiTargetsCursor_breakEnd");
              Owner.AppendCoroutine(waitAndBreakPointReset(), ePauseType.SYSTEM);
              //this.createBreakEffect(1);
              //if (AttachmentNamePairList.Count <= 0)
              //  return;
              //this.MultiTargetCursor.gameObject.SetActive(true);
            }
        }

        /*private void createBreakEffect(int _targetMotion)
        {
          for (int index = 0; index < this.BreakEffectList.Count; ++index)
          {
            if (_targetMotion == this.BreakEffectList[index].TargetMotionIndex)
            {
              SkillEffectCtrl effect = this.battleEffectPool.GetEffect(this.Owner.IsLeftDir ? this.BreakEffectList[index].PrefabLeft : this.BreakEffectList[index].Prefab);
              effect.transform.parent = ExceptNGUIRoot.Transform;
              effect.InitializeSort();
              effect.PlaySe(this.Owner.SoundUnitId, this.Owner.IsLeftDir);
              effect.SetPossitionAppearanceType(this.BreakEffectList[index], this.Owner.GetFirstParts(true), this.Owner, (Skill) null);
              effect.ExecAppendCoroutine(this.Owner);
            }
          }
        }*/

        private IEnumerator updateChangeAttachment(float _timer, bool _enable)
        {
            PartsData partsData = this;
            while (true)
            {
                _timer -= partsData.Owner.DeltaTimeForPause;
                if (_timer >= 0.0)
                {
                    if (partsData.IsBreak == _enable)
                        yield return null;
                    else
                        break;
                }
                else
                    goto label_5;
            }
            yield break;
        label_5:
            BattleSpineController currentSpineCtrl = partsData.Owner.GetCurrentSpineCtrl();
            if (_enable)
            {
                foreach (AttachmentNamePair attachmentNamePair in partsData.AttachmentNamePairList)
                {
                    (currentSpineCtrl.skeleton.skin == null ? currentSpineCtrl.skeleton.data.defaultSkin : currentSpineCtrl.skeleton.skin).AddAttachment(attachmentNamePair.TargetIndex, attachmentNamePair.TargetAttachmentName, attachmentNamePair.AppliedAttachment);
                    currentSpineCtrl.skeleton.slots.Items[attachmentNamePair.TargetIndex].attachment = attachmentNamePair.AppliedAttachment;
                }
            }
            else
            {
                foreach (AttachmentNamePair attachmentNamePair in partsData.AttachmentNamePairList)
                {
                    (currentSpineCtrl.skeleton.skin == null ? currentSpineCtrl.skeleton.data.defaultSkin : currentSpineCtrl.skeleton.skin).AddAttachment(attachmentNamePair.TargetIndex, attachmentNamePair.TargetAttachmentName, attachmentNamePair.TargetAttachment);
                    currentSpineCtrl.skeleton.slots.Items[attachmentNamePair.TargetIndex].attachment = attachmentNamePair.TargetAttachment;
                }
            }
        }

        public void FixAttachment(UnitCtrl _owner)
        {
            BattleSpineController currentSpineCtrl = _owner.GetCurrentSpineCtrl();
            foreach (AttachmentNamePair attachmentNamePair in AttachmentNamePairList)
            {
                (currentSpineCtrl.skeleton.skin == null ? currentSpineCtrl.skeleton.data.defaultSkin : currentSpineCtrl.skeleton.skin).AddAttachment(attachmentNamePair.TargetIndex, attachmentNamePair.TargetAttachmentName, attachmentNamePair.TargetAttachment);
                currentSpineCtrl.skeleton.slots.Items[attachmentNamePair.TargetIndex].attachment = attachmentNamePair.TargetAttachment;
            }
        }

        public void DisableCursor() { }// => this.MultiTargetCursor.SetActive(false);

        private IEnumerator waitAndBreakPointReset()
        {
            PartsData partsData = this;
            //float time = 1.12f;
            /*while ((double)time > 0.0)
            {
                time -= BattleManager.DeltaTime_60fps;.0
                yield return (object)null;
            }*/
            RecoverTime = 1.12f;
            while (RecoverTime > 0.0)
            {
                RecoverTime -= BattleManager.DeltaTime_60fps;
                yield return null;
            }
            RecoverTime = 1.12f;
            partsData.IsBreak = false;
            partsData.Owner.AppendCoroutine(partsData.updateChangeAttachment(partsData.ChangeAttachmentEndTime, false), ePauseType.SYSTEM, partsData.Owner);
            partsData.BreakPoint = partsData.MaxBreakPoint;
            partsData.OnBreakEnd.Call();
        }
        public override LongWithEx GetDefZeroForDamagedEnergy()
        {
            return BattleUtil.GetEffectiveParameter(DefForDamagedEnergy, getAdditionalBuffEx(UnitCtrl.BuffParamKind.DEF));
        }

        private LongWithEx DefForDamagedEnergy = 0;

        // Token: 0x04003038 RID: 12344
        private LongWithEx MagicDefForDamagedEnergy = 0;

        public override LongWithEx GetMagicDefZeroForDamagedEnergy()
        {
            return BattleUtil.GetEffectiveParameter(MagicDefForDamagedEnergy, getAdditionalBuffEx(UnitCtrl.BuffParamKind.MAGIC_DEF));
        }
    }
}
