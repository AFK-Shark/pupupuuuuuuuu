using System;
using UnityEngine;

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    [Header("Storage Settings")]
    [SerializeField] private SaveStorageType storageType = SaveStorageType.Json;
    [SerializeField] private string jsonFileName = "save.json";

    [Header("Auto Save")]
    [SerializeField] private bool autoSaveEnabled = true;
    [SerializeField] private float autoSaveInterval = 10f;

    public GameData CurrentData { get; private set; }

    public event Action<GameData> OnDataLoaded;
    public event Action<GameData> OnDataChanged;
    public event Action OnDataSaved;

    private ISaveBackend _backend;
    private float _autoSaveTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeBackend();
        Load();
    }

    private void Update()
    {
        if (!autoSaveEnabled || CurrentData == null)
            return;

        _autoSaveTimer += Time.unscaledDeltaTime;

        if (_autoSaveTimer >= autoSaveInterval)
        {
            Save();
            _autoSaveTimer = 0f;
        }
    }

    private void InitializeBackend()
    {
        switch (storageType)
        {
            case SaveStorageType.Json:
                _backend = new JsonSaveBackend(jsonFileName);
                break;

            case SaveStorageType.PlayerPrefs:
                _backend = new PlayerPrefsSaveBackend();
                break;

            default:
                _backend = new JsonSaveBackend(jsonFileName);
                break;
        }
    }

    public void SwitchStorage(SaveStorageType newStorageType, bool loadAfterSwitch = true)
    {
        storageType = newStorageType;
        InitializeBackend();

        if (loadAfterSwitch)
            Load();
    }

    public void Save()
    {
        if (CurrentData == null)
            CurrentData = new GameData();

        _backend.Save(CurrentData);
        OnDataSaved?.Invoke();
    }

    public void Load()
    {
        CurrentData = _backend.Load();

        if (CurrentData == null)
            CurrentData = new GameData();

        OnDataLoaded?.Invoke(CurrentData);
        OnDataChanged?.Invoke(CurrentData);
    }

    public void DeleteSave()
    {
        _backend.Delete();
        CurrentData = new GameData();

        OnDataLoaded?.Invoke(CurrentData);
        OnDataChanged?.Invoke(CurrentData);
    }

    public bool HasSave()
    {
        return _backend != null && _backend.HasSave();
    }

    public void AddScore(int amount)
    {
        if (CurrentData == null)
            CurrentData = new GameData();

        CurrentData.score += amount;
        OnDataChanged?.Invoke(CurrentData);
    }

    public void AddPlayTime(float deltaTime)
    {
        if (CurrentData == null)
            CurrentData = new GameData();

        CurrentData.playTime += deltaTime;
        OnDataChanged?.Invoke(CurrentData);
    }

    public void SetCheckpoint(string checkpointId)
    {
        if (CurrentData == null)
            CurrentData = new GameData();

        CurrentData.lastCheckpointId = checkpointId;
        OnDataChanged?.Invoke(CurrentData);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            Save();
    }

    private void OnApplicationQuit()
    {
        Save();
    }
}