using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Pengaturan Prefab")]
    public GameObject enemyPrefab;
    public GameObject markerPrefab; // Objek titik/tanda peringatan (Ember Drift)
    
    [Header("Referensi Lingkungan")]
    public Transform[] spawnPoints;
    public Transform enemiesContainer;
    public Transform greenhouseTarget;

    [Header("Pengaturan Peluang")]
    [Range(0f, 1f)]
    public float spawnProbability = 0.5f; // Peluang 50% musuh muncul setelah ada tanda

    // Status Internal
    private GameObject currentEnemy = null;
    private GameObject activeMarker = null;
    private Transform selectedSpawnPoint = null;

    private int nextEventDay = 6; // Pasti hari ke-6 untuk pertama kali
    private bool hasSpawnedMarkerToday = false;
    private bool forceGuaranteedSpawn = false; // True saat dipicu lewat tombol debug M

    public int GetNextEventDay()
    {
        return nextEventDay;
    }

    public void SetNextEventDay(int day)
    {
        nextEventDay = Mathf.Max(1, day);
    }

    private void Start()
    {
        if (GameModeManager.IsChallengeMode)
        {
            nextEventDay = GameModeManager.GetChallengeFirstEventDay();
        }

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnTimePhaseChanged += TriggerPhase;
            TimeManager.Instance.OnDayChanged += ResetDailyFlags;
            TimeManager.Instance.OnTimeRewinded += HandleTimeRewinded;
        }
    }

    private void OnDestroy()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnTimePhaseChanged -= TriggerPhase;
            TimeManager.Instance.OnDayChanged -= ResetDailyFlags;
            TimeManager.Instance.OnTimeRewinded -= HandleTimeRewinded;
        }
    }

    private void Update()
    {
#if UNITY_EDITOR
        // Tombol Debug M: memicu jadwal telegraph & kemunculan musuh
        // - Jika Pagi / Siang: dijadwalkan di hari yang sama (telegraph muncul saat Sore, musuh spawn saat Malam)
        // - Jika Sore / Malam: dijadwalkan di hari berikutnya (besok Sore telegraph, besok Malam spawn)
        if (Input.GetKeyDown(KeyCode.M))
        {
            TriggerDebugSpawn();
        }
#endif
    }

    public void TriggerDebugSpawn()
    {
        if (TimeManager.Instance == null) return;

        int currentDay = TimeManager.Instance.currentDay;
        TimeManager.TimeOfDay phase = TimeManager.Instance.currentTime;

        forceGuaranteedSpawn = true;

        if (phase == TimeManager.TimeOfDay.Pagi || phase == TimeManager.TimeOfDay.Siang)
        {
            nextEventDay = currentDay;
            hasSpawnedMarkerToday = false;
            Debug.Log($"[DEBUG M] Fase {phase}: Telegraph (Sore) & Spawn Musuh (Malam) dijadwalkan untuk HARI INI (Hari ke-{nextEventDay})!");
        }
        else
        {
            nextEventDay = currentDay + 1;
            Debug.Log($"[DEBUG M] Fase {phase}: Telegraph (Sore) & Spawn Musuh (Malam) dijadwalkan untuk BESOK (Hari ke-{nextEventDay})!");
        }
    }

    // Dijalankan setiap kali hari berganti (pagi hari)
    private void ResetDailyFlags(int day)
    {
        hasSpawnedMarkerToday = false;
        if (activeMarker != null)
        {
            Destroy(activeMarker);
        }
    }

    // Dijalankan saat pemain tertangkap musuh dan waktu dimundurkan 3 hari
    private void HandleTimeRewinded(int rewoundDay)
    {
        hasSpawnedMarkerToday = false;
        forceGuaranteedSpawn = false;
        if (activeMarker != null)
        {
            Destroy(activeMarker);
        }

        // Karena waktu dimundurkan 3 hari dari malam serangan, jadwalkan kembali serangan
        nextEventDay = GameModeManager.IsChallengeMode
            ? rewoundDay + GameModeManager.GetChallengeRewindDelay()
            : rewoundDay + 3;
        Debug.Log("Waktu termundur! Jadwal kemunculan musuh kembali ke hari ke-" + nextEventDay);
    }

    // Dijalankan setiap kali fase waktu (Pagi/Siang/Sore/Malam) berganti
    private void TriggerPhase(TimeManager.TimeOfDay phase)
    {
        int currentDay = TimeManager.Instance.currentDay;

        // Jika hari ini adalah jadwal event (kemunculan)
        if (currentDay == nextEventDay)
        {
            // Jika musuh sebelumnya entah bagaimana masih hidup, tunda jadwal ke besok
            if (currentEnemy != null)
            {
                nextEventDay++;
                return;
            }

            // MUNCULKAN TANDA DI SORE HARI
            if (phase == TimeManager.TimeOfDay.Sore && !hasSpawnedMarkerToday)
            {
                MunculkanTitik();
            }
            // TENTUKAN MUNCUL/TIDAKNYA MUSUH DI MALAM HARI
            else if (phase == TimeManager.TimeOfDay.Malam && hasSpawnedMarkerToday)
            {
                EksekusiKemunculan();
            }
        }
    }

    private void MunculkanTitik()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return;

        // Pilih salah satu titik secara acak
        selectedSpawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
        
        if (markerPrefab != null)
        {
            activeMarker = Instantiate(markerPrefab, selectedSpawnPoint.position, Quaternion.identity);
        }
        
        hasSpawnedMarkerToday = true;
        AudioManager.Instance?.PlayMonsterTelegraph();
        Debug.Log("PERINGATAN SORE HARI: Telegraph (Ember Drift) muncul di " + selectedSpawnPoint.name + "!");
        NotificationUI.Show("Warning! Strange embers appeared outside — an enemy may come tonight!", NotificationUI.NotificationType.Warning);
    }

    private void EksekusiKemunculan()
    {
        // Malam telah tiba, hapus titik/tanda peringatan
        if (activeMarker != null)
        {
            Destroy(activeMarker);
        }

        int currentDay = TimeManager.Instance.currentDay;
        
        // Aturan: Dipicu debug M (100%), hari pertama serangan pasti muncul (100%), selain itu gunakan peluang
        int guaranteedDay = GameModeManager.IsChallengeMode ? GameModeManager.GetChallengeFirstEventDay() : 6;
        float effectiveProbability = GameModeManager.IsChallengeMode
            ? GameModeManager.GetChallengeSpawnProbability(spawnProbability)
            : spawnProbability;

        bool shouldSpawn = forceGuaranteedSpawn || (currentDay == guaranteedDay) || (Random.value <= effectiveProbability);
        forceGuaranteedSpawn = false;

        if (shouldSpawn)
        {
            SpawnEnemy();
        }
        else
        {
            Debug.Log("MALAM HARI: ZONK! Musuh tidak jadi muncul malam ini.");
            NotificationUI.Show("The embers faded... The night is safe.", NotificationUI.NotificationType.Info);
        }

        // Jadwalkan event berikutnya (5 hingga 7 hari ke depan)
        JadwalkanBerikutnya();
    }

    private void SpawnEnemy()
    {
        if (selectedSpawnPoint == null) return;

        currentEnemy = Instantiate(enemyPrefab, selectedSpawnPoint.position, Quaternion.identity, enemiesContainer);
        
        EnemyController enemyScript = currentEnemy.GetComponent<EnemyController>();
        if (enemyScript != null)
        {
            enemyScript.greenhouseTarget = greenhouseTarget;
            if (GameModeManager.IsChallengeMode)
            {
                enemyScript.speed *= GameModeManager.GetChallengeEnemySpeedMultiplier();
            }
        }

        Debug.Log("MALAM HARI: MUSUH MUNCUL!");
        NotificationUI.Show("Chronowraith has appeared! Defend the greenhouse!", NotificationUI.NotificationType.Danger);
    }

    private void JadwalkanBerikutnya()
    {
        int currentDay = TimeManager.Instance != null ? TimeManager.Instance.currentDay : 1;
        int delay;
        if (GameModeManager.IsChallengeMode)
        {
            // Wave 0 memakai interval sama seperti Casual (5-7 hari), lalu menyusut setiap wave berikutnya
            delay = GameModeManager.GetChallengeNextDelay();
            GameModeManager.AdvanceChallengeWave();
        }
        else
        {
            delay = Random.Range(5, 8); // Casual: 5, 6, atau 7 hari
        }

        nextEventDay = currentDay + delay;
        Debug.Log("Siklus direset. Jadwal peringatan berikutnya pada hari ke-" + nextEventDay);
    }
}
