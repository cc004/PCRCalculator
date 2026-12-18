using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PCRCaculator
{
    public class CalculatePageButton : MonoBehaviour
    {
        public Text headText;
        public List<Image> equipmentIcons;
        public List<Text> oddTexts;
        public Text countText;
        public Text costAPText;


        public void SetButton(QuestRewardData data,int count,int costAP)
        {
            headText.text = data.quest_name;
            for(int i = 0; i < equipmentIcons.Count; i++)
            {
                if (data.rewardEquips.Count > i)
                {
                    //string equip_path = "equipments/icon_equipment_" + data.rewardEquips[i];
                    //Sprite sprite = MainManager.LoadSourceSprite(equip_path);
                    ABExTool.SetSprite(equipmentIcons[i], ABExTool.SpriteType.装备图标, data.rewardEquips[i]);
                    oddTexts[i].text = data.odds[i] + "%";
                }
                else
                {
                    ABExTool.SetSprite(equipmentIcons[i], ABExTool.SpriteType.装备图标, 999999);
                    oddTexts[i].text = "???";
                }
            }
            countText.text = count + "";
            costAPText.text = costAP + "";

        }
    }
}