using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PCRApi;
using PCRCaculator;
using UnityEngine;

internal static class AbMemoryProbe
{
    const string Owner = "all_battleunitprefab_170101.unity3d";
    const string First = "all_fxsk_0092.unity3d";
    const string Second = "all_fxsk_0093.unity3d";
    const string Unused = "all_fxsk_9999.unity3d";

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static byte[] Sample(string name) => File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, "AB", name));

    static void Register(string name, byte[] bytes, AssetManager manager)
    {
        string key = "a/" + name;
        manager.registries[key] = new Content { url = key, md5 = Content.CalcMd5(bytes), size = bytes.Length };
        var folder = Path.Combine(ABExTool.persistentDataPath, ".ABExt2", manager.SubFolder);
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, name), bytes);
    }

    public static void Main()
    {
        Console.SetOut(TextWriter.Null);
        MainManager.Instance = new MainManager { Version = new() };
        ABExTool.persistentDataPath = Path.Combine(AppContext.BaseDirectory, "probe");
        var mgr = ABExTool.mgrCharacter;
        var version = typeof(AssetManager).GetProperty(nameof(AssetManager.Ver));
        version.SetValue(mgr, "101");
        version.SetValue(ABExTool.mgrDataJP, "100");
        // The real 170101 prefab declares 0092/0093. Stand in for the missing CDN
        // bundles with distinct local AB files, with one deliberately broken at first.
        Register(Owner, Sample(Owner), mgr);
        Register(First, Sample("unit_icon_unit_170131.unity3d"), mgr);
        Register(Second, new byte[128], mgr);
        Register(Unused, new byte[128], mgr);

        var loaded = ABExTool.AssetBundleDic;
        Check(!ABExTool.PrepareBattleUnitResources(new[] { 170101 }).Success, "bad effect passed preflight");
        Check(loaded.Count == 0, "preflight opened a Unity bundle");
        bool failed = false;
        try { ABExTool.TryGetAssetBundleByName(Owner, false); }
        catch (Exception) { failed = true; }
        Check(failed && loaded.Keys.SequenceEqual(new[] { First }), "partially loaded owner");
        var first = loaded[First];

        Register(Second, Sample("unit_icon_unit_170231.unity3d"), mgr);
        Check(ABExTool.PrepareBattleUnitResources(new[] { 170101 }).Success, "retry preflight");
        var owner = ABExTool.TryGetAssetBundleByName(Owner, false);
        Check(owner != null && loaded.Keys.SequenceEqual(new[] { First, Second, Owner }), "effect order");
        Check(ABExTool.TryGetAssetBundleByName(Owner, false) == owner && loaded[First] == first, "reuse");
        Check(ABExTool.TryGetAssetBundleByName("all_battleunitprefab_170201.unity3d", false) != null &&
              loaded.Count == 4, "unrelated effects");

        // Inject a recursive manifest graph into the name cache, keeping real file IO and parsing.
        var names = (Dictionary<string, string[]>)typeof(ABExTool)
            .GetField("dependencyNamesByHash", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var old = ABExTool.mgrDataJP;
        const string a = "all_fxsk_0001.unity3d", b = "all_fxsk_0002.unity3d";
        var bytesA = Sample("icon_unit_plate_170131.unity3d");
        var bytesB = Sample("icon_unit_plate_170231.unity3d");
        Register(a, bytesA, old);
        Register(b, bytesB, mgr);
        Register(b, new byte[128], old); // The current manifest should win.
        names[Content.CalcMd5(bytesA)] = new[] { b, First };
        names[Content.CalcMd5(bytesB)] = new[] { a, "all_fxsk_missing.unity3d" };
        Check(ABExTool.TryGetAssetBundleByName(a, true) != null && loaded.ContainsKey(b) &&
              loaded.Count == 6 && !loaded.ContainsKey(Unused), "cycle, optional dependency or old manifest");
        Console.Error.WriteLine("Client AB checks passed (server shim).");
    }
}
