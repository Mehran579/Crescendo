using UnityEngine;

// Put this on BOTH players (keyboard and mouse).
public class DancePlayer : MonoBehaviour
{
    public DanceFloor floor;
    public DanceStats stats;

    Tile current;

    void Start() => floor.OnBeatEvent += CheckTile;

    void OnDestroy()
    {
        if (floor != null) floor.OnBeatEvent -= CheckTile;
        if (current != null) current.PlayerLeft();
    }

    void Update()
    {
        Tile t = floor.GetTileAt(transform.position);
        if (t == current) return;

        if (current != null) current.PlayerLeft();
        current = t;
        if (current != null) current.PlayerEntered();
    }

    void CheckTile()
    {
        Tile t = floor.GetTileAt(transform.position);
        if (t == null) return;

        switch (t.State)
        {
            case TileState.Blue: stats.score += 10 * stats.scoreMultiplier; break;
            case TileState.Red: stats.health -= 1; break;
            case TileState.Green: break;   // safe, no effect
            case TileState.Purple: stats.score += 50 * stats.scoreMultiplier; break;
        }

        Debug.Log($"{name} on {t.State} | Score: {stats.score} | Health: {stats.health}");
    }
}