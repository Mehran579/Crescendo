using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Runs danger patterns one at a time: Blue -> Yellow (warning) -> Red (danger) -> Blue, then a gap.
public class DanceFloor : MonoBehaviour
{
    public Tile tilePrefab;
    public float tileSize = 1.1f;

    [Header("Timing (seconds)")]
    public float dangerDuration = 1.5f;
    public float transitionDuration = 0.3f;
    public float gapBeforeNextPattern = 0.5f;
    public float startDelay = 1.5f;

    [Header("Levels (endless)")]
    public float secondsPerLevel = 10f;
    public float elapsedTime;          // play time since patterns started
    public int patternsCompleted;

    [Header("Pattern Size (tiles per pattern)")]
    [Tooltip("Dangerous tiles at level 1.")]
    public int minDangerTiles = 3;
    [Tooltip("Extra dangerous tiles added per level (0.5 = one more every 2 levels).")]
    public float dangerTilesPerLevel = 0.5f;
    [Tooltip("Cap: never more dangerous tiles than this, however long the game runs.")]
    [UnityEngine.Serialization.FormerlySerializedAs("maxDangerTiles")]
    public int maxNoOfDangerousTiles = 15;

    [Header("Warning (yellow) time")]
    [Tooltip("Warning time at level 1, in seconds.")]
    public float startWarningDelay = 1.5f;
    [Tooltip("Seconds taken off the warning time per level.")]
    public float warningDecreasePerLevel = 0.07f;
    [Tooltip("Cap: the warning never gets shorter than this.")]
    public float minWarningDelay = 0.6f;

    [Header("Healing tiles (purple -> green)")]
    [Tooltip("Chance per pattern that a healing tile appears (0.15 = about 1 pattern in 7).")]
    [Range(0f, 1f)] public float healChance = 0.15f;
    [Tooltip("Patterns that must pass after a heal before another can appear.")]
    public int minPatternsBetweenHeals = 3;
    [Tooltip("Random number of healing tiles per pattern (inclusive).")]
    public Vector2Int healTilesPerPattern = new Vector2Int(1, 3);
    int patternsSinceHeal = 999;

    [Header("Player speed (per level)")]
    [Tooltip("Extra player speed per level above 1 (0.03 = +3% per level).")]
    public float playerSpeedPerLevel = 0.03f;
    [Tooltip("Cap: players never move faster than this multiple of their base speed.")]
    public float maxPlayerSpeedMultiplier = 1.6f;

    // Multiplier for player walk and dash speed at the current level (1 at level 1).
    public float PlayerSpeedFactor =>
        Mathf.Clamp(1f + playerSpeedPerLevel * (CurrentLevel - 1), 1f, Mathf.Max(1f, maxPlayerSpeedMultiplier));

    public enum Phase { Idle, Warning, Danger, Reset, Gap }
    public Phase CurrentPhase { get; private set; } = Phase.Idle;

    public System.Action OnPatternStart;

    [Header("HYPED UP")]
    public HypedUpManager hyped;
    // Patterns run this many times faster while HYPED UP.
    public float SpeedFactor => hyped != null && hyped.IsHyped ? Mathf.Max(0.01f, hyped.speedMultiplier) : 1f;

    // Endless: the level keeps rising; difficulty values are capped separately.
    public int CurrentLevel => 1 + Mathf.FloorToInt(elapsedTime / Mathf.Max(0.01f, secondsPerLevel));

    bool running;

    [Header("Debug")]
    [Tooltip("Show the current level on screen (and in the Console) each time it goes up.")]
    public bool debugLevel = false;
    [Tooltip("How long the on-screen level message stays up, in seconds.")]
    public float debugShowTime = 2f;

    // Fires with the new level each time it goes up.
    public System.Action<int> OnLevelChanged;

    int lastLevel = 1;
    float debugTimer;
    GUIStyle debugStyle;

