using UnityEngine;

public enum TileState { Blue, Red, Green, Purple }

public class Tile : MonoBehaviour
{
    [Header("Tile Colors")]
    public Color blueColor = Color.blue;
    public Color redColor = Color.red;
    public Color greenColor = Color.green;
    public Color purpleColor = new Color(0.6f, 0.2f, 0.9f);

    [Header("Glow")]
    public float normalGlow = 2f;
    public float steppedGlow = 5f;   // glow while a player stands on the tile

    public TileState State { get; private set; }
    public TileState NextState { get; private set; }
    public bool holdNextBeat;

    Renderer rend;
    Color currentColor = Color.white;
    int occupants;

    void Awake() => rend = GetComponent<Renderer>();

    Color ColorFor(TileState s) => s switch
    {
        TileState.Blue => blueColor,
        TileState.Red => redColor,
        TileState.Green => greenColor,
        TileState.Purple => purpleColor,
        _ => Color.white
    };

    public void SetState(TileState s)
    {
        State = s;
        currentColor = ColorFor(s);
        ApplyColor();
    }

    public void SetNext(TileState s) => NextState = s;

    // Blink helper: shows the incoming color or the current one, without changing State.
    public void ShowPreview(bool showNext)
    {
        currentColor = ColorFor(showNext ? NextState : State);
        ApplyColor();
    }

    public void SetDark()
    {
        currentColor = Color.black;
        ApplyColor();
    }

    public void PlayerEntered()
    {
        occupants++;
        ApplyColor();
    }

    public void PlayerLeft()
    {
        occupants = Mathf.Max(0, occupants - 1);
        ApplyColor();
    }

    void ApplyColor()
    {
        float glow = occupants > 0 ? steppedGlow : normalGlow;

        // Built-in/Standard shader. For URP use "_BaseColor" instead of material.color.
        rend.material.color = currentColor;
        rend.material.EnableKeyword("_EMISSION");
        rend.material.SetColor("_EmissionColor", currentColor * glow);
    }
}