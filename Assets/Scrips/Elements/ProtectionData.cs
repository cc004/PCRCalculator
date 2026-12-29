using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using Elements.Battle;

namespace Elements
{
    public class ProtectionData 
    {
        private readonly List<eActionType> NoneEffectActionList = new List<eActionType>
        {
            eActionType.IF_FOR_ALL, eActionType.IF_FOR_CHILDREN
        };
        public float Timer; 

        public UnitCtrl Source { get; set; }
        public eStateIconType IconType { get; set; }
        public bool Enable { get; set; }
        public int Counter { get; set; } = -1;
        public BasePartsData ProtectionParts { get; set; }
        public UnitCtrl Target { get; set; }
        public GameObject EffectPrefab { get; set; }
        public GameObject EffectPrefabLeft { get; set; }
        public List<AbnormalStateEffectPrefabData> EffectPrefabForProtectionPartsList { get; set; } = new List<AbnormalStateEffectPrefabData>();
        public int EffectMaxCount { get; set; }
        public float EffectDuration { get; set; }
        private int effectCounter { get; set; }
        public bool IsEnchantProtect { get; set; }
        public bool HasCountLimit { get => Counter != -1; }

        public void StartTimer() 
        { 
            var enumerator = updateTimer();
            if (Target != null && enumerator != null)
            {
                Target.AppendCoroutine(enumerator, ePauseType.SYSTEM);
            }
        }

        public void DisableIcon()
        {
            UnitCtrl owner = IsEnchantProtect ? ProtectionParts.Owner : Target;
            owner.OnChangeState?.Invoke(owner, IconType, false);
        }

        public void EnableIcon()
        {
            UnitCtrl owner = IsEnchantProtect ? ProtectionParts.Owner : Target;
            owner.OnChangeState?.Invoke(owner, IconType, true);
        }

        public void UpdateIconCount()
        {
            if (!HasCountLimit) return;
            UnitCtrl owner = IsEnchantProtect ? ProtectionParts.Owner : Target;
            owner.OnChangeStateNum?.Invoke(owner, IconType, Counter);
        }

        private IEnumerator updateTimer()
        {
            // A replacement may have disabled this instance before its very first tick.
            while (Enable)
            {
                UnitCtrl owner = ProtectionParts.Owner;
                if (Target.IdleOnly || Target.IsDead || Timer <= 0f || owner.IdleOnly || owner.IsDead)
                {
                    Disable();
                    yield break;
                }
                Timer -= Target.DeltaTimeForPause;
                yield return null;
            }
        }

        public void Disable() 
        { 
            Timer = 0f;
            Enable = false;
            DisableIcon();
        }

        public void DisableIfOwnerDead() 
        { 
            if (!Enable)
                return;

            if (ProtectionParts == null)
                return;

            var owner = ProtectionParts.Owner;
            if (owner == null)
                return;

            if (owner.IdleOnly || (long)owner.Hp <= 0L)
            {
                Disable();
            }
        }

        public bool TryExec() 
        { 
            if (!Enable)
                return false;

            if (ProtectionParts == null)
                return false;

            var owner = ProtectionParts.Owner;
            if (owner == null)
                return false;

            if (owner.IsUnableActionState())
                return false;

            if (owner.IsConfusionOrConvert())
                return false;

            if (owner.ToadDatas != null && owner.ToadDatas.Count > 0)
                return false;

            if (HasCountLimit)
            {
                Counter--;
                if (Counter == 0)
                {
                    Disable();
                }
                else
                {
                    UpdateIconCount();
                }
            }
            return true;

        }

        // public void StartEffect(UnitCtrl _target, IBattleEffectPool _pool, IBattleManagerForUnitActionController _battleManager, eActionType _actionType) 
        // { 
            // ignore efect
        // }

        // public IEnumerator UpdateEffect(float _deltaTime) 
        // { 
            // ignore efect
        // }

    }

}