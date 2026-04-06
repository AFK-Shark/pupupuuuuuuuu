using System;
using UnityEngine;
using UObject = UnityEngine.Object;

public interface IAssetHandle : IDisposable
{
    AssetKey Key { get; }
    Type AssetType { get; }
    UObject UntypedAsset { get; }
    bool IsReleased { get; }
    void Release();
}