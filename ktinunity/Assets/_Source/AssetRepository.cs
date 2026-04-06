using System.Collections.Generic;

internal sealed class AssetRepository
{
    private readonly Dictionary<string, AssetCacheEntry> _entries = new();

    public string Name { get; }

    public AssetRepository(string name)
    {
        Name = name;
    }

    public bool TryGet(string cacheKey, out AssetCacheEntry entry)
    {
        return _entries.TryGetValue(cacheKey, out entry);
    }

    public void AddOrReplace(string cacheKey, AssetCacheEntry entry)
    {
        _entries[cacheKey] = entry;
    }

    public bool Remove(string cacheKey, out AssetCacheEntry entry)
    {
        if (_entries.TryGetValue(cacheKey, out entry))
        {
            _entries.Remove(cacheKey);
            return true;
        }

        return false;
    }

    public List<AssetCacheEntry> Snapshot()
    {
        return new List<AssetCacheEntry>(_entries.Values);
    }
}