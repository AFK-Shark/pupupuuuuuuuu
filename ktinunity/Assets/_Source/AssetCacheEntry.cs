using System;
using UnityEngine;
using UObject = UnityEngine.Object;

internal sealed class AssetCacheEntry
{
    public string CacheKey { get; private set; }
    public AssetKey Key { get; private set; }
    public Type AssetType { get; private set; }
    public UObject Asset { get; private set; }
    public object NativeHandle { get; private set; }
    public IAssetProvider Provider { get; private set; }
    public long LoadDurationMs { get; private set; }

    public int RefCount { get; private set; }
    public float LastAccessTime { get; private set; }
    public int TotalRequests { get; private set; }
    public string LastRequester { get; private set; }

    public AssetCacheEntry(
        string cacheKey,
        AssetKey key,
        Type assetType,
        UObject asset,
        object nativeHandle,
        IAssetProvider provider,
        long loadDurationMs)
    {
        CacheKey = cacheKey;
        Key = key;
        AssetType = assetType;
        Asset = asset;
        NativeHandle = nativeHandle;
        Provider = provider;
        LoadDurationMs = loadDurationMs;

        RefCount = 0;
        LastAccessTime = Time.unscaledTime;
        TotalRequests = 0;
        LastRequester = "none";
    }

    public void Retain(string requester)
    {
        RefCount++;
        TotalRequests++;
        LastRequester = string.IsNullOrWhiteSpace(requester) ? "unknown" : requester;
        LastAccessTime = Time.unscaledTime;
    }

    public int ReleaseRef()
    {
        RefCount = Math.Max(0, RefCount - 1);
        LastAccessTime = Time.unscaledTime;
        return RefCount;
    }
}