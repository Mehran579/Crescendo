using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Aesthetic audio equalizer: a row of glowing bars driven by the music's spectrum,
// mirrored so bass sits in the middle, with floating peak caps that fall slowly.
// Builds its bars at start; move/rotate/scale this object to place the whole equalizer.
public class SongEqualizer : MonoBehaviour
{
    [Header("Audio")]
    [Tooltip("Source to listen to. Empty = the MusicManager's music, else everything the listener hears.")]
    public AudioSource source;
    [Range(6, 13)] public int fftPower = 10;          // 2^10 = 1024 spectrum samples
    public FFTWindow window = FFTWindow.BlackmanHarris;
    [Tooltip("Browser builds only: scales the browser's audio levels to match the Editor. Raise if bars look low on the web.")]
    public float webglGain = 1f;

#if UNITY_WEBGL && !UNITY_EDITOR
    // Assets/Plugins/WebGL/SongEqualizerWebGL.jslib: Unity's spectrum is empty in WebGL,
    // so the browser's own audio analyser supplies it.
    [DllImport("__Internal")] static extern int EQ_Init(int fftSize);
    [DllImport("__Internal")] static extern int EQ_GetSpectrum(float[] data, int length);
#endif

    [Header("Bars")]
    [Tooltip("Bars on each side of the centre (total = 2x).")]
    [Range(4, 64)] public int barsPerSide = 24;
    public float width = 10f;                         // total width of the row
    [Range(0.1f, 1f)] public float barFill = 0.7f;    // bar width vs. its slot
    public float depth = 0.15f;
    public float minHeight = 0.05f;
    public float maxHeight = 3f;
    public float sensitivity = 40f;
    [Tooltip("Lifts the quieter high frequencies so the outer bars move too.")]
    public float highBoost = 3f;

    [Header("HYPED UP intensity")]
    [Tooltip("Normal play: the bars' ceiling wanders between these fractions of Max Height. Louder parts of the song push it towards the top value.")]
    [Range(0.1f, 1f)] public float normalCeilingMin = 0.4f;
    [Range(0.1f, 1f)] public float normalCeilingMax = 0.8f;
    [Tooltip("How quickly the normal ceiling follows the song's loudness (higher = faster).")]
    public float ceilingFollowSpeed = 1.5f;
    [Tooltip("Extra slow random drift of the normal ceiling, as a fraction (0 = none).")]
    [Range(0f, 0.3f)] public float ceilingWander = 0.1f;
    [Tooltip("Normal play: glow multiplier.")]
    [Range(0f, 1f)] public float normalGlowScale = 0.5f;
    [Tooltip("HYPED UP: extra sensitivity so bars hit their peaks.")]
    public float hypedSensitivityBoost = 1.4f;
    [Tooltip("Seconds to blend between normal and HYPED UP intensity.")]
    public float intensityBlendTime = 0.4f;
    public HypedUpManager hyped;

    [Header("Motion")]
    public float riseSpeed = 25f;
    public float fallSpeed = 6f;

    [Header("Peak caps")]
    public bool showPeaks = true;
    public float peakHeight = 0.06f;
    public float peakHold = 0.25f;
    public float peakFallSpeed = 1.5f;

    [Header("Look")]
    public Material barMaterial;
    public Gradient colors = DefaultGradient();
    [Tooltip("Glow strength (HDR). Works with Bloom.")]
    public float glow = 2.5f;
    public float loudGlowBoost = 3f;
    public Color peakColor = new Color(1f, 1f, 1f);

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    float[] spectrum;
    float[] levels;
    float[] peaks;
    float[] peakTimers;
    Transform[] bars;
    Transform[] caps;
    Renderer[] barRenderers;
    MaterialPropertyBlock block;
    int[] bandStart, bandEnd;
    float intensity;   // 0 = normal, 1 = HYPED UP
    float loudness;    // smoothed overall level, 0..1
    float wanderSeed;

