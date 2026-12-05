using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class InventoryUI : MonoBehaviour
{
    [Header("Pengaturan Ukuran UI (1.5x = 120x120)")]
    public float uiScaleMultiplier = 1.5f;

    [Header("Sprite Box UI")]
    public Sprite seedBoxSprite;   // Assets/UI/item-box-pressed-16x16
    public Sprite usableBoxSprite; // Assets/UI/item-box-selected-16x16

    [Header("Sprite Ikon Item")]
    public Sprite normalSeedIcon;  // 1: Benih tanaman biasa (Trap plant seed)
    public Sprite chronosSeedIcon; // 2: Benih Chronos Root
    public Sprite trapIcon;        // E: Item Trap
    public Sprite timeSeedIcon;    // Q: Item Time Seed / Hourglass (Pause time)

    [Header("Referensi Slot UI (Otomatis dibuat/dihubungkan)")]
    public Image slotQBox;
    public Image slotQIcon;
    public Text slotQCountText;

    public Image slot1Box;
    public Image slot1Icon;
    public Text slot1CountText;

    public Image slot2Box;
    public Image slot2Icon;
    public Text slot2CountText;

    public Image slotEBox;
    public Image slotEIcon;
    public Text slotECountText;

    private PlayerInteraction playerInteraction;
    private Text modeStatusHudText;

    private void OnEnable()
    {
        KeybindManager.OnKeybindsChanged += RefreshKeybindLabels;
        EnsureUIInitialized();
        RefreshKeybindLabels();
        RefreshUI();
    }

    private void OnDisable()
    {
        KeybindManager.OnKeybindsChanged -= RefreshKeybindLabels;
    }

    private void Start()
    {
        EnsureUIInitialized();
        RefreshKeybindLabels();
        RefreshUI();
    }

    public void RefreshKeybindLabels()
    {
        SetSlotKeyLabel(slotQBox, KeybindManager.GetDisplayName(KeybindManager.GetKey(KeybindManager.GameAction.UseTimeSeed)));
        SetSlotKeyLabel(slot1Box, KeybindManager.GetDisplayName(KeybindManager.GetKey(KeybindManager.GameAction.SelectNormalSeed)));
        SetSlotKeyLabel(slot2Box, KeybindManager.GetDisplayName(KeybindManager.GetKey(KeybindManager.GameAction.SelectChronosSeed)));
        SetSlotKeyLabel(slotEBox, KeybindManager.GetDisplayName(KeybindManager.GetKey(KeybindManager.GameAction.Interact)));
    }

    private void SetSlotKeyLabel(Image boxImage, string label)
    {
        if (boxImage == null) return;
        Transform keyTransform = boxImage.rectTransform.Find("KeyText");
        if (keyTransform != null)
        {
            Text keyText = keyTransform.GetComponent<Text>();
            if (keyText != null) keyText.text = label;
        }
    }

    private void Update()
    {
        RefreshUI();
    }

    private void EnsureUIInitialized()
    {
        if (playerInteraction == null)
        {
            playerInteraction = FindFirstObjectByType<PlayerInteraction>();
        }

        if (slot1Box == null || slot2Box == null || slotQBox == null || slotEBox == null)
        {
            if (!TryBindExistingUI())
            {
                BuildDefaultUI();
            }
        }

        ApplyLayoutScale();
        ApplySprites();
        ApplyPixelifyFont();
        EnsureModeHudExists();
    }

    private void ApplyPixelifyFont()
    {
        Font pixelFont = UIFontProvider.GetFont(true);
        if (pixelFont == null) return;

        ApplyFontToSlot(slotQBox, slotQCountText, pixelFont);
        ApplyFontToSlot(slot1Box, slot1CountText, pixelFont);
        ApplyFontToSlot(slot2Box, slot2CountText, pixelFont);
        ApplyFontToSlot(slotEBox, slotECountText, pixelFont);
    }

    private void ApplyFontToSlot(Image boxImage, Text countText, Font font)
    {
        if (boxImage != null)
        {
            Transform keyTransform = boxImage.rectTransform.Find("KeyText");
            if (keyTransform != null)
            {
                Text keyText = keyTransform.GetComponent<Text>();
                if (keyText != null) keyText.font = font;
            }
        }
        if (countText != null)
        {
            countText.font = font;
        }
    }

    private void EnsureModeHudExists()
    {
        if (!Application.isPlaying) return;
        Transform canvasTransform = transform.Find("InventoryCanvas");
        if (canvasTransform == null) return;

        Transform existing = canvasTransform.Find("ModeStatusBanner");
        if (existing != null)
        {
            modeStatusHudText = existing.GetComponentInChildren<Text>();
            return;
        }

        GameObject bannerObj = new GameObject("ModeStatusBanner");
        bannerObj.transform.SetParent(canvasTransform, false);

        RectTransform bannerRect = bannerObj.AddComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.5f, 1f);
        bannerRect.anchorMax = new Vector2(0.5f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = new Vector2(0f, -18f);
        bannerRect.sizeDelta = new Vector2(620f, 40f);

        Image bg = bannerObj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.12f, 0.14f, 0.78f);
        bg.raycastTarget = false;

        Outline border = bannerObj.AddComponent<Outline>();
        border.effectColor = GameModeManager.IsChallengeMode
            ? new Color(0.68f, 0.50f, 0.36f, 0.9f)
            : new Color(0.36f, 0.50f, 0.52f, 0.85f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject txtObj = new GameObject("StatusText");
        txtObj.transform.SetParent(bannerObj.transform, false);
        RectTransform txtRect = txtObj.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(12f, 2f);
        txtRect.offsetMax = new Vector2(-12f, -2f);

        modeStatusHudText = txtObj.AddComponent<Text>();
        modeStatusHudText.font = UIFontProvider.GetFont(true);
        modeStatusHudText.fontSize = 21;
        modeStatusHudText.alignment = TextAnchor.MiddleCenter;
        modeStatusHudText.color = new Color(0.92f, 0.91f, 0.85f, 1f);
        modeStatusHudText.raycastTarget = false;

        Outline txtOutline = txtObj.AddComponent<Outline>();
        txtOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        txtOutline.effectDistance = new Vector2(1.2f, -1.2f);
    }

    private bool TryBindExistingUI()
    {
        Transform canvasTransform = transform.Find("InventoryCanvas");
        if (canvasTransform == null) return false;

        Transform barTransform = canvasTransform.Find("InventoryBar");
        if (barTransform == null) return false;

        BindSlot(barTransform.Find("Slot_Q_TimeSeed"), out slotQBox, out slotQIcon, out slotQCountText);
        BindSlot(barTransform.Find("Slot_1_NormalSeed"), out slot1Box, out slot1Icon, out slot1CountText);
        BindSlot(barTransform.Find("Slot_2_ChronosSeed"), out slot2Box, out slot2Icon, out slot2CountText);
        BindSlot(barTransform.Find("Slot_E_Trap"), out slotEBox, out slotEIcon, out slotECountText);

        return slotQBox != null && slot1Box != null && slot2Box != null && slotEBox != null;
    }

    private void BindSlot(Transform slotTransform, out Image boxImage, out Image iconImage, out Text countText)
    {
        boxImage = null;
        iconImage = null;
        countText = null;

        if (slotTransform == null) return;

        boxImage = slotTransform.GetComponent<Image>();
        Transform iconTransform = slotTransform.Find("Icon");
        if (iconTransform != null) iconImage = iconTransform.GetComponent<Image>();

        Transform countTransform = slotTransform.Find("CountText");
        if (countTransform != null) countText = countTransform.GetComponent<Text>();
    }

    private void ApplyLayoutScale()
    {
        float s = Mathf.Max(0.5f, uiScaleMultiplier);

        Transform canvasTransform = transform.Find("InventoryCanvas");
        if (canvasTransform != null)
        {
            Transform barTransform = canvasTransform.Find("InventoryBar");
            if (barTransform != null)
            {
                RectTransform barRect = barTransform.GetComponent<RectTransform>();
                if (barRect != null)
                {
                    barRect.sizeDelta = new Vector2(420f * s, 90f * s);
                }
            }
        }

        UpdateSlotDimensions(slotQBox, slotQIcon, slotQCountText, new Vector2(-156f * s, 45f * s), s);
        UpdateSlotDimensions(slot1Box, slot1Icon, slot1CountText, new Vector2(-48f * s, 45f * s), s);
        UpdateSlotDimensions(slot2Box, slot2Icon, slot2CountText, new Vector2(48f * s, 45f * s), s);
        UpdateSlotDimensions(slotEBox, slotEIcon, slotECountText, new Vector2(156f * s, 45f * s), s);
    }

    private void UpdateSlotDimensions(Image boxImage, Image iconImage, Text countText, Vector2 anchoredPos, float s)
    {
        if (boxImage == null) return;

        RectTransform slotRect = boxImage.rectTransform;
        slotRect.anchoredPosition = anchoredPos;
        slotRect.sizeDelta = new Vector2(80f * s, 80f * s);

        if (iconImage != null)
        {
            iconImage.rectTransform.sizeDelta = new Vector2(50f * s, 50f * s);
        }

        int scaledFontSize = Mathf.RoundToInt(18f * s);

        Transform keyTransform = slotRect.Find("KeyText");
        if (keyTransform != null)
        {
            RectTransform keyRect = keyTransform.GetComponent<RectTransform>();
            if (keyRect != null)
            {
                keyRect.anchoredPosition = new Vector2(6f * s, -4f * s);
                keyRect.sizeDelta = new Vector2(36f * s, 28f * s);
            }
            Text keyText = keyTransform.GetComponent<Text>();
            if (keyText != null)
            {
                keyText.fontSize = scaledFontSize;
            }
        }

        if (countText != null)
        {
            RectTransform countRect = countText.rectTransform;
            countRect.anchoredPosition = new Vector2(-6f * s, 4f * s);
            countRect.sizeDelta = new Vector2(48f * s, 28f * s);
            countText.fontSize = scaledFontSize;
        }
    }

    private void ApplySprites()
    {
        if (slotQBox != null && usableBoxSprite != null) slotQBox.sprite = usableBoxSprite;
        if (slotEBox != null && usableBoxSprite != null) slotEBox.sprite = usableBoxSprite;
        if (slot1Box != null && seedBoxSprite != null) slot1Box.sprite = seedBoxSprite;
        if (slot2Box != null && seedBoxSprite != null) slot2Box.sprite = seedBoxSprite;

        if (slotQIcon != null && timeSeedIcon != null) slotQIcon.sprite = timeSeedIcon;
        if (slot1Icon != null && normalSeedIcon != null) slot1Icon.sprite = normalSeedIcon;
        if (slot2Icon != null && chronosSeedIcon != null) slot2Icon.sprite = chronosSeedIcon;
        if (slotEIcon != null && trapIcon != null) slotEIcon.sprite = trapIcon;
    }

    private void RefreshUI()
    {
        if (playerInteraction == null)
        {
            playerInteraction = FindFirstObjectByType<PlayerInteraction>();
        }

        GameManager gm = GameManager.Instance != null ? GameManager.Instance : FindFirstObjectByType<GameManager>();
        if (gm == null) return;

        int timeCount = gm.timeItemCount;
        int normalSeedCount = gm.seedCount;
        int chronosSeedCount = gm.chronosSeedCount;
        int trapCount = gm.trapCount;

        // Perbarui teks jumlah item
        if (slotQCountText != null) slotQCountText.text = timeCount.ToString();
        if (slot1CountText != null) slot1CountText.text = normalSeedCount.ToString();
        if (slot2CountText != null) slot2CountText.text = chronosSeedCount.ToString();
        if (slotECountText != null) slotECountText.text = trapCount.ToString();

        // Transparansi ikon saat stok 0 vs ada stok
        UpdateIconAlpha(slotQIcon, timeCount > 0);
        UpdateIconAlpha(slot1Icon, normalSeedCount > 0);
        UpdateIconAlpha(slot2Icon, chronosSeedCount > 0);
        UpdateIconAlpha(slotEIcon, trapCount > 0);

        // Highlight slot benih yang sedang dipilih (1 atau 2)
        Crop.CropType activeSeed = playerInteraction != null
            ? playerInteraction.selectedSeedType
            : Crop.CropType.Normal;

        UpdateSeedSelectionVisual(slot1Box, activeSeed == Crop.CropType.Normal);
        UpdateSeedSelectionVisual(slot2Box, activeSeed == Crop.CropType.ChronosRoot);

        if (modeStatusHudText != null && TimeManager.Instance != null)
        {
            int day = TimeManager.Instance.currentDay;
            string phaseName = GetPhaseLabel(TimeManager.Instance.currentTime);
            if (GameModeManager.IsChallengeMode)
            {
                string tier = GameModeManager.GetChallengeThreatLabel();
                modeStatusHudText.text = $"CHALLENGE [{tier}]  •  DAY {day} ({phaseName})  •  SCORE {GameModeManager.ChallengeScore}  •  BEST {GameModeManager.ChallengeHighScore}";
            }
            else
            {
                modeStatusHudText.text = $"CASUAL  •  DAY {day}  •  {phaseName}";
            }
        }
    }

    private string GetPhaseLabel(TimeManager.TimeOfDay phase)
    {
        switch (phase)
        {
            case TimeManager.TimeOfDay.Pagi: return "Morning";
            case TimeManager.TimeOfDay.Siang: return "Day";
            case TimeManager.TimeOfDay.Sore: return "Afternoon";
            case TimeManager.TimeOfDay.Malam: return "Night";
            default: return phase.ToString();
        }
    }

    private void UpdateIconAlpha(Image icon, bool hasStock)
    {
        if (icon == null) return;
        Color c = icon.color;
        c.a = hasStock ? 1f : 0.35f;
        icon.color = c;
    }

    private void UpdateSeedSelectionVisual(Image box, bool isSelected)
    {
        if (box == null) return;
        box.color = isSelected ? Color.white : new Color(0.7f, 0.7f, 0.7f, 0.9f);
        box.rectTransform.localScale = isSelected ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
    }

    [ContextMenu("Rebuild Inventory UI")]
    public void BuildDefaultUI()
    {
        float s = Mathf.Max(0.5f, uiScaleMultiplier);

        Transform existingCanvas = transform.Find("InventoryCanvas");
        if (existingCanvas != null)
        {
            if (Application.isPlaying) Destroy(existingCanvas.gameObject);
            else DestroyImmediate(existingCanvas.gameObject);
        }

        GameObject canvasObj = new GameObject("InventoryCanvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject barObj = new GameObject("InventoryBar");
        barObj.transform.SetParent(canvas.transform, false);
        RectTransform barRect = barObj.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.5f, 0f);
        barRect.anchorMax = new Vector2(0.5f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.anchoredPosition = new Vector2(0f, 24f);
        barRect.sizeDelta = new Vector2(420f * s, 90f * s);

        Font defaultFont = UIFontProvider.GetFont(true);

        // Urutan kiri ke kanan di bagian bawah layar (1.5x lebih besar):
        // [Q: Time Seed]   [1: Trap Plant Seed] [2: Chronos Root Seed]   [E: Trap]
        CreateSlot(barRect, "Slot_Q_TimeSeed", "Q", new Vector2(-156f * s, 45f * s), s, usableBoxSprite, timeSeedIcon, defaultFont, out slotQBox, out slotQIcon, out slotQCountText);
        CreateSlot(barRect, "Slot_1_NormalSeed", "1", new Vector2(-48f * s, 45f * s), s, seedBoxSprite, normalSeedIcon, defaultFont, out slot1Box, out slot1Icon, out slot1CountText);
        CreateSlot(barRect, "Slot_2_ChronosSeed", "2", new Vector2(48f * s, 45f * s), s, seedBoxSprite, chronosSeedIcon, defaultFont, out slot2Box, out slot2Icon, out slot2CountText);
        CreateSlot(barRect, "Slot_E_Trap", "E", new Vector2(156f * s, 45f * s), s, usableBoxSprite, trapIcon, defaultFont, out slotEBox, out slotEIcon, out slotECountText);
    }

    private void CreateSlot(
        RectTransform parent,
        string slotName,
        string keyLabel,
        Vector2 anchoredPos,
        float s,
        Sprite boxSprite,
        Sprite itemIconSprite,
        Font font,
        out Image boxImage,
        out Image iconImage,
        out Text countText)
    {
        GameObject slotObj = new GameObject(slotName);
        slotObj.transform.SetParent(parent, false);
        RectTransform slotRect = slotObj.AddComponent<RectTransform>();
        slotRect.anchorMin = new Vector2(0.5f, 0f);
        slotRect.anchorMax = new Vector2(0.5f, 0f);
        slotRect.pivot = new Vector2(0.5f, 0.5f);
        slotRect.anchoredPosition = anchoredPos;
        slotRect.sizeDelta = new Vector2(80f * s, 80f * s);

        boxImage = slotObj.AddComponent<Image>();
        boxImage.sprite = boxSprite;
        boxImage.type = Image.Type.Simple;

        // Ikon item di tengah box
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(slotRect, false);
        RectTransform iconRect = iconObj.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(50f * s, 50f * s);

        iconImage = iconObj.AddComponent<Image>();
        iconImage.sprite = itemIconSprite;
        iconImage.preserveAspect = true;

        int scaledFontSize = Mathf.RoundToInt(18f * s);

        // Label Tombol (Q, 1, 2, E) di pojok kiri atas
        GameObject keyObj = new GameObject("KeyText");
        keyObj.transform.SetParent(slotRect, false);
        RectTransform keyRect = keyObj.AddComponent<RectTransform>();
        keyRect.anchorMin = new Vector2(0f, 1f);
        keyRect.anchorMax = new Vector2(0f, 1f);
        keyRect.pivot = new Vector2(0f, 1f);
        keyRect.anchoredPosition = new Vector2(6f * s, -4f * s);
        keyRect.sizeDelta = new Vector2(36f * s, 28f * s);

        Text keyText = keyObj.AddComponent<Text>();
        keyText.font = font;
        keyText.text = keyLabel;
        keyText.fontSize = scaledFontSize;
        keyText.fontStyle = FontStyle.Bold;
        keyText.alignment = TextAnchor.UpperLeft;
        keyText.color = new Color(0.95f, 0.95f, 0.85f, 1f);
        Outline keyOutline = keyObj.AddComponent<Outline>();
        keyOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        keyOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // Label Jumlah Item di pojok kanan bawah
        GameObject countObj = new GameObject("CountText");
        countObj.transform.SetParent(slotRect, false);
        RectTransform countRect = countObj.AddComponent<RectTransform>();
        countRect.anchorMin = new Vector2(1f, 0f);
        countRect.anchorMax = new Vector2(1f, 0f);
        countRect.pivot = new Vector2(1f, 0f);
        countRect.anchoredPosition = new Vector2(-6f * s, 4f * s);
        countRect.sizeDelta = new Vector2(48f * s, 28f * s);

        countText = countObj.AddComponent<Text>();
        countText.font = font;
        countText.text = "0";
        countText.fontSize = scaledFontSize;
        countText.fontStyle = FontStyle.Bold;
        countText.alignment = TextAnchor.LowerRight;
        countText.color = Color.white;
        Outline countOutline = countObj.AddComponent<Outline>();
        countOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        countOutline.effectDistance = new Vector2(1.5f, -1.5f);
    }
}
