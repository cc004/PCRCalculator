using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using PCRCaculator.SQL;
using PCRCaculator.Guild;
using System.Linq;
using System;

namespace PCRCaculator
{
    public class RoleSlotPrefab : MonoBehaviour
    {
        public Slider roleSlotLevelSlider;
        public Slider roleSlotStarSlider;
        public Text roleSlotLevelText;
        public Text roleSlotStarText;
        public Text roleSlotNameText;
        public Text roleSlotValueText;
        public Image roleSlotIcon;
        private int masteryId;
        public int MasteryId => masteryId;
        private Dictionary<int, UnitRoleMasterySlotEnhanceData> UnitRoleMasterySlotEnhanceDataDic => MainManager.Instance.UnitRoleMasterySlotEnhanceDataDic;

        public void OnLevelSliderValueChanged()
        {
            int level = Mathf.RoundToInt(roleSlotLevelSlider.value);
            roleSlotLevelText.text = level.ToString();

            // 当等级为0时，星级必须为0
            if (level == 0)
            {
                roleSlotStarSlider.value = 0;
                roleSlotStarText.text = "0";
            }

            UpdateRoleMasteryData(level, null, true);
            RoleMasteryManager.Instance?.UpdateRoleMasteryData();
        }

        public void OnStarSliderValueChanged()
        {
            int level = roleSlotLevelSlider != null ? Mathf.RoundToInt(roleSlotLevelSlider.value) : 0;
            int star = Mathf.RoundToInt(roleSlotStarSlider.value);

            // 当等级为0时，星级不能增加
            if (level == 0 && star > 0)
            {
                star = 0;
                roleSlotStarSlider.value = 0;
            }

            roleSlotStarText.text = star.ToString();
            UpdateRoleMasteryData(null, star, true);
            RoleMasteryManager.Instance?.UpdateRoleMasteryData();
        }

        private void UpdateRoleMasteryData(int? level, int? star, bool isUIOperation = false)
        {
            var playerGroup = GuildManager.Instance?.SettingData?.GetCurrentPlayerGroup();
            if (playerGroup?.roleMastery == null) return;

            if (!playerGroup.roleMastery.ContainsKey(masteryId))
            {
                playerGroup.roleMastery[masteryId] = (0, 0);
            }

            var (slotLevel, enhanceLevel) = playerGroup.roleMastery[masteryId];
            int newSlotLevel = level ?? slotLevel;
            int newEnhanceLevel = star ?? enhanceLevel;

            // 只有在UI操作且等级变为0时，才强制星级为0
            if (isUIOperation && newSlotLevel == 0)
            {
                newEnhanceLevel = 0;
            }

            playerGroup.roleMastery[masteryId] = (newSlotLevel, newEnhanceLevel);
            RefreshDisplayData(newSlotLevel, newEnhanceLevel);
        }

        private void RefreshDisplayData(int level, int star)
        {
            if (!UnitRoleMasterySlotEnhanceDataDic.TryGetValue(masteryId, out var slotEnhanceData)) return;

            roleSlotLevelSlider.maxValue = UnitRoleMasterySlotEnhanceData.MaxLevel;
            roleSlotStarSlider.maxValue = UnitRoleMasterySlotEnhanceData.MaxStars;
            int displayLevel = Math.Max(1, level);
            if (!slotEnhanceData.slot_level_info.TryGetValue(displayLevel, out var slot))
                slot = slotEnhanceData.slot_level_info[5];
            string name = displayLevel > 5 ? slot.name.Replace("Lv5", $"Lv{displayLevel}") : slot.name;
            string iconName = level > 0 ? $"icon_item_{slot.icon_id:D5}" : $"icon_item_invalid_{slot.icon_id:D5}";
            Sprite icon = Resources.Load<Sprite>($"item/{iconName}");
            if (icon == null && level > 5 && slotEnhanceData.slot_level_info.TryGetValue(5, out var fifth))
                icon = Resources.Load<Sprite>($"item/icon_item_{fifth.icon_id:D5}");

            var enhanceData = slotEnhanceData.Enhancement(level, star);
            float value = GetFormatEnhanceValue(enhanceData?.role_param_type_1 ?? 0, enhanceData?.enhance_value_1 ?? 0);
            roleSlotNameText.text = name;
            roleSlotValueText.text = enhanceData?.role_param_type_1 > 7 ? $"{value}" : $"{value}%" ;
            roleSlotLevelText.text = level.ToString();
            roleSlotStarText.text = star.ToString();
            roleSlotIcon.sprite = icon;

            roleSlotLevelSlider.value = level;
            roleSlotStarSlider.value = star;
        }

        public void SetRoleSlotData(int level, int star, int masteryId)
        {
            this.masteryId = masteryId;

            var playerGroup = GuildManager.Instance?.SettingData?.GetCurrentPlayerGroup();
            if (playerGroup?.roleMastery != null)
            {
                playerGroup.roleMastery[masteryId] = (level, star);
            }

            RefreshDisplayData(level, star);
        }

        public static float GetFormatEnhanceValue(int roleParamType, int enhanceValue)
        {
            double divisor = roleParamType == 14 ? 10.0 : 100.0;
            double value = enhanceValue / divisor;

            // 先保留一位小数（乘10再舍入）
            double temp = value * 10.0;

            // 拆分整数与小数部分
            double integerPart = Math.Floor(temp);
            double fractionalPart = temp - integerPart;

            double rounded;

            // 银行家舍入（round half to even）
            if (fractionalPart == 0.5 || fractionalPart == -0.5)
            {
                // 如果是 .5，则判断整数部分是奇还是偶
                if (((long)integerPart & 1) != 0)
                    rounded = integerPart + Math.Sign(fractionalPart); // 奇数 → 进位
                else
                    rounded = integerPart; // 偶数 → 不进位
            }
            else
            {
                // 普通四舍五入
                rounded = Math.Floor(temp + 0.5 * Math.Sign(temp));
            }

            // 恢复到一位小数
            return (float)(rounded / 10.0);
        }
    }
}
