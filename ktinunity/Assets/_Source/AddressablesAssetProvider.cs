#if ADDRESSABLES
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public sealed class AddressablesAssetProvider : IAssetProvider
{
    public string ProviderId => "addressables";

    public bool CanLoad(AssetKey key)
    {
        return key.Provider.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
               key.Provider.Equals(ProviderId, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<AssetLoadResult<ProviderLoadedAsset>> LoadAsync<T>(AssetKey key, CancellationToken ct)
        where T : UnityEngine.Object
    {
        AsyncOperationHandle<T> handle = default;

        try
        {
            handle = Addressables.LoadAssetAsync<T>(key.Id);

            while (!handle.IsDone)
            {
                if (ct.IsCancellationRequested)
                {
                    Addressables.Release(handle);
                    return AssetLoadResult<ProviderLoadedAsset>.Fail(
                        AssetLoadError.Cancelled,
                        $"Addressables load cancelled: {key.Id}");
                }

                await Task.Yield();
            }

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
                return AssetLoadResult<ProviderLoadedAsset>.Fail(
                    AssetLoadError.NotFound,
                    $"Addressables asset not found: {key.Id}");

            return AssetLoadResult<ProviderLoadedAsset>.Ok(
                new ProviderLoadedAsset(handle.Result, handle));
        }
        catch (Exception ex)
        {
            if (handle.IsValid())
                Addressables.Release(handle);

            return AssetLoadResult<ProviderLoadedAsset>.Fail(
                AssetLoadError.Unknown,
                $"Addressables load failed: {key.Id}",
                ex);
        }
    }

    public void Release(AssetKey key, UnityEngine.Object asset, object nativeHandle)
    {
        if (nativeHandle is AsyncOperationHandle handle && handle.IsValid())
            Addressables.Release(handle);
    }

    public void Warmup()
    {
    }

    public void ClearCache()
    {
    }
}
#endif