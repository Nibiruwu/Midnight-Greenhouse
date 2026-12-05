using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuUI : MonoBehaviour
{
    public static PauseMenuUI Instance;
    public static bool IsPaused { get; private set; }

    [Header("Pengaturan Main Menu")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Pause UI Sprites (Assets/UI/Pause)")]
    public Sprite pauseContainerSprite;

    [Header("HUD Pause Button Sprites (32x32)")]
    public Sprite hudPauseNormalSprite;
    public Sprite hudPauseHoverSprite;
    public Sprite hudPausePressedSprite;

    [Header("Pause Menu Button Sprites (128x32)")]
    public Sprite resumeNormalSprite;
    public Sprite resumeHoverSprite;
    public Sprite resumePressedSprite;

    public Sprite keybindsNormalSprite;
    public Sprite keybindsHoverSprite;
    public Sprite keybindsPressedSprite;

    public Sprite mainMenuNormalSprite;
    public Sprite mainMenuHoverSprite;
    public Sprite mainMenuPressedSprite;

    [Header("Keybind Panel Sprites (Assets/UI/Keybind)")]
    public KeybindUISprites keybindSprites = new KeybindUISprites();

    private GameObject pauseCanvasObj;
    private GameObject backdropPanel;
    private GameObject pausePanel;
    private GameObject mainMenuPanel;
    private GameObject hudPauseButtonObj;

    private KeybindPanelView keybindPanelView;
    private Font uiFont;
    private bool cameFromMainMenu = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        IsPaused = false;
        Time.timeScale = 1f;
        KeybindManager.EnsureInitialized();
        EnsureEventSystem();
        BuildPauseUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    private void Update()
    {
        if (keybindPanelView != null && keybindPanelView.TickRebindListener())
        {
            return;
        }

        if (KeybindManager.GetKeyDown(KeybindManager.GameAction.Pause))
        {
            if (!IsPaused)
            {
                OpenPauseMenu();
            }
            else if (keybindPanelView != null && keybindPanelView.IsVisible)
            {
                CloseKeybindsPanel();
            }
            else
            {
                ResumeGame();
            }
        }
    }

    public void OpenPauseMenu()
    {
        AudioManager.Instance?.PlayUIInteraction();
        IsPaused = true;
        Time.timeScale = 0f;
        cameFromMainMenu = false;

        if (backdropPanel != null) backdropPanel.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(true);
        keybindPanelView?.Hide();
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (hudPauseButtonObj != null) hudPauseButtonObj.SetActive(false);
    }

    public void ResumeGame()
    {
        AudioManager.Instance?.PlayUIInteraction();
        IsPaused = false;
        Time.timeScale = 1f;

        if (backdropPanel != null) backdropPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        keybindPanelView?.Hide();
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (hudPauseButtonObj != null) hudPauseButtonObj.SetActive(true);
    }

    public void OpenKeybindsFromPause()
    {
        AudioManager.Instance?.PlayUIInteraction();
        cameFromMainMenu = false;
        OpenKeybindsPanel();
    }

    public void OpenKeybindsFromMainMenu()
    {
        AudioManager.Instance?.PlayUIInteraction();
        cameFromMainMenu = true;
        OpenKeybindsPanel();
    }

    private void OpenKeybindsPanel()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        keybindPanelView?.Show();
    }

    public void CloseKeybindsPanel()
    {
        keybindPanelView?.Hide();
        if (cameFromMainMenu)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        }
        else
        {
            if (pausePanel != null) pausePanel.SetActive(true);
        }
    }

    public void GoToMainMenu()
    {
        AudioManager.Instance?.PlayUIInteraction();
        keybindPanelView?.Hide();
        SaveManager.SaveGame();

        if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            IsPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
            return;
        }

        // Fallback overlay
        IsPaused = true;
        Time.timeScale = 0f;
        if (backdropPanel != null) backdropPanel.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(false);
        keybindPanelView?.Hide();
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (hudPauseButtonObj != null) hudPauseButtonObj.SetActive(false);
    }

    public void RestartGame()
    {
        AudioManager.Instance?.PlayUIInteraction();
        keybindPanelView?.Hide();
        IsPaused = false;
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.buildIndex);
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

    private void BuildPauseUI()
    {
        uiFont = UIFontProvider.GetFont(true);

        pauseCanvasObj = new GameObject("PauseMenuCanvas");
        pauseCanvasObj.transform.SetParent(transform, false);

        Canvas canvas = pauseCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = pauseCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        pauseCanvasObj.AddComponent<GraphicRaycaster>();

        // HUD Pause Button top-left (hud_pause_button_sheet_32x32_96x32)
        if (hudPauseNormalSprite != null)
        {
            hudPauseButtonObj = CreateSpriteSwapButton(
                pauseCanvasObj.transform,
                "HUD_PauseButton",
                new Vector2(80f, 80f),
                hudPauseNormalSprite,
                hudPauseHoverSprite,
                hudPausePressedSprite,
                OpenPauseMenu
            );
        }
        else
        {
            hudPauseButtonObj = CreateStyledButton(
                pauseCanvasObj.transform,
                "HUD_PauseButton",
                "II  PAUSE",
                new Vector2(150f, 46f),
                20,
                new Color(0.11f, 0.18f, 0.21f, 0.85f),
                OpenPauseMenu
            );
        }

        RectTransform hudBtnRect = hudPauseButtonObj.GetComponent<RectTransform>();
        hudBtnRect.anchorMin = new Vector2(0f, 1f);
        hudBtnRect.anchorMax = new Vector2(0f, 1f);
        hudBtnRect.pivot = new Vector2(0f, 1f);
        hudBtnRect.anchoredPosition = new Vector2(24f, -24f);

        // Semi-transparent dark backdrop
        backdropPanel = new GameObject("Backdrop");
        backdropPanel.transform.SetParent(pauseCanvasObj.transform, false);
        RectTransform bgRect = backdropPanel.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = backdropPanel.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.05f, 0.07f, 0.72f);

        BuildMainPausePanel();
        keybindPanelView = new KeybindPanelView(backdropPanel.transform, keybindSprites, CloseKeybindsPanel);
        BuildMainMenuOverlayPanel();

        backdropPanel.SetActive(false);
        pausePanel.SetActive(false);
        keybindPanelView.Hide();
        mainMenuPanel.SetActive(false);
    }

    private void BuildMainPausePanel()
    {
        if (pauseContainerSprite != null)
        {
            pausePanel = new GameObject("PausePanel");
            pausePanel.transform.SetParent(backdropPanel.transform, false);
            RectTransform rect = pausePanel.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(480f, 576f);

            Image panelImg = pausePanel.AddComponent<Image>();
            panelImg.sprite = pauseContainerSprite;
            panelImg.preserveAspect = true;
            panelImg.color = Color.white;

            VerticalLayoutGroup layout = pausePanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(64, 64, 158, 52);
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }
        else
        {
            pausePanel = CreatePanelContainer(backdropPanel.transform, "PausePanel", new Vector2(460f, 420f));

            VerticalLayoutGroup layout = pausePanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 36, 36);
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateTitleText(pausePanel.transform, "PAUSED", 42);
        }

        if (resumeNormalSprite != null)
        {
            CreateSpriteSwapButton(pausePanel.transform, "ResumeButton", new Vector2(352f, 88f), resumeNormalSprite, resumeHoverSprite, resumePressedSprite, ResumeGame);
        }
        else
        {
            CreateStyledButton(pausePanel.transform, "ResumeButton", "RESUME", new Vector2(360f, 64f), 26, new Color(0.16f, 0.44f, 0.36f, 1f), ResumeGame);
        }

        if (keybindsNormalSprite != null)
        {
            CreateSpriteSwapButton(pausePanel.transform, "KeybindsButton", new Vector2(352f, 88f), keybindsNormalSprite, keybindsHoverSprite, keybindsPressedSprite, OpenKeybindsFromPause);
        }
        else
        {
            CreateStyledButton(pausePanel.transform, "KeybindsButton", "KEYBINDS", new Vector2(360f, 64f), 26, new Color(0.16f, 0.28f, 0.34f, 1f), OpenKeybindsFromPause);
        }

        if (mainMenuNormalSprite != null)
        {
            CreateSpriteSwapButton(pausePanel.transform, "MainMenuButton", new Vector2(352f, 88f), mainMenuNormalSprite, mainMenuHoverSprite, mainMenuPressedSprite, GoToMainMenu);
        }
        else
        {
            CreateStyledButton(pausePanel.transform, "MainMenuButton", "MAIN MENU", new Vector2(360f, 64f), 26, new Color(0.38f, 0.18f, 0.20f, 1f), GoToMainMenu);
        }
    }

    private void BuildMainMenuOverlayPanel()
    {
        mainMenuPanel = CreatePanelContainer(backdropPanel.transform, "MainMenuPanel", new Vector2(520f, 460f));

        VerticalLayoutGroup layout = mainMenuPanel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 40, 40);
        layout.spacing = 22f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        CreateTitleText(mainMenuPanel.transform, "MAIN MENU", 44);

        CreateStyledButton(mainMenuPanel.transform, "ContinueButton", "CONTINUE", new Vector2(380f, 64f), 26, new Color(0.16f, 0.44f, 0.36f, 1f), ResumeGame);
        CreateStyledButton(mainMenuPanel.transform, "RestartButton", "RESTART GAME", new Vector2(380f, 64f), 26, new Color(0.24f, 0.34f, 0.42f, 1f), RestartGame);
        CreateStyledButton(mainMenuPanel.transform, "MenuKeybindsButton", "KEYBINDS", new Vector2(380f, 64f), 26, new Color(0.16f, 0.28f, 0.34f, 1f), OpenKeybindsFromMainMenu);
    }

    private GameObject CreateSpriteSwapButton(
        Transform parent,
        string name,
        Vector2 size,
        Sprite normalSprite,
        Sprite hoverSprite,
        Sprite pressedSprite,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.sprite = normalSprite;
        img.preserveAspect = true;
        img.color = Color.white;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.SpriteSwap;

        SpriteState state = new SpriteState
        {
            highlightedSprite = hoverSprite != null ? hoverSprite : normalSprite,
            pressedSprite = pressedSprite != null ? pressedSprite : normalSprite,
            selectedSprite = hoverSprite != null ? hoverSprite : normalSprite,
            disabledSprite = normalSprite
        };
        btn.spriteState = state;
        btn.onClick.AddListener(onClick);

        return btnObj;
    }

    private GameObject CreatePanelContainer(Transform parent, string name, Vector2 size)
    {
        GameObject panelObj = new GameObject(name);
        panelObj.transform.SetParent(parent, false);
        RectTransform rect = panelObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image img = panelObj.AddComponent<Image>();
        img.color = new Color(0.07f, 0.11f, 0.13f, 0.96f);

        Outline outline = panelObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.32f, 0.56f, 0.62f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);

        return panelObj;
    }

    private void CreateTitleText(Transform parent, string title, int fontSize)
    {
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(parent, false);
        RectTransform rect = titleObj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(400f, fontSize + 18f);

        Text text = titleObj.AddComponent<Text>();
        text.font = uiFont;
        text.text = title;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.95f, 0.96f, 0.90f, 1f);

        Outline outline = titleObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private GameObject CreateStyledButton(Transform parent, string name, string label, Vector2 size, int fontSize, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Outline outline = btnObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.55f, 0.78f, 0.82f, 0.7f);
        outline.effectDistance = new Vector2(2f, -2f);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text textComp = textObj.AddComponent<Text>();
        textComp.font = uiFont;
        textComp.text = label;
        textComp.fontSize = fontSize;
        textComp.fontStyle = FontStyle.Bold;
        textComp.alignment = TextAnchor.MiddleCenter;
        textComp.color = Color.white;

        return btnObj;
    }
}
