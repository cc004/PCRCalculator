using Cute;
using Elements.Battle;

namespace Elements
{
    public class AttackSealData
    {
        public enum eExecConditionType
        {
            DAMAGE_ONCE = 1,
            TARGET = 2,
            DAMAGE = 3,
            CRITICAL = 4,
            HIT = 5
        }
        public float LimitTime { get; set; }
        public float SealEffectTime { get; set; }
        public eStateIconType IconType { get; set; }
        public int ActionId { get; set; }
        public AttackSealData.eExecConditionType ExecConditionType { get; set; }


        public void AddSeal(UnitCtrl _target)
        {
            SealData seal = _target.SealDictionary[IconType];
            if (seal.GetCurrentCount() == 0)
            {
                _target.OnChangeState.Call(_target, IconType, true);
            }

            seal.AddSeal(LimitTime, _target, IconType, 1);
        }
    }

    // Namespace: Elements
    public class AttackSealDataForAllEnemy // TypeDefIndex: 1461
    {
        public float LimitTime;
        public float SealEffectTime;
        public AttackSealData.eExecConditionType ExecConditionType { get; }
        public eStateIconType iconType;
        public int maxCount;
        public bool isDisplayCount;

        public AttackSealDataForAllEnemy(eStateIconType _iconType, int _maxCount, bool _isDisplayCount,
            AttackSealData.eExecConditionType _execConditionType, float _sealEffectTime, float _limitTime)
        {
            iconType = _iconType;
            maxCount = _maxCount;
            isDisplayCount = _isDisplayCount;
            ExecConditionType = _execConditionType;
            SealEffectTime = _sealEffectTime;
            LimitTime = _limitTime;
        }

        public void AddSeal(UnitCtrl _target)
        {
            if (!_target.SealDictionary.ContainsKey(iconType))
            {
                SealData sealData = new SealData
                {
                    Max = maxCount,
                    DisplayCount = isDisplayCount
                };
                _target.SealDictionary.Add(iconType, sealData);
            }

            SealData seal = _target.SealDictionary[iconType];
            if (seal.GetCurrentCount() == 0)
            {
                _target.OnChangeState.Call(_target, iconType, true);
            }

            seal.AddSeal(SealEffectTime, _target, iconType, 1);
        }
    }

}
