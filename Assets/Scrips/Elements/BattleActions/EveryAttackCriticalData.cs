using System.Collections;

namespace Elements
{
    public class EveryAttackCriticalData
    {
        public float Timer;
        public eStateIconType IconType { get; set; }
        public bool Enable { get; set; }

        public void StartTimer(UnitCtrl _owner)
        {
            _owner.AppendCoroutine(updateTimer(_owner), ePauseType.SYSTEM);
        }

        private IEnumerator updateTimer(UnitCtrl _owner)
        {
            while (Enable)
            {
                if (_owner.IdleOnly || _owner.IsDead || Timer <= 0f)
                {
                    Timer = 0f;
                    Enable = false;
                    _owner.OnChangeState?.Invoke(_owner, IconType, false);
                    yield break;
                }
                Timer -= _owner.DeltaTimeForPause;
                yield return null;
            }
        }
    }
}
