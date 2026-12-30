using System.Collections.Generic;
using UnityEngine;

namespace Elements
{
    public static class AbromalStateIconController
    {
        private const string STATUS_ICON_PREFIX = "icon_status_";
        private static HashSet<int> staticStatusIconIdSet;

        public static bool HasStatusIcon(eStateIconType _iconType)
        {
            if (_iconType == eStateIconType.NONE || _iconType == eStateIconType.INVALID_VALUE)
                return false;
            return staticStatusIconIdSet == null || staticStatusIconIdSet.Contains((int)_iconType);
        }

        internal static void InitializeStatusIconIdSet(List<Sprite> icons)
        {
            if (icons == null || staticStatusIconIdSet != null)
                return;

            var ids = new HashSet<int>();
            for (int i = 0; i < icons.Count; i++)
            {
                var sprite = icons[i];
                if (sprite == null)
                    continue;
                string name = sprite.name;
                if (name.StartsWith(STATUS_ICON_PREFIX))
                {
                    if (int.TryParse(name.Substring(STATUS_ICON_PREFIX.Length), out int id))
                        ids.Add(id);
                }
                // BattleScene stores the sliced atlas by status ID. Slot zero fills missing icons.
                else if (name.StartsWith("AtlasAbnormalState_") && sprite != icons[0])
                    ids.Add(i);
            }
            staticStatusIconIdSet = ids;
        }

        public static void StaticRelease() => staticStatusIconIdSet = null;
    }
}
