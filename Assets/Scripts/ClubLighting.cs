using System.Collections.Generic;
using UnityEngine;

// Club lighting rig, built at start around the DanceFloor:
// moving-head spots with visible beams, floor wash lights, lasers and a strobe.
// Everything follows the music's beat (bar length from MusicManager / 4 beats per bar),
// switches "programs" every few bars, builds up before HYPED UP and goes into OVERDRIVE during it.
public class ClubLighting : MonoBehaviour
{
    [Header("References (found automatically when empty)")]
    public DanceFloor floor;
    public HypedUpManager hyped;
    public Light mainLight;
    [Tooltip("Club/AdditiveBeam material used for beams and lasers.")]
    public Material beamMaterial;

    [Header("Overall")]
    [Tooltip("Master brightness for every club light, beam and laser. 1 = full.")]
    [Range(0f, 1.5f)] public float overallBrightness = 0.6f;
    [Tooltip("How hard the lights flash on each beat. 0 = steady, 1 = full flash.")]
    [Range(0f, 1f)] public float beatFlash = 0.5f;
    [Tooltip("How fast spotlights and lasers move. 1 = original speed.")]
    [Range(0.1f, 2f)] public float motionSpeed = 0.7f;
    [Tooltip("Turn the lasers on or off (also works while playing).")]
    public bool enableLasers = true;
    [Tooltip("Turn the strobe flashes on or off.")]
    public bool enableStrobe = true;

    [Header("Club mood (runtime only, restored on stop)")]
    public bool darkenScene = true;
    public float mainLightIntensity = 0.35f;
    public Color mainLightColor = new Color(0.45f, 0.4f, 1f);
    [Range(0f, 1f)] public float ambientScale = 0.35f;

    [Header("Beat")]
    public int beatsPerBar = 4;
    [Tooltip("Used when no track with a hype up point is playing.")]
    public float fallbackBpm = 124f;
    [Tooltip("A new light program every this many bars.")]
    public int barsPerProgram = 2;
    [Tooltip("Bars before HYPED UP where the lights build up.")]
    public float buildUpBars = 2f;

    [Header("Moving heads")]
    [Range(0, 12)] public int headCount = 6;
    public float headHeight = 4.5f;
    public float headBackOffset = 1f;
    public float beamLength = 7f;
    public float beamAngle = 14f;
    [Range(0f, 1f)] public float beamAlpha = 0.18f;
    public bool realHeadLights = true;
    public float headLightIntensity = 30f;
    public float sweepSpeed = 0.6f;

    [Header("Floor wash")]
    public float washIntensity = 6f;
    public float washRange = 6f;

    [Header("Lasers")]
    [Range(0, 24)] public int laserCount = 10;
    public float laserLength = 18f;
    public float laserWidth = 0.025f;
    public float laserFan = 70f;
    [Range(0f, 1f)] public float laserAlpha = 0.8f;

    [Header("Strobe")]
    public float strobeIntensity = 40f;
    public float strobeFlashTime = 0.05f;

    [Header("Colours")]
    public Color[] palette =
    {
        new Color(1f, 0.15f, 0.6f), new Color(0.2f, 0.5f, 1f), new Color(0.6f, 0.2f, 1f),
        new Color(0.1f, 1f, 0.8f), new Color(1f, 0.8f, 0.2f)
    };
    public Color[] overdrivePalette =
    {
        new Color(1f, 0.1f, 0.15f), Color.white, new Color(1f, 0.1f, 0.8f), new Color(1f, 0.5f, 0.05f)
    };

    public enum Program { Sweep, Mirror, Chase, Pulse, Lasers }
    public Program CurrentProgram { get; private set; }

    static readonly int ColorId = Shader.PropertyToID("_Color");

    readonly List<Transform> heads = new List<Transform>();
    readonly List<Light> headLights = new List<Light>();
    readonly List<Renderer> beams = new List<Renderer>();
    readonly List<Light> washes = new List<Light>();
    readonly List<LineRenderer> lasers = new List<LineRenderer>();
    Light strobe;
    MaterialPropertyBlock mpb;
    Vector3 center, size, rigBack;

    int lastBeat = -1, lastHalf = -1;
    float pulse, strobeTimer, hypeBlend, laserBlend, fallbackClock, nextBuildStrobe;

    // saved mood
    bool moodApplied;
    float savedIntensity, savedAmbientIntensity;
    Color savedColor, savedAmbient, savedSky, savedEquator, savedGround;
    bool savedUseTemp;

