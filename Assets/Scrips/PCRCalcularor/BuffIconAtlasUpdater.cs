#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using AssetsTools.NET.Extra;
using UnityEngine;

namespace PCRCaculator.Battle
{
    // Display only. SealAction uses the original status-ID set, independent of download timing.
    internal static class BuffIconAtlasUpdater
    {
        private const string BundleName = "atlasngui_atlasabnormalstate.unity3d";
        private const string TextureAssetName = "AtlasAbnormalState";
        private const string MapFileName = "buff-icon-map.txt";
        private const string SpriteNamePrefix = "icon_status_";
        private const int MaxIconIndex = 512;

        private static bool started;
        private static readonly Dictionary<int, Sprite> icons = new();

        public static void StartPrefetch(MonoBehaviour host)
        {
            if (started) return;
            started = true;
            host.StartCoroutine(PrepareRoutine());
        }

        public static void ApplyTo(BattleUIManager manager)
        {
            if (manager == null || manager.buffDebuffIcons == null || manager.buffDebuffIcons.Count == 0)
                return;

            var sprites = manager.buffDebuffIcons;
            foreach (var pair in icons)
            {
                while (sprites.Count <= pair.Key)
                    sprites.Add(sprites[0]);
                sprites[pair.Key] = pair.Value;
            }
        }

        private static IEnumerator PrepareRoutine()
        {
            var read = Task.Run(() =>
            {
                var bytes = ABExTool.GetCachedBundleBytes(BundleName);
                return (bytes, rects: bytes == null ? null : ReadSpriteRects(bytes));
            });
            while (!read.IsCompleted)
                yield return null;
            if (read.IsFaulted)
            {
                Debug.LogWarning($"读取状态图集失败，继续使用内置图标。{read.Exception.GetBaseException().Message}");
                yield break;
            }
            var (raw, rects) = read.Result;
            if (rects == null || rects.Count == 0)
                yield break;

            var request = AssetBundle.LoadFromMemoryAsync(raw);
            yield return request;
            var bundle = request.assetBundle;
            if (bundle == null)
                yield break;

            try
            {
                var texture = bundle.LoadAsset<Texture2D>(TextureAssetName);
                if (texture == null)
                    yield break;

                foreach (var pair in rects)
                {
                    int id = pair.Key;
                    var r = pair.Value;
                    if (id <= 0 || id > MaxIconIndex || r.Width <= 0 || r.Height <= 0 ||
                        r.X < 0 || r.Y < 0 || r.X > texture.width - r.Width || r.Y > texture.height - r.Height)
                        continue;

                    // NGUI measures Y from the top of the atlas.
                    var rect = new Rect(r.X, texture.height - r.Y - r.Height, r.Width, r.Height);
                    var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f));
                    sprite.name = SpriteNamePrefix + id;
                    sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    icons[id] = sprite;
                }
                // buff-icon-map.txt uses display slot = atlas ID. Resolve against the original slices.
                var overrides = new Dictionary<int, Sprite>();
                foreach (var entry in LoadOverrideMap())
                    if (entry.Key > 0 && entry.Key <= MaxIconIndex && icons.TryGetValue(entry.Value, out var icon))
                        overrides[entry.Key] = icon;
                foreach (var entry in overrides)
                    icons[entry.Key] = entry.Value;
            }
            finally
            {
                bundle.Unload(false);
            }

            ApplyTo(BattleUIManager.Instance);
        }

        private struct SpriteRect
        {
            public int X;
            public int Y;
            public int Width;
            public int Height;
        }

        /// <summary>读包内 MonoBehaviour(mSprites) 里每个 icon_status_N 的矩形。</summary>
        private static Dictionary<int, SpriteRect> ReadSpriteRects(byte[] raw)
        {
            var result = new Dictionary<int, SpriteRect>();

            using var stream = new MemoryStream(raw);
            var assetsManager = new AssetsManager();
            try
            {
                var bundle = assetsManager.LoadBundleFile(stream, BundleName);
                if (bundle == null)
                {
                    return result;
                }

                var instance = assetsManager.LoadAssetsFileFromBundle(bundle, 0);
                if (instance == null)
                {
                    return result;
                }

                foreach (var assetInfo in instance.file.GetAssetsOfType(AssetClassID.MonoBehaviour))
                {
                    var baseField = assetsManager.GetBaseField(instance, assetInfo);
                    if (baseField == null)
                    {
                        continue;
                    }

                    var spritesField = baseField["mSprites"];
                    if (spritesField == null || spritesField.IsDummy)
                    {
                        continue;
                    }

                    var array = spritesField["Array"];
                    if (array == null || array.IsDummy)
                    {
                        continue;
                    }

                    foreach (var child in array)
                    {
                        var nameField = child["name"];
                        if (nameField == null || nameField.IsDummy)
                        {
                            continue;
                        }

                        int number = ParseIconNumber(nameField.AsString);
                        if (number < 0)
                        {
                            continue;
                        }

                        result[number] = new SpriteRect
                        {
                            X = child["x"].AsInt,
                            Y = child["y"].AsInt,
                            Width = child["width"].AsInt,
                            Height = child["height"].AsInt,
                        };
                    }
                }
            }
            finally
            {
                assetsManager.UnloadAll();
            }

            return result;
        }

        private static int ParseIconNumber(string name)
        {
            if (string.IsNullOrEmpty(name) || !name.StartsWith(SpriteNamePrefix, StringComparison.Ordinal))
            {
                return -1;
            }

            string tail = name.Substring(SpriteNamePrefix.Length);
            return int.TryParse(tail, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : -1;
        }

        private static Dictionary<int, int> LoadOverrideMap()
        {
            var result = new Dictionary<int, int>();
            try
            {
                string root = string.IsNullOrEmpty(ABExTool.persistentDataPath)
                    ? Application.persistentDataPath
                    : ABExTool.persistentDataPath;
                string path = Path.Combine(root, MapFileName);
                if (!File.Exists(path))
                {
                    return result;
                }

                foreach (string line in File.ReadAllLines(path))
                {
                    string text = line.Trim();
                    if (text.Length == 0 || text.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var parts = text.Split('=');
                    if (parts.Length != 2)
                    {
                        continue;
                    }

                    if (int.TryParse(parts[0].Trim(), out int index) &&
                        int.TryParse(parts[1].Trim(), out int number))
                    {
                        result[index] = number;
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[BuffIconAtlas] 读取 {MapFileName} 失败: {exception.Message}");
            }

            return result;
        }

    }
}
#endif
