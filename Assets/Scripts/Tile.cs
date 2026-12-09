using System.Collections;
using UnityEngine;

public enum TileState { Blue, Yellow, Red, Green, Purple }

public class Tile : MonoBehaviour
{
    [Header("Tile Colors")]
    public Color blueColor = new Color(0.15f, 0.35f, 1f);
    public Color yellowColor = new Color(1f, 0.85f, 0.1f);
    public Color redColor = new Color(1f, 0.1f, 0.1f);
    public Color greenColor = Color.green;
    public Color purpleColor = new Color(0.6f, 0.2f, 0.9f);

    // The state that counts for gameplay. It switches only when the colour fade has finished.
    public TileState State { get; private set; } = TileState.Blue;
    public bool IsTransitioning { get; private set; }

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    Renderer rend;
    MaterialPropertyBlock block;
    Color currentColor;
    Coroutine fade;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        currentColor = blueColor;
        ApplyColor(currentColor);
    }

    public Color ColorFor(TileState s) => s switch
    {
        TileState.Blue => blueColor,
        TileState.Yellow => yellowColor,
        TileState.Red => redColor,
        TileState.Green => greenColor,
        TileState.Purple => purpleColor,
        _ => Color.white
    };

    // Instantly sets a state (used at start-up).
    public void SetStateImmediate(TileState s)
    {
        if (fade != null) StopCoroutine(fade);
        IsTransitioning = false;
        State = s;
        currentColor = ColorFor(s);
        ApplyColor(currentColor);
    }

    // Smoothly fades to a new state; the state applies once the fade ends.
    public void TransitionTo(TileState s, float duration)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(FadeRoutine(s, duration));
    }

    IEnumerator FadeRoutine(TileState target, float duration)
    {
        IsTransitioning = true;
        Color from = currentColor;
        Color to = ColorFor(target);
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            currentColor = Color.Lerp(from, to, Mathf.Clamp01(t / duration));
            ApplyColor(currentColor);
            yield return null;
        }
        currentColor = to;
        ApplyColor(currentColor);
        State = target;
        IsTransitioning = false;
        fade = null;
    }

    void ApplyColor(Color c)
    {
        if (rend == null) return;
        rend.GetPropertyBlock(block);
        block.SetColor(BaseColorId, c);
        block.SetColor(ColorId, c);
        rend.SetPropertyBlock(block);
    }
}
