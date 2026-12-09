using System.Collections;
using UnityEngine;

// Afterimage trail: the number of snapshots and the time between them come from the dash distance.
// Snapshots are spread evenly over the dash and each one fades out. Based on the dashtrailplayer reference script.
public class DashTrail : MonoBehaviour
{
    [Header("Trail")]
    [Tooltip("Distance (metres) between snapshots. Copies = dash distance / spacing.")]
    public float spacing = 0.4f;
    public int minCopies = 1;
    public int maxCopies = 15;
    public float meshDestroyDelay = 0.4f;   // lifetime of each snapshot
    public Material mat;                    // transparent material for the afterimages

    [Header("Fade")]
    [Tooltip("Float property to fade (e.g. _Alpha). Leave empty to fade the colour's alpha instead.")]
    public string shaderVarRef = "";
    public float shaderFadeRate = 0.1f;      // amount removed each fade step
    public float shaderFadeRefreshRate = 0.03f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    SkinnedMeshRenderer[] skinnedMeshRenderers;
    Coroutine trailRoutine;

    // Last dash's numbers, for checking in the Inspector or tests.
    public int LastCopyCount { get; private set; }
    public float LastInterval { get; private set; }

    // Call this when a dash starts, with where it starts, where it ends and how long it takes.
    public void Play(Vector3 from, Vector3 to, float dashDuration)
    {
        if (mat == null || !isActiveAndEnabled) return;

        Vector3 d = to - from;
        d.y = 0f;
        float distance = d.magnitude;

        int copies = Mathf.Clamp(Mathf.RoundToInt(distance / Mathf.Max(0.01f, spacing)),
                                 Mathf.Max(1, minCopies), Mathf.Max(1, maxCopies));
        float interval = Mathf.Max(0f, dashDuration) / copies;

        LastCopyCount = copies;
        LastInterval = interval;

        // A new dash replaces the previous trail's remaining spawns (old copies still fade out).
        if (trailRoutine != null) StopCoroutine(trailRoutine);
        trailRoutine = StartCoroutine(TrailRoutine(copies, interval));
    }

    IEnumerator TrailRoutine(int copies, float interval)
    {
        if (skinnedMeshRenderers == null)
            skinnedMeshRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();

        for (int i = 0; i < copies; i++)
        {
            foreach (SkinnedMeshRenderer smr in skinnedMeshRenderers)
                if (smr != null && smr.enabled) SpawnSnapshot(smr);
            if (i < copies - 1) yield return new WaitForSeconds(interval);
        }
        trailRoutine = null;
    }

    void SpawnSnapshot(SkinnedMeshRenderer smr)
    {
        GameObject obj = new GameObject("DashTrail_Snapshot");
        obj.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);

        // The baked pose already carries the character's scale through its bones,
        // so the snapshot itself stays at scale 1 (adding scale again shrinks or grows it).
        Mesh mesh = new Mesh();
        smr.BakeMesh(mesh, false);
        obj.transform.localScale = Vector3.one;

        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        Material instance = new Material(mat);
        mr.sharedMaterial = instance;

        // The fade runs on this player, so it keeps going after the snapshot is spawned.
        StartCoroutine(Fade(instance));
        StartCoroutine(Cleanup(obj, mesh, instance, meshDestroyDelay));
    }

    IEnumerator Fade(Material m)
    {
        bool useFloat = !string.IsNullOrEmpty(shaderVarRef) && m.HasProperty(shaderVarRef);
        int colorId = m.HasProperty(BaseColorId) ? BaseColorId : ColorId;
        float value = useFloat ? m.GetFloat(shaderVarRef) : m.GetColor(colorId).a;

        while (value > 0f && m != null)
        {
            value = Mathf.Max(0f, value - shaderFadeRate);
            if (useFloat) m.SetFloat(shaderVarRef, value);
            else { Color c = m.GetColor(colorId); c.a = value; m.SetColor(colorId, c); }
            yield return new WaitForSeconds(shaderFadeRefreshRate);
        }
    }

    // Destroy the object together with its baked mesh and material copy so they don't pile up.
    IEnumerator Cleanup(GameObject obj, Mesh mesh, Material m, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null) Destroy(obj);
        if (mesh != null) Destroy(mesh);
        if (m != null) Destroy(m);
    }
}
