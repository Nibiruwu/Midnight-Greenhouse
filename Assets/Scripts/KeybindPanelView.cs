using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class KeybindUISprites
{
    [Header("Keybind UI Sprites (Assets/UI/Keybind)")]
    public Sprite containerSprite;
    public Sprite slotNormalSprite;
    public Sprite slotHoverSprite;
    public Sprite slotActiveSprite;
    public Sprite resetNormalSprite;
    public Sprite resetHoverSprite;
    public Sprite resetPressedSprite;
    public Sprite backNormalSprite;
    public Sprite backHoverSprite;
    public Sprite backPressedSprite;
}

public class KeybindPanelView
{
    private const float NativeWidth = 288f;
    private const float NativeHeight = 256f;
    private const float PanelScale = 3.25f;

    // Exact pixel coordinates inside keybind_menu_container_288x256.png
    private const float SlotLeftPx = 216f;
    private const float SlotFirstTopPx = 45f;
    private const float SlotRowStepPx = 16f;
    private const float SlotWidthPx = 52f;
    private const float SlotHeightPx = 14f;

    private const float ResetLeftPx = 40f;
    private const float BackLeftPx = 152f;
    private const float FooterTopPx = 215f;
    private const float FooterWidthPx = 96f;
    private const float FooterHeightPx = 28f;

    public GameObject RootObject { get; private set; }
    public bool IsWaitingForKey { get; private set; }
    public bool IsVisible => RootObject != null && RootObject.activeSelf;

    private readonly KeybindUISprites sprites;
    private readonly Action onBackCallback;
    private readonly Dictionary<KeybindManager.GameAction, Text> slotTexts = new Dictionary<KeybindManager.GameAction, Text>();
    private readonly Dictionary<KeybindManager.GameAction, Image> slotImages = new Dictionary<KeybindManager.GameAction, Image>();
    private Text statusText;
    private KeybindManager.GameAction pendingRebindAction;

    public KeybindPanelView(Transform parent, KeybindUISprites sprites, Action onBackCallback)
    {
        this.sprites = sprites;
        this.onBackCallback = onBackCallback;
        Build(parent);
    }

    public void Show()
    {
        IsWaitingForKey = false;
        RefreshLabels();
        if (statusText != null)
        {
            statusText.text = "Click a key slot to rebind  •  ESC to cancel";
        }
        if (RootObject != null) RootObject.SetActive(true);
    }

    public void Hide()
    {
        IsWaitingForKey = false;
        RefreshLabels();
        if (RootObject != null) RootObject.SetActive(false);
    }

