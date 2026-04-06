using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

public sealed class AssetManager : MonoBehaviour
{
    public static AssetManager Instance { get; private set; }

    [Header("Providers")]
    [SerializeField] private bool enableResourcesProvider = true;
    [SerializeField] private bool enableMockProvider = false;
    [SerializeField] private bool enableAddressablesProvider = true;

    [Header("Cache Policy")]
    [SerializeField] private bool keepReleasedAssetsInCache = true;
    [SerializeField] private float releasedAssetIdleLifetime = 30f;
    [SerializeField] private float cleanupInterval = 5f;

    [Header("Debug")]
    [SerializeField] private bool verboseLogs = true;

    private readonly Dictionary<string, IAssetProvider> _providers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AssetRepository> _repositories = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Task<AssetLoadResult<ProviderLoadedAsset>>> _inflight = new();

    private readonly object _syncRoot = new();

    private float _cleanupTimer;

    public event Action<string> OnTrace;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildProviders();
        Warmup();
    }

    private void Update()
    {
        _cleanupTimer += Time.unscaledDeltaTime;

        if (_cleanupTimer >= cleanupInterval)
        {
            _cleanupTimer = 0f;
            CleanupExpiredEntries();
        }
    }

    private void BuildProviders()
    {
        _providers.Clear();

#if ADDRESSABLES
        if (enableAddressablesProvider)
            RegisterProvider(new AddressablesAssetProvider());
#endif

        if (enableResourcesProvider)
            RegisterProvider(new ResourcesAssetProvider());

        if (enableMockProvider)
            RegisterProvider(new MockAssetProvider(new Dictionary<string, UnityEngine.Object>()));
    }

    public void RegisterProvider(IAssetProvider provider)
    {
        if (provider == null)
            return;

        _providers[provider.ProviderId] = provider;
        Trace($"Provider registered: {provider.ProviderId}");
    }

    public void Warmup()
    {
        foreach (IAssetProvider provider in _providers.Values)
            provider.Warmup();

        Trace("Warmup completed.");
    }

    public AssetLoadResult<AssetHandle<T>> Load<T>(AssetKey key, string requester = null) where T : UnityEngine.Object
    {
        requester ??= "SyncCaller";
        string cacheKey = key.ToCacheKey(typeof(T));
        AssetRepository repo = GetRepository(key.Bank);

        if (repo.TryGet(cacheKey, out AssetCacheEntry cachedEntry))
        {
            if (cachedEntry.Asset is not T typedCachedAsset)
            {
                return AssetLoadResult<AssetHandle<T>>.Fail(
                    AssetLoadError.TypeMismatch,
                    $"Cached asset type mismatch for {key}");
            }

            cachedEntry.Retain(requester);
            Trace($"CACHE HIT sync {cacheKey} requester={requester} refs={cachedEntry.RefCount}");
            return AssetLoadResult<AssetHandle<T>>.Ok(new AssetHandle<T>(key, typedCachedAsset, ReleaseInternal));
        }

        AssetLoadResult<IAssetProvider> providerResult = ResolveProvider(key);
        if (!providerResult.Success)
        {
            return AssetLoadResult<AssetHandle<T>>.Fail(providerResult.Error, providerResult.Message, providerResult.Exception);
        }

        if (providerResult.Value is not ISyncAssetProvider syncProvider)
        {
            return AssetLoadResult<AssetHandle<T>>.Fail(
                AssetLoadError.ProviderUnavailable,
                $"Provider '{providerResult.Value.ProviderId}' does not support sync load for {key}");
        }

        Stopwatch sw = Stopwatch.StartNew();
        AssetLoadResult<ProviderLoadedAsset> loadResult = syncProvider.Load<T>(key);
        sw.Stop();

        if (!loadResult.Success)
            return AssetLoadResult<AssetHandle<T>>.Fail(loadResult.Error, loadResult.Message, loadResult.Exception);

        AssetCacheEntry newEntry = new AssetCacheEntry(
            cacheKey,
            key,
            typeof(T),
            loadResult.Value.Asset,
            loadResult.Value.NativeHandle,
            syncProvider,
            sw.ElapsedMilliseconds);

        repo.AddOrReplace(cacheKey, newEntry);
        newEntry.Retain(requester);

        Trace($"LOAD OK sync {cacheKey} provider={syncProvider.ProviderId} ms={sw.ElapsedMilliseconds} requester={requester}");
        return AssetLoadResult<AssetHandle<T>>.Ok(new AssetHandle<T>(key, (T)newEntry.Asset, ReleaseInternal));
    }

    public async Task<AssetLoadResult<AssetHandle<T>>> LoadAsync<T>(
        AssetKey key,
        CancellationToken ct = default,
        string requester = null) where T : UnityEngine.Object
    {
        requester ??= "AsyncCaller";
        string cacheKey = key.ToCacheKey(typeof(T));
        AssetRepository repo = GetRepository(key.Bank);

        if (repo.TryGet(cacheKey, out AssetCacheEntry cachedEntry))
        {
            if (cachedEntry.Asset is not T typedCachedAsset)
            {
                return AssetLoadResult<AssetHandle<T>>.Fail(
                    AssetLoadError.TypeMismatch,
                    $"Cached asset type mismatch for {key}");
            }

            cachedEntry.Retain(requester);
            Trace($"CACHE HIT async {cacheKey} requester={requester} refs={cachedEntry.RefCount}");
            return AssetLoadResult<AssetHandle<T>>.Ok(new AssetHandle<T>(key, typedCachedAsset, ReleaseInternal));
        }

        Task<AssetLoadResult<ProviderLoadedAsset>> sharedTask;

        lock (_syncRoot)
        {
            if (repo.TryGet(cacheKey, out cachedEntry))
            {
                if (cachedEntry.Asset is not T typedCachedAsset)
                {
                    return AssetLoadResult<AssetHandle<T>>.Fail(
                        AssetLoadError.TypeMismatch,
                        $"Cached asset type mismatch for {key}");
                }

                cachedEntry.Retain(requester);
                Trace($"CACHE HIT async(recheck) {cacheKey} requester={requester} refs={cachedEntry.RefCount}");
                return AssetLoadResult<AssetHandle<T>>.Ok(new AssetHandle<T>(key, typedCachedAsset, ReleaseInternal));
            }

            if (!_inflight.TryGetValue(cacheKey, out sharedTask))
            {
                sharedTask = InternalLoadAndCacheAsync<T>(key, cacheKey, requester, repo);
                _inflight[cacheKey] = sharedTask;
                Trace($"INFLIGHT CREATED {cacheKey} requester={requester}");
            }
            else
            {
                Trace($"INFLIGHT JOIN {cacheKey} requester={requester}");
            }
        }

        AssetLoadResult<ProviderLoadedAsset> result;

        try
        {
            result = await sharedTask.WaitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return AssetLoadResult<AssetHandle<T>>.Fail(
                AssetLoadError.Cancelled,
                $"Waiting for asset was cancelled: {key}");
        }

        if (!result.Success)
            return AssetLoadResult<AssetHandle<T>>.Fail(result.Error, result.Message, result.Exception);

        if (!repo.TryGet(cacheKey, out AssetCacheEntry loadedEntry))
        {
            return AssetLoadResult<AssetHandle<T>>.Fail(
                AssetLoadError.Unknown,
                $"Asset loaded but cache entry missing for {key}");
        }

        loadedEntry.Retain(requester);
        return AssetLoadResult<AssetHandle<T>>.Ok(new AssetHandle<T>(key, (T)loadedEntry.Asset, ReleaseInternal));
    }

    private async Task<AssetLoadResult<ProviderLoadedAsset>> InternalLoadAndCacheAsync<T>(
        AssetKey key,
        string cacheKey,
        string requester,
        AssetRepository repo) where T : UnityEngine.Object
    {
        Stopwatch sw = Stopwatch.StartNew();

        try
        {
            AssetLoadResult<IAssetProvider> providerResult = ResolveProvider(key);
            if (!providerResult.Success)
                return AssetLoadResult<ProviderLoadedAsset>.Fail(providerResult.Error, providerResult.Message, providerResult.Exception);

            IAssetProvider provider = providerResult.Value;
            Trace($"LOAD START {cacheKey} provider={provider.ProviderId} requester={requester}");

            AssetLoadResult<ProviderLoadedAsset> result = await provider.LoadAsync<T>(key, CancellationToken.None);

            sw.Stop();

            if (!result.Success)
            {
                Trace($"LOAD FAIL {cacheKey} provider={provider.ProviderId} error={result.Error} msg={result.Message}");
                return result;
            }

            if (result.Value.Asset is not T)
            {
                return AssetLoadResult<ProviderLoadedAsset>.Fail(
                    AssetLoadError.TypeMismatch,
                    $"Provider returned wrong type for {key}");
            }

            AssetCacheEntry entry = new AssetCacheEntry(
                cacheKey,
                key,
                typeof(T),
                result.Value.Asset,
                result.Value.NativeHandle,
                provider,
                sw.ElapsedMilliseconds);

            repo.AddOrReplace(cacheKey, entry);

            Trace($"LOAD OK {cacheKey} provider={provider.ProviderId} ms={sw.ElapsedMilliseconds}");
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            Trace($"LOAD EXCEPTION {cacheKey} msg={ex.Message}");

            return AssetLoadResult<ProviderLoadedAsset>.Fail(
                AssetLoadError.Unknown,
                $"Unhandled load error for {key}",
                ex);
        }
        finally
        {
            lock (_syncRoot)
            {
                _inflight.Remove(cacheKey);
            }
        }
    }

    public async Task PreloadAsync<T>(IEnumerable<AssetKey> keys, CancellationToken ct = default)
        where T : UnityEngine.Object
    {
        List<AssetHandle<T>> tempHandles = new();

        try
        {
            foreach (AssetKey key in keys)
            {
                if (ct.IsCancellationRequested)
                    break;

                AssetLoadResult<AssetHandle<T>> result = await LoadAsync<T>(key, ct, "Preload");

                if (result.Success)
                    tempHandles.Add(result.Value);
                else
                    Trace($"PRELOAD FAIL {key} error={result.Error} msg={result.Message}");
            }
        }
        finally
        {
            foreach (AssetHandle<T> handle in tempHandles)
                handle.Release();
        }
    }

    public void Release(IAssetHandle handle)
    {
        handle?.Release();
    }

    public void Release<T>(AssetKey key) where T : UnityEngine.Object
    {
        ReleaseInternal(key, typeof(T));
    }

    private void ReleaseInternal(AssetKey key, Type assetType)
    {
        string cacheKey = key.ToCacheKey(assetType);
        AssetRepository repo = GetRepository(key.Bank);

        if (!repo.TryGet(cacheKey, out AssetCacheEntry entry))
            return;

        int refs = entry.ReleaseRef();
        Trace($"RELEASE {cacheKey} refs={refs}");

        if (refs > 0)
            return;

        if (!keepReleasedAssetsInCache)
            UnloadEntry(repo, cacheKey, entry);
    }

    public void ClearCache(bool force = false)
    {
        foreach (AssetRepository repo in _repositories.Values)
        {
            foreach (AssetCacheEntry entry in repo.Snapshot())
            {
                if (!force && entry.RefCount > 0)
                    continue;

                UnloadEntry(repo, entry.CacheKey, entry);
            }
        }

        foreach (IAssetProvider provider in _providers.Values)
            provider.ClearCache();

        Trace($"ClearCache(force={force}) completed.");
    }

    private void CleanupExpiredEntries()
    {
        if (!keepReleasedAssetsInCache)
            return;

        float now = Time.unscaledTime;

        foreach (AssetRepository repo in _repositories.Values)
        {
            foreach (AssetCacheEntry entry in repo.Snapshot())
            {
                if (entry.RefCount > 0)
                    continue;

                if (now - entry.LastAccessTime < releasedAssetIdleLifetime)
                    continue;

                UnloadEntry(repo, entry.CacheKey, entry);
            }
        }
    }

    private void UnloadEntry(AssetRepository repo, string cacheKey, AssetCacheEntry entry)
    {
        if (!repo.Remove(cacheKey, out _))
            return;

        entry.Provider.Release(entry.Key, entry.Asset, entry.NativeHandle);
        Trace($"UNLOAD {cacheKey} provider={entry.Provider.ProviderId}");
    }

    private AssetRepository GetRepository(string bank)
    {
        string repoName = string.IsNullOrWhiteSpace(bank) ? "Default" : bank;

        if (!_repositories.TryGetValue(repoName, out AssetRepository repo))
        {
            repo = new AssetRepository(repoName);
            _repositories[repoName] = repo;
        }

        return repo;
    }

    private AssetLoadResult<IAssetProvider> ResolveProvider(AssetKey key)
    {
        if (!key.Provider.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            if (_providers.TryGetValue(key.Provider, out IAssetProvider exactProvider))
                return AssetLoadResult<IAssetProvider>.Ok(exactProvider);

            return AssetLoadResult<IAssetProvider>.Fail(
                AssetLoadError.ProviderUnavailable,
                $"Provider '{key.Provider}' not registered for {key}");
        }

        foreach (IAssetProvider provider in _providers.Values)
        {
            if (provider.CanLoad(key))
                return AssetLoadResult<IAssetProvider>.Ok(provider);
        }

        return AssetLoadResult<IAssetProvider>.Fail(
            AssetLoadError.ProviderUnavailable,
            $"No provider available for {key}");
    }

    public string BuildDebugReport()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== AssetManager Report ===");

        foreach (var pair in _repositories)
        {
            sb.AppendLine($"Repository: {pair.Key}");

            foreach (AssetCacheEntry entry in pair.Value.Snapshot())
            {
                sb.AppendLine(
                    $"- {entry.CacheKey} | refs={entry.RefCount} | requests={entry.TotalRequests} | lastRequester={entry.LastRequester} | loadMs={entry.LoadDurationMs}");
            }
        }

        return sb.ToString();
    }

    private void Trace(string message)
    {
        if (verboseLogs)
            Debug.Log($"[AssetManager] {message}");

        OnTrace?.Invoke(message);
    }
}