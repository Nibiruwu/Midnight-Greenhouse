using UnityEngine;

public static class GameModeManager
{
    public enum GameMode
    {
        Casual,
        Challenge
    }

    private const string ChallengeHighScoreKey = "MidnightGreenhouse_ChallengeHighScore_v1";
    private const string ChallengeBestDayKey = "MidnightGreenhouse_ChallengeBestDay_v1";

    public static GameMode CurrentMode { get; private set; } = GameMode.Casual;
    public static bool IsChallengeMode => CurrentMode == GameMode.Challenge;

    public static int ChallengeScore { get; private set; } = 0;
    public static int ChallengeWave { get; private set; } = 0;

    private static bool hasNotifiedNewRecordThisRun = false;
    private static int previousRecordAtRunStart = 0;

    public static int ChallengeHighScore => PlayerPrefs.GetInt(ChallengeHighScoreKey, 0);
    public static int ChallengeBestDay => PlayerPrefs.GetInt(ChallengeBestDayKey, 0);

    public static void StartCasual(bool resetProgress)
    {
        CurrentMode = GameMode.Casual;
        ChallengeScore = 0;
        ChallengeWave = 0;
        hasNotifiedNewRecordThisRun = false;

        if (resetProgress)
        {
            SaveManager.ClearSave();
        }
    }

    public static void StartChallenge()
    {
        CurrentMode = GameMode.Challenge;
        ChallengeScore = 0;
        ChallengeWave = 0;
        previousRecordAtRunStart = ChallengeHighScore;
        hasNotifiedNewRecordThisRun = false;
    }

    public static void AdvanceChallengeWave()
    {
        if (!IsChallengeMode) return;
        ChallengeWave++;
    }

    public static void AddChallengeScore(int points)
    {
        if (!IsChallengeMode || points <= 0) return;

        ChallengeScore += points;

        if (ChallengeScore > ChallengeHighScore)
        {
            PlayerPrefs.SetInt(ChallengeHighScoreKey, ChallengeScore);
            PlayerPrefs.Save();

            if (!hasNotifiedNewRecordThisRun && previousRecordAtRunStart > 0)
            {
                hasNotifiedNewRecordThisRun = true;
                NotificationUI.Show($"New Challenge Record: {ChallengeScore}!", NotificationUI.NotificationType.Chronos);
            }
        }
    }

    public static void RecordChallengeDay(int day)
    {
        if (!IsChallengeMode) return;
        if (day > ChallengeBestDay)
        {
            PlayerPrefs.SetInt(ChallengeBestDayKey, day);
            PlayerPrefs.Save();
        }
    }

    // Same first attack day as Casual so player can grow & harvest traps first
    public static int GetChallengeFirstEventDay()
    {
        return 6;
    }

    // Starts with Casual's exact interval (5-7 days on Wave 0), then shrinks by 1 day every wave down to 1 day
    public static int GetChallengeNextDelay()
    {
        int minDelay = Mathf.Max(1, 5 - ChallengeWave);
        int maxDelay = Mathf.Max(1, 7 - ChallengeWave);
        return Random.Range(minDelay, maxDelay + 1);
    }

    public static int GetChallengeRewindDelay()
    {
        return Mathf.Min(3, Mathf.Max(1, 5 - ChallengeWave));
    }

    // Starts with Casual's exact probability (50% on first probabilistic wave), then rises +10% per wave up to 95%
    public static float GetChallengeSpawnProbability(float baseProbability = 0.5f)
    {
        return Mathf.Clamp(baseProbability + Mathf.Max(0, ChallengeWave - 1) * 0.10f, baseProbability, 0.95f);
    }

    // Starts at 1.00x (same as Casual), then rises smoothly each wave up to 1.42x
    public static float GetChallengeEnemySpeedMultiplier()
    {
        return Mathf.Clamp(1.00f + ChallengeWave * 0.06f, 1.00f, 1.42f);
    }

    public static string GetChallengeThreatLabel()
    {
        if (ChallengeWave < 2) return "TIER I";
        if (ChallengeWave < 4) return "TIER II";
        if (ChallengeWave < 6) return "TIER III";
        return "NIGHTMARE";
    }
}
