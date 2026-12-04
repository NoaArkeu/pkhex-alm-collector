using System.Collections.Concurrent;
using System.Text.Json;
using PKHeX.Core;

namespace PkGenerator.Engine;

public record MasterTemplateMeta(
    ushort Species,
    byte Form,
    string SpeciesName,
    string ContainerFormat,
    string HonorMode,
    GameVersion OriginVersion,
    byte OriginGeneration,
    bool IsShiny,
    bool HasEarthRibbon,
    int RibbonCount,
    int Score,
    string FileName,
    DateTime CreatedAt
);

/// <summary>
/// 全图鉴最高荣誉母版库（持久化二进制 .pk8/.pk7/.pk9 + 元数据索引）：
/// 1. 首次生成或后台预热时，将经过多起源精算、全奖章/地球奖章刷满、100%绿勾的母版存盘；
/// 2. 后续每次请求直接加载母版字节流并交由 IdentityReroller 重铸全新独立 PID/EC/TID/SID 与 HOME追踪码，
///    兼顾 <5ms 极速出货与每只个体身份证绝对独立（杜绝克隆体）。
/// </summary>
public static class MasterTemplateVault
{
    private static readonly ConcurrentDictionary<string, MasterTemplateMeta> Index = new();
    private static readonly string VaultDir = Path.Combine(
        Environment.GetEnvironmentVariable("PK_DATA_DIR") ?? "data",
        "master_vault"
    );
    private static readonly string IndexFilePath = Path.Combine(VaultDir, "vault_index.json");
    public static string StorageDirectory => VaultDir;
    private static readonly object IoLock = new();

    static MasterTemplateVault()
    {
        LoadIndexFromDisk();
    }

    private static string BuildKey(ushort species, byte form, string containerFormat, string honorMode)
        => $"{species:0000}_{form:00}_{containerFormat.ToUpperInvariant()}_{honorMode.ToUpperInvariant()}";

    public static bool TryLoadTemplate(
        ushort species,
        byte form,
        string containerFormat,
        string honorMode,
        out PKM? clonedPkm,
        out MasterTemplateMeta? meta)
    {
        clonedPkm = null;
        meta = null;

        string key = BuildKey(species, form, containerFormat, honorMode);
        if (!Index.TryGetValue(key, out var foundMeta))
            return false;

        string binPath = Path.Combine(VaultDir, foundMeta.FileName);
        if (!File.Exists(binPath))
        {
            Index.TryRemove(key, out _);
            return false;
        }

        try
        {
            byte[] raw = File.ReadAllBytes(binPath);
            var pk = EntityFormat.GetFromBytes(raw);
            if (pk == null || pk.Species != species)
                return false;

            clonedPkm = pk;
            meta = foundMeta;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void SaveTemplate(PKM pk, string containerFormat, string honorMode, bool hasEarthRibbon, int ribbonCount, int score)
    {
        try
        {
            lock (IoLock)
            {
                if (!Directory.Exists(VaultDir))
                    Directory.CreateDirectory(VaultDir);

                string key = BuildKey(pk.Species, pk.Form, containerFormat, honorMode);
                string fileName = $"{key}.{pk.Extension}";
                string binPath = Path.Combine(VaultDir, fileName);

                var clone = pk.Clone();
                clone.ForcePartyData();
                byte[] bytes = new byte[clone.SIZE_PARTY];
                clone.WriteDecryptedDataParty(bytes);
                File.WriteAllBytes(binPath, bytes);

                string speciesName = pk.Species < GameInfo.Strings.Species.Count
                    ? GameInfo.Strings.Species[pk.Species]
                    : $"Species_{pk.Species}";

                var meta = new MasterTemplateMeta(
                    Species: pk.Species,
                    Form: pk.Form,
                    SpeciesName: speciesName,
                    ContainerFormat: containerFormat.ToUpperInvariant(),
                    HonorMode: honorMode,
                    OriginVersion: pk.Version,
                    OriginGeneration: pk.Generation,
                    IsShiny: pk.IsShiny,
                    HasEarthRibbon: hasEarthRibbon,
                    RibbonCount: ribbonCount,
                    Score: score,
                    FileName: fileName,
                    CreatedAt: DateTime.UtcNow
                );

                Index[key] = meta;
                PersistIndexLocked();
            }
        }
        catch
        {
            // 存储异常不阻断主生成流程
        }
    }

    public static void Invalidate(ushort species, byte form, string containerFormat, string honorMode)
    {
        lock (IoLock)
        {
            string key = BuildKey(species, form, containerFormat, honorMode);
            if (Index.TryRemove(key, out var removed))
            {
                string binPath = Path.Combine(VaultDir, removed.FileName);
                if (File.Exists(binPath))
                    File.Delete(binPath);
                PersistIndexLocked();
            }
        }
    }

    public static int Count => Index.Count;

    public static IReadOnlyCollection<MasterTemplateMeta> GetAll()
        => Index.Values.OrderBy(v => v.Species).ThenBy(v => v.Form).ToList();

    private static void LoadIndexFromDisk()
    {
        try
        {
            if (!File.Exists(IndexFilePath)) return;
            string json = File.ReadAllText(IndexFilePath);
            var list = JsonSerializer.Deserialize<List<MasterTemplateMeta>>(json);
            if (list == null) return;
            foreach (var item in list)
            {
                Index[BuildKey(item.Species, item.Form, item.ContainerFormat, item.HonorMode)] = item;
            }
        }
        catch
        {
            // 忽略损坏索引
        }
    }

    private static void PersistIndexLocked()
    {
        string json = JsonSerializer.Serialize(Index.Values.OrderBy(v => v.Species).ToList(), new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(IndexFilePath, json);
    }
}
