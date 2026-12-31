using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace PCRCaculator
{
    public static class SaveManager
    {
        private static Dictionary<string, string> objDict;

        private static string path
        {
            get
            {
#if PLATFORM_ANDROID
                return Application.persistentDataPath + "/存档.json";
#else
                return MainManager.GetSaveDataPath() + "/../../存档.json";
#endif
            }
        }

        private static void LoadAll()
        {
            try
            {
                objDict = JsonConvert.DeserializeObject<Dictionary<string, string>>(
                    File.ReadAllText(path));
            }
            catch (Exception e)
            {
                objDict = new Dictionary<string, string>();
            }
        }

        private static void SaveAll()
        {
            File.WriteAllText(path, JsonConvert.SerializeObject(objDict));
        }

        public static T Load<T>()
        {
            if (objDict == null) LoadAll();
            return JsonConvert.DeserializeObject<T>(objDict[typeof(T).FullName ?? nameof(T)]);
        }

        public static bool TryLoad<T>(out T value)
        {
            if (objDict == null) LoadAll();
            if (objDict != null && objDict.TryGetValue(typeof(T).FullName ?? nameof(T), out string json))
            {
                try
                {
                    value = JsonConvert.DeserializeObject<T>(json);
                    return value != null;
                }
                catch
                {
                    value = default;
                    return false;
                }
            }

            value = default;
            return false;
        }

        public static void Save<T>(T t)
        {
            if (objDict == null) LoadAll();
            objDict[typeof(T).FullName ?? nameof(T)] = JsonConvert.SerializeObject(t);
            SaveAll();
        }

        public static void SaveTogether<TFirst, TSecond>(TFirst first, TSecond second)
        {
            if (objDict == null) LoadAll();

            string firstJson = JsonConvert.SerializeObject(first);
            string secondJson = JsonConvert.SerializeObject(second);
            objDict[typeof(TFirst).FullName ?? nameof(TFirst)] = firstJson;
            objDict[typeof(TSecond).FullName ?? nameof(TSecond)] = secondJson;
            SaveAll();
        }
    }
}