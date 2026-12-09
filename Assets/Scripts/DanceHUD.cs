using UnityEngine;
using TMPro;

public class DanceHUD : MonoBehaviour
{
    public DanceStats stats;
    public DanceFloor floor;
    public TMP_Text scoreText;
    public TMP_Text healthText;

    void Update()
    {
        bool hypedUp = floor != null && floor.hyped != null && floor.hyped.IsHyped;
        scoreText.text = hypedUp
            ? $"Score: {stats.score:N0}  HYPED UP!"
            : $"Score: {stats.score:N0}";
        healthText.text = $"Health: {stats.health}";
    }
}
