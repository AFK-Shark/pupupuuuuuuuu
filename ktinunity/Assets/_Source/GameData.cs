using System;

[Serializable]
public class GameData
{
    public int score;
    public float playTime;
    public string lastCheckpointId;

    public GameData()
    {
        score = 0;
        playTime = 0f;
        lastCheckpointId = string.Empty;
    }
}