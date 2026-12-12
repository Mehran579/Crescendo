using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// After-death panel: this run's score and time, earlier runs from this session (newest first),
// the personal best, a celebration when a new best is set, and Restart / Quit buttons.
// The whole panel is built at start on its own screen canvas; set the two fonts in the Inspector.
public class GameOverPanel : MonoBehaviour
{
    public struct Run { public int number; public int score; public float time; }

    // Runs played this session (kept across scene reloads, cleared when the game closes).
    static readonly List<Run> sessionRuns = new List<Run>();
    const string BestKey = "BestScore";
    const string BestTimeKey = "BestTime";

    [Header("Fonts")]
    [Tooltip("Big headline font (Kablammo).")]
    public TMP_FontAsset titleFont;
    [Tooltip("Score / body font (Rubik Burned).")]
    public TMP_FontAsset bodyFont;

    [Header("Look")]
    public Color backdrop = new Color(0.03f, 0.01f, 0.08f, 0.85f);
    public Color panelColor = new Color(0.08f, 0.04f, 0.18f, 0.95f);
    public Color accent = new Color(1f, 0.2f, 0.6f);
    public Color gold = new Color(1f, 0.82f, 0.2f);
    public Color textColor = Color.white;
    public Color dimText = new Color(0.75f, 0.7f, 0.9f);
    [Range(1, 10)] public int maxPreviousRuns = 5;

    [Header("Scenes")]
    [Tooltip("Build index Quit loads.")]
    public int quitSceneIndex = 0;

    GameObject root;
    CanvasGroup group;
    RectTransform card;
    TMP_Text title, scoreText, timeText, bestText, badge, runsText;
    Image cardImage;
    bool newBest, shown;

    void Awake()
    {
        Build();
        root.SetActive(false);
    }

    public static string FormatTime(float s)
    {
        int m = Mathf.FloorToInt(s / 60f);
        return $"{m}:{Mathf.FloorToInt(s % 60f):00}";
    }

    public void Show(int score, float time, float delay)
    {
        if (shown) return;
        shown = true;

        int prevBest = PlayerPrefs.GetInt(BestKey, 0);
        bool hadBest = PlayerPrefs.HasKey(BestKey);
        newBest = score > prevBest || (!hadBest && score > 0);
        if (newBest)
        {
            PlayerPrefs.SetInt(BestKey, score);
            PlayerPrefs.SetFloat(BestTimeKey, time);
            PlayerPrefs.Save();
        }
        int best = Mathf.Max(score, prevBest);
        float bestTime = newBest ? time : PlayerPrefs.GetFloat(BestTimeKey, time);

        // Earlier runs, newest first (e.g. Run 3, Run 2, Run 1).
        var sb = new System.Text.StringBuilder();
        int shownRuns = 0;
        for (int i = sessionRuns.Count - 1; i >= 0 && shownRuns < maxPreviousRuns; i--, shownRuns++)
        {
            Run r = sessionRuns[i];
            sb.AppendLine($"Run {r.number}    {r.score} pts    {FormatTime(r.time)}");
        }
        sessionRuns.Add(new Run { number = sessionRuns.Count + 1, score = score, time = time });

        title.text = newBest ? "NEW BEST!" : "GAME OVER";
        title.color = newBest ? gold : accent;
        scoreText.text = $"{score}";
        scoreText.color = newBest ? gold : textColor;
        timeText.text = $"Survived  {FormatTime(time)}";
        bestText.text = newBest ? (hadBest ? $"Old best  {prevBest}" : "First record!") : $"Personal best  {best}   ({FormatTime(bestTime)})";
        bestText.color = newBest ? gold : dimText;
        badge.gameObject.SetActive(newBest);
        runsText.text = sb.Length > 0 ? "THIS SESSION\n" + sb.ToString().TrimEnd() : "";
        cardImage.color = newBest ? Color.Lerp(panelColor, gold, 0.12f) : panelColor;

        StartCoroutine(Appear(delay));
    }

    IEnumerator Appear(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        root.SetActive(true);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.35f;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            group.alpha = e;
            card.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, e);
            yield return null;
        }
        group.interactable = true;
        group.blocksRaycasts = true;
    }

    void Update()
    {
        if (shown && group != null && group.interactable)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) { Restart(); return; }
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { Quit(); return; }
        }
        if (!shown || !newBest || root == null || !root.activeSelf) return;
        // Awarding look: pulsing gold score and a wobbling badge.
        float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
        scoreText.transform.localScale = Vector3.one * (1f + 0.06f * p);
        scoreText.color = Color.Lerp(gold, Color.white, p * 0.5f);
        badge.transform.localRotation = Quaternion.Euler(0f, 0f, -12f + Mathf.Sin(Time.unscaledTime * 3f) * 4f);
        title.color = Color.Lerp(gold, accent, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    public void Quit() => SceneManager.LoadScene(quitSceneIndex);

    // ---------- UI building ----------

    void Build()
    {
        root = new GameObject("Game Over UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        root.layer = LayerMask.NameToLayer("UI");
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;

        Image bg = Box("Backdrop", root.transform, backdrop);
        Stretch(bg.rectTransform);

        cardImage = Box("Card", root.transform, panelColor);
        card = cardImage.rectTransform;
        card.sizeDelta = new Vector2(900, 900);
        var outline = cardImage.gameObject.AddComponent<Outline>();
        outline.effectColor = accent; outline.effectDistance = new Vector2(4, -4);

        title = Label("Title", card, titleFont, 110, new Vector2(0, 340), new Vector2(860, 150));
        Label("Score Label", card, bodyFont, 34, new Vector2(0, 230), new Vector2(800, 50)).text = "SCORE";
        scoreText = Label("Score", card, titleFont, 150, new Vector2(0, 130), new Vector2(800, 170));
        timeText = Label("Time", card, bodyFont, 44, new Vector2(0, 20), new Vector2(800, 60));
        bestText = Label("Best", card, bodyFont, 36, new Vector2(0, -40), new Vector2(800, 55));

        badge = Label("New Best Badge", card, titleFont, 44, new Vector2(330, 230), new Vector2(260, 70));
        badge.text = "RECORD!";
        badge.color = gold;
        badge.gameObject.SetActive(false);

        runsText = Label("Session Runs", card, bodyFont, 30, new Vector2(0, -175), new Vector2(800, 210));
        runsText.color = dimText;
        runsText.alignment = TextAlignmentOptions.Top;
        runsText.lineSpacing = 8f;

        Button("Restart", card, new Vector2(-200, -370), accent, Restart);
        Button("Quit", card, new Vector2(200, -370), new Color(0.3f, 0.25f, 0.5f), Quit);

        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            Debug.LogWarning("GameOverPanel: no EventSystem in the scene, the buttons won't be clickable.");
    }

    static Image Box(string name, Transform parent, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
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
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = textColor;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        var r = t.rectTransform;
        r.anchoredPosition = pos;
        r.sizeDelta = box;
        return t;
    }

    void Button(string label, Transform parent, Vector2 pos, Color c, UnityEngine.Events.UnityAction onClick)
    {
        Image img = Box(label + " Button", parent, c);
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = new Vector2(320, 100);
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colors;
        b.onClick.AddListener(onClick);
        TMP_Text t = Label("Text", img.transform, titleFont, 50, Vector2.zero, new Vector2(320, 100));
        t.text = label.ToUpper();
    }
}
