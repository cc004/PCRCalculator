using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PCRCaculator.Guild
{
    public class UBTime : MonoBehaviour
    {
        private const float CountdownInputThreshold = 90f;

        public TMP_InputField inputField;
        private List<float> ubTimes = new List<float>();
        private List<int> semanUbTimes = new List<int>();
        private bool semanUB = false;
        
        public void SetSemanMode(bool semanUB)
        {
            this.semanUB = semanUB;
            if (semanUB)
            {
                inputField.text = string.Join('\n', semanUbTimes);
            }
            else
            {
                inputField.text = string.Join('\n', ubTimes.Select(FormatFrame));
            }
        }

        public void StartEdit()
        {
            inputField.interactable = true;
        }
        public void FinishEdit()
        {
            inputField.interactable = false;
            if (semanUB)
            {
                SetSemanUBTimes(inputField.text.Split('\n').Where(s => !string.IsNullOrWhiteSpace(s)).Select(int.Parse).ToList());
            }
            else
            {
                int limitTime = GuildManager.Instance.SettingData.limitTime;
                SetUBTimes(inputField.text.Split('\n')
                    .Where(line => !string.IsNullOrWhiteSpace(line))
                    .Select(line => ParseFrame(line, limitTime))
                    .ToList());
            }
        }
        
        public List<float> GetUBTimes()
        {
            return ubTimes;
        }

        public List<int> GetSemanUBTimes()
        {
            return semanUbTimes;
        }

        public void SetUBTimes(List<float> times)
        {
            ubTimes = times;
            if (!semanUB)
                inputField.text = string.Join('\n', times.Select(FormatFrame));
        }

        // Mark short frame values so reopening a saved axis cannot reinterpret them as seconds.
        internal static string FormatFrame(float frame)
        {
            string text = frame.ToString("R");
            return frame < CountdownInputThreshold ? text + "f" : text;
        }

        internal static float ParseFrame(string text, int countdownSeconds)
        {
            if (!TryParseFrame(text, countdownSeconds, out float frame))
                throw new FormatException($"无效的 UB 时间：{text}");
            return frame;
        }

        internal static bool TryParseFrame(string text, int? countdownSeconds, out float frame)
        {
            text = text.Trim();
            bool explicitFrame = text.EndsWith("f", StringComparison.OrdinalIgnoreCase);
            if (explicitFrame)
                text = text.Substring(0, text.Length - 1);

            if (!float.TryParse(text, out frame) || float.IsNaN(frame) || float.IsInfinity(frame))
                return false;

            if (!explicitFrame && countdownSeconds.HasValue && frame < CountdownInputThreshold)
            {
                int second = (int)frame;
                float sameFrameOrder = frame - second;
                frame = countdownSeconds.Value * 60 - second * 60 + sameFrameOrder;
            }

            return true;
        }

        public void SetSemanUBTimes(List<int> times)
        {
            semanUbTimes = times;
            if (semanUB)
                inputField.text = string.Join('\n', times);
        }
    }
}