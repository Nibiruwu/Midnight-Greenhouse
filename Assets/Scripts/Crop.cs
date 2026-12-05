using System.Collections;
using UnityEngine;

public class Crop : MonoBehaviour
{
    public enum CropType { Normal, ChronosRoot }

    [Header("Jenis & Pertumbuhan Tanaman")]
    public CropType cropType = CropType.Normal;
    public int daysPlanted = 0;
    public int daysToMature = 3;

    [Header("Sprites Trap Plant (Assets/Crop/TrapPlant)")]
    public Sprite defaultNormalSprite;    // Stage 0: Seed (Plantphases_0)
    public Sprite trapPlantStage1Sprite;  // Stage 1: Sprout (Plantphases_1)
    public Sprite trapPlantStage2Sprite;  // Stage 2: Growing (Plantphases_2)
    public Sprite trapPlantStage3Sprite;  // Stage 3: Mature (Plantphases_3)

    [Header("Sprites Chronos Root (Sprout -> Seedling -> Mature)")]
    public Sprite chronosSproutSprite;   // Stage 0: Sprout (Benih / Tunas Awal)
    public Sprite chronosSeedlingSprite; // Stage 1: Seedling (Pertumbuhan Tengah)
    public Sprite chronosMatureSprite;   // Stage 2: Mature (Siap Panen)

    private SpriteRenderer spriteRenderer;
    private Coroutine chronosTransitionCoroutine;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && defaultNormalSprite == null)
        {
            defaultNormalSprite = spriteRenderer.sprite;
        }
    }

    private void Start()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnDayChanged += Grow;
            TimeManager.Instance.OnTimeRewinded += RewindGrowth;
        }
        UpdateVisual();
    }

    private void OnDestroy()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnDayChanged -= Grow;
            TimeManager.Instance.OnTimeRewinded -= RewindGrowth;
        }
    }

    private void Grow(int currentDay)
    {
        // Chronos Root tidak pernah tumbuh saat hari berganti secara normal
        if (cropType == CropType.ChronosRoot)
        {
            return;
        }

        // Otomatis tumbuh setiap hari berganti untuk Trap Plant
        daysPlanted++;
        UpdateVisual();
    }

    private void RewindGrowth(int targetDay)
    {
        if (cropType == CropType.ChronosRoot)
        {
            // Sinergi Reverse-Time: Chronos Root langsung matang dan siap panen ketika waktu dimundurkan
            daysPlanted = daysToMature;

            if (chronosTransitionCoroutine != null)
            {
                StopCoroutine(chronosTransitionCoroutine);
            }
            chronosTransitionCoroutine = StartCoroutine(AnimateChronosReverseGrowth());

            Debug.Log("Waktu diputar mundur! Chronos Root (Akar Waktu) tumbuh melewati fase Seedling hingga Mature dan siap dipanen!");
            NotificationUI.Show("Chronos Root matured from time rewind! Ready to harvest!", NotificationUI.NotificationType.Chronos);
            return;
        }

        // Memaksa umur Trap Plant kembali ke 0 (fase benih)
        daysPlanted = 0;
        UpdateVisual();
        Debug.Log("Pemain ketahuan! Tanaman tereset menjadi benih.");
    }

    private IEnumerator AnimateChronosReverseGrowth()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;

            // Tampilkan fase Seedling terlebih dahulu saat efek waktu berputar mundur
            if (chronosSeedlingSprite != null)
            {
                spriteRenderer.sprite = chronosSeedlingSprite;
                yield return new WaitForSeconds(1f);
            }

            // Kemudian masuk ke tampilan Mature (Siap Panen)
            if (chronosMatureSprite != null)
            {
                spriteRenderer.sprite = chronosMatureSprite;
            }
        }

        chronosTransitionCoroutine = null;
    }

    public void UpdateVisual()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) return;

        // Gunakan warna putih asli untuk menampilkan sprite dari asset tanpa tint warna
        spriteRenderer.color = Color.white;

        if (cropType == CropType.ChronosRoot)
        {
            if (daysPlanted <= 0)
            {
                if (chronosSproutSprite != null)
                    spriteRenderer.sprite = chronosSproutSprite;
            }
            else if (daysPlanted < daysToMature)
            {
                if (chronosSeedlingSprite != null)
                    spriteRenderer.sprite = chronosSeedlingSprite;
            }
            else
            {
                if (chronosMatureSprite != null)
                    spriteRenderer.sprite = chronosMatureSprite;
            }
        }
        else
        {
            // Gunakan 4 fase sprite dari Assets/Crop/TrapPlant.png
            if (daysPlanted <= 0)
            {
                if (defaultNormalSprite != null)
                    spriteRenderer.sprite = defaultNormalSprite;
            }
            else if (daysPlanted == 1)
            {
                if (trapPlantStage1Sprite != null)
                    spriteRenderer.sprite = trapPlantStage1Sprite;
                else if (defaultNormalSprite != null)
                    spriteRenderer.sprite = defaultNormalSprite;
            }
            else if (daysPlanted < daysToMature)
            {
                if (trapPlantStage2Sprite != null)
                    spriteRenderer.sprite = trapPlantStage2Sprite;
                else if (trapPlantStage1Sprite != null)
                    spriteRenderer.sprite = trapPlantStage1Sprite;
            }
            else
            {
                if (trapPlantStage3Sprite != null)
                    spriteRenderer.sprite = trapPlantStage3Sprite;
                else if (defaultNormalSprite != null)
                    spriteRenderer.sprite = defaultNormalSprite;
            }
        }
    }

    public void Harvest()
    {
        if (daysPlanted >= daysToMature)
        {
            AudioManager.Instance?.PlayHarvestCrop();
            if (GameManager.Instance != null)
            {
                if (cropType == CropType.Normal)
                {
                    GameManager.Instance.trapCount++; // Memberikan item jebakan
                    GameManager.Instance.UnlockChronosRoot(); // Membuka benih Chronos Root untuk mimpi berikutnya
                    GameModeManager.AddChallengeScore(50);
                    Debug.Log("Tanaman dipanen! Kamu mendapatkan 1 Jebakan. Total Jebakan: " + GameManager.Instance.trapCount);
                    NotificationUI.Show($"Harvested Trap Plant! +1 Trap (Total: {GameManager.Instance.trapCount})", NotificationUI.NotificationType.Success);
                }
                else if (cropType == CropType.ChronosRoot)
                {
                    GameManager.Instance.timeItemCount++; // Memberikan item Time Seed (Pause 15 detik)
                    GameModeManager.AddChallengeScore(150);
                    Debug.Log("Chronos Root dipanen! Kamu mendapatkan 1 Time Seed (Tekan Q/F untuk Pause 15 detik). Total Time Seed: " + GameManager.Instance.timeItemCount);
                    NotificationUI.Show($"Harvested Chronos Root! +1 Time Seed (Total: {GameManager.Instance.timeItemCount})", NotificationUI.NotificationType.Chronos);
                }
            }
            gameObject.SetActive(false);
            Destroy(gameObject);
            SaveManager.SaveGame();
        }
    }
}
