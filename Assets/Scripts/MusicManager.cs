using UnityEngine;

// Plays the background music on a loop. Survives scene reloads (game over restart)
// so the music keeps playing instead of starting over.
[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    public AudioClip music;
    [Range(0f, 1f)] public float volume = 0.6f;
    public bool keepPlayingOnRestart = true;

    AudioSource source;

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
        source.clip = music;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D, same volume everywhere
        source.volume = volume;
        if (music != null) source.Play();
    }

    void Update()
    {
        if (source != null) source.volume = volume;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Play() { if (!source.isPlaying) source.Play(); }
    public void Pause() => source.Pause();
    public void Stop() => source.Stop();
}
