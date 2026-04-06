using UnityEngine;

public class PlayerPrefsSaveBackend : ISaveBackend
{
    private const string SaveKey = "GAME_SAVE_DATA";

    public void Save(GameData data)
    {
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    public GameData Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey))
            return new GameData();

        string json = PlayerPrefs.GetString(SaveKey, string.Empty);

        if (string.IsNullOrWhiteSpace(json))
            return new GameData();

        GameData data = JsonUtility.FromJson<GameData>(json);
        return data ?? new GameData();
    }

    public bool HasSave()
    {
        return PlayerPrefs.HasKey(SaveKey);
    }

    public void Delete()
    {
        if (PlayerPrefs.HasKey(SaveKey))
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}