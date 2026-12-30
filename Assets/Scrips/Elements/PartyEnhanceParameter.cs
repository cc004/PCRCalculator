using System;
using System.Collections.Generic;
using PCRCaculator;

namespace Elements
{
    public class PartyEnhanceParameter
    {
        private readonly Dictionary<eParamType, long> connectRankBuffParameters = new Dictionary<eParamType, long>();
        private readonly List<TranscendDamageParameter> transcendDamageParameters = new List<TranscendDamageParameter>();
        private readonly ConnectRankTempData connectRankTempData;

        public IReadOnlyDictionary<eParamType, long> ConnectRankBuffParameterDictionary => connectRankBuffParameters;
        public IReadOnlyList<TranscendDamageParameter> TranscendDamageParameterList => transcendDamageParameters;

        public PartyEnhanceParameter(List<UnitData> _unitDataList, ConnectRankTempData _connectRankTempData,
            int _systemId, Func<int, bool> _funcEnhanceTargetUnitCheck = null)
        {
            connectRankTempData = _connectRankTempData;
            int coefficient = 100;
            var boosts = MainManager.Instance?.ConnectRankBoostDic;
            if (boosts != null && boosts.TryGetValue(_systemId, out var boost))
                coefficient += boost.coefficient;
            foreach (var unit in _unitDataList)
            {
                int level = unit.GetConnectRankBonusLevel();
                int scale = _funcEnhanceTargetUnitCheck == null || _funcEnhanceTargetUnitCheck(unit.Id) ? coefficient : 100;
                addEachConnectRankBonus(level, scale);
            }
        }

        private void addEachConnectRankBonus(int _targetBonusLevel, int _coefficient)
        {
            foreach (var pair in connectRankTempData.CreateRankBonusDictionary(_targetBonusLevel))
            {
                eParamType type = ConnectRankDefine.GetParamTypeFromRankBonusType((ConnectRankDefine.eBonusType)pair.Key);
                if (type == eParamType.NONE)
                    continue;
                long primary = unchecked(pair.Value.PrimaryValue * _coefficient) / 100;
                if (type == eParamType.TRANSCEND_DAMAGE)
                {
                    long secondary = unchecked(pair.Value.SecondaryValue * _coefficient) / 100;
                    transcendDamageParameters.Add(new TranscendDamageParameter(primary, secondary));
                }
                else
                {
                    connectRankBuffParameters.TryGetValue(type, out long previous);
                    connectRankBuffParameters[type] = previous + primary;
                }
            }
        }
    }
}
