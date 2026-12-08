using UnityEngine;
using TMPro;

public class DanceHUD : MonoBehaviour
{
    public DanceStats stats;
    public TMP_Text scoreText;
    public TMP_Text healthText;

    void Update()
    {
        scoreText.text = $"Score: {stats.score}";
        healthText.text = $"Health: {stats.health}";
    }
}