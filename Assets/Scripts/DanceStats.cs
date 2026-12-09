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

    void Awake()
    {
        if (floor == null) floor = FindAnyObjectByType<DanceFloor>();
    }

    void Update()
    {
        if (health <= 0 && !reloading)
        {
            reloading = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
        if (reloading) return;

        // Score only climbs once the floor has started running patterns.
        if (floor != null && floor.CurrentPhase != DanceFloor.Phase.Idle)
        {
            // Rate grows with level and with game speed: HYPED UP multiplies it by its speed multiplier.
            float levelFactor = 1f + levelRateBonus * (floor.CurrentLevel - 1);
            PointsPerSecond = basePointsPerSecond * levelFactor * floor.SpeedFactor * Mathf.Max(1, scoreMultiplier);
            scoreExact += PointsPerSecond * Time.deltaTime;
            score = Mathf.FloorToInt(scoreExact);
        }
        else PointsPerSecond = 0f;
    }
}
