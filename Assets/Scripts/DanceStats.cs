using UnityEngine;
using UnityEngine.SceneManagement;

public class DanceStats : MonoBehaviour
{
    public int health = 5;
    public int score;
    public int scoreMultiplier = 1;
    bool reloading;

    void Update()
    {
        if (health <= 0 && !reloading)
        {
            reloading = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
