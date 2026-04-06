using UnityEngine;
using UObject = UnityEngine.Object;

public struct ProviderLoadedAsset
{
    public UObject Asset { get; private set; }
    public object NativeHandle { get; private set; }

    public ProviderLoadedAsset(UObject asset, object nativeHandle)
    {
        Asset = asset;
        NativeHandle = nativeHandle;
    }
}