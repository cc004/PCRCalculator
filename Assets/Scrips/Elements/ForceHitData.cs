using System.Collections.Generic;
using System.Linq;

namespace Elements
{
    public class ForceHitData
    {
        private readonly List<int> actionValueList = new List<int>();
        private int remainingCount;
        public eActionType ActionType { get; private set; }
        public bool CanUse => remainingCount > 0;

        public ForceHitData(eActionType _eActionType, List<int> _actionValueList, int _remainCounts)
        {
            ActionType = _eActionType;
            tryAddActionValueRange(_actionValueList);
            setRemainingCount(_remainCounts);
        }

        public bool IsEqualWithOtherData(ForceHitData _otherData)
        {
            return ActionType == _otherData.ActionType && actionValueList.Count == _otherData.actionValueList.Count
                && actionValueList.OrderBy(x => x).SequenceEqual(_otherData.actionValueList.OrderBy(x => x));
        }

        public bool Consume()
        {
            if (remainingCount <= 0)
                return false;
            return --remainingCount != 0;
        }

        public bool ContainsActionValue(int _actionValue) => actionValueList.Contains(_actionValue);

        private bool tryAddActionValue(int _actionValue)
        {
            if (_actionValue == -1 || actionValueList.Contains(_actionValue))
                return false;
            actionValueList.Add(_actionValue);
            return true;
        }

        private int tryAddActionValueRange(List<int> _actionValueList)
        {
            int added = 0;
            foreach (int value in _actionValueList)
                if (tryAddActionValue(value))
                    added++;
            return added;
        }

        private void setRemainingCount(int _count) => remainingCount = _count <= 0 ? int.MaxValue : _count;
    }
}
