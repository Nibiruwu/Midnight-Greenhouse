using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerInteraction : MonoBehaviour
{
    public Transform interactionPoint;
    public float interactionRadius = 0.3f;
    public LayerMask interactableLayer;
    
    [Header("Prefabs")]
    public GameObject cropPrefab;
    public GameObject trapPrefab;

    [Header("Referensi Environment")]
    public Tilemap groundTilemap;    // Untuk area pasang jebakan
    public Tilemap farmlandTilemap;  // Untuk area tanam benih

    [Header("Pilihan Benih Aktif")]
    public Crop.CropType selectedSeedType = Crop.CropType.Normal;

    private Animator anim;

    private void Start()
    {
        anim = GetComponent<Animator>();
        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
        }

        // Pusatkan titik interaksi tepat pada posisi pemain (bukan mengikuti arah hadap)
        if (interactionPoint != null)
        {
            interactionPoint.localPosition = new Vector3(0f, -0.1f, 0f);
        }
    }

    private void Update()
    {
        if (PauseMenuUI.IsPaused) return;

        // Pilih Benih Biasa (Default: 1)
        if (KeybindManager.GetKeyDown(KeybindManager.GameAction.SelectNormalSeed))
        {
            SelectSeedType(Crop.CropType.Normal);
        }
        // Pilih Benih Chronos Root (Default: 2)
        else if (KeybindManager.GetKeyDown(KeybindManager.GameAction.SelectChronosSeed))
        {
            SelectSeedType(Crop.CropType.ChronosRoot);
        }
        // Ganti / Toggle jenis benih (Default: Tab)
        else if (KeybindManager.GetKeyDown(KeybindManager.GameAction.ToggleSeed))
        {
            Crop.CropType nextType = selectedSeedType == Crop.CropType.Normal
                ? Crop.CropType.ChronosRoot
                : Crop.CropType.Normal;
            SelectSeedType(nextType);
        }

        // Gunakan Time Seed untuk Pause waktu 15 detik (Default: Q, atau F)
        if (KeybindManager.GetKeyDown(KeybindManager.GameAction.UseTimeSeed) || Input.GetKeyDown(KeyCode.F))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.UseTimeItem();
            }
        }

        // Interaksi utama: Tidur / Panen / Tanam Benih / Pasang Jebakan (Default: E, atau Space)
        if (KeybindManager.GetKeyDown(KeybindManager.GameAction.Interact) || Input.GetKeyDown(KeyCode.Space))
        {
            Interact();
        }
    }

    private void SelectSeedType(Crop.CropType type)
    {
        selectedSeedType = type;
        AudioManager.Instance?.PlayUIInteraction();
        if (GameManager.Instance != null)
        {
            string seedName = type == Crop.CropType.ChronosRoot ? "Chronos Root Seed" : "Trap Plant Seed";
            int stock = GameManager.Instance.GetSeedCount(type);
            Debug.Log($"Memilih {seedName}. Stok saat ini: {stock}");
            NotificationUI.Show($"Selected {seedName} (Stock: {stock})", NotificationUI.NotificationType.Info);
        }
    }

    private void TriggerInteractAnimation()
    {
        if (anim != null)
        {
            anim.SetTrigger("Interact");
        }
    }

    private void Interact()
    {
        Vector3 interactPos = interactionPoint != null ? interactionPoint.position : transform.position;
        float effectiveRadius = Mathf.Max(interactionRadius, 0.45f);
        Collider2D[] hits = Physics2D.OverlapCircleAll(interactPos, effectiveRadius, interactableLayer);

        if (hits != null && hits.Length > 0)
        {
            // 1. Interaksi dengan Bed Trigger untuk tidur
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].gameObject.name == "Bed Trigger")
                {
                    if (TimeManager.Instance.currentTime == TimeManager.TimeOfDay.Sore ||
                        TimeManager.Instance.currentTime == TimeManager.TimeOfDay.Malam)
                    {
                        TriggerInteractAnimation();
                        GameManager.Instance.Sleep();
                    }
                    else
                    {
                        Debug.Log("Belum waktunya tidur! Tunggu sampai sore atau malam tiba.");
                        NotificationUI.Show("You can only sleep in the Afternoon or Night!", NotificationUI.NotificationType.Warning);
                    }
                    return;
                }
            }

            // 2. Interaksi dengan Tanaman (Hanya Panen)
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                Crop crop = hits[i].GetComponent<Crop>();
                if (crop != null)
                {
                    if (crop.daysPlanted >= crop.daysToMature)
                    {
                        TriggerInteractAnimation();
                        crop.Harvest();
                    }
                    else
                    {
                        if (crop.cropType == Crop.CropType.ChronosRoot)
                        {
                            Debug.Log("Chronos Root belum siap dipanen! Biarkan dirimu tertangkap musuh agar waktu berputar mundur.");
                            NotificationUI.Show("Chronos Root needs time rewind to mature!", NotificationUI.NotificationType.Chronos);
                        }
                        else
                        {
                            Debug.Log("Tanaman ini belum siap dipanen.");
                            NotificationUI.Show($"Trap Plant is still growing ({crop.daysPlanted}/{crop.daysToMature} days).", NotificationUI.NotificationType.Warning);
                        }
                    }
                    return;
                }
            }
        }
        else
        {
            // 3. Menanam Benih atau Memasang Jebakan tepat pada posisi pemain
            Vector3Int cellPosFarmland = farmlandTilemap.WorldToCell(interactPos);
            Vector3Int cellPosGround = groundTilemap.WorldToCell(interactPos);

            TileBase farmlandTile = farmlandTilemap.GetTile(cellPosFarmland);
            TileBase groundTile = groundTilemap.GetTile(cellPosGround);

            // Cek prioritas pertama: Apakah titik interaksi berada di atas tile Farmland?
            if (farmlandTile != null)
            {
                if (GameManager.Instance.GetSeedCount(selectedSeedType) > 0)
                {
                    PlantSeed(cellPosFarmland, farmlandTilemap, selectedSeedType);
                }
                else
                {
                    string seedName = selectedSeedType == Crop.CropType.ChronosRoot ? "Chronos Root Seed" : "Trap Plant Seed";
                    Debug.Log($"Tidak ada {seedName} untuk ditanam!");
                    NotificationUI.Show($"No {seedName} left!", NotificationUI.NotificationType.Warning);
                }
            }
            // Cek prioritas kedua: Jika bukan Farmland, apakah ada tile Ground (tanah biasa)?
            else if (groundTile != null)
            {
                if (GameManager.Instance.trapCount > 0)
                {
                    PlaceTrap(cellPosGround, groundTilemap);
                }
                else
                {
                    Debug.Log("Tidak ada jebakan untuk dipasang.");
                    NotificationUI.Show("No Traps left to place!", NotificationUI.NotificationType.Warning);
                }
            }
            else
            {
                Debug.Log("Area di luar batas valid!");
            }
        }
    }

    private void PlantSeed(Vector3Int cellPosition, Tilemap targetTilemap, Crop.CropType seedType)
    {
        if (!GameManager.Instance.ConsumeSeed(seedType)) return;

        TriggerInteractAnimation();
        AudioManager.Instance?.PlayPlantSeed();

        Vector3 spawnPosition = targetTilemap.GetCellCenterWorld(cellPosition);
        GameObject newCrop = Instantiate(cropPrefab, spawnPosition, Quaternion.identity);
        newCrop.layer = LayerMask.NameToLayer("Interactable");

        Crop cropScript = newCrop.GetComponent<Crop>();
        if (cropScript != null)
        {
            cropScript.cropType = seedType;
            cropScript.UpdateVisual();
        }

        string seedName = seedType == Crop.CropType.ChronosRoot ? "Chronos Root" : "Trap Plant";
        int remaining = GameManager.Instance.GetSeedCount(seedType);
        Debug.Log($"{seedName} berhasil ditanam! Sisa stok: {remaining}");
        NotificationUI.Show($"Planted {seedName}! ({remaining} left)", NotificationUI.NotificationType.Success);
        SaveManager.SaveGame();
    }

    private void PlaceTrap(Vector3Int cellPosition, Tilemap targetTilemap)
    {
        GameManager.Instance.trapCount--;
        TriggerInteractAnimation();
        AudioManager.Instance?.PlayPlantSeed();

        Vector3 spawnPosition = targetTilemap.GetCellCenterWorld(cellPosition);
        GameObject newTrap = Instantiate(trapPrefab, spawnPosition, Quaternion.identity);
        newTrap.layer = LayerMask.NameToLayer("Interactable");

        if (newTrap.GetComponent<Trap>() == null)
        {
            newTrap.AddComponent<Trap>();
        }

        Debug.Log("Jebakan berhasil dipasang! (Akan kadaluarsa dalam 1 hari)");
        NotificationUI.Show($"Trap placed! ({GameManager.Instance.trapCount} left, expires tomorrow)", NotificationUI.NotificationType.Success);
        SaveManager.SaveGame();
    }

    private void OnDrawGizmosSelected()
    {
        if (interactionPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(interactionPoint.position, interactionRadius);
        }
    }
}