    public bool TickRebindListener()
    {
        if (!IsWaitingForKey) return false;
        if (!Input.anyKeyDown) return true;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            IsWaitingForKey = false;
            AudioManager.Instance?.PlayUIInteraction();
            RefreshLabels();
            if (statusText != null)
            {
                statusText.text = "Rebinding cancelled.";
            }
            return true;
        }

        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
        {
            return true;
        }

        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            if (key == KeyCode.None || key == KeyCode.Escape) continue;
            if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6) continue;

            if (Input.GetKeyDown(key))
            {
                KeybindManager.SetKey(pendingRebindAction, key);
                IsWaitingForKey = false;
                AudioManager.Instance?.PlayUIInteraction();
                RefreshLabels();
                if (statusText != null)
                {
                    statusText.text = $"{KeybindManager.GetActionLabel(pendingRebindAction)} bound to [ {KeybindManager.GetDisplayName(key)} ]";
                }
                return true;
            }
        }

        return true;
    }

    private void StartRebinding(KeybindManager.GameAction action)
    {
        AudioManager.Instance?.PlayUIInteraction();
        IsWaitingForKey = true;
        pendingRebindAction = action;
        RefreshLabels();

        if (slotTexts.TryGetValue(action, out Text txt) && txt != null)
        {
            txt.text = "...";
        }
        if (slotImages.TryGetValue(action, out Image img) && img != null && sprites != null && sprites.slotActiveSprite != null)
        {
            img.sprite = sprites.slotActiveSprite;
        }
        if (statusText != null)
        {
            statusText.text = $"Press a new key for '{KeybindManager.GetActionLabel(action)}' (ESC to cancel)...";
        }
    }

    private void ResetDefaults()
    {
        AudioManager.Instance?.PlayUIInteraction();
        IsWaitingForKey = false;
        KeybindManager.ResetToDefaults();
        RefreshLabels();
        if (statusText != null)
        {
            statusText.text = "Keybinds reset to defaults.";
        }
    }

    private void HandleBack()
    {
        AudioManager.Instance?.PlayUIInteraction();
        Hide();
        onBackCallback?.Invoke();
    }

    public void RefreshLabels()
    {
        foreach (KeyValuePair<KeybindManager.GameAction, Text> pair in slotTexts)
        {
            if (pair.Value != null)
            {
                pair.Value.text = KeybindManager.GetDisplayName(KeybindManager.GetKey(pair.Key));
            }
            if (slotImages.TryGetValue(pair.Key, out Image img) && img != null && sprites != null && sprites.slotNormalSprite != null)
            {
                img.sprite = sprites.slotNormalSprite;
            }
        }
    }

    private void Build(Transform parent)
    {
        Font boldFont = UIFontProvider.GetFont(true);
        Font regularFont = UIFontProvider.GetFont(false);

        RootObject = new GameObject("KeybindsPanel");
        RootObject.transform.SetParent(parent, false);

        RectTransform panelRect = RootObject.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(0f, 16f);
        panelRect.sizeDelta = new Vector2(NativeWidth * PanelScale, NativeHeight * PanelScale);

        Image panelImg = RootObject.AddComponent<Image>();
        bool hasArt = sprites != null && sprites.containerSprite != null;
        if (hasArt)
        {
            panelImg.sprite = sprites.containerSprite;
            panelImg.preserveAspect = true;
            panelImg.color = Color.white;
        }
        else
        {
            panelImg.color = new Color(0.07f, 0.11f, 0.13f, 0.96f);
        }

        // 10 keybind slots snapped pixel-perfectly over keybind_menu_container_288x256
        Array actions = Enum.GetValues(typeof(KeybindManager.GameAction));
        slotTexts.Clear();
        slotImages.Clear();

        for (int i = 0; i < actions.Length; i++)
        {
            KeybindManager.GameAction action = (KeybindManager.GameAction)actions.GetValue(i);
            float topPx = SlotFirstTopPx + i * SlotRowStepPx;

            // If fallback (no container art), render text label on the left
            if (!hasArt)
            {
                CreateFallbackLabel(RootObject.transform, action, topPx, regularFont);
            }

            CreateKeySlotButton(RootObject.transform, action, topPx, boldFont);
        }

        // Footer buttons: RESET (left) and BACK (right)
        CreateFooterButton(
            RootObject.transform,
            "ResetButton",
            "RESET",
            ResetLeftPx,
            FooterTopPx,
            sprites != null ? sprites.resetNormalSprite : null,
            sprites != null ? sprites.resetHoverSprite : null,
            sprites != null ? sprites.resetPressedSprite : null,
            boldFont,
            ResetDefaults
        );

        CreateFooterButton(
            RootObject.transform,
            "BackButton",
            "BACK",
            BackLeftPx,
            FooterTopPx,
            sprites != null ? sprites.backNormalSprite : null,
            sprites != null ? sprites.backHoverSprite : null,
            sprites != null ? sprites.backPressedSprite : null,
            boldFont,
            HandleBack
        );

        // Status hint cleanly positioned right below the ornate frame
        GameObject statusObj = new GameObject("StatusText");
        statusObj.transform.SetParent(RootObject.transform, false);
        RectTransform statusRect = statusObj.AddComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 0f);
        statusRect.anchorMax = new Vector2(0.5f, 0f);
        statusRect.pivot = new Vector2(0.5f, 1f);
        statusRect.anchoredPosition = new Vector2(0f, -12f);
        statusRect.sizeDelta = new Vector2(920f, 40f);

        statusText = statusObj.AddComponent<Text>();
        statusText.font = regularFont;
        statusText.text = "Click a key slot to rebind  •  ESC to cancel";
        statusText.fontSize = 22;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = new Color(0.86f, 0.85f, 0.78f, 1f);
        Outline statusOutline = statusObj.AddComponent<Outline>();
        statusOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        statusOutline.effectDistance = new Vector2(1.5f, -1.5f);

        RootObject.SetActive(false);
    }

    private void CreateFallbackLabel(Transform parent, KeybindManager.GameAction action, float topPx, Font font)
    {
        GameObject lblObj = new GameObject("Label_" + action);
        lblObj.transform.SetParent(parent, false);
        RectTransform rect = lblObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(24f * PanelScale, -(topPx + SlotHeightPx * 0.5f) * PanelScale);
        rect.sizeDelta = new Vector2(180f * PanelScale, SlotHeightPx * PanelScale);

        Text txt = lblObj.AddComponent<Text>();
        txt.font = font;
        txt.text = KeybindManager.GetActionLabel(action);
        txt.fontSize = 22;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.color = new Color(0.92f, 0.94f, 0.92f, 1f);
    }

    private void CreateKeySlotButton(Transform parent, KeybindManager.GameAction action, float topPx, Font font)
    {
        GameObject btnObj = new GameObject("KeySlot_" + action);
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(
            (SlotLeftPx + SlotWidthPx * 0.5f) * PanelScale,
            -(topPx + SlotHeightPx * 0.5f) * PanelScale
        );
        rect.sizeDelta = new Vector2(SlotWidthPx * PanelScale, SlotHeightPx * PanelScale);

        Image img = btnObj.AddComponent<Image>();
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        if (sprites != null && sprites.slotNormalSprite != null)
        {
            img.sprite = sprites.slotNormalSprite;
            img.preserveAspect = false;
            img.color = Color.white;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = sprites.slotHoverSprite != null ? sprites.slotHoverSprite : sprites.slotNormalSprite,
                pressedSprite = sprites.slotActiveSprite != null ? sprites.slotActiveSprite : sprites.slotNormalSprite,
                selectedSprite = sprites.slotHoverSprite != null ? sprites.slotHoverSprite : sprites.slotNormalSprite,
                disabledSprite = sprites.slotNormalSprite
            };
        }
        else
        {
            img.color = new Color(0.14f, 0.24f, 0.28f, 1f);
        }

        KeybindManager.GameAction captured = action;
        btn.onClick.AddListener(() => StartRebinding(captured));

        GameObject txtObj = new GameObject("KeyText");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRect = txtObj.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(6f, 2f);
        txtRect.offsetMax = new Vector2(-6f, -2f);

        Text txt = txtObj.AddComponent<Text>();
        txt.font = font;
        txt.text = KeybindManager.GetDisplayName(KeybindManager.GetKey(action));
        txt.fontSize = 22;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 14;
        txt.resizeTextMaxSize = 24;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = new Color(0.95f, 0.91f, 0.82f, 1f);

        Outline outline = txtObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.04f, 0.04f, 0.04f, 0.92f);
        outline.effectDistance = new Vector2(1.4f, -1.4f);

        slotTexts[action] = txt;
        slotImages[action] = img;
    }

    private void CreateFooterButton(
        Transform parent,
        string name,
        string fallbackLabel,
        float leftPx,
        float topPx,
        Sprite normal,
        Sprite hover,
        Sprite pressed,
        Font font,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(
            (leftPx + FooterWidthPx * 0.5f) * PanelScale,
            -(topPx + FooterHeightPx * 0.5f) * PanelScale
        );
        rect.sizeDelta = new Vector2(FooterWidthPx * PanelScale, FooterHeightPx * PanelScale);

        Image img = btnObj.AddComponent<Image>();
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        if (normal != null)
        {
            img.sprite = normal;
            img.preserveAspect = true;
            img.color = Color.white;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = hover != null ? hover : normal,
                pressedSprite = pressed != null ? pressed : normal,
                selectedSprite = hover != null ? hover : normal,
                disabledSprite = normal
            };
        }
        else
        {
            img.color = new Color(0.18f, 0.30f, 0.34f, 1f);
            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRect = txtObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.text = fallbackLabel;
            txt.fontSize = 24;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
        }
    }
}
