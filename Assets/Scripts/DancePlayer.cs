using UnityEngine;

// Put this on BOTH players. Each player is checked independently:
// standing on an active red tile costs 1 life, at most once per pattern.
public class DancePlayer : MonoBehaviour
{
    public DanceFloor floor;
    public DanceStats stats;

    public bool hitThisPattern;
    public bool healedThisPattern;
    // True while the player is mid-dash: tiles passed over during a dash never hurt.
    public bool isDashing;
    public Tile CurrentTile { get; private set; }

    PlayerControllerKeyboard keyboard;
    PlayerControllerMouse mouse;

    void Start()
    {
        keyboard = GetComponent<PlayerControllerKeyboard>();
        mouse = GetComponent<PlayerControllerMouse>();
        floor.OnPatternStart += ResetHit;
    }

    void OnDestroy()
    {
        if (floor != null) floor.OnPatternStart -= ResetHit;
    }

    void ResetHit() { hitThisPattern = false; healedThisPattern = false; }

    void Update()
    {
        CurrentTile = floor.GetTileAt(transform.position);
        isDashing = (keyboard != null && keyboard.IsDashing) || (mouse != null && mouse.IsDashing);

        // Only the tile the player stops on counts, not ones crossed mid-dash.
        if (CurrentTile == null || isDashing) return;

        // A fully green tile heals +1, at most once per pattern.
        if (!healedThisPattern && CurrentTile.State == TileState.Green && !CurrentTile.IsTransitioning)
        {
            healedThisPattern = true;
            stats.health += 1;
        }

        if (hitThisPattern) return;

        // Green (safe) and yellow (warning) never hurt; only a fully red tile does.
        if (CurrentTile.State == TileState.Red && !CurrentTile.IsTransitioning)
        {
            hitThisPattern = true;
            stats.health -= 1;
        }
    }
}