    void Update()
    {
        if (running) elapsedTime += Time.deltaTime;

        int level = CurrentLevel;
        if (level != lastLevel)
        {
            lastLevel = level;
            OnLevelChanged?.Invoke(level);
            if (debugLevel)
            {
                debugTimer = debugShowTime;
                Debug.Log($"[DanceFloor] Level {level}  |  danger tiles {DangerTileCount()}  |  warning {CurrentWarningTime:0.00}s  |  player speed x{PlayerSpeedFactor:0.00}");
            }
        }
        if (debugTimer > 0f) debugTimer -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (!debugLevel || debugTimer <= 0f) return;
        if (debugStyle == null)
            debugStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 40,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        float a = Mathf.Clamp01(debugTimer / 0.5f);   // fade out over the last half second
        Rect r = new Rect(0, Screen.height * 0.18f, Screen.width, 60);
        GUI.color = new Color(0, 0, 0, 0.7f * a);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), $"LEVEL {lastLevel}", debugStyle);
        GUI.color = new Color(1f, 0.9f, 0.2f, a);
        GUI.Label(r, $"LEVEL {lastLevel}", debugStyle);
        GUI.color = Color.white;
    }

    public float CurrentWarningTime =>
        Mathf.Max(minWarningDelay, startWarningDelay - warningDecreasePerLevel * (CurrentLevel - 1));

    const int Size = 5;
    float Offset => (Size - 1) / 2f;
    Tile[,] tiles = new Tile[Size, Size];
    readonly List<Tile> allTiles = new List<Tile>();

    void Start()
    {
        // Place each existing child tile in the grid by its position, not hierarchy order.
        tiles = new Tile[Size, Size];
        allTiles.Clear();
        foreach (Tile t in GetComponentsInChildren<Tile>())
        {
            Vector2Int c = CellOf(t.transform.position);
            if (c.x < 0 || c.x >= Size || c.y < 0 || c.y >= Size) continue;
            tiles[c.x, c.y] = t;
            allTiles.Add(t);
            t.SetStateImmediate(TileState.Blue);
        }
        StartCoroutine(PatternLoop());
    }

    Vector2Int CellOf(Vector3 worldPos)
    {
        Vector3 local = worldPos - transform.position;
        return new Vector2Int(Mathf.RoundToInt(local.x / tileSize + Offset),
                              Mathf.RoundToInt(local.z / tileSize + Offset));
    }

    int DangerTileCount()
    {
        int n = minDangerTiles + Mathf.FloorToInt(dangerTilesPerLevel * (CurrentLevel - 1));
        return Mathf.Clamp(n, 1, Mathf.Max(1, maxNoOfDangerousTiles));
    }

    List<Tile> PickPattern()
    {
        var pool = new List<Tile>();
        foreach (Tile t in allTiles)
            if (t.State == TileState.Blue) pool.Add(t);   // never green/purple tiles

        int count = Mathf.Min(DangerTileCount(), pool.Count);
        var picked = new List<Tile>(count);
        for (int i = 0; i < count; i++)
        {
            int idx = Random.Range(0, pool.Count);
            picked.Add(pool[idx]);
            pool.RemoveAt(idx);
        }
        return picked;
    }

    // Rare heal: picks from blue tiles that are NOT in this pattern's danger set.
    List<Tile> PickHealTiles(List<Tile> danger)
    {
        var heal = new List<Tile>();
        patternsSinceHeal++;
        if (patternsSinceHeal <= minPatternsBetweenHeals || Random.value > healChance) return heal;

        var pool = new List<Tile>();
        foreach (Tile t in allTiles)
            if (t.State == TileState.Blue && !danger.Contains(t)) pool.Add(t);
        int count = Mathf.Min(
    Random.Range(healTilesPerPattern.x, healTilesPerPattern.y + 1),
    pool.Count
);
        for (int i = 0; i < count; i++)
        {
            int idx = Random.Range(0, pool.Count);
            heal.Add(pool[idx]);
            pool.RemoveAt(idx);
        }
        if (heal.Count > 0) patternsSinceHeal = 0;
        return heal;
    }

    IEnumerator PatternLoop()
    {
        yield return new WaitForSeconds(startDelay);
        running = true;

        while (true)
        {
            List<Tile> pattern = PickPattern();
            List<Tile> heal = PickHealTiles(pattern);
            OnPatternStart?.Invoke();

            // Warning: fade to yellow (heal tiles to purple), then hold for this level's warning time.
            CurrentPhase = Phase.Warning;
            float s = SpeedFactor;
            foreach (Tile t in pattern) t.TransitionTo(TileState.Yellow, transitionDuration / s);
            foreach (Tile t in heal) t.TransitionTo(TileState.Purple, transitionDuration / s);
            yield return new WaitForSeconds((transitionDuration + CurrentWarningTime) / s);

            // Danger: fade to red, then hold.
            CurrentPhase = Phase.Danger;
            s = SpeedFactor;
            foreach (Tile t in pattern) t.TransitionTo(TileState.Red, transitionDuration / s);
            foreach (Tile t in heal) t.TransitionTo(TileState.Green, transitionDuration / s);
            yield return new WaitForSeconds((transitionDuration + dangerDuration) / s);

            // Reset: back to blue.
            CurrentPhase = Phase.Reset;
            s = SpeedFactor;
            foreach (Tile t in pattern) t.TransitionTo(TileState.Blue, transitionDuration / s);
            foreach (Tile t in heal) t.TransitionTo(TileState.Blue, transitionDuration / s);
            yield return new WaitForSeconds(transitionDuration / s);

            // Gap before next pattern.
            CurrentPhase = Phase.Gap;
            yield return new WaitForSeconds(gapBeforeNextPattern / SpeedFactor);
            patternsCompleted++;
        }
    }

    // Grid helpers for dashing: cell (x = column along world X, y = row along world Z).
    public Vector2Int GetCell(Vector3 worldPos) => CellOf(worldPos);
    public bool IsInside(Vector2Int c) => c.x >= 0 && c.x < Size && c.y >= 0 && c.y < Size;
    public Vector3 CellCenter(Vector2Int c) =>
        transform.position + new Vector3((c.x - Offset) * tileSize, 0f, (c.y - Offset) * tileSize);

    public Tile GetTileAt(Vector3 worldPos)
    {
        Vector2Int c = CellOf(worldPos);
        if (c.x < 0 || c.x >= Size || c.y < 0 || c.y >= Size) return null;
        return tiles[c.x, c.y];
    }

    [ContextMenu("Build Floor")]
    void BuildFloor()
    {
        ClearFloor();
        for (int x = 0; x < Size; x++)
            for (int z = 0; z < Size; z++)
            {
                Vector3 pos = transform.position +
                    new Vector3((x - Offset) * tileSize, 0, (z - Offset) * tileSize);
#if UNITY_EDITOR
                Tile t = (Tile)UnityEditor.PrefabUtility.InstantiatePrefab(tilePrefab, transform);
                t.transform.position = pos;
#endif
            }
    }

    [ContextMenu("Clear Floor")]
    void ClearFloor()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
}
