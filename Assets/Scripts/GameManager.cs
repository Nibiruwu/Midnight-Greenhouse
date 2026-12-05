using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    
    // Saya beri 1 benih awal untuk testing hari pertama, silakan ubah ke 0 jika ingin pemain murni mencari dulu
    public int seedCount = 1; 
    public int chronosSeedCount = 0;
    public int trapCount = 0;
    public int timeItemCount = 0; // Item hasil panen Chronos Root (Time Seed)

    [Header("Pengaturan Chronos Root & Mimpi")]
    public bool isChronosUnlocked = false;
    public float extraTimeDuration = 15f; // Tambahan waktu pause 15 detik
    [Range(0f, 1f)]
    public float noDropProbability = 0.30f; // 30% peluang tidak dapat benih saat mimpi

    private List<Crop.CropType> unlockedPlants = new List<Crop.CropType> { Crop.CropType.Normal };

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        SyncUnlockedPlants();
        EnsureCoreUIExists();
    }

    private void Start()
    {
        if (GameModeManager.IsChallengeMode)
        {
            seedCount = Mathf.Max(seedCount, 1);
            int best = GameModeManager.ChallengeHighScore;
            string bestStr = best > 0 ? $" Best Score: {best}" : "";
            NotificationUI.Show($"Challenge Mode — 1 Run, No Save!{bestStr}", NotificationUI.NotificationType.Warning);
        }
        else
        {
            SaveManager.LoadGame();
        }
    }

    private void OnApplicationQuit()
    {
        SaveManager.SaveGame();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveManager.SaveGame();
        }
    }

    public void RefreshUnlockedPlants()
    {
        SyncUnlockedPlants();
    }

    private void EnsureCoreUIExists()
    {
        if (KeybindManager.Instance == null && FindFirstObjectByType<KeybindManager>() == null)
        {
            GameObject kbObj = new GameObject("KeybindManager");
            kbObj.AddComponent<KeybindManager>();
        }
        if (NotificationUI.Instance == null && FindFirstObjectByType<NotificationUI>() == null)
        {
            GameObject notifObj = new GameObject("NotificationUI");
            notifObj.AddComponent<NotificationUI>();
        }
        if (PauseMenuUI.Instance == null && FindFirstObjectByType<PauseMenuUI>() == null)
        {
            GameObject pauseObj = new GameObject("PauseMenuUI");
            pauseObj.AddComponent<PauseMenuUI>();
        }
    }

    private void Update()
    {
        if (PauseMenuUI.IsPaused) return;

#if UNITY_EDITOR
        // Debug hotkeys untuk menambahkan item ke inventory (hanya aktif di Unity Editor, nonaktif di build)
        if (Input.GetKeyDown(KeyCode.N))
        {
            trapCount++;
            Debug.Log("[DEBUG N] +1 Trap Item. Total Trap: " + trapCount);
            NotificationUI.Show($"[DEBUG] +1 Trap (Total: {trapCount})", NotificationUI.NotificationType.Info);
        }
        if (Input.GetKeyDown(KeyCode.B))
        {
            timeItemCount++;
            Debug.Log("[DEBUG B] +1 Time Seed Item. Total Time Seed: " + timeItemCount);
            NotificationUI.Show($"[DEBUG] +1 Time Seed (Total: {timeItemCount})", NotificationUI.NotificationType.Chronos);
        }
        if (Input.GetKeyDown(KeyCode.H))
        {
            seedCount++;
            Debug.Log("[DEBUG H] +1 Trap Plant Seed. Total Trap Plant Seed: " + seedCount);
            NotificationUI.Show($"[DEBUG] +1 Trap Plant Seed (Total: {seedCount})", NotificationUI.NotificationType.Info);
        }
        if (Input.GetKeyDown(KeyCode.J))
        {
            chronosSeedCount++;
            Debug.Log("[DEBUG J] +1 Chronos Root Seed. Total Chronos Root Seed: " + chronosSeedCount);
            NotificationUI.Show($"[DEBUG] +1 Chronos Root Seed (Total: {chronosSeedCount})", NotificationUI.NotificationType.Chronos);
        }
#endif
    }

    private void SyncUnlockedPlants()
    {
        if (!unlockedPlants.Contains(Crop.CropType.Normal))
        {
            unlockedPlants.Add(Crop.CropType.Normal);
        }

        if (isChronosUnlocked && !unlockedPlants.Contains(Crop.CropType.ChronosRoot))
        {
            unlockedPlants.Add(Crop.CropType.ChronosRoot);
        }
    }

    // Dipanggil saat pemain pertama kali memanen tanaman pertama (Normal)
    public void UnlockChronosRoot()
    {
        if (!isChronosUnlocked)
        {
            isChronosUnlocked = true;
            SyncUnlockedPlants();
            Debug.Log("--- TANAMAN BARU TERBUKA ---");
            Debug.Log("Chronos Root (Akar Waktu) telah terbuka! Kamu kini berkesempatan mendapatkan benihnya lewat mimpi di malam hari.");
            NotificationUI.Show("New Plant Unlocked: Chronos Root! Available in night dreams.", NotificationUI.NotificationType.Chronos);
        }
    }

    // Dipanggil saat klik kasur (Bed) di malam hari
    public void Sleep()
    {
        Debug.Log("Pemain tidur... Skip waktu ke Pagi Hari.");
        NotificationUI.Show("Sleeping until morning...", NotificationUI.NotificationType.Info);
        // Fungsi AdvanceDay di TimeManager otomatis mereset waktu ke 0 (Pagi)
        TimeManager.Instance.AdvanceDay();
    }

    // Fungsi ini dipanggil secara otomatis dari dalam TimeManager.cs setiap kali hari berganti (AdvanceDay)
    public void GiveDreamSeed()
    {
        SyncUnlockedPlants();
        Debug.Log("--- HARI BARU ---");

        // 1. Cek peluang 30% benih tidak drop sama sekali saat mimpi
        if (Random.value < noDropProbability)
        {
            Debug.Log("Mimpi semalam terasa kabur... Kamu tidak mendapatkan benih apapun pagi ini.");
            NotificationUI.Show("Dream faded... No seeds received this morning.", NotificationUI.NotificationType.Warning);
            return;
        }

        // 2. Jika baru ada 1 jenis tanaman yang terbuka (sebelum panen pertama)
        if (unlockedPlants.Count <= 1)
        {
            AddSeed(Crop.CropType.Normal, 1);
            Debug.Log($"Mimpi aneh semalam memberimu petunjuk... Kamu mendapatkan 1 Benih Biasa! (Total Benih Biasa: {seedCount})");
            NotificationUI.Show($"Dream Seed: +1 Trap Plant Seed (Total: {seedCount})", NotificationUI.NotificationType.Success);
            return;
        }

        // 3. Jika pemain sudah membuka benih tanaman baru:
        // - 10% peluang drop semua jenis tanaman sekaligus
        // - 40% peluang drop 2 benih dari 2 jenis berbeda
        // - Sisanya (50% default): drop 1 benih acak dari tanaman yang sudah terbuka
        float roll = Random.value;

        if (roll < 0.10f)
        {
            // 10% chance: Drop semua jenis benih yang sudah terbuka sekaligus
            foreach (Crop.CropType type in unlockedPlants)
            {
                AddSeed(type, 1);
            }
            Debug.Log($"MIMPI LANGKA (10%)! Kamu mendapatkan semua jenis benih sekaligus! (Benih Biasa: {seedCount}, Chronos Root: {chronosSeedCount})");
            NotificationUI.Show("Rare Dream! +1 Trap Plant Seed & +1 Chronos Root Seed!", NotificationUI.NotificationType.Chronos);
        }
        else if (roll < 0.50f)
        {
            // 40% chance (0.10 hingga 0.50): Drop 2 benih untuk 2 jenis yang berbeda
            List<Crop.CropType> pool = new List<Crop.CropType>(unlockedPlants);
            int typesToDrop = Mathf.Min(2, pool.Count);

            for (int i = 0; i < typesToDrop; i++)
            {
                int randomIndex = Random.Range(0, pool.Count);
                Crop.CropType chosenType = pool[randomIndex];
                pool.RemoveAt(randomIndex);
                AddSeed(chosenType, 1);
            }
            Debug.Log($"MIMPI BERUNTUNG (40%)! Kamu mendapatkan 2 benih dari 2 jenis berbeda! (Benih Biasa: {seedCount}, Chronos Root: {chronosSeedCount})");
            NotificationUI.Show("Lucky Dream! +1 Trap Plant Seed & +1 Chronos Root Seed!", NotificationUI.NotificationType.Success);
        }
        else
        {
            // Default (50% chance): Drop 1 benih acak di antara tanaman yang terbuka
            Crop.CropType randomType = unlockedPlants[Random.Range(0, unlockedPlants.Count)];
            AddSeed(randomType, 1);
            string seedName = randomType == Crop.CropType.ChronosRoot ? "Chronos Root Seed" : "Trap Plant Seed";
            int newTotal = GetSeedCount(randomType);
            Debug.Log($"Mimpi semalam memberimu 1 {seedName}! (Benih Biasa: {seedCount}, Chronos Root: {chronosSeedCount})");
            NotificationUI.Show($"Dream Seed: +1 {seedName} (Total: {newTotal})", NotificationUI.NotificationType.Success);
        }
    }

    public void AddSeed(Crop.CropType type, int amount)
    {
        if (type == Crop.CropType.ChronosRoot)
        {
            chronosSeedCount += amount;
        }
        else
        {
            seedCount += amount;
        }
    }

    public int GetSeedCount(Crop.CropType type)
    {
        return type == Crop.CropType.ChronosRoot ? chronosSeedCount : seedCount;
    }

    public bool ConsumeSeed(Crop.CropType type)
    {
        if (type == Crop.CropType.ChronosRoot)
        {
            if (chronosSeedCount <= 0) return false;
            chronosSeedCount--;
            return true;
        }
        else
        {
            if (seedCount <= 0) return false;
            seedCount--;
            return true;
        }
    }

    // Menggunakan hasil panen Chronos Root untuk menghentikan waktu selama 15 detik
    public void UseTimeItem()
    {
        if (timeItemCount <= 0)
        {
            Debug.Log("Tidak memiliki Time Seed untuk digunakan!");
            NotificationUI.Show("No Time Seed available!", NotificationUI.NotificationType.Warning);
            return;
        }

        if (TimeManager.Instance != null)
        {
            if (TimeManager.Instance.isTimePaused)
            {
                Debug.Log("Efek Time Seed masih aktif! Tunggu hingga selesai.");
                NotificationUI.Show("Time is already paused!", NotificationUI.NotificationType.Warning);
                return;
            }

            timeItemCount--;
            AudioManager.Instance?.PlayTimeSeedReverse();
            TimeManager.Instance.PauseTime(extraTimeDuration);
            Debug.Log("Time Seed digunakan! Sisa Time Seed: " + timeItemCount);
        }
    }
}
