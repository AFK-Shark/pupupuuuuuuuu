using System.IO;
using UnityEngine;

public class JsonSaveBackend : ISaveBackend
{
    private readonly string _filePath;

    public JsonSaveBackend(string fileName = "save.json")
    {
        _filePath = Path.Combine(Application.persistentDataPath, fileName);
    }

    public void Save(GameData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(_filePath, json);
    }

    public GameData Load()
    {
        if (!File.Exists(_filePath))
            return new GameData();

        string json = File.ReadAllText(_filePath);

        if (string.IsNullOrWhiteSpace(json))
            return new GameData();

        GameData data = JsonUtility.FromJson<GameData>(json);
        return data ?? new GameData();
    }

    public bool HasSave()
    {
        return File.Exists(_filePath);
    }

    public void Delete()
    {
        if (File.Exists(_filePath))
            File.Delete(_filePath);
    }
}