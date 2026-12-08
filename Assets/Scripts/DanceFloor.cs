using System.Collections;
using UnityEngine;

public class DanceFloor : MonoBehaviour
{
    public Tile tilePrefab;
    public float tileSize = 1.1f;
    public float bpm = 100f;

    [Header("Beat Warning")]
    public float warnTime = 0.5f;     // seconds before each beat that tiles start blinking
    public float blinkRate = 0.1f;    // seconds per blink step

    [Header("Game Over Blink")]
    public float blinkInterval = 0.2f;
    public int blinkCount = 6;

    public System.Action OnBeatEvent;

    const int Size = 5;
    float Offset => (Size - 1) / 2f;
    Tile[,] tiles = new Tile[Size, Size];
    float beatInterval, nextBeat;
    bool isGameOver;
    bool previewShowingNext;

    void Start()
    {
        beatInterval = 60f / bpm;
        nextBeat = Time.time + beatInterval;

        // Pick up the tiles that already exist as children (built in the editor)
        tiles = new Tile[Size, Size];
        Tile[] found = GetComponentsInChildren<Tile>();
        for (int i = 0; i < found.Length && i < Size * Size; i++)
        {
            int x = i / Size;
            int z = i % Size;
            tiles[x, z] = found[i];
            found[i].holdNextBeat = false;
            found[i].SetState(TileState.Blue);
            found[i].SetNext(RollState());
        }
    }

    void Update()
    {
        if (isGameOver) return;

        if (Time.time >= nextBeat)
        {
            OnBeat();
            nextBeat += beatInterval;
        }

        UpdatePreview();
    }

    TileState RollState()
    {
        float r = Random.value;
        if (r < 0.55f) return TileState.Blue;
        if (r < 0.75f) return TileState.Red;
        if (r < 0.90f) return TileState.Green;
        return TileState.Purple;
    }

    void OnBeat()
    {
        foreach (Tile t in tiles)
        {
            if (t == null) continue;

            bool wasHold = t.holdNextBeat;   // this beat's state came from a green hold
            t.SetState(t.NextState);         // apply the state that was blinking

            if (t.State == TileState.Green && !wasHold)
            {
                t.SetNext(TileState.Green);  // fresh green stays green one more beat
                t.holdNextBeat = true;
            }
            else
            {
                t.holdNextBeat = false;
                t.SetNext(RollState());
            }
        }

        previewShowingNext = false;
        OnBeatEvent?.Invoke();
    }

    void UpdatePreview()
    {
        float timeLeft = nextBeat - Time.time;
        bool showNext = timeLeft <= warnTime && Mathf.FloorToInt(timeLeft / blinkRate) % 2 == 0;

        if (showNext == previewShowingNext) return;
        previewShowingNext = showNext;

        foreach (Tile t in tiles)
            if (t != null) t.ShowPreview(showNext);
    }

    public IEnumerator GameOverBlink()
    {
        isGameOver = true;   // stops the beat so nothing else changes

        for (int i = 0; i < blinkCount; i++)
        {
            foreach (Tile t in tiles)
            {
                if (t == null) continue;
                if (i % 2 == 0) t.SetState(TileState.Red);
                else t.SetDark();
            }
            yield return new WaitForSeconds(blinkInterval);
        }
    }

    public Tile GetTileAt(Vector3 worldPos)
    {
        Vector3 local = worldPos - transform.position;
        int x = Mathf.RoundToInt(local.x / tileSize + Offset);
        int z = Mathf.RoundToInt(local.z / tileSize + Offset);
        if (x < 0 || x >= Size || z < 0 || z >= Size) return null;
        return tiles[x, z];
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