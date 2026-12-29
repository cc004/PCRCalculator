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
        private readonly List<eActionType> NoneEffectActionList; 
        public float Timer; 

        public UnitCtrl Source { get; set; }
        public eStateIconType IconType { get; set; }
        public bool Enable { get; set; }
        public int Counter { get; set; }
        public BasePartsData ProtectionParts { get; set; }
        public UnitCtrl Target { get; set; }
        public GameObject EffectPrefab { get; set; }
        public GameObject EffectPrefabLeft { get; set; }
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

        private UnitCtrl IconOwner => IsEnchantProtect ? ProtectionParts?.Owner : Target;

        internal void EnableIcon()
        {
            var owner = IconOwner;
            owner?.OnChangeState?.Invoke(owner, IconType, true);
        }

        internal void DisableIcon()
        {
            var owner = IconOwner;
            owner?.OnChangeState?.Invoke(owner, IconType, false);
        }

        internal void UpdateIconCount()
        {
            if (!HasCountLimit) return;
            var owner = IconOwner;
            owner?.OnChangeStateNum?.Invoke(owner, IconType, Counter);
        }

        public void DisplayIcon()
        {
            EnableIcon();
            UpdateIconCount();
        }

        private IEnumerator updateTimer()
        {
            // A replacement may have disabled this instance before its very first tick.
            while (Enable)
            {
                var owner = ProtectionParts?.Owner;
                if (Target.IdleOnly || Target.IsDead || Timer <= 0f || owner is null || owner.IdleOnly || owner.IsDead)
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

            if (owner.IdleOnly || owner.Hp <= 0)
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