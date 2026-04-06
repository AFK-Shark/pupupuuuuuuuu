using UnityEngine;
using UObject = UnityEngine.Object;

public interface ISyncAssetProvider : IAssetProvider
{
    AssetLoadResult<ProviderLoadedAsset> Load<T>(AssetKey key) where T : UObject;
}