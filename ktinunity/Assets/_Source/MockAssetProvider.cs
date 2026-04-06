using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class MockAssetProvider : ISyncAssetProvider
{
    private readonly Dictionary<string, UnityEngine.Object> _assets;

    public string ProviderId => "mock";

    public MockAssetProvider(Dictionary<string, UnityEngine.Object> assets)
    {
        _assets = assets ?? new Dictionary<string, UnityEngine.Object>();
    }

    public bool CanLoad(AssetKey key)
    {
        return key.Provider.Equals("mock", StringComparison.OrdinalIgnoreCase) ||
               (key.Provider.Equals("auto", StringComparison.OrdinalIgnoreCase) && _assets.ContainsKey(key.Id));
    }

    public AssetLoadResult<ProviderLoadedAsset> Load<T>(AssetKey key) where T : UnityEngine.Object
    {
        if (!_assets.TryGetValue(key.Id, out var asset) || asset == null)
            return AssetLoadResult<ProviderLoadedAsset>.Fail(
                AssetLoadError.NotFound,
                $"Mock asset not found: {key.Id}");

        if (asset is not T typedAsset)
            return AssetLoadResult<ProviderLoadedAsset>.Fail(
                AssetLoadError.TypeMismatch,
                $"Mock asset '{key.Id}' is not of type {typeof(T).Name}");

        return AssetLoadResult<ProviderLoadedAsset>.Ok(new ProviderLoadedAsset(typedAsset, null));
    }

    public Task<AssetLoadResult<ProviderLoadedAsset>> LoadAsync<T>(AssetKey key, CancellationToken ct)
        where T : UnityEngine.Object
    {
        return Task.FromResult(Load<T>(key));
    }

    public void Release(AssetKey key, UnityEngine.Object asset, object nativeHandle)
    {
    }

    public void Warmup()
    {
    }

    public void ClearCache()
    {
    }
}