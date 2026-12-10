using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MusicTrack
{
    public AudioClip clip;
    [Tooltip("Seconds into this track when HYPED UP starts. 0 = this track never triggers HYPED UP.")]
    public float hypeUpPoint;
    [Tooltip("Worked out for you: length of one bar in seconds (hype up point / bars before hype).")]
    public float barLength;
}

// Plays a list of tracks: when one ends, a random other one starts.
// Other scripts listen to OnTrackStarted and read SongTime / CurrentTrack.
[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    public List<MusicTrack> tracks = new List<MusicTrack>();
    [Tooltip("Every track's hype up point lands on this bar.")]
    public int barsBeforeHype = 11;
    [Range(0f, 1f)] public float volume = 0.6f;
    public bool keepPlayingOnRestart = false;

    public MusicTrack CurrentTrack { get; private set; }
    public int CurrentIndex { get; private set; } = -1;
    public float SongTime => source != null && source.clip != null ? source.time : 0f;
    public float CurrentBarLength => BarLengthOf(CurrentTrack);

    // Fires every time a new track starts playing.
    public System.Action<MusicTrack> OnTrackStarted;

    AudioSource source;
    bool paused;

    public float BarLengthOf(MusicTrack t) =>
        t != null && t.hypeUpPoint > 0f ? t.hypeUpPoint / Mathf.Max(1, barsBeforeHype) : 0f;

    void OnValidate()
    {
        if (tracks == null) return;
        foreach (MusicTrack t in tracks) if (t != null) t.barLength = BarLengthOf(t);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);   // a copy from the reloaded scene; keep the original playing
            return;
        }
        Instance = this;
        if (keepPlayingOnRestart) DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.loop = false;
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D, same volume everywhere
        source.volume = volume;
    }

    // Started in Start so listeners that subscribe in their own Start/Awake still get the first track.
    void Start()
    {
        if (Instance == this && CurrentTrack == null) PlayNext();
    }

    void Update()
    {
        if (source == null || CurrentTrack == null) return;
        source.volume = volume;
        // Track finished on its own: start another one.
        if (!paused && !source.isPlaying) PlayNext();
    }

    // Picks a random track, avoiding the one that just played when there is a choice.
    [ContextMenu("Play Next Track")]
    public void PlayNext()
    {
        var choices = new List<int>();
        for (int i = 0; i < tracks.Count; i++)
            if (tracks[i] != null && tracks[i].clip != null && i != CurrentIndex)
                choices.Add(i);
        if (choices.Count == 0 && CurrentIndex >= 0 && tracks[CurrentIndex]?.clip != null)
            choices.Add(CurrentIndex);   // only one usable track: replay it
        if (choices.Count == 0) return;

        CurrentIndex = choices[Random.Range(0, choices.Count)];
        CurrentTrack = tracks[CurrentIndex];
        source.clip = CurrentTrack.clip;
        source.time = 0f;
        source.Play();
        paused = false;
        OnTrackStarted?.Invoke(CurrentTrack);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Play() { paused = false; source.UnPause(); }
    public void Pause() { paused = true; source.Pause(); }
    public void Stop() { paused = true; source.Stop(); }
}