    static Gradient DefaultGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.15f, 0.6f), 0f),    // pink (bass, centre)
                new GradientColorKey(new Color(0.55f, 0.2f, 1f), 0.45f), // purple
                new GradientColorKey(new Color(0.1f, 0.8f, 1f), 1f),     // cyan (treble, edges)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    void Start()
    {
        if (source == null && MusicManager.Instance != null)
            source = MusicManager.Instance.GetComponent<AudioSource>();

        if (hyped == null) hyped = FindAnyObjectByType<HypedUpManager>();
        int samples = 1 << fftPower;
        spectrum = new float[samples];
#if UNITY_WEBGL && !UNITY_EDITOR
        EQ_Init(samples * 2);   // browser FFT size = 2x the number of bins
#endif
        wanderSeed = Random.value * 100f;
        levels = new float[barsPerSide];
        peaks = new float[barsPerSide];
        peakTimers = new float[barsPerSide];
        block = new MaterialPropertyBlock();

        BuildBands(samples);
        BuildBars();
    }

    // Logarithmic bands: each bar covers a wider slice of higher frequencies, like a real EQ.
    void BuildBands(int samples)
    {
        bandStart = new int[barsPerSide];
        bandEnd = new int[barsPerSide];
        float minBin = 1f, maxBin = samples * 0.5f;   // upper half is mostly empty for music
        for (int i = 0; i < barsPerSide; i++)
        {
            float a = minBin * Mathf.Pow(maxBin / minBin, (float)i / barsPerSide);
            float b = minBin * Mathf.Pow(maxBin / minBin, (float)(i + 1) / barsPerSide);
            bandStart[i] = Mathf.Clamp(Mathf.FloorToInt(a), 0, samples - 1);
            bandEnd[i] = Mathf.Clamp(Mathf.Max(bandStart[i] + 1, Mathf.FloorToInt(b)), 1, samples);
        }
    }

    void BuildBars()
    {
        int total = barsPerSide * 2;
        bars = new Transform[total];
        caps = new Transform[total];
        barRenderers = new Renderer[total];
        float slot = width / total;

        for (int i = 0; i < total; i++)
        {
            float x = -width * 0.5f + slot * (i + 0.5f);
            bars[i] = MakeCube("Bar " + i, x, slot * barFill, out barRenderers[i]);
            if (showPeaks)
            {
                caps[i] = MakeCube("Peak " + i, x, slot * barFill, out Renderer capR);
                block.Clear();
                block.SetColor(BaseColorId, peakColor);
                block.SetColor(EmissionId, peakColor * glow);
                capR.SetPropertyBlock(block);
            }
        }
    }

    Transform MakeCube(string n, float x, float w, out Renderer r)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = n;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(x, 0f, 0f);
        go.transform.localScale = new Vector3(w, minHeight, depth);
        r = go.GetComponent<Renderer>();
        if (barMaterial != null) r.sharedMaterial = barMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    void Update()
    {
        if (bars == null) return;

#if UNITY_WEBGL && !UNITY_EDITOR
        // Browser analyser hears all game audio (music + effects).
        int got = EQ_GetSpectrum(spectrum, spectrum.Length);
        if (got == 0) System.Array.Clear(spectrum, 0, spectrum.Length);
        else if (webglGain != 1f) for (int i = 0; i < got; i++) spectrum[i] *= webglGain;
#else
        if (source != null) source.GetSpectrumData(spectrum, 0, window);
        else AudioListener.GetSpectrumData(spectrum, 0, window);
#endif

        float dt = Time.deltaTime;
        bool isHyped = hyped != null && hyped.IsHyped;
        intensity = Mathf.MoveTowards(intensity, isHyped ? 1f : 0f, dt / Mathf.Max(0.01f, intensityBlendTime));
        float glowScale = Mathf.Lerp(normalGlowScale, 1f, intensity);
        float sens = sensitivity * Mathf.Lerp(1f, hypedSensitivityBoost, intensity);
        for (int i = 0; i < barsPerSide; i++)
        {
            float sum = 0f;
            for (int s = bandStart[i]; s < bandEnd[i]; s++) sum += spectrum[s];
            float avg = sum / (bandEnd[i] - bandStart[i]);

            // Boost higher bands (they carry less energy), then compress so loud bass doesn't clip.
            float boost = 1f + highBoost * i / Mathf.Max(1, barsPerSide - 1);
            float target = Mathf.Clamp01(Mathf.Sqrt(avg * sens * boost));

            float speed = target > levels[i] ? riseSpeed : fallSpeed;
            levels[i] = Mathf.MoveTowards(levels[i], target, speed * dt);

            if (levels[i] >= peaks[i]) { peaks[i] = levels[i]; peakTimers[i] = peakHold; }
            else if ((peakTimers[i] -= dt) <= 0f)
                peaks[i] = Mathf.Max(levels[i], peaks[i] - peakFallSpeed * dt);
        }

        // Normal play: the ceiling breathes between min and max with the song's loudness
        // (plus a slow drift), instead of a flat cap. HYPED UP lifts it to full height.
        float avgLevel = 0f;
        for (int i = 0; i < barsPerSide; i++) avgLevel += levels[i];
        avgLevel /= Mathf.Max(1, barsPerSide);
        loudness = Mathf.Lerp(loudness, Mathf.Clamp01(avgLevel * 1.6f), 1f - Mathf.Exp(-ceilingFollowSpeed * dt));
        float wander = (Mathf.PerlinNoise(wanderSeed, Time.time * 0.25f) - 0.5f) * 2f * ceilingWander;
        float normalCeiling = Mathf.Clamp(Mathf.Lerp(normalCeilingMin, normalCeilingMax, loudness) + wander,
                                          normalCeilingMin, normalCeilingMax);
        float heightScale = Mathf.Lerp(normalCeiling, 1f, intensity);

        // Mirror: bar index 0 (bass) sits in the middle and spreads outward.
        int total = barsPerSide * 2;
        for (int i = 0; i < total; i++)
        {
            int band = i < barsPerSide ? barsPerSide - 1 - i : i - barsPerSide;
            float lvl = levels[band];
            float h = Mathf.Lerp(minHeight, maxHeight, lvl * heightScale);

            Transform bar = bars[i];
            Vector3 sc = bar.localScale; sc.y = h; bar.localScale = sc;
            Vector3 p = bar.localPosition; p.y = h * 0.5f; bar.localPosition = p;

            Color c = colors.Evaluate((float)band / Mathf.Max(1, barsPerSide - 1));
            block.Clear();
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionId, c * ((glow + loudGlowBoost * lvl) * glowScale));
            barRenderers[i].SetPropertyBlock(block);

            if (caps[i] != null)
            {
                float ph = Mathf.Lerp(minHeight, maxHeight, peaks[band] * heightScale);
                Vector3 cs = caps[i].localScale; cs.y = peakHeight; caps[i].localScale = cs;
                Vector3 cp = caps[i].localPosition; cp.y = ph + peakHeight * 1.5f; caps[i].localPosition = cp;
            }
        }
    }
}
