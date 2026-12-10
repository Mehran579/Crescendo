using UnityEngine;
using TMPro;

public class DanceHUD : MonoBehaviour
{
    public DanceStats stats;
    public DanceFloor floor;
    public TMP_Text scoreText;
    public TMP_Text scoreText2;
    public TMP_Text healthText;
    public TMP_Text healthText2;

    void Update()
    {
        bool hypedUp = floor != null && floor.hyped != null && floor.hyped.IsHyped;
        scoreText.text = $"{stats.score:N0}";
        scoreText2.text = $"{stats.score:N0}";
        healthText.text = $"{stats.health}";
        healthText2.text = $"{stats.health}";
    }
}
