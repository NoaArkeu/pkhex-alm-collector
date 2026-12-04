using System.Collections.Concurrent;
using System.Text.Json;
using PKHeX.Core;

namespace PkGenerator.Engine;

public record OriginRecipe(
    ushort Species,
    byte Form,
    string ContainerFormat,
    string HonorMode,
    GameVersion WinningOrigin,
    bool UseShinyInOrigin,
    DateTime UpdatedAt
);

/// <summary>
/// 物种级「起源配方缓存」（仅记录最优起源版本与闪光策略，绝不缓存/克隆任何具体精灵 PID/ID/EC，
/// 确保每次生成都重新铸造全新随机 PID、EC、TID/SID 与 HOME 追踪码，彻底杜绝多只同号非法问题）。
/// </summary>
public static class OriginRecipeCache
{
    private static readonly ConcurrentDictionary<string, OriginRecipe> Cache = new();
    private static readonly string CacheFilePath = Path.Combine(
        Environment.GetEnvironmentVariable("PK_DATA_DIR") ?? "data",
        "origin_recipes.json"
    );
    private static readonly object FileLock = new();

    static OriginRecipeCache()
    {
        LoadFromDisk();
    }

    private static string BuildKey(ushort species, byte form, string containerFormat, string honorMode)
        => $"{species}:{form}:{containerFormat.ToUpperInvariant()}:{honorMode.ToUpperInvariant()}";

    public static bool TryGet(ushort species, byte form, string containerFormat, string honorMode, out OriginRecipe? recipe)
        => Cache.TryGetValue(BuildKey(species, form, containerFormat, honorMode), out recipe);

    public static void Save(OriginRecipe recipe)
    {
        string key = BuildKey(recipe.Species, recipe.Form, recipe.ContainerFormat, recipe.HonorMode);
        Cache[key] = recipe;
        PersistToDisk();
    }

    public static void Invalidate(ushort species, byte form, string containerFormat, string honorMode)
    {
        string key = BuildKey(species, form, containerFormat, honorMode);
        if (Cache.TryRemove(key, out _))
            PersistToDisk();
    }

    public static int Count => Cache.Count;

    public static IReadOnlyCollection<OriginRecipe> GetAll() => Cache.Values.ToList();

    private static void LoadFromDisk()
    {
        try
        {
            if (!File.Exists(CacheFilePath)) return;
            string json = File.ReadAllText(CacheFilePath);
            var list = JsonSerializer.Deserialize<List<OriginRecipe>>(json);
            if (list == null) return;
            foreach (var item in list)
            {
                Cache[BuildKey(item.Species, item.Form, item.ContainerFormat, item.HonorMode)] = item;
            }
        }
        catch
        {
            // 忽略损坏的缓存文件，自动重建
        }
    }

    private static void PersistToDisk()
    {
        try
        {
            lock (FileLock)
            {
                string? dir = Path.GetDirectoryName(CacheFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonSerializer.Serialize(Cache.Values.ToList(), new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(CacheFilePath, json);
            }
        }
        catch
        {
            // 持久化失败不影响内存运行
        }
    }
}
