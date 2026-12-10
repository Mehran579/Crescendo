using TMPro;
using UnityEngine;

// Shows the current bar of the playing track. Bar length = the track's hype up point / bars before hype,
// so the count starts at 0, reaches 11 exactly at HYPED UP, keeps counting to the end of the track,
// and starts again from 0 when the next track begins.
[RequireComponent(typeof(TMP_Text))]
public class BarsDisplay : MonoBehaviour
{
    public string format = "Bar {0}";

    TMP_Text text;

    void Awake() => text = GetComponent<TMP_Text>();
    private void Start()
    {
        Debug.Log(gameObject);
    }
    void Update()
    {
        MusicManager m = MusicManager.Instance;
        float len = m != null ? m.CurrentBarLength : 0f;
        if (len <= 0f) { text.text = string.Format(format, 0); return; }

        int bar = Mathf.FloorToInt(m.SongTime / len + 0.0001f);
        text.text = string.Format(format, bar);
    }
}
