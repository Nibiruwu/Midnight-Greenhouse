using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[ExecuteAlways]
public class MainMenuUI : MonoBehaviour
{
    [Header("Scene Gameplay")]
    public string gameSceneName = "Scene";

    [Header("Main Menu Sprites (Assets/UI/Main Menu)")]
    public Sprite backgroundSprite;
    public Sprite titleSprite;

    [Header("Start & Quit Button Sprites (96x32)")]
    public Sprite startNormalSprite;
    public Sprite startHoverSprite;
    public Sprite startPressedSprite;

    public Sprite quitNormalSprite;
    public Sprite quitHoverSprite;
    public Sprite quitPressedSprite;

    [Header("Mode & Keybind Button Sprites (144x32)")]
    public Sprite casualNormalSprite;
    public Sprite casualHoverSprite;
    public Sprite casualPressedSprite;

    public Sprite newCasualNormalSprite;
    public Sprite newCasualHoverSprite;
    public Sprite newCasualPressedSprite;

    public Sprite challengeNormalSprite;
    public Sprite challengeHoverSprite;
    public Sprite challengePressedSprite;

    public Sprite keybindNormalSprite;
    public Sprite keybindHoverSprite;
    public Sprite keybindPressedSprite;

    [Header("Mode Info Button & Box Sprites")]
    public Sprite infoNormalSprite;
    public Sprite infoHoverSprite;
    public Sprite infoPressedSprite;
    public Sprite infoBackNormalSprite;
    public Sprite infoBackHoverSprite;
    public Sprite infoBackPressedSprite;
    public Sprite modeInfoBoxSprite;

    [Header("Keybind Panel Sprites (Assets/UI/Keybind)")]
    public KeybindUISprites keybindSprites = new KeybindUISprites();

    private GameObject mainButtonsGroup;
    private GameObject modeSelectGroup;
    private GameObject modeInfoOverlay;
    private GameObject keybindOverlay;

    private RectTransform casualBtnRect;
    private RectTransform newCasualBtnRect;
    private RectTransform challengeBtnRect;
    private RectTransform modeBackBtnRect;
    private RectTransform infoBtnRect;
    private GameObject newCasualBtnObj;

    private Text statusHintText;
    private Text modeInfoBestScoreText;
    private KeybindPanelView keybindPanelView;

    private void OnEnable()
    {
        EnsureEventSystem();
        if (transform.Find("MainMenuCanvas") == null)
        {
            BuildMainMenuUI();
        }
    }

