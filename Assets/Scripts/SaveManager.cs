using System;
using System.Collections.Generic;
using UnityEngine;

public static class SaveManager
{
    private const string SaveKey = "MidnightGreenhouse_SaveData_v1";

    [Serializable]
    public class CropSaveData
    {
        public float x;
        public float y;
        public int cropType;
        public int daysPlanted;
    }

    [Serializable]
    public class TrapSaveData
    {
        public float x;
        public float y;
        public int daysActive;
    }

    [Serializable]
    public class GameSaveData
    {
        public int currentDay = 1;
        public int currentTimePhase = 0;
        public float dayTimer = 0f;

        public int seedCount = 1;
        public int chronosSeedCount = 0;
        public int trapCount = 0;
        public int timeItemCount = 0;
        public bool isChronosUnlocked = false;

        public int nextEventDay = 6;

        public bool hasPlayerPos = false;
        public float playerX = 0f;
        public float playerY = 0f;

        public List<CropSaveData> crops = new List<CropSaveData>();
        public List<TrapSaveData> traps = new List<TrapSaveData>();
    }

    public static bool HasSave()
    {
        return PlayerPrefs.HasKey(SaveKey);
    }

    public static void ClearSave()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    public static void SaveGame()
    {
        if (GameModeManager.IsChallengeMode) return;

        GameManager gm = GameManager.Instance;
        TimeManager tm = TimeManager.Instance;
        if (gm == null || tm == null) return;

        GameSaveData data = new GameSaveData
        {
            currentDay = tm.currentDay,
            currentTimePhase = (int)tm.currentTime,
            dayTimer = tm.GetTimer(),
            seedCount = gm.seedCount,
            chronosSeedCount = gm.chronosSeedCount,
            trapCount = gm.trapCount,
            timeItemCount = gm.timeItemCount,
            isChronosUnlocked = gm.isChronosUnlocked
        };

        EnemySpawner spawner = UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        if (spawner != null)
        {
            data.nextEventDay = spawner.GetNextEventDay();
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            data.hasPlayerPos = true;
            data.playerX = playerObj.transform.position.x;
            data.playerY = playerObj.transform.position.y;
        }

        Crop[] allCrops = UnityEngine.Object.FindObjectsByType<Crop>(FindObjectsSortMode.None);
        foreach (Crop crop in allCrops)
        {
            data.crops.Add(new CropSaveData
            {
                x = crop.transform.position.x,
                y = crop.transform.position.y,
                cropType = (int)crop.cropType,
                daysPlanted = crop.daysPlanted
            });
        }

        Trap[] allTraps = UnityEngine.Object.FindObjectsByType<Trap>(FindObjectsSortMode.None);
        foreach (Trap trap in allTraps)
        {
            data.traps.Add(new TrapSaveData
            {
                x = trap.transform.position.x,
                y = trap.transform.position.y,
                daysActive = trap.GetDaysActive()
            });
        }

        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
        Debug.Log($"[SaveManager] Progress saved (Day {data.currentDay}, Crops: {data.crops.Count}, Traps: {data.traps.Count}).");
    }

    public static bool LoadGame()
    {
        if (GameModeManager.IsChallengeMode) return false;
        if (!HasSave()) return false;

        GameManager gm = GameManager.Instance;
        TimeManager tm = TimeManager.Instance;
        if (gm == null || tm == null) return false;

        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return false;

        GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
        if (data == null) return false;

        // 1. Restore inventory & unlock state
        gm.seedCount = data.seedCount;
        gm.chronosSeedCount = data.chronosSeedCount;
        gm.trapCount = data.trapCount;
        gm.timeItemCount = data.timeItemCount;
        gm.isChronosUnlocked = data.isChronosUnlocked;
        gm.RefreshUnlockedPlants();

        // 2. Restore day & time phase
        tm.RestoreTimeState(data.currentDay, (TimeManager.TimeOfDay)data.currentTimePhase, data.dayTimer);

        // 3. Restore enemy schedule
        EnemySpawner spawner = UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        if (spawner != null)
        {
            spawner.SetNextEventDay(data.nextEventDay);
        }

        // 4. Restore player position
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null && data.hasPlayerPos)
        {
            playerObj.transform.position = new Vector3(data.playerX, data.playerY, playerObj.transform.position.z);
        }

        // 5. Restore planted crops & placed traps
        PlayerInteraction interaction = UnityEngine.Object.FindFirstObjectByType<PlayerInteraction>();
        if (interaction != null)
        {
            // Clear any pre-existing crops/traps
            foreach (Crop existing in UnityEngine.Object.FindObjectsByType<Crop>(FindObjectsSortMode.None))
                UnityEngine.Object.Destroy(existing.gameObject);
            foreach (Trap existing in UnityEngine.Object.FindObjectsByType<Trap>(FindObjectsSortMode.None))
                UnityEngine.Object.Destroy(existing.gameObject);

            if (interaction.cropPrefab != null && data.crops != null)
            {
                foreach (CropSaveData cData in data.crops)
                {
                    GameObject cropObj = UnityEngine.Object.Instantiate(interaction.cropPrefab, new Vector3(cData.x, cData.y, 0f), Quaternion.identity);
                    cropObj.layer = LayerMask.NameToLayer("Interactable");
                    Crop crop = cropObj.GetComponent<Crop>();
                    if (crop != null)
                    {
                        crop.cropType = (Crop.CropType)cData.cropType;
                        crop.daysPlanted = cData.daysPlanted;
                        crop.UpdateVisual();
                    }
                }
            }

            if (interaction.trapPrefab != null && data.traps != null)
            {
                foreach (TrapSaveData tData in data.traps)
                {
                    GameObject trapObj = UnityEngine.Object.Instantiate(interaction.trapPrefab, new Vector3(tData.x, tData.y, 0f), Quaternion.identity);
                    trapObj.layer = LayerMask.NameToLayer("Interactable");
                    Trap trap = trapObj.GetComponent<Trap>();
                    if (trap == null) trap = trapObj.AddComponent<Trap>();
                    trap.SetDaysActive(tData.daysActive);
                }
            }
        }

        Debug.Log($"[SaveManager] Loaded saved progress (Day {data.currentDay}, Crops: {data.crops.Count}, Traps: {data.traps.Count}).");
        NotificationUI.Show($"Loaded saved progress — Day {data.currentDay}!", NotificationUI.NotificationType.Info);
        return true;
    }
}