    void Start()
    {
        if (floor == null) floor = FindAnyObjectByType<DanceFloor>();
        if (hyped == null) hyped = FindAnyObjectByType<HypedUpManager>();
        if (mainLight == null)
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { mainLight = l; break; }
        mpb = new MaterialPropertyBlock();

        Bounds b = new Bounds(floor != null ? floor.transform.position : transform.position, Vector3.one * 10f);
        if (floor != null)
        {
            Renderer[] rs = floor.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) { b = rs[0].bounds; foreach (Renderer r in rs) b.Encapsulate(r.bounds); }
        }
        center = b.center; center.y = b.max.y;
        size = b.size;
        rigBack = new Vector3(center.x, center.y, center.z + size.z * 0.5f + headBackOffset);

        BuildHeads();
        BuildWashes();
        BuildLasers();
        strobe = MakeLight("Strobe", LightType.Point, center + Vector3.up * 5f, 25f);
        strobe.color = Color.white;
        ApplyMood(true);
    }

    Light MakeLight(string name, LightType type, Vector3 pos, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = type;
        l.range = range;
        l.intensity = 0f;
        l.shadows = LightShadows.None;
        return l;
    }

    void BuildHeads()
    {
        Mesh cone = BuildCone(beamLength, beamAngle, 24);
        Material coneMat = beamMaterial != null ? new Material(beamMaterial) : null;
        if (coneMat != null) { coneMat.SetFloat("_FadeAxis", 0f); coneMat.SetFloat("_UseEdge", 1f); }

        for (int i = 0; i < headCount; i++)
        {
            float k = headCount == 1 ? 0.5f : (float)i / (headCount - 1);
            Vector3 pos = rigBack + new Vector3((k - 0.5f) * size.x, headHeight, 0f);
            Light l = MakeLight($"Moving Head {i + 1}", LightType.Spot, pos, beamLength * 1.6f);
            l.spotAngle = beamAngle * 1.3f;
            l.innerSpotAngle = beamAngle * 0.6f;
            l.enabled = realHeadLights;
            heads.Add(l.transform);
            headLights.Add(l);

            var beam = new GameObject("Beam");
            beam.transform.SetParent(l.transform, false);
            beam.AddComponent<MeshFilter>().sharedMesh = cone;
            var mr = beam.AddComponent<MeshRenderer>();
            mr.sharedMaterial = coneMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            beams.Add(mr);
        }
    }

    void BuildWashes()
    {
        for (int i = 0; i < 4; i++)
        {
            float sx = (i % 2 == 0 ? -0.45f : 0.45f) * size.x;
            float sz = (i < 2 ? -0.45f : 0.45f) * size.z;
            washes.Add(MakeLight($"Floor Wash {i + 1}", LightType.Point, center + new Vector3(sx, 0.8f, sz), washRange));
        }
    }

    void BuildLasers()
    {
        if (beamMaterial == null) return;
        Material laserMat = new Material(beamMaterial);
        laserMat.SetFloat("_FadeAxis", 1f);
        laserMat.SetFloat("_UseEdge", 0f);
        laserMat.SetFloat("_Falloff", 0.8f);
        laserMat.SetColor(ColorId, Color.white);
        for (int i = 0; i < laserCount; i++)
        {
            var go = new GameObject($"Laser {i + 1}");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = laserMat;
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.textureMode = LineTextureMode.Stretch;
            lr.startWidth = laserWidth;
            lr.endWidth = laserWidth * 3f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            lasers.Add(lr);
        }
    }

    static Mesh BuildCone(float length, float angleDeg, int seg)
    {
        float r = Mathf.Tan(angleDeg * 0.5f * Mathf.Deg2Rad) * length;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = 2f * Mathf.PI * i / seg;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 normal = (dir * length - Vector3.forward * r).normalized;
            v.Add(Vector3.zero); n.Add(normal); uv.Add(new Vector2((float)i / seg, 0f));
            v.Add(dir * r + Vector3.forward * length); n.Add(normal); uv.Add(new Vector2((float)i / seg, 1f));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2;
            tri.Add(a); tri.Add(a + 3); tri.Add(a + 1);
        }
        var m = new Mesh { name = "Beam Cone" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateBounds();
        return m;
    }

    void ApplyMood(bool on)
    {
        if (!darkenScene) return;
        if (on && !moodApplied)
        {
            if (mainLight != null)
            {
                savedIntensity = mainLight.intensity; savedColor = mainLight.color; savedUseTemp = mainLight.useColorTemperature;
                mainLight.useColorTemperature = false;
                mainLight.intensity = mainLightIntensity;
                mainLight.color = mainLightColor;
            }
            savedAmbientIntensity = RenderSettings.ambientIntensity;
            savedAmbient = RenderSettings.ambientLight; savedSky = RenderSettings.ambientSkyColor;
            savedEquator = RenderSettings.ambientEquatorColor; savedGround = RenderSettings.ambientGroundColor;
            RenderSettings.ambientIntensity = savedAmbientIntensity * ambientScale;
            RenderSettings.ambientLight = savedAmbient * ambientScale;
            RenderSettings.ambientSkyColor = savedSky * ambientScale;
            RenderSettings.ambientEquatorColor = savedEquator * ambientScale;
            RenderSettings.ambientGroundColor = savedGround * ambientScale;
            moodApplied = true;
        }
        else if (!on && moodApplied)
        {
            if (mainLight != null)
            {
                mainLight.intensity = savedIntensity; mainLight.color = savedColor; mainLight.useColorTemperature = savedUseTemp;
            }
            RenderSettings.ambientIntensity = savedAmbientIntensity;
            RenderSettings.ambientLight = savedAmbient; RenderSettings.ambientSkyColor = savedSky;
            RenderSettings.ambientEquatorColor = savedEquator; RenderSettings.ambientGroundColor = savedGround;
            moodApplied = false;
        }
    }

    void OnDisable() => ApplyMood(false);
    void OnEnable() { if (mpb != null) ApplyMood(true); }

    static Color Pick(Color[] p, int i) => p == null || p.Length == 0 ? Color.white : p[((i % p.Length) + p.Length) % p.Length];

    void Update()
    {
        // ---- beat clock ----
        MusicManager m = MusicManager.Instance;
        float barLen, songT;
        if (m != null && m.CurrentBarLength > 0f) { barLen = m.CurrentBarLength; songT = m.SongTime; }
        else { barLen = 60f / Mathf.Max(1f, fallbackBpm) * beatsPerBar; fallbackClock += Time.deltaTime; songT = fallbackClock; }
        float beatLen = barLen / Mathf.Max(1, beatsPerBar);
        int beat = Mathf.FloorToInt(songT / beatLen);
        int half = Mathf.FloorToInt(songT / (beatLen * 0.5f));
        int bar = Mathf.FloorToInt(songT / barLen);
        if (beat < lastBeat) { lastBeat = beat - 1; lastHalf = half - 1; }   // new track

        bool overdrive = hyped != null && hyped.IsHyped;
        bool buildUp = !overdrive && hyped != null && hyped.Phase == HypedUpManager.HypePhase.Normal
                       && hyped.PhaseTimeLeft <= buildUpBars * barLen;
        hypeBlend = Mathf.MoveTowards(hypeBlend, overdrive ? 1f : 0f, Time.deltaTime * 3f);

        if (beat != lastBeat) { lastBeat = beat; pulse = 1f; }
        if (half != lastHalf)
        {
            lastHalf = half;
            // OVERDRIVE strobe on every beat (not every half beat) so it's punchy but not harsh.
            if (overdrive && half % 2 == 0) { strobeTimer = strobeFlashTime; pulse = 1f; }
        }
        if (buildUp)
        {
            // Strobe gets faster as HYPED UP gets closer.
            float progress = 1f - Mathf.Clamp01(hyped.PhaseTimeLeft / Mathf.Max(0.01f, buildUpBars * barLen));
            float interval = Mathf.Lerp(beatLen, beatLen * 0.25f, progress);
            if (Time.time >= nextBuildStrobe) { strobeTimer = strobeFlashTime; nextBuildStrobe = Time.time + interval; }
        }
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime / Mathf.Max(0.05f, beatLen * 0.8f));
        strobeTimer -= Time.deltaTime;

        CurrentProgram = (Program)((bar / Mathf.Max(1, barsPerProgram)) % 5);
        if (!enableLasers && CurrentProgram == Program.Lasers) CurrentProgram = Program.Sweep;
        float speed = Mathf.Lerp(1f, 2f, hypeBlend) * motionSpeed;
        float B = overallBrightness;
        float pulseK = pulse * beatFlash;   // softened beat flash
        float t = Time.time * sweepSpeed * speed;

        // ---- moving heads ----
        int n = heads.Count;
        for (int i = 0; i < n; i++)
        {
            float k = n == 1 ? 0f : (float)i / (n - 1) - 0.5f;
            float px, pz, level;
            Program prog = overdrive ? Program.Mirror : CurrentProgram;
            switch (prog)
            {
                case Program.Mirror:
                    px = k * size.x * 0.9f * Mathf.Sin(t * 1.3f);
                    pz = Mathf.Sin(t * 1.3f + i) * 0.3f * size.z;
                    level = overdrive ? 0.6f + 0.4f * pulseK : 0.6f + 0.4f * pulseK; break;
                case Program.Chase:
                    px = k * size.x * 0.8f; pz = 0f;
                    level = (half % n) == i ? 1f : 0.25f; break;
                case Program.Pulse:
                    px = Mathf.Sin(t + i) * 0.15f * size.x; pz = Mathf.Cos(t * 0.8f + i) * 0.15f * size.z;
                    level = 0.4f + 0.6f * pulseK; break;
                case Program.Lasers:
                    px = Mathf.Sin(t * 0.5f) * 0.4f * size.x + k * 0.3f * size.x; pz = Mathf.Cos(t * 0.4f) * 0.3f * size.z;
                    level = 0.3f; break;
                default: // Sweep
                    px = Mathf.Sin(t) * 0.4f * size.x + k * 0.3f * size.x; pz = Mathf.Cos(t * 0.8f) * 0.35f * size.z;
                    level = 0.7f + 0.3f * pulseK; break;
            }
            if (buildUp) { px = k * 0.1f * size.x; pz = 0f; level = 0.6f + 0.4f * pulseK; }
            level *= B;   // converge on the centre

            Vector3 target = center + new Vector3(px, 0f, pz);
            Transform h = heads[i];
            h.rotation = Quaternion.Slerp(h.rotation, Quaternion.LookRotation(target - h.position), 1f - Mathf.Exp(-12f * Time.deltaTime));

            Color c = overdrive ? Pick(overdrivePalette, beat + i)
                    : buildUp ? Color.Lerp(Pick(palette, bar), Color.white, 0.6f)
                    : Pick(palette, bar + (prog == Program.Chase ? 0 : i));
            headLights[i].color = c;
            headLights[i].intensity = headLightIntensity * level;
            mpb.SetColor(ColorId, new Color(c.r, c.g, c.b, beamAlpha * level));
            beams[i].SetPropertyBlock(mpb);
        }

        // ---- floor wash ----
        for (int i = 0; i < washes.Count; i++)
        {
            Color c = overdrive ? Pick(overdrivePalette, beat + i) : Pick(palette, bar + i * 2 + 1);
            washes[i].color = c;
            washes[i].intensity = washIntensity * B * (0.5f + 0.5f * pulseK) * (overdrive ? 1.25f : 1f);
        }

        // ---- lasers ----
        bool lasersOn = enableLasers && (overdrive || CurrentProgram == Program.Lasers);
        laserBlend = Mathf.MoveTowards(laserBlend, lasersOn ? 1f : 0f, Time.deltaTime * 4f);
        int ln = lasers.Count;
        for (int j = 0; j < ln; j++)
        {
            LineRenderer lr = lasers[j];
            lr.enabled = laserBlend > 0.01f;
            if (!lr.enabled) continue;
            float f = ln == 1 ? 0.5f : (float)j / (ln - 1);
            float yaw = 180f + Mathf.Lerp(-laserFan, laserFan, f) * 0.5f + Mathf.Sin(t * 1.1f) * 15f;
            float pitch = -Mathf.Lerp(2f, 18f, 0.5f + 0.5f * Mathf.Sin(t * 1.7f + j * 0.4f));
            Vector3 origin = rigBack + Vector3.up * 0.4f;
            Vector3 dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            lr.SetPosition(0, origin);
            lr.SetPosition(1, origin + dir * laserLength);
            Color c = overdrive ? Pick(overdrivePalette, beat + j) : Pick(palette, bar + j);
            c.a = laserAlpha * B * laserBlend * (0.7f + 0.3f * pulseK);
            lr.startColor = c; lr.endColor = c;
        }

        // ---- strobe ----
        strobe.intensity = enableStrobe && strobeTimer > 0f ? strobeIntensity * B : 0f;
    }
}