    private void Start()
    {
        if (!Application.isPlaying) return;

        Time.timeScale = 1f;
        KeybindManager.EnsureInitialized();
        EnsureEventSystem();
        BuildMainMenuUI();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        if (keybindPanelView != null && keybindPanelView.IsVisible)
        {
            if (keybindPanelView.TickRebindListener()) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseKeybinds();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (modeInfoOverlay != null && modeInfoOverlay.activeSelf)
            {
                CloseModeInfo();
            }
            else if (modeSelectGroup != null && modeSelectGroup.activeSelf)
            {
                BackFromModeSelect();
            }
        }
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }
    }

    [ContextMenu("Rebuild Main Menu UI")]
    public void BuildMainMenuUI()
    {
        Transform existing = transform.Find("MainMenuCanvas");
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        Font boldFont = UIFontProvider.GetFont(true);
        Font regularFont = UIFontProvider.GetFont(false);

        GameObject canvasObj = new GameObject("MainMenuCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // 1. Background fullscreen
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = backgroundSprite;
        bgImg.preserveAspect = false;
        bgImg.color = Color.white;

        // 2. Title Logo (192x64 -> 4x = 768x256)
        GameObject titleObj = new GameObject("TitleLogo");
        titleObj.transform.SetParent(canvasObj.transform, false);
        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(-240f, -54f);
        titleRect.sizeDelta = new Vector2(768f, 256f);

        Image titleImg = titleObj.AddComponent<Image>();
        titleImg.sprite = titleSprite;
        titleImg.preserveAspect = true;
        titleImg.raycastTarget = false;

        // 3. Top-Level Main Buttons Group (START, KEYBIND, QUIT)
        mainButtonsGroup = CreateFullGroup(canvasObj.transform, "MainButtonsGroup");

        CreateSpriteSwapButton(
            mainButtonsGroup.transform,
            "StartButton",
            new Vector2(-240f, -4f),
            new Vector2(312f, 104f),
            startNormalSprite,
            startHoverSprite,
            startPressedSprite,
            "START",
            boldFont,
            OnStartClicked
        );

        CreateSpriteSwapButton(
            mainButtonsGroup.transform,
            "KeybindButton",
            new Vector2(-240f, -122f),
            new Vector2(404f, 90f),
            keybindNormalSprite,
            keybindHoverSprite,
            keybindPressedSprite,
            "KEYBIND",
            boldFont,
            OnKeybindClicked
        );

        CreateSpriteSwapButton(
            mainButtonsGroup.transform,
            "QuitButton",
            new Vector2(-240f, -240f),
            new Vector2(312f, 104f),
            quitNormalSprite,
            quitHoverSprite,
            quitPressedSprite,
            "QUIT",
            boldFont,
            OnQuitClicked
        );

        // Status hint below main buttons
        GameObject hintObj = new GameObject("StatusHintText");
        hintObj.transform.SetParent(mainButtonsGroup.transform, false);
        RectTransform hintRect = hintObj.AddComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0.5f);
        hintRect.anchorMax = new Vector2(0.5f, 0.5f);
        hintRect.pivot = new Vector2(0.5f, 0.5f);
        hintRect.anchoredPosition = new Vector2(-240f, -326f);
        hintRect.sizeDelta = new Vector2(680f, 44f);

        statusHintText = hintObj.AddComponent<Text>();
        statusHintText.font = regularFont;
        statusHintText.fontSize = 22;
        statusHintText.alignment = TextAnchor.MiddleCenter;
        statusHintText.color = new Color(0.86f, 0.90f, 0.88f, 0.95f);
        Outline hintOutline = hintObj.AddComponent<Outline>();
        hintOutline.effectColor = new Color(0f, 0f, 0f, 0.88f);
        hintOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // 4. Mode Selection Group (shown after clicking START)
        BuildModeSelectGroup(canvasObj.transform, boldFont);

        // 5. Gamemodes Info Box Overlay (shown after clicking '?' info button)
        BuildModeInfoOverlay(canvasObj.transform, boldFont, regularFont);

        // 6. Keybinds Overlay (shared pixel-art Keybind UI from Assets/UI/Keybind)
        BuildKeybindOverlay(canvasObj.transform);

        modeSelectGroup.SetActive(false);
        modeInfoOverlay.SetActive(false);
        keybindOverlay.SetActive(false);
        mainButtonsGroup.SetActive(true);

        UpdateStatusHint();
    }

    private void BuildModeSelectGroup(Transform parent, Font boldFont)
    {
        modeSelectGroup = CreateFullGroup(parent, "ModeSelectGroup");

        GameObject casualObj = CreateSpriteSwapButton(
            modeSelectGroup.transform,
            "CasualButton",
            new Vector2(-240f, 36f),
            new Vector2(432f, 96f),
            casualNormalSprite,
            casualHoverSprite,
            casualPressedSprite,
            "CASUAL",
            boldFont,
            OnCasualClicked
        );
        casualBtnRect = casualObj.GetComponent<RectTransform>();

        newCasualBtnObj = CreateSpriteSwapButton(
            modeSelectGroup.transform,
            "NewCasualButton",
            new Vector2(-240f, -74f),
            new Vector2(432f, 96f),
            newCasualNormalSprite,
            newCasualHoverSprite,
            newCasualPressedSprite,
            "NEW CASUAL",
            boldFont,
            OnNewCasualClicked
        );
        newCasualBtnRect = newCasualBtnObj.GetComponent<RectTransform>();

        GameObject challengeObj = CreateSpriteSwapButton(
            modeSelectGroup.transform,
            "ChallengeButton",
            new Vector2(-240f, -184f),
            new Vector2(432f, 96f),
            challengeNormalSprite,
            challengeHoverSprite,
            challengePressedSprite,
            "CHALLENGE",
            boldFont,
            OnChallengeClicked
        );
        challengeBtnRect = challengeObj.GetComponent<RectTransform>();

        // Info '?' button right beside the top mode button
        GameObject infoObj = CreateSpriteSwapButton(
            modeSelectGroup.transform,
            "ModeInfoButton",
            new Vector2(26f, 36f),
            new Vector2(72f, 72f),
            infoNormalSprite,
            infoHoverSprite,
            infoPressedSprite,
            "?",
            boldFont,
            OnModeInfoClicked
        );
        infoBtnRect = infoObj.GetComponent<RectTransform>();

        // Back button below modes (reuses Back sprite from Keybind footer sheet)
        GameObject backObj = CreateSpriteSwapButton(
            modeSelectGroup.transform,
            "ModeBackButton",
            new Vector2(-240f, -296f),
            new Vector2(264f, 77f),
            keybindSprites != null ? keybindSprites.backNormalSprite : null,
            keybindSprites != null ? keybindSprites.backHoverSprite : null,
            keybindSprites != null ? keybindSprites.backPressedSprite : null,
            "BACK",
            boldFont,
            BackFromModeSelect
        );
        modeBackBtnRect = backObj.GetComponent<RectTransform>();
    }

    private void RefreshModeSelectionLayout()
    {
        bool hasCasualSave = SaveManager.HasSave();

        if (newCasualBtnObj != null)
        {
            newCasualBtnObj.SetActive(hasCasualSave);
        }

        if (hasCasualSave)
        {
            // 3 selections: CASUAL, NEW CASUAL, CHALLENGE
            if (casualBtnRect != null) casualBtnRect.anchoredPosition = new Vector2(-240f, 36f);
            if (infoBtnRect != null) infoBtnRect.anchoredPosition = new Vector2(26f, 36f);
            if (newCasualBtnRect != null) newCasualBtnRect.anchoredPosition = new Vector2(-240f, -74f);
            if (challengeBtnRect != null) challengeBtnRect.anchoredPosition = new Vector2(-240f, -184f);
            if (modeBackBtnRect != null) modeBackBtnRect.anchoredPosition = new Vector2(-240f, -298f);
        }
        else
        {
            // 2 selections: CASUAL, CHALLENGE
            if (casualBtnRect != null) casualBtnRect.anchoredPosition = new Vector2(-240f, -6f);
            if (infoBtnRect != null) infoBtnRect.anchoredPosition = new Vector2(26f, -6f);
            if (challengeBtnRect != null) challengeBtnRect.anchoredPosition = new Vector2(-240f, -120f);
            if (modeBackBtnRect != null) modeBackBtnRect.anchoredPosition = new Vector2(-240f, -238f);
        }
    }

    private void BuildModeInfoOverlay(Transform parent, Font boldFont, Font regularFont)
    {
        modeInfoOverlay = CreateFullGroup(parent, "ModeInfoOverlay");

        // Dark click-to-close backdrop
        Image backdropImg = modeInfoOverlay.AddComponent<Image>();
        backdropImg.color = new Color(0.02f, 0.04f, 0.05f, 0.72f);
        Button backdropBtn = modeInfoOverlay.AddComponent<Button>();
        backdropBtn.transition = Selectable.Transition.None;
        backdropBtn.onClick.AddListener(CloseModeInfo);

        // Container using gamemodes_info_box_blank_288x144 (3.4x = 979 x 490)
        GameObject boxObj = new GameObject("GamemodesInfoBox");
        boxObj.transform.SetParent(modeInfoOverlay.transform, false);
        RectTransform boxRect = boxObj.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.anchoredPosition = new Vector2(0f, 20f);
        boxRect.sizeDelta = new Vector2(979f, 490f);

        Image boxImg = boxObj.AddComponent<Image>();
        if (modeInfoBoxSprite != null)
        {
            boxImg.sprite = modeInfoBoxSprite;
            boxImg.preserveAspect = true;
            boxImg.color = Color.white;
        }
        else
        {
            boxImg.color = new Color(0.08f, 0.13f, 0.15f, 0.96f);
        }

        // Interior text container below baked-in "GAMEMODES" header
        GameObject contentObj = new GameObject("InfoContent");
        contentObj.transform.SetParent(boxObj.transform, false);
        RectTransform contentRect = contentObj.AddComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = new Vector2(56f, 40f);
        contentRect.offsetMax = new Vector2(-56f, -148f);

        VerticalLayoutGroup vLayout = contentObj.AddComponent<VerticalLayoutGroup>();
        vLayout.spacing = 14f;
        vLayout.childAlignment = TextAnchor.UpperLeft;
        vLayout.childControlWidth = true;
        vLayout.childControlHeight = true;
        vLayout.childForceExpandWidth = true;
        vLayout.childForceExpandHeight = false;

        CreateModeDescriptionRow(
            contentObj.transform,
            "CASUAL",
            "Relaxed greenhouse experience with auto-saved progress and easier pacing. Enemies appear less often (first on Day 6, then every 5-7 days).",
            new Color(0.60f, 0.78f, 0.66f, 1f),
            boldFont,
            regularFont
        );

        CreateModeDescriptionRow(
            contentObj.transform,
            "NEW CASUAL",
            "Clears your saved Casual progress and starts a brand-new Casual greenhouse from Day 1.",
            new Color(0.76f, 0.74f, 0.62f, 1f),
            boldFont,
            regularFont
        );

        CreateModeDescriptionRow(
            contentObj.transform,
            "CHALLENGE",
            "1 run, no saving, and escalating difficulty! Starts like Casual (Day 6, 5-7d, 50%), then intervals shrink and spawn chance rises every wave. Survive & harvest for a High Score.",
            new Color(0.84f, 0.68f, 0.50f, 1f),
            boldFont,
            regularFont
        );

        // Live Challenge High Score line at bottom of box
        GameObject bestObj = new GameObject("BestScoreLine");
        bestObj.transform.SetParent(contentObj.transform, false);
        Text bestTxt = bestObj.AddComponent<Text>();
        bestTxt.font = boldFont;
        bestTxt.fontSize = 21;
        bestTxt.alignment = TextAnchor.MiddleCenter;
        bestTxt.color = new Color(0.74f, 0.85f, 0.86f, 1f);
        bestTxt.raycastTarget = false;
        modeInfoBestScoreText = bestTxt;

        // Back button below info box (btn_info_back_sq_sheet_24x24_72x24)
        CreateSpriteSwapButton(
            modeInfoOverlay.transform,
            "CloseInfoButton",
            new Vector2(0f, -276f),
            new Vector2(72f, 72f),
            infoBackNormalSprite != null ? infoBackNormalSprite : (keybindSprites != null ? keybindSprites.backNormalSprite : null),
            infoBackHoverSprite != null ? infoBackHoverSprite : (keybindSprites != null ? keybindSprites.backHoverSprite : null),
            infoBackPressedSprite != null ? infoBackPressedSprite : (keybindSprites != null ? keybindSprites.backPressedSprite : null),
            "<",
            boldFont,
            CloseModeInfo
        );
    }

    private void CreateModeDescriptionRow(Transform parent, string title, string description, Color titleColor, Font boldFont, Font regularFont)
    {
        GameObject rowObj = new GameObject("Info_" + title);
        rowObj.transform.SetParent(parent, false);

        Text txt = rowObj.AddComponent<Text>();
        txt.font = regularFont;
        txt.fontSize = 21;
        txt.lineSpacing = 1.08f;
        txt.supportRichText = true;
        txt.alignment = TextAnchor.UpperLeft;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.color = new Color(0.88f, 0.90f, 0.88f, 1f);
        txt.raycastTarget = false;

        string hex = ColorUtility.ToHtmlStringRGB(titleColor);
        txt.text = $"<color=#{hex}><b>{title}</b></color> — {description}";

        Outline outline = rowObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);
    }

    private void BuildKeybindOverlay(Transform parent)
    {
        keybindOverlay = CreateFullGroup(parent, "KeybindOverlay");

        Image bg = keybindOverlay.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.04f, 0.05f, 0.78f);

        keybindPanelView = new KeybindPanelView(keybindOverlay.transform, keybindSprites, CloseKeybinds);
    }

    private GameObject CreateFullGroup(Transform parent, string name)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return obj;
    }

    private void UpdateStatusHint()
    {
        if (statusHintText == null) return;
        int bestScore = GameModeManager.ChallengeHighScore;
        string challengeStr = bestScore > 0 ? $"  •  Challenge Best: {bestScore}" : "";
        statusHintText.text = (SaveManager.HasSave()
            ? "Casual progress saved"
            : "Ready to enter the greenhouse") + challengeStr;
    }

    private void UpdateModeInfoBestScore()
    {
        if (modeInfoBestScoreText == null) return;
        int best = GameModeManager.ChallengeHighScore;
        int bestDay = GameModeManager.ChallengeBestDay;
        modeInfoBestScoreText.text = best > 0
            ? $"Challenge Best Score: {best}  •  Furthest Day: {bestDay}"
            : "Challenge Best Score: 0  (No completed runs yet)";
    }

    private GameObject CreateSpriteSwapButton(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Sprite normalSprite,
        Sprite hoverSprite,
        Sprite pressedSprite,
        string fallbackLabel,
        Font font,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        if (normalSprite != null)
        {
            img.sprite = normalSprite;
            img.preserveAspect = true;
            img.color = Color.white;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = hoverSprite != null ? hoverSprite : normalSprite,
                pressedSprite = pressedSprite != null ? pressedSprite : normalSprite,
                selectedSprite = hoverSprite != null ? hoverSprite : normalSprite,
                disabledSprite = normalSprite
            };
        }
        else
        {
            img.color = new Color(0.18f, 0.28f, 0.30f, 0.95f);
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text textComp = textObj.AddComponent<Text>();
            textComp.font = font;
            textComp.text = fallbackLabel;
            textComp.fontSize = 26;
            textComp.alignment = TextAnchor.MiddleCenter;
            textComp.color = Color.white;
        }

        return btnObj;
    }

    public void OnStartClicked()
    {
        AudioManager.Instance?.PlayUIInteraction();
        RefreshModeSelectionLayout();
        if (mainButtonsGroup != null) mainButtonsGroup.SetActive(false);
        if (modeSelectGroup != null) modeSelectGroup.SetActive(true);
    }

    public void OnCasualClicked()
    {
        AudioManager.Instance?.PlayUIInteraction();
        GameModeManager.StartCasual(resetProgress: false);
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnNewCasualClicked()
    {
        AudioManager.Instance?.PlayUIInteraction();
        GameModeManager.StartCasual(resetProgress: true);
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnChallengeClicked()
    {
        AudioManager.Instance?.PlayUIInteraction();
        GameModeManager.StartChallenge();
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnModeInfoClicked()
    {
        AudioManager.Instance?.PlayUIInteraction();
        UpdateModeInfoBestScore();
        if (modeInfoOverlay != null)
        {
            modeInfoOverlay.SetActive(!modeInfoOverlay.activeSelf);
        }
    }

    public void CloseModeInfo()
    {
        AudioManager.Instance?.PlayUIInteraction();
        if (modeInfoOverlay != null) modeInfoOverlay.SetActive(false);
    }

    public void BackFromModeSelect()
    {
        AudioManager.Instance?.PlayUIInteraction();
        if (modeInfoOverlay != null) modeInfoOverlay.SetActive(false);
        if (modeSelectGroup != null) modeSelectGroup.SetActive(false);
        if (mainButtonsGroup != null) mainButtonsGroup.SetActive(true);
        UpdateStatusHint();
    }

    public void OnKeybindClicked()
    {
        AudioManager.Instance?.PlayUIInteraction();
        if (keybindOverlay != null) keybindOverlay.SetActive(true);
        keybindPanelView?.Show();
    }

    public void CloseKeybinds()
    {
        keybindPanelView?.Hide();
        if (keybindOverlay != null) keybindOverlay.SetActive(false);
    }

    public void OnQuitClicked()
    {
        AudioManager.Instance?.PlayUIInteraction();
        Debug.Log("Quitting Midnight Greenhouse...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        if (statusHintText != null)
        {
            statusHintText.text = "Progress saved! You can safely close this browser tab.";
        }
#else
        Application.Quit();
#endif
    }
}
