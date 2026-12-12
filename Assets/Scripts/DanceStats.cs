using UnityEngine;
using UnityEngine.SceneManagement;

public class DanceStats : MonoBehaviour
{
    public int health = 5;
    public int score;
    public int scoreMultiplier = 1;

    [Header("Survival score")]
    public DanceFloor floor;
    [Tooltip("Points per second at level 1, normal speed.")]
    public float basePointsPerSecond = 2f;
    [Tooltip("Extra rate added per level above 1 (0.15 = +15% per level).")]
    public float levelRateBonus = 0.15f;

    public float PointsPerSecond { get; private set; }

    float scoreExact;
    bool reloading;

    [Header("Game over")]
    [Tooltip("Panel shown when the players die. Empty = found automatically; if none, the scene restarts like before.")]
    public GameOverPanel gameOverPanel;
    [Tooltip("Seconds to let the die animation play before the panel appears.")]
    public float panelDelay = 1.2f;

    public bool IsDead { get; private set; }
    // Seconds survived since the floor started running patterns.
    public float TimeSurvived { get; private set; }

    void Awake()
    {
        if (floor == null) floor = FindAnyObjectByType<DanceFloor>();
        if (gameOverPanel == null) gameOverPanel = FindAnyObjectByType<GameOverPanel>(FindObjectsInactive.Include);
    }

    void Die()
    {
        IsDead = true;
        health = 0;
        // Both players: play the die animation and stop all control.
        foreach (DancePlayer p in FindObjectsByType<DancePlayer>(FindObjectsSortMode.None))
        {
            Animator anim = p.GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("die");
            var kb = p.GetComponent<PlayerControllerKeyboard>(); if (kb != null) kb.enabled = false;
            var ms = p.GetComponent<PlayerControllerMouse>(); if (ms != null) ms.enabled = false;
            p.enabled = false;
            Rigidbody rb = p.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        }
        if (gameOverPanel != null) gameOverPanel.Show(score, TimeSurvived, panelDelay);
        else { reloading = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    }

    void Update()
    {
        if (IsDead || reloading) return;
        if (health <= 0) { Die(); return; }

        // Score only climbs once the floor has started running patterns.
        if (floor != null && floor.CurrentPhase != DanceFloor.Phase.Idle)
        {
            // Rate grows with level and with game speed: HYPED UP multiplies it by its speed multiplier.
            float levelFactor = 1f + levelRateBonus * (floor.CurrentLevel - 1);
            PointsPerSecond = basePointsPerSecond * levelFactor * floor.SpeedFactor * Mathf.Max(1, scoreMultiplier);
            scoreExact += PointsPerSecond * Time.deltaTime;
            TimeSurvived += Time.deltaTime;
            score = Mathf.FloorToInt(scoreExact);
        }
        else PointsPerSecond = 0f;
    }
}
