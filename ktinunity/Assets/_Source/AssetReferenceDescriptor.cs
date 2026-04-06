using UnityEngine;

[CreateAssetMenu(fileName = "AssetReference", menuName = "Assets/Asset Reference")]
public sealed class AssetReferenceDescriptor : ScriptableObject
{
    [SerializeField] private AssetKey key;
    public AssetKey Key => key;
}