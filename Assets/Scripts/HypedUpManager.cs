using UnityEngine;

// HYPED UP cycle: normal play for 'normalDuration', then HYPED UP for 'hypedDuration',
// then a cool-down, then the normal countdown starts again.
public class HypedUpManager : MonoBehaviour
{
    [Header("Cycle (seconds)")]
    public float normalDuration = 19.35f;
    public float hypedDuration = 10f;
    public float cooldownDuration = 5.48f;

    [Header("HYPED UP Effect")]
    [Tooltip("How much faster tile patterns run while HYPED UP (2 = twice as fast).")]
    public float speedMultiplier = 2f;

    public enum HypePhase { Normal, Hyped, Cooldown }
    public HypePhase Phase { get; private set; } = HypePhase.Normal;
    public bool IsHyped => Phase == HypePhase.Hyped;
    public float PhaseTimeLeft => Mathf.Max(0f, phaseEnd - timer);

    public System.Action<bool> OnHypedChanged;

    public float timer;   // time spent in the current phase
    float phaseEnd;

    void Start() => Enter(HypePhase.Normal);

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < phaseEnd) return;

        switch (Phase)
        {
            case HypePhase.Normal: Enter(HypePhase.Hyped); break;
            case HypePhase.Hyped: Enter(HypePhase.Cooldown); break;
            default: Enter(HypePhase.Normal); break;
        }
    }

    void Enter(HypePhase p)
    {
        bool wasHyped = IsHyped;
        Phase = p;
        timer = 0f;
        phaseEnd = p switch
        {
            HypePhase.Normal => normalDuration,
            HypePhase.Hyped => hypedDuration,
            _ => cooldownDuration
        };
        if (wasHyped != IsHyped) OnHypedChanged?.Invoke(IsHyped);
    }
}
