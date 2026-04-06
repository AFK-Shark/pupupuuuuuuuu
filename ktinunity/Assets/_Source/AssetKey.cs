using System;
using UnityEngine;

[Serializable]
public struct AssetKey : IEquatable<AssetKey>
{
    [SerializeField] private string id;
    [SerializeField] private string provider;
    [SerializeField] private string bank;

    public string Id => string.IsNullOrWhiteSpace(id) ? string.Empty : id;
    public string Provider => string.IsNullOrWhiteSpace(provider) ? "auto" : provider;
    public string Bank => string.IsNullOrWhiteSpace(bank) ? "Default" : bank;

    public AssetKey(string id, string provider = "auto", string bank = "Default")
    {
        this.id = id;
        this.provider = provider;
        this.bank = bank;
    }

    public string ToCacheKey(Type assetType)
    {
        return $"{Bank}|{Provider}|{assetType.FullName}|{Id}";
    }

    public bool Equals(AssetKey other)
    {
        return Id == other.Id && Provider == other.Provider && Bank == other.Bank;
    }

    public override bool Equals(object obj)
    {
        return obj is AssetKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Provider, Bank);
    }

    public override string ToString()
    {
        return $"[{Bank}] {Provider}:{Id}";
    }
}