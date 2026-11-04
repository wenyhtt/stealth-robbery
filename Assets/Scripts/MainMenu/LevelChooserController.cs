using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LevelChooserController : MonoBehaviour
{
    public void SelectLevel(int levelNumber)
    {
        string sceneName = $"Level{levelNumber}";
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Cannot load level because it is not in Build Settings: {sceneName}", this);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
