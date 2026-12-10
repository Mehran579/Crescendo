using UnityEngine;

// Put this on BOTH players. Each player is checked independently:
// standing on an active red tile costs 1 life, at most once per pattern;
// standing on an active green tile heals 1 life, at most once per pattern.
public class DancePlayer : MonoBehaviour
{
    public DanceFloor floor;
    public DanceStats stats;

    [Header("Effects")]
    [Tooltip("Effect on this player, played each time they heal.")]
    public GameObject healEffect;
    [Tooltip("Effect on this player, played each time they take damage.")]
    public GameObject damageEffect;

    [Header("Camera shake on damage")]
    public CameraShake cameraShake;
    public float shakeDuration = 0.25f;
    public float shakeStrength = 0.15f;

    public bool hitThisPattern;
    public bool healedThisPattern;
    // True while the player is mid-dash: tiles passed over during a dash never hurt.
    public bool isDashing;
    public Tile CurrentTile { get; private set; }

    // True while the player is stopped on the tile (not dashing across it).
    public bool IsStandingOn(Tile t) => t != null && !isDashing && CurrentTile == t;

    PlayerControllerKeyboard keyboard;
    PlayerControllerMouse mouse;

    void Awake()
    {
        // The effects sit on the player and would otherwise play once at the start.
        StopEffect(healEffect);
        StopEffect(damageEffect);
    }

    void Start()
    {
        keyboard = GetComponent<PlayerControllerKeyboard>();
        mouse = GetComponent<PlayerControllerMouse>();
        if (cameraShake == null) cameraShake = FindAnyObjectByType<CameraShake>();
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
            PlayEffect(healEffect);
        }

        if (hitThisPattern) return;

        // Green (safe) and yellow (warning) never hurt; only a fully red tile does.
        if (CurrentTile.State == TileState.Red && !CurrentTile.IsTransitioning)
        {
            hitThisPattern = true;
            stats.health -= 1;
            PlayEffect(damageEffect);
            if (cameraShake != null) cameraShake.Shake(shakeDuration, shakeStrength);
        }
    }

    static void PlayEffect(GameObject fx)
    {
        if (fx == null) return;
        if (!fx.activeSelf) fx.SetActive(true);
        foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Clear(false);
            ps.Play(false);
        }
    }

    static void StopEffect(GameObject fx)
    {
        if (fx == null) return;
        foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
