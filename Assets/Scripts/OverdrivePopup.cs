using TMPro;
using UnityEngine;

// Big "OVERDRIVE!!" punch-in when HYPED UP starts: slams in large, flickers, and fades out fast.
[RequireComponent(typeof(TMP_Text))]
public class OverdrivePopup : MonoBehaviour
{
    public HypedUpManager hyped;
    public string message = "OVERDRIVE!!";
    [Tooltip("Total time on screen, in seconds.")]
    public float duration = 0.8f;
    public float startScale = 2.2f;
    public float endScale = 1.15f;
    public Color colorA = new Color(1f, 0.15f, 0.35f);
    public Color colorB = new Color(1f, 0.9f, 0.2f);
    public float flickerInterval = 0.06f;
    public float shakeAngle = 4f;

    TMP_Text text;
    float t = -1f;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        text.text = message;
        Hide();
    }

    void Start()
    {
        if (hyped == null) hyped = FindAnyObjectByType<HypedUpManager>();
        if (hyped != null) hyped.OnHypedChanged += HypedChanged;
    }

    void OnDestroy()
    {
        if (hyped != null) hyped.OnHypedChanged -= HypedChanged;
    }

    void HypedChanged(bool isHyped) { if (isHyped) Play(); }

    [ContextMenu("Play")]
    public void Play()
    {
        text.text = message;
        t = 0f;
    }

    void Hide()
    {
        t = -1f;
        text.alpha = 0f;
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
    }

    void Update()
    {
        if (t < 0f) return;
        t += Time.unscaledDeltaTime;
        float p = t / Mathf.Max(0.05f, duration);
        if (p >= 1f) { Hide(); return; }

        // Slam in over the first 12%, then drift slightly bigger while fading out over the last 45%.
        float s = p < 0.12f ? Mathf.Lerp(startScale, 1f, Mathf.SmoothStep(0f, 1f, p / 0.12f))
                            : Mathf.Lerp(1f, endScale, (p - 0.12f) / 0.88f);
        transform.localScale = Vector3.one * s;
        transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-shakeAngle, shakeAngle) * (1f - p));

        bool flick = Mathf.FloorToInt(t / Mathf.Max(0.01f, flickerInterval)) % 2 == 0;
        Color c = flick ? colorA : colorB;
        c.a = p < 0.55f ? 1f : 1f - (p - 0.55f) / 0.45f;
        text.color = c;
    }
}
