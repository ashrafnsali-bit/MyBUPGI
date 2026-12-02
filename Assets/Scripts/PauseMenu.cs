using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// In-game pause menu (Esc / P or losing pointer lock) with resume, restart,
/// controls help, master volume and fullscreen. Built procedurally so it works
/// with the already-generated UI style and needs no scene wiring.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    /// <summary>One-shot flag: reload the scene and jump straight into the run.</summary>
    public static bool AutoStartAfterReload;

    private const string VolumeKey = "MyBUPGI_MasterVolume";
    private const string MuteKey = "MyBUPGI_Muted";

    private GameObject root;
    private GameObject mainPanel;
    private GameObject helpPanel;
    private Text volumeText;
    private Text muteText;
    private bool isOpen;
    private bool helpOpen;
    private float pointerLockLostAt = -10f;

    private float Volume
    {
        get { return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f)); }
        set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    private bool Muted
    {
        get { return PlayerPrefs.GetInt(MuteKey, 0) == 1; }
        set { PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    void Awake()
    {
        GamePause.ResetState();
        ApplyVolume();
    }

    void Start()
    {
        Build();
        SetVisible(false);
    }

    void Update()
    {
        // Esc is usually consumed by the browser to release pointer lock, so the
        // browser also reports pointer-lock loss through OnPointerLockLost(). The
        // timestamp guard stops the same Esc press from opening and immediately
        // closing the menu through both paths.
        if (Input.GetKeyDown(KeyCode.Escape) && Time.unscaledTime - pointerLockLostAt < 0.4f) return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (!isOpen && !GamePause.GameplayActive) return;
            if (helpOpen) ShowHelp(false);
            else Toggle();
        }
    }

    /// <summary>Called from the WebGL page when the browser releases pointer lock.</summary>
    public void OnPointerLockLost(string unused)
    {
        pointerLockLostAt = Time.unscaledTime;
        // Clicking a group/chat drawer also releases pointer lock. In that case
        // the drawer owns the pause, so do not stack the menu on top of it.
        if (GamePause.OverlayPaused) return;
        if (!isOpen && GamePause.GameplayActive) Open();
    }

    public void Toggle()
    {
        if (isOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (isOpen || !GamePause.GameplayActive) return;
        // A browser drawer is already freezing the world; the menu would only
        // cover the chat/group UI the player is using.
        if (GamePause.OverlayPaused) return;
        isOpen = true;
        ShowHelp(false);
        SetVisible(true);
        GamePause.SetMenuPaused(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RefreshVolume();
        Analytics.Track("pause_open");
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        SetVisible(false);
        GamePause.SetMenuPaused(false);
        if (GamePause.GameplayActive)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void SetVisible(bool visible)
    {
        if (root != null) root.SetActive(visible);
    }

    private void ShowHelp(bool show)
    {
        helpOpen = show;
        if (mainPanel != null) mainPanel.SetActive(!show);
        if (helpPanel != null) helpPanel.SetActive(show);
    }

    private void RestartLevel()
    {
        Analytics.Track("restart_level");
        GamePause.ResetState();
        Time.timeScale = 1f;
        AutoStartAfterReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void BackToMenu()
    {
        Analytics.Track("back_to_menu");
        GamePause.ResetState();
        Time.timeScale = 1f;
        AutoStartAfterReload = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ChangeVolume(float delta)
    {
        Muted = false;
        Volume = Volume + delta;
        ApplyVolume();
        RefreshVolume();
    }

    private void ToggleMute()
    {
        Muted = !Muted;
        ApplyVolume();
        RefreshVolume();
    }

    private void ApplyVolume()
    {
        AudioListener.volume = Muted ? 0f : Volume;
    }

    private void RefreshVolume()
    {
        int pct = Mathf.RoundToInt(Volume * 100f);
        if (volumeText != null)
            volumeText.text = ArabicUI.Format(ArabicStrings.PauseVolumeValue, pct);
        if (muteText != null)
            muteText.text = Muted ? ArabicStrings.PauseUnmute : ArabicStrings.PauseMute;
    }

    // ------------------------------------------------------------------ UI

    private void Build()
    {
        root = new GameObject("PauseMenuCanvas");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70; // above HUD, announcements and game-over panel
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        GameObject dimObj = new GameObject("Dim");
        dimObj.transform.SetParent(root.transform, false);
        Image dim = dimObj.AddComponent<Image>();
        dim.color = new Color(0.015f, 0.025f, 0.045f, 0.82f);
        Stretch(dim.rectTransform);

        GameObject cardObj = new GameObject("PauseCard");
        cardObj.transform.SetParent(root.transform, false);
        Image cardImg = cardObj.AddComponent<Image>();
        UIStyle.StyleCard(cardImg, new Color(0.065f, 0.095f, 0.15f, 0.97f));
        RectTransform cardRt = cardObj.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(660, 680);
        cardRt.anchoredPosition = Vector2.zero;

        GameObject accentObj = new GameObject("Accent");
        accentObj.transform.SetParent(cardObj.transform, false);
        Image accent = accentObj.AddComponent<Image>();
        accent.color = new Color(1f, 0.78f, 0.18f, 1f);
        RectTransform accentRt = accentObj.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0.06f, 1f);
        accentRt.anchorMax = new Vector2(0.94f, 1f);
        accentRt.pivot = new Vector2(0.5f, 1f);
        accentRt.offsetMin = new Vector2(0, -4);
        accentRt.offsetMax = Vector2.zero;

        Text title = CreateText(cardObj.transform, "Title", ArabicStrings.PauseTitle, 52, new Color(1f, 0.82f, 0.2f), 44);
        PlaceTop(title.rectTransform, 62, 80);

        Text subtitle = CreateText(cardObj.transform, "Subtitle", ArabicStrings.PauseSubtitle, 24, new Color(0.82f, 0.88f, 0.96f), 40);
        PlaceTop(subtitle.rectTransform, 116, 44);

        mainPanel = new GameObject("MainPanel");
        mainPanel.transform.SetParent(cardObj.transform, false);
        Stretch(mainPanel.AddComponent<RectTransform>());

        CreateButton(mainPanel.transform, "ResumeButton", ArabicStrings.PauseResume, 168, 66,
            new Color(0.11f, 0.72f, 0.36f), Close, 30);

        CreateButton(mainPanel.transform, "RestartButton", ArabicStrings.PauseRestart, 246, 58,
            new Color(0.15f, 0.34f, 0.58f), RestartLevel, 25);

        CreateButton(mainPanel.transform, "HowToButton", ArabicStrings.PauseHowTo, 316, 58,
            new Color(0.16f, 0.22f, 0.33f), () => ShowHelp(true), 25);

        // Volume row
        volumeText = CreateText(mainPanel.transform, "VolumeText", "", 23, Color.white, 34);
        RectTransform vr = volumeText.rectTransform;
        vr.anchorMin = vr.anchorMax = new Vector2(0.5f, 1f);
        vr.pivot = new Vector2(0.5f, 0.5f);
        vr.anchoredPosition = new Vector2(0, -402);
        vr.sizeDelta = new Vector2(280, 44);

        CreateButton(mainPanel.transform, "VolumeDown", "-", 402, 48, new Color(0.18f, 0.24f, 0.34f),
            () => ChangeVolume(-0.1f), 30, 68, -190);
        CreateButton(mainPanel.transform, "VolumeUp", "+", 402, 48, new Color(0.18f, 0.24f, 0.34f),
            () => ChangeVolume(0.1f), 30, 68, 190);

        Button muteBtn = CreateButton(mainPanel.transform, "MuteButton", "", 462, 48,
            new Color(0.15f, 0.2f, 0.3f), ToggleMute, 23);
        muteText = muteBtn.GetComponentInChildren<Text>();

        CreateButton(mainPanel.transform, "FullscreenButton", ArabicStrings.PauseFullscreen, 522, 48,
            new Color(0.12f, 0.18f, 0.27f), ToggleFullscreen, 22);

        CreateButton(mainPanel.transform, "MenuButton", ArabicStrings.PauseMainMenu, 590, 54,
            new Color(0.52f, 0.16f, 0.16f), BackToMenu, 24);

        Text hint = CreateText(mainPanel.transform, "Hint", ArabicStrings.PauseHint, 20,
            new Color(0.62f, 0.70f, 0.80f), 32);
        PlaceTop(hint.rectTransform, 648, 32);

        BuildHelp(cardObj.transform);
        RefreshVolume();
    }

    private void BuildHelp(Transform parent)
    {
        helpPanel = new GameObject("HelpPanel");
        helpPanel.transform.SetParent(parent, false);
        Stretch(helpPanel.AddComponent<RectTransform>());
        Image bg = helpPanel.AddComponent<Image>();
        UIStyle.StyleCard(bg, new Color(0.065f, 0.095f, 0.15f, 1f));

        Text title = CreateText(helpPanel.transform, "HelpTitle", ArabicStrings.PauseHowTo, 40,
            new Color(1f, 0.82f, 0.2f), 40);
        PlaceTop(title.rectTransform, 62, 60);

        string body = ArabicStrings.PauseHelpBody1 + "\n\n" +
                      ArabicStrings.PauseHelpBody2 + "\n\n" +
                      ArabicStrings.PauseHelpBody3 + "\n\n" +
                      ArabicStrings.PauseHelpBody4 + "\n\n" +
                      ArabicStrings.PauseHelpBody5;
        Text bodyText = CreateText(helpPanel.transform, "HelpBody", body, 26, Color.white, 34);
        bodyText.lineSpacing = 1.25f;
        RectTransform br = bodyText.rectTransform;
        br.anchorMin = new Vector2(0, 0);
        br.anchorMax = new Vector2(1, 1);
        br.offsetMin = new Vector2(46, 132);
        br.offsetMax = new Vector2(-46, -132);

        Text saved = CreateText(helpPanel.transform, "Saved", ArabicStrings.PauseSaved, 19,
            new Color(0.42f, 0.92f, 0.6f), 28);
        PlaceTop(saved.rectTransform, 560, 30);

        CreateButton(helpPanel.transform, "BackButton", ArabicStrings.PauseBack, 620, 52,
            new Color(0.16f, 0.22f, 0.33f), () => ShowHelp(false), 24);

        helpPanel.SetActive(false);
    }

    private void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
    }

    private static Text CreateText(Transform parent, string name, string value, int size, Color color, float height)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text text = obj.AddComponent<Text>();
        UIStyle.ConfigureArabicText(text, size, color, true);
        text.text = value;
        text.raycastTarget = false;
        RectTransform rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(560, height);
        return text;
    }

    private static void PlaceTop(RectTransform rt, float offsetY, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, -offsetY);
        rt.sizeDelta = new Vector2(560, height);
    }

    private Button CreateButton(Transform parent, string name, string label, float topOffset, float height,
        Color color, UnityAction onClick, int fontSize, float width = 430, float x = 0f)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        Button btn = obj.AddComponent<Button>();
        UIStyle.StyleButton(btn, img, color, true);
        btn.onClick.AddListener(onClick);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, -topOffset);
        rt.sizeDelta = new Vector2(width, height);

        Text text = CreateText(obj.transform, "Text", label, fontSize, Color.white, height);
        RectTransform tr = text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        return btn;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
