using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Settings button that pauses the game and opens a panel with a volume slider.
// The UI is a normal part of the scene (child "Settings UI"): move, resize and restyle it freely.
// The references below are wired to those objects; "Build UI" (component menu) recreates them if needed.
// Pausing stops time AND all audio, so the music-driven floor stays in sync when you resume.
// The volume is saved and restored the next time the game starts.
public class SettingsMenu : MonoBehaviour
{
    const string VolumeKey = "MasterVolume";

    [Header("Scene UI (wired automatically by Build UI)")]
    public Button settingsButton;
    public GameObject pausePanel;
    public Slider volumeSlider;
    public TMP_Text volumeValue;
    public Button resumeButton;

    [Header("Build UI look")]
    [Tooltip("Icon for the settings button (Assets/Sprites/setting.png).")]
    public Sprite buttonIcon;
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;
    public float buttonSize = 110f;
    public Vector2 buttonMargin = new Vector2(30f, 30f);
    public Color backdrop = new Color(0.03f, 0.01f, 0.08f, 0.75f);
    public Color panelColor = new Color(0.08f, 0.04f, 0.18f, 0.95f);
    public Color accent = new Color(1f, 0.2f, 0.6f);

    [Header("Controls")]
    [Tooltip("Esc also opens and closes the menu.")]
    public bool escapeToggles = true;
    [Range(0f, 1f)] public float defaultVolume = 1f;

    public bool IsOpen { get; private set; }

    float savedTimeScale = 1f;
    DanceStats stats;

    void Awake()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, defaultVolume);
        if (settingsButton != null) settingsButton.onClick.AddListener(Toggle);
        if (resumeButton != null) resumeButton.onClick.AddListener(Close);
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(AudioListener.volume);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void Start() => stats = FindAnyObjectByType<DanceStats>();

    void OnDestroy()
    {
        // Never leave the game frozen or silent when the scene changes.
        if (IsOpen) { Time.timeScale = savedTimeScale; AudioListener.pause = false; }
    }

    void Update()
    {
        bool dead = stats != null && stats.IsDead;
        if (settingsButton != null && settingsButton.gameObject.activeSelf == dead) settingsButton.gameObject.SetActive(!dead);
        if (dead) { if (IsOpen) Close(); return; }

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (escapeToggles && kb != null && kb.escapeKey.wasPressedThisFrame) Toggle();
    }

    public void Toggle() { if (IsOpen) Close(); else Open(); }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        UpdateVolumeLabel(AudioListener.volume);
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = savedTimeScale;
        AudioListener.pause = false;
        PlayerPrefs.Save();
    }

    void SetVolume(float v)
    {
        AudioListener.volume = v;
        PlayerPrefs.SetFloat(VolumeKey, v);
        UpdateVolumeLabel(v);
    }

    void UpdateVolumeLabel(float v) { if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(v * 100f) + "%"; }

    // ---------- Edit-time UI building ----------

    // Creates the settings UI as scene objects under this object (replacing an old "Settings UI").
    [ContextMenu("Build UI")]
    public void BuildUI()
    {
        Transform old = transform.Find("Settings UI");
        if (old != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject); else
#endif
            Destroy(old.gameObject);
        }

        var root = new GameObject("Settings UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        root.layer = LayerMask.NameToLayer("UI");
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;   // under the game over panel (100)
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Pause panel first so the settings button draws on top.
        Image bg = Box("Pause Panel", root.transform, backdrop);
        Stretch(bg.rectTransform);
        pausePanel = bg.gameObject;

        Image card = Box("Card", pausePanel.transform, panelColor);
        card.rectTransform.sizeDelta = new Vector2(760, 520);
        var outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = accent; outline.effectDistance = new Vector2(4, -4);

        Label("Title", card.transform, titleFont, 90, new Vector2(0, 170), new Vector2(700, 120)).text = "PAUSED";
        Label("Volume Label", card.transform, bodyFont, 40, new Vector2(-230, 30), new Vector2(240, 60)).text = "VOLUME";
        volumeValue = Label("Volume Value", card.transform, bodyFont, 40, new Vector2(270, 30), new Vector2(140, 60));
        volumeValue.text = "100%";
        volumeSlider = BuildSlider(card.transform, new Vector2(0, -40), new Vector2(560, 36));

        Image resume = Box("Resume Button", card.transform, accent);
        resume.rectTransform.anchoredPosition = new Vector2(0, -170);
        resume.rectTransform.sizeDelta = new Vector2(320, 100);
        resumeButton = resume.gameObject.AddComponent<Button>();
        SetColors(resumeButton);
        Label("Text", resume.transform, titleFont, 50, Vector2.zero, new Vector2(320, 100)).text = "RESUME";

        // Settings button, top-right corner.
        Image btnImg = Box("Settings Button", root.transform, Color.white);
        btnImg.sprite = buttonIcon;
        btnImg.preserveAspect = true;
        RectTransform br = btnImg.rectTransform;
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(1f, 1f);
        br.anchoredPosition = new Vector2(-buttonMargin.x, -buttonMargin.y);
        br.sizeDelta = new Vector2(buttonSize, buttonSize);
        settingsButton = btnImg.gameObject.AddComponent<Button>();
        SetColors(settingsButton);

        pausePanel.SetActive(false);   // hidden while editing; opened by the button
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.Undo.RegisterCreatedObjectUndo(root, "Build Settings UI");
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }

    Slider BuildSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Volume Slider", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchoredPosition = pos; r.sizeDelta = size;

        Image track = Box("Background", go.transform, new Color(1f, 1f, 1f, 0.15f));
        Stretch(track.rectTransform);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        Stretch((RectTransform)fillArea.transform);
        Image fill = Box("Fill", fillArea.transform, accent);
        Stretch(fill.rectTransform);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        Stretch((RectTransform)handleArea.transform);
        Image handle = Box("Handle", handleArea.transform, Color.white);
        handle.rectTransform.anchorMin = new Vector2(0, 0);
        handle.rectTransform.anchorMax = new Vector2(0, 1);
        handle.rectTransform.offsetMin = new Vector2(-22, -14);
        handle.rectTransform.offsetMax = new Vector2(22, 14);

        var s = go.AddComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.SetValueWithoutNotify(1f);
        return s;
    }

    static void SetColors(Button b)
    {
        var c = b.colors;
        c.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
        c.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = c;
    }

    static Image Box(string name, Transform parent, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        var img = go.GetComponent<Image>();
        img.color = c;
        return img;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = box;
        return t;
    }
}
