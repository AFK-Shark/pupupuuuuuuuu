using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class ResourcesAssetProvider : ISyncAssetProvider
{
    public string ProviderId => "resources";

    public bool CanLoad(AssetKey key)
    {
        return key.Provider.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
               key.Provider.Equals(ProviderId, StringComparison.OrdinalIgnoreCase);
    }

    public AssetLoadResult<ProviderLoadedAsset> Load<T>(AssetKey key) where T : UnityEngine.Object
    {
        try
        {
            UnityEngine.Object asset = Resources.Load(key.Id, typeof(T));

            if (asset == null)
                return AssetLoadResult<ProviderLoadedAsset>.Fail(
                    AssetLoadError.NotFound,
                    $"Resources asset not found: {key.Id}");

            if (asset is not T typedAsset)
                return AssetLoadResult<ProviderLoadedAsset>.Fail(
                    AssetLoadError.TypeMismatch,
                    $"Resources asset '{key.Id}' is not of type {typeof(T).Name}");

            return AssetLoadResult<ProviderLoadedAsset>.Ok(new ProviderLoadedAsset(typedAsset, null));
        }
        catch (Exception ex)
        {
            return AssetLoadResult<ProviderLoadedAsset>.Fail(
                AssetLoadError.Unknown,
                $"Resources load failed: {key.Id}",
                ex);
        }
    }

    public async Task<AssetLoadResult<ProviderLoadedAsset>> LoadAsync<T>(AssetKey key, CancellationToken ct)
        where T : UnityEngine.Object
    {
        try
        {
            ResourceRequest request = Resources.LoadAsync(key.Id, typeof(T));

            while (!request.isDone)
            {
                if (ct.IsCancellationRequested)
                    return AssetLoadResult<ProviderLoadedAsset>.Fail(
                        AssetLoadError.Cancelled,
                        $"Resources load cancelled: {key.Id}");

                await Task.Yield();
            }

            UnityEngine.Object asset = request.asset;

            if (asset == null)
                return AssetLoadResult<ProviderLoadedAsset>.Fail(
                    AssetLoadError.NotFound,
                    $"Resources asset not found: {key.Id}");

            if (asset is not T typedAsset)
                return AssetLoadResult<ProviderLoadedAsset>.Fail(
                    AssetLoadError.TypeMismatch,
                    $"Resources asset '{key.Id}' is not of type {typeof(T).Name}");

            return AssetLoadResult<ProviderLoadedAsset>.Ok(new ProviderLoadedAsset(typedAsset, null));
        }
        catch (Exception ex)
        {
            return AssetLoadResult<ProviderLoadedAsset>.Fail(
                AssetLoadError.Unknown,
                $"Resources async load failed: {key.Id}",
                ex);
        }
    }

    public void Release(AssetKey key, UnityEngine.Object asset, object nativeHandle)
    {
        if (asset == null)
            return;

        if (asset is GameObject || asset is Component)
            return;

        try
        {
            Resources.UnloadAsset(asset);
        }
        catch
        {
        }
    }

    public void Warmup()
    {
    }

    public void ClearCache()
    {
    }
}