using UnityEngine;
using UnityEngine.Rendering.Universal; // Wajib untuk mengakses Light2D di URP

public class LightingManager : MonoBehaviour
{
    public Light2D globalLight;

    [Header("Warna Cahaya Waktu")]
    public Color morningColor = new Color(1f, 0.9f, 0.7f);   // Kekuningan
    public Color dayColor = Color.white;                     // Putih terang
    public Color afternoonColor = new Color(1f, 0.5f, 0.3f); // Oranye senja
    public Color nightColor = new Color(0.45f, 0.5f, 0.75f); // Biru malam (tetap terlihat jelas)

    [Header("Intensitas Cahaya")]
    public float morningIntensity = 0.8f;
    public float dayIntensity = 1f;
    public float afternoonIntensity = 0.6f;
    public float nightIntensity = 0.45f; // Cukup redup untuk malam namun tetap jelas terlihat

    private void Start()
    {
        // Menyambungkan fungsi UpdateLighting ke event dari TimeManager
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnTimePhaseChanged += UpdateLighting;
            // Panggil sekali di awal agar cahayanya sesuai dengan waktu mulai
            UpdateLighting(TimeManager.Instance.currentTime);
        }
    }

    private void OnDestroy()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnTimePhaseChanged -= UpdateLighting;
        }
    }

    private void UpdateLighting(TimeManager.TimeOfDay phase)
    {
        switch (phase)
        {
            case TimeManager.TimeOfDay.Pagi:
                globalLight.color = morningColor;
                globalLight.intensity = morningIntensity;
                break;
            case TimeManager.TimeOfDay.Siang:
                globalLight.color = dayColor;
                globalLight.intensity = dayIntensity;
                break;
            case TimeManager.TimeOfDay.Sore:
                globalLight.color = afternoonColor;
                globalLight.intensity = afternoonIntensity;
                break;
            case TimeManager.TimeOfDay.Malam:
                globalLight.color = nightColor;
                globalLight.intensity = nightIntensity;
                break;
        }
    }
}