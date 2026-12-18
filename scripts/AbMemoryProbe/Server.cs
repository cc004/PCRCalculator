using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using Elements;
using Newtonsoft.Json;
using PCRCaculator;
using UnityEngine;

internal static class AbMemoryProbe
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    // None of the checked-in unit prefabs references the projectile in 300399.
    // In the temporary test cache only, give two units that same fallback bundle.
    static void CreateProjectileFixtures()
    {
        var reader = new AssetsManager();
        AssetsFileInstance Open(string name) => reader.LoadAssetsFileFromBundle(reader.LoadBundleFile(
            Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, "AB", name + ".unity3d"))), 0);
        AssetFileInfo Header(AssetsFileInstance f) => f.file.GetAssetsOfType(AssetClassID.AssetBundle).Single();
        var weapon = Open("all_battleunit_300399");
        var unit = Open("all_battleunitprefab_170201");
        var projectile = reader.GetBaseField(weapon, Header(weapon))["m_Container"]["Array"].Children
            .Single(x => x["first"].AsString.EndsWith("/fx_m_popedoll_attack_a.prefab"))["second"]["asset"]["m_PathID"].AsLong;
        var header = reader.GetBaseField(unit, Header(unit));
        header["m_Dependencies"]["Array"].Children.Single().AsString = "all_battleunit_300399.unity3d";
        var ext = unit.file.Metadata.Externals.Single();
        ext.PathName = ext.OriginalPathName = $"archive:/{weapon.name}/{weapon.name}";

        void Redirect(AssetTypeValueField field)
        {
            if ((field.FieldName == "Prefab" || field.FieldName == "PrefabLeft") &&
                field.Children.Any(c => c.FieldName == "m_FileID") && field["m_FileID"].AsInt == 1)
                field["m_PathID"].AsLong = projectile;
            else
                foreach (var child in field.Children) Redirect(child);
        }

        foreach (var item in unit.file.GetAssetsOfType(AssetClassID.MonoBehaviour))
        {
            var data = reader.GetBaseField(unit, item);
            if (!data.Children.Any(c => c.FieldName == "MainSkillList")) continue;
            Redirect(data);
            item.SetNewData(data);
        }

        var folder = Path.Combine(ABExTool.persistentDataPath, ".ABExt2", ABExTool.mgrDataJP.SubFolder);
        Directory.CreateDirectory(folder);
        foreach (var id in new[] { 300301, 300302 })
        {
            var name = $"all_battleunitprefab_{id}.unity3d";
            header["m_Name"].AsString = name;
            Header(unit).SetNewData(header);
            var bundle = unit.parentBundle.file;
            // AssetsTools indexes files by CAB name, even when the outer filename differs.
            bundle.BlockAndDirInfo.DirectoryInfos[0].Name = $"CAB-{id:x32}";
            bundle.BlockAndDirInfo.DirectoryInfos[0].SetNewData(unit.file);
            using var writer = new AssetsFileWriter(File.Create(Path.Combine(folder, name)));
            bundle.Write(writer);
        }
        reader.UnloadAll();
    }

    static object Snapshot(GameObject prefab, bool requireGun)
    {
        var controller = UnityEngine.Object.Instantiate(prefab).GetComponent<UnitActionController>();
        var skills = new List<Skill> { controller.Attack, controller.Annihilation };
        foreach (var field in typeof(UnitActionController).GetFields().Where(f => f.FieldType == typeof(List<Skill>)))
            if (field.GetValue(controller) is List<Skill> list) skills.AddRange(list);
        var effects = skills.Where(s => s != null).SelectMany(s => s.SkillEffects).ToList();
        for (int i = 0; i < effects.Count; i++) effects.AddRange(effects[i].FireArmEndEffects);

        object Describe(GameObject obj)
        {
            if (obj == null) return null;
            var effect = obj.GetComponent<SkillEffectCtrl>();
            var firearm = obj.GetComponent<FirearmCtrl>()?.GetPrefabData();
            var pos = obj.transform.position;
            return new { obj.name, obj.activeSelf, type = effect?.GetType().Name, repeat = effect?.IsRepeat,
                common = effect?.IsCommon, position = new[] { pos.x, pos.y, pos.z }, firearm };
        }
        if (requireGun)
        {
            Check(effects.Any(e => e.Prefab?.GetComponent<FirearmCtrl>() != null), $"missing projectile on {prefab.name}, {effects.Count} effects");
            Check(effects.Any(e => e.PrefabLeft?.GetComponent<FirearmCtrl>() != null), "missing left projectile");
        }
        return effects.Select(e => new { e.EffectBehavior, e.ExecTime, right = Describe(e.Prefab),
                                         left = Describe(e.PrefabLeft) }).ToArray();
    }

    public static void Main(string[] args)
    {
        var output = Console.Out;
        Console.SetOut(TextWriter.Null);
        MainManager.Instance = new MainManager { Version = new() };
        ABExTool.persistentDataPath = Path.Combine(AppContext.BaseDirectory, "probe-" + args[0]);
        bool light = args[0] != "full", compact = args[0] == "compact";
        Check(AssetBundle.UseServerLightweightRootEffectPrefabs == light &&
              AssetBundle.UseServerCompactBattleunitBundleData == light, "startup switches");
        if (args[0] == "light") AssetBundle.UseServerCompactBattleunitBundleData = false;
        AssetBundle.CaptureServerEffectPrefabAudit = !compact;
        var reader = (AssetsManager)typeof(AssetBundle).GetField("am",
            BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var ids = new[] { 170101, 170201, 170301 };
        var before = GC.GetTotalMemory(true);
        var prefabs = ids.Select(ABExTool.LoadUnitPrefab).ToArray();
        long retained = GC.GetTotalMemory(true) - before;
        int expected = compact ? 3 : 6;
        Check(reader.Bundles.Count == expected && reader.Files.Count == expected &&
              ABExTool.AssetBundleDic.Count == expected, "parsed file retention");
        Check(AssetBundle.ServerCompactedBattleunitBundleCount == (compact ? 3 : 0), "release count");
        if (!compact)
        {
            var audit = (Dictionary<string, object>)AssetBundle.GetServerEffectPrefabAuditSnapshot(0);
            Check((int)audit["referenced_prefabs"] > 0 && (int)audit["raw_errors"] == 0 &&
                  (int)audit["runtime_missing_raw_root_skill_effect_prefabs"] == 0, "root component mismatch");
            Console.Error.WriteLine($"{args[0]}: {audit["referenced_prefabs"]} references, {audit["raw_root_skill_effect_prefabs"]} skill roots");
        }
        var snapshot = prefabs.Select(p => Snapshot(p, false)).ToList();
        CreateProjectileFixtures();
        var results = new GameObject[400];
        Parallel.For(0, results.Length, new ParallelOptions { MaxDegreeOfParallelism = 8 },
            i => results[i] = ABExTool.LoadUnitPrefab(300301 + i % 2));
        for (int i = 0; i < results.Length; i++)
            Check(ReferenceEquals(results[i], results[i % 2]), "inconsistent cached prefab");
        Check(AssetBundle.ServerCompactedBattleunitBundleCount == (compact ? 4 : 0), "fallback compaction");
        Check(ABExTool.AssetBundleDic.ContainsKey("all_battleunit_300399.unity3d") != compact, "fallback retention");
        snapshot.Add(Snapshot(results[0], true));
        snapshot.Add(Snapshot(results[1], true));
        for (int i = 0; i < ids.Length; i++)
            Check(ABExTool.LoadUnitPrefab(ids[i]) == prefabs[i], "cache identity");
        if (compact)
        {
            // The pool can satisfy a second lookup without reopening the compacted file.
            var owner = ABExTool.AssetBundleDic["all_battleunitprefab_300301.unity3d"];
            var path = owner.GetAllAssetNames().First(p => p.EndsWith(".prefab"));
            Check(owner.LoadAsset<GameObject>(path) == results[0], "cached object after compaction");
            const string shared = "all_battleunit_300399.unity3d";
            Check(!ABExTool.AssetBundleDic.ContainsKey(shared), "cached asset reopened dependencies");
            // Force the path taken for an uncached external reference on the same owner.
            typeof(AssetBundle).GetMethod("LoadDeps", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(owner, null);
            var deps = (AssetBundle[])typeof(AssetBundle)
                .GetField("dependencies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);
            Check(deps.Contains(ABExTool.AssetBundleDic[shared]), "missing dependency after compaction");
        }
        Console.Error.WriteLine($"{args[0]}: {retained} retained bytes, {expected} parsed ABs (3 units)");
        output.WriteLine(JsonConvert.SerializeObject(snapshot));
    }
}
