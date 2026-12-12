using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Play button: shows the controls panel for a moment, then loads the game.
public class SceneLoader : MonoBehaviour
{
    [Tooltip("Controls / tutorial panel shown before the game loads. Empty = load straight away.")]
    public GameObject tutorialPanel;
    [Tooltip("Seconds the tutorial stays up before the game starts.")]
    public float tutorialTime = 1.5f;
    [Tooltip("Build index of the game scene.")]
    public int gameSceneIndex = 1;

    bool loading;

    void Awake()
    {
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
    }

    public void OnClick()
    {
        if (loading) return;
        loading = true;
        StartCoroutine(ShowThenLoad());
    }

    IEnumerator ShowThenLoad()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
            // Load in the background while the tutorial is up, so the game starts right on time.
            AsyncOperation op = SceneManager.LoadSceneAsync(gameSceneIndex);
            op.allowSceneActivation = false;
            yield return new WaitForSecondsRealtime(tutorialTime);
            op.allowSceneActivation = true;
        }
        else SceneManager.LoadScene(gameSceneIndex);
    }
}
