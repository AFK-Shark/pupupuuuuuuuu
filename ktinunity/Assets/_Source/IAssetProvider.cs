using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public interface IAssetProvider
{
    string ProviderId { get; }
    bool CanLoad(AssetKey key);

    Task<AssetLoadResult<ProviderLoadedAsset>> LoadAsync<T>(AssetKey key, CancellationToken ct)
        where T : Object;

    void Release(AssetKey key, Object asset, object nativeHandle);
    void Warmup();
    void ClearCache();
}