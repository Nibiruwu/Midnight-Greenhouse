using UnityEngine;
using System;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance;

    public enum TimeOfDay { Pagi, Siang, Sore, Malam }
    public TimeOfDay currentTime;

    public int currentDay = 1;
    public float phaseDuration = 10f; // 10 detik per fase waktu (Pagi, Siang, Sore, Malam)
    public float dayDuration = 40f;   // 40 detik per hari (4 fase x 10 detik)
    private float timer;

    [Header("Status Pause Waktu (Chronos Root)")]
    public bool isTimePaused = false;
    private float pauseTimer = 0f;

    public Action<int> OnDayChanged; // Event saat hari berganti
    public Action<TimeOfDay> OnTimePhaseChanged; // Event saat fase waktu berganti
    public Action<int> OnTimeRewinded; // Event khusus saat musuh memundurkan waktu
    public Action<bool> OnTimePauseChanged; // Event saat waktu di-pause / dilanjutkan oleh Time Seed

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        dayDuration = phaseDuration * 4f;
    }

    private void Update()
    {
        if (isTimePaused)
        {
            pauseTimer -= Time.deltaTime;
            if (pauseTimer <= 0f)
            {
                isTimePaused = false;
                pauseTimer = 0f;
                OnTimePauseChanged?.Invoke(false);
                Debug.Log("Efek Time Seed selesai! Waktu kembali berjalan normal.");
                NotificationUI.Show("Time Seed expired! Time resumed.", NotificationUI.NotificationType.Info);
            }
        }
        else
        {
            timer += Time.deltaTime;
            UpdatePhase();

            // Jika tidak tidur sampai akhir waktu, paksa ganti hari
            if (timer >= dayDuration)
            {
                AdvanceDay();
            }
        }

#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.T))
        {
            AdvanceDay();
        }
#endif
    }

    private void UpdatePhase()
    {
        TimeOfDay newPhase = currentTime;
        float fraction = timer / dayDuration;

        // Masing-masing dari 4 fase berdurasi 25% dari total hari (10 detik per fase)
        if (fraction < 0.25f) newPhase = TimeOfDay.Pagi;
        else if (fraction < 0.50f) newPhase = TimeOfDay.Siang;
        else if (fraction < 0.75f) newPhase = TimeOfDay.Sore;
        else newPhase = TimeOfDay.Malam;

        if (newPhase != currentTime)
        {
            currentTime = newPhase;
            OnTimePhaseChanged?.Invoke(currentTime);
            AudioManager.Instance?.OnPhaseChanged(currentTime);
            NotificationUI.Show($"Day {currentDay} - {GetPhaseEnglishName(currentTime)}", NotificationUI.NotificationType.Info);
        }
    }

    private string GetPhaseEnglishName(TimeOfDay phase)
    {
        switch (phase)
        {
            case TimeOfDay.Pagi: return "Morning";
            case TimeOfDay.Siang: return "Day";
            case TimeOfDay.Sore: return "Afternoon";
            case TimeOfDay.Malam: return "Night";
            default: return phase.ToString();
        }
    }

    public void PauseTime(float duration)
    {
        isTimePaused = true;
        pauseTimer += duration;
        OnTimePauseChanged?.Invoke(true);
        Debug.Log($"Waktu dihentikan sementara selama {duration} detik! Gunakan waktu ekstra ini untuk menanam atau memasang jebakan.");
        NotificationUI.Show($"Time Seed used! Time & enemies paused for {duration:0}s!", NotificationUI.NotificationType.Chronos);
    }

    public void AdvanceDay()
    {
        currentDay++;
        timer = 0f; // Reset waktu ke 0 detik

        if (isTimePaused)
        {
            isTimePaused = false;
            pauseTimer = 0f;
            OnTimePauseChanged?.Invoke(false);
        }
        
        // Memaksa fase waktu menjadi Pagi
        currentTime = TimeOfDay.Pagi;
        
        // MEMICU EVENT CAHAYA: Ini yang membuat suasana kembali terang!
        OnTimePhaseChanged?.Invoke(currentTime);
        AudioManager.Instance?.OnPhaseChanged(currentTime);
        
        // Memicu event pergantian hari (untuk tanaman tumbuh, musuh spawn, dll)
        OnDayChanged?.Invoke(currentDay);
        GameModeManager.RecordChallengeDay(currentDay);
        GameModeManager.AddChallengeScore(100);
        NotificationUI.Show($"Day {currentDay} - Morning", NotificationUI.NotificationType.Info);
        
        // Panggil sistem mimpi & dapat benih di GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GiveDreamSeed(); 
        }

        SaveManager.SaveGame();
    }

    public float GetTimer()
    {
        return timer;
    }

    public void RestoreTimeState(int day, TimeOfDay phase, float savedTimer)
    {
        currentDay = Mathf.Max(1, day);
        currentTime = phase;
        timer = Mathf.Clamp(savedTimer, 0f, dayDuration);
        isTimePaused = false;
        pauseTimer = 0f;
        OnTimePhaseChanged?.Invoke(currentTime);
        AudioManager.Instance?.OnPhaseChanged(currentTime);
    }

    // Mekanik Musuh: Mundurkan waktu
    public void RewindTime(int daysToRewind)
    {
        currentDay = Mathf.Max(1, currentDay - daysToRewind);
        timer = 0f; // Reset ke pagi
        currentTime = TimeOfDay.Pagi;

        if (isTimePaused)
        {
            isTimePaused = false;
            pauseTimer = 0f;
            OnTimePauseChanged?.Invoke(false);
        }

        OnTimePhaseChanged?.Invoke(currentTime);
        AudioManager.Instance?.OnPhaseChanged(currentTime);
        OnTimeRewinded?.Invoke(currentDay);
        Debug.Log("Waktu diputar mundur! Sekarang hari ke-" + currentDay);
        NotificationUI.Show($"Time rewound 3 days! Back to Day {currentDay}.", NotificationUI.NotificationType.Danger);
        SaveManager.SaveGame();
    }
}
