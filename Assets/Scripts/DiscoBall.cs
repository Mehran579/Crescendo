using System.Collections.Generic;
using UnityEngine;

// Disco ball: a mirror-tiled sphere that spins and throws coloured spot lights across the floor.
// Builds its tiles and lights at start. Pulses on each music bar and goes wild during HYPED UP.
public class DiscoBall : MonoBehaviour
{
    [Header("Ball")]
    [Tooltip("Off: no physical ball, only the spinning light beams.")]
    public bool showBall = true;
    public float radius = 0.6f;
    [Tooltip("Rows of mirror tiles from top to bottom.")]
    [Range(6, 30)] public int tileRows = 16;
    public float tileGap = 0.15f;              // fraction of each tile left empty
    public Material mirrorMaterial;
    public Material coreMaterial;
    public float spinSpeed = 30f;              // degrees per second

    [Header("Beams (spot lights from the ball)")]
    [Range(0, 8)] public int beamCount = 6;
    public float beamIntensity = 25f;
    public float beamRange = 14f;
    public float beamAngle = 22f;
    [Tooltip("How far below horizontal the beams point (degrees).")]
    public float beamTilt = 50f;
    public Color[] beamColors =
    {
        new Color(1f, 0.15f, 0.6f), new Color(0.2f, 0.6f, 1f), new Color(0.6f, 0.2f, 1f),
        new Color(0.1f, 1f, 0.8f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.3f, 0.2f)
    };
    public float colorCycleSpeed = 0.15f;

    [Header("Music")]
    [Tooltip("Flash brighter on every music bar.")]
    public bool pulseOnBars = true;
    public float pulseBoost = 0.8f;            // +80% at the start of each bar
    [Tooltip("During HYPED UP: spin this many times faster and boost the lights.")]
    public float hypedSpinMultiplier = 3f;
    public float hypedIntensityMultiplier = 1.6f;
    public HypedUpManager hyped;

    Transform spinner;
    readonly List<Light> beams = new List<Light>();
    float colorT;
    float pulse;
    int lastBar = -1;
    float hypeBlend;

    void Start()
    {
        if (hyped == null) hyped = FindAnyObjectByType<HypedUpManager>();
        spinner = new GameObject("Spinner").transform;
        spinner.SetParent(transform, false);
        if (showBall) BuildBall();
        BuildBeams();
    }

    void BuildBall()
    {
        // Dark core so gaps between tiles look like grout.
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Core";
        Destroy(core.GetComponent<Collider>());
        core.transform.SetParent(spinner, false);
        core.transform.localScale = Vector3.one * radius * 2f * 0.98f;
        if (coreMaterial != null) core.GetComponent<Renderer>().sharedMaterial = coreMaterial;

        // Mirror tiles in latitude rings; each ring gets as many tiles as fit its circumference.
        float rowAngle = 180f / tileRows;
        float tileSize = radius * Mathf.Deg2Rad * rowAngle * (1f - tileGap);
        for (int r = 0; r < tileRows; r++)
        {
            float lat = -90f + rowAngle * (r + 0.5f);
            float ringRadius = radius * Mathf.Cos(lat * Mathf.Deg2Rad);
            int count = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * ringRadius / (radius * Mathf.Deg2Rad * rowAngle)));
            float offset = (r % 2) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float lon = 360f * (i + offset) / count;
                Quaternion q = Quaternion.Euler(0f, lon, 0f) * Quaternion.Euler(-lat, 0f, 0f);
                Vector3 normal = q * Vector3.forward;

                GameObject t = GameObject.CreatePrimitive(PrimitiveType.Quad);
                t.name = "Mirror";
                Destroy(t.GetComponent<Collider>());
                t.transform.SetParent(spinner, false);
                t.transform.localPosition = normal * radius;
                t.transform.localRotation = Quaternion.LookRotation(-normal, q * Vector3.up); // quad faces -Z
                t.transform.localScale = new Vector3(tileSize, tileSize, 1f);
                var rend = t.GetComponent<Renderer>();
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (mirrorMaterial != null) rend.sharedMaterial = mirrorMaterial;
            }
        }
    }

    void BuildBeams()
    {
        for (int i = 0; i < beamCount; i++)
        {
            var go = new GameObject($"Beam {i + 1}");
            go.transform.SetParent(spinner, false);
            go.transform.localRotation = Quaternion.Euler(beamTilt, 360f * i / beamCount, 0f);
            go.transform.localPosition = go.transform.localRotation * Vector3.forward * radius;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = beamRange;
            l.spotAngle = beamAngle;
            l.innerSpotAngle = beamAngle * 0.5f;
            l.intensity = beamIntensity;
            l.shadows = LightShadows.None;
            l.color = beamColors.Length > 0 ? beamColors[i % beamColors.Length] : Color.white;
            beams.Add(l);
        }
    }

    void Update()
    {
        bool isHyped = hyped != null && hyped.IsHyped;
        hypeBlend = Mathf.MoveTowards(hypeBlend, isHyped ? 1f : 0f, Time.deltaTime * 2f);

        float spin = spinSpeed * Mathf.Lerp(1f, hypedSpinMultiplier, hypeBlend);
        spinner.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);

        // Beat pulse from the music's bars.
        MusicManager m = MusicManager.Instance;
        if (pulseOnBars && m != null && m.CurrentBarLength > 0f)
        {
            int bar = Mathf.FloorToInt(m.SongTime / m.CurrentBarLength);
            if (bar != lastBar) { lastBar = bar; pulse = 1f; }
        }
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 3f);

        float intensity = beamIntensity * (1f + pulseBoost * pulse) * Mathf.Lerp(1f, hypedIntensityMultiplier, hypeBlend);

        // Colours drift round the palette (faster when HYPED UP).
        colorT += Time.deltaTime * colorCycleSpeed * Mathf.Lerp(1f, hypedSpinMultiplier, hypeBlend);
        int n = beamColors.Length;
        for (int i = 0; i < beams.Count; i++)
        {
            beams[i].intensity = intensity;
            if (n == 0) continue;
            float p = Mathf.Repeat(colorT + (float)i / beams.Count, 1f) * n;
            int a = Mathf.FloorToInt(p) % n;
            beams[i].color = Color.Lerp(beamColors[a], beamColors[(a + 1) % n], p - Mathf.Floor(p));
        }
    }

    void OnDrawGizmos()
    {
        if (!showBall) return;
        Gizmos.color = new Color(0.8f, 0.8f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
