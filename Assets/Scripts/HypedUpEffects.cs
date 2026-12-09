using UnityEngine;

// Turns effect objects on for HYPED UP and off again when it ends.
// 'effects' appear when HYPED UP starts; 'earlyEffects' appear 'earlyLeadTime' seconds before it.
public class HypedUpEffects : MonoBehaviour
{
    public HypedUpManager hyped;

    [Header("Start with HYPED UP")]
    public GameObject[] effects;

    [Header("Start before HYPED UP")]
    public GameObject[] earlyEffects;
    [Tooltip("Seconds before HYPED UP that the early effects start.")]
    public float earlyLeadTime = 1.5f;

    bool shown, earlyShown;

    void Awake()
    {
        if (hyped == null) hyped = FindAnyObjectByType<HypedUpManager>();
        // Force both groups hidden at the start.
        shown = true; SetShown(effects, false, ref shown);
        earlyShown = true; SetShown(earlyEffects, false, ref earlyShown);
    }

    void Update()
    {
        bool isHyped = hyped != null && hyped.IsHyped;
        bool aboutToHype = hyped != null &&
                           hyped.Phase == HypedUpManager.HypePhase.Normal &&
                           hyped.PhaseTimeLeft <= earlyLeadTime;

        if (isHyped != shown) SetShown(effects, isHyped, ref shown);

        bool wantEarly = isHyped || aboutToHype;
        if (wantEarly != earlyShown) SetShown(earlyEffects, wantEarly, ref earlyShown);
    }

    static void SetShown(GameObject[] list, bool on, ref bool state)
    {
        state = on;
        if (list == null) return;
        foreach (GameObject fx in list)
        {
            if (fx == null) continue;
            fx.SetActive(on);
            if (on)
                foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>())
                    ps.Play(true);
        }
    }
}
