using UnityEngine;

// Small camera shake. Applied in LateUpdate on top of wherever other scripts
// (e.g. CameraViewToggle) put the camera this frame, so it never drifts.
[DefaultExecutionOrder(1000)]
public class CameraShake : MonoBehaviour
{
    [Tooltip("How fast the shake jitters.")]
    public float frequency = 25f;

    float timeLeft, duration, strength;
    Vector3 applied;     // offset added last frame
    Vector3 lastWritten; // camera position we left last frame
    float seed;

    void Awake() => seed = Random.value * 100f;

    public void Shake(float seconds, float amount)
    {
        // A new shake never makes a stronger running one weaker.
        if (amount >= strength * (timeLeft / Mathf.Max(0.0001f, duration)))
        {
            duration = Mathf.Max(0.0001f, seconds);
            timeLeft = duration;
            strength = amount;
        }
    }

    void LateUpdate()
    {
        // If nothing else moved the camera since last frame, take our old offset back off.
        // If something did (e.g. CameraViewToggle), its new position is already clean.
        if (applied != Vector3.zero && transform.position == lastWritten)
            transform.position -= applied;
        applied = Vector3.zero;
        if (timeLeft <= 0f) return;

        timeLeft -= Time.unscaledDeltaTime;
        float fade = Mathf.Clamp01(timeLeft / duration);
        float t = Time.unscaledTime * frequency;
        Vector3 local = new Vector3(
            Mathf.PerlinNoise(seed, t) - 0.5f,
            Mathf.PerlinNoise(seed + 10f, t) - 0.5f,
            0f) * (2f * strength * fade * fade);
        applied = transform.rotation * local;   // shake across the screen, not toward it
        transform.position += applied;
        lastWritten = transform.position;
    }

    void OnDisable()
    {
        if (transform.position == lastWritten) transform.position -= applied;
        applied = Vector3.zero;
        timeLeft = 0f;
    }
}
