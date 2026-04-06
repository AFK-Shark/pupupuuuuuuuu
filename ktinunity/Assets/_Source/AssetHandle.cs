using System;
using UnityEngine;
using UObject = UnityEngine.Object;

public sealed class AssetHandle<T> : IAssetHandle where T : UObject
{
    private Action<AssetKey, Type> _releaseAction;

    public AssetKey Key { get; private set; }
    public T Asset { get; private set; }
    public Type AssetType => typeof(T);
    public UObject UntypedAsset => Asset;
    public bool IsReleased { get; private set; }

    internal AssetHandle(AssetKey key, T asset, Action<AssetKey, Type> releaseAction)
    {
        Key = key;
        Asset = asset;
        _releaseAction = releaseAction;
    }

    public void Release()
    {
        if (IsReleased)
            return;

        IsReleased = true;

        if (_releaseAction != null)
        {
            _releaseAction.Invoke(Key, typeof(T));
            _releaseAction = null;
        }
    }

    public void Dispose()
    {
        Release();
    }
}