using UnityEngine;

// HYPED UP follows the music: when a track starts, wait for its hype up point,
// stay HYPED UP for 'hypedDuration', then wait (Cooldown) until the next track starts.
public class HypedUpManager : MonoBehaviour
{
    [Header("HYPED UP")]
    public float hypedDuration = 10f;
    [Tooltip("How much faster tile patterns run while HYPED UP (2 = twice as fast).")]
    public float speedMultiplier = 2f;

    // Normal = counting to this track's hype point, Hyped = active, Cooldown = waiting for the next track.
    public enum HypePhase { Normal, Hyped, Cooldown }
    public HypePhase Phase { get; private set; } = HypePhase.Cooldown;
    public bool IsHyped => Phase == HypePhase.Hyped;

    // Seconds until the current phase ends (infinite while waiting for the next track).
    public float PhaseTimeLeft => Phase switch
    {
        HypePhase.Normal when hypePoint > 0f => Mathf.Max(0f, hypePoint - SongTime),
        HypePhase.Hyped => Mathf.Max(0f, hypedDuration - timer),
        _ => float.PositiveInfinity
    };

    public System.Action<bool> OnHypedChanged;

    public float timer;   // time spent HYPED UP so far
    float hypePoint;
    MusicManager music;

    float SongTime => music != null ? music.SongTime : 0f;

    void Awake()
    {
        music = MusicManager.Instance != null ? MusicManager.Instance : FindAnyObjectByType<MusicManager>();
        if (music != null) music.OnTrackStarted += TrackStarted;
    }

    void Start()
    {
        if (music != null && music.CurrentTrack != null && Phase == HypePhase.Cooldown && hypePoint == 0f)
            TrackStarted(music.CurrentTrack);   // a track was already playing
    }

    void OnDestroy()
    {
        if (music != null) music.OnTrackStarted -= TrackStarted;
    }

    void TrackStarted(MusicTrack t)
    {
        hypePoint = t != null ? t.hypeUpPoint : 0f;
        Enter(hypePoint > 0f ? HypePhase.Normal : HypePhase.Cooldown);   // also ends any HYPED UP still running
    }

    void Update()
    {
        switch (Phase)
        {
            case HypePhase.Normal:
                if (SongTime >= hypePoint)
                {
                    Enter(HypePhase.Hyped);
                    timer = SongTime - hypePoint;   // stay in sync if this frame arrived late
                }
                break;
            case HypePhase.Hyped:
                timer += Time.deltaTime;
                if (timer >= hypedDuration) Enter(HypePhase.Cooldown);
                break;
        }
    }

    void Enter(HypePhase p)
    {
        bool wasHyped = IsHyped;
        Phase = p;
        timer = 0f;
        if (wasHyped != IsHyped) OnHypedChanged?.Invoke(IsHyped);
    }
}
