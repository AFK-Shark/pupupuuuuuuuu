using System;
using TMPro;
using UnityEngine;

public class ClickerGameController : MonoBehaviour
{
    [Header("Game Balance")]
    [SerializeField] private int basePoints = 10;
    [SerializeField] private float minHoldTime = 0.1f;
    [SerializeField] private float maxHoldTime = 3f;

    [Header("UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text holdInfoText;

    private void Start()
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.OnDataLoaded += HandleDataUpdated;
            SaveSystem.Instance.OnDataChanged += HandleDataUpdated;
        }

        RefreshUI();
    }

    private void OnDestroy()
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.OnDataLoaded -= HandleDataUpdated;
            SaveSystem.Instance.OnDataChanged -= HandleDataUpdated;
        }
    }

    private void Update()
    {
        if (SaveSystem.Instance == null)
            return;

        SaveSystem.Instance.AddPlayTime(Time.deltaTime);
        RefreshTimerOnly();
    }

    public void ProcessClick(float holdDuration)
    {
        if (SaveSystem.Instance == null)
            return;

        float clampedHold = Mathf.Clamp(holdDuration, minHoldTime, maxHoldTime);
        int earnedPoints = Mathf.RoundToInt(basePoints * clampedHold);

        SaveSystem.Instance.AddScore(earnedPoints);

        if (holdInfoText != null)
            holdInfoText.text = $"Hold: {clampedHold:F2} c | +{earnedPoints} score";
    }

    public void SaveNow()
    {
        SaveSystem.Instance?.Save();
    }

    public void LoadNow()
    {
        SaveSystem.Instance?.Load();
    }

    public void ResetProgress()
    {
        SaveSystem.Instance?.DeleteSave();
    }

    private void HandleDataUpdated(GameData data)
    {
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (SaveSystem.Instance == null || SaveSystem.Instance.CurrentData == null)
            return;

        if (scoreText != null)
            scoreText.text = $"Очки: {SaveSystem.Instance.CurrentData.score}";

        RefreshTimerOnly();
    }

    private void RefreshTimerOnly()
    {
        if (SaveSystem.Instance == null || SaveSystem.Instance.CurrentData == null || timerText == null)
            return;

        TimeSpan time = TimeSpan.FromSeconds(SaveSystem.Instance.CurrentData.playTime);
        timerText.text = $"Время: {time:hh\\:mm\\:ss}";
    }
}