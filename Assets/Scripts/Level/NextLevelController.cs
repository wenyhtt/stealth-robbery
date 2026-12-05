using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class NextLevelController : MonoBehaviour
{
    [SerializeField] private int mainMenuBuildIndex;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Text nextLevelButtonText;

    private static NextLevelController instance;
    private Canvas nextLevelCanvas;
    private string pendingSceneName = string.Empty;
    private int pendingBuildIndex = -1;

    public static bool IsLevelComplete { get; private set; }

    private void Awake()
    {
        instance = this;
        IsLevelComplete = false;
        Time.timeScale = 1f;
        nextLevelCanvas = GetComponent<Canvas>();
        nextLevelCanvas.enabled = false;
        nextLevelButton.onClick.AddListener(LoadNextLevel);
        exitButton.onClick.AddListener(ReturnToMainMenu);
    }

    public static bool TryShow(string sceneName, int buildIndex)
    {
        if (IsLevelComplete || GameOverController.IsGameOver || instance == null) return false;

        IsLevelComplete = true;
        Time.timeScale = 0f;
        instance.pendingSceneName = sceneName != null ? sceneName.Trim() : string.Empty;
        instance.pendingBuildIndex = buildIndex;

        if (instance.nextLevelButtonText != null)
        {
            bool isFinalToMenu = instance.pendingBuildIndex == instance.mainMenuBuildIndex &&
                                 (string.IsNullOrEmpty(instance.pendingSceneName) ||
                                  instance.pendingSceneName == "MainMenu");
            instance.nextLevelButtonText.text = isFinalToMenu ? "Main Menu" : "Next Level";
        }

        instance.nextLevelCanvas.enabled = true;
        return true;
    }

    public void LoadNextLevel()
    {
        IsLevelComplete = false;
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(pendingSceneName))
        {
            if (!Application.CanStreamedLevelBeLoaded(pendingSceneName))
            {
                Debug.LogError($"Cannot load scene '{pendingSceneName}' because it is not in Build Settings.", this);
                return;
            }

            SceneManager.LoadScene(pendingSceneName);
            return;
        }

        if (pendingBuildIndex >= 0 && pendingBuildIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(pendingBuildIndex);
            return;
        }

        Debug.LogError("NextLevelController has no valid target scene configured.", this);
    }

    public void ReturnToMainMenu()
    {
        IsLevelComplete = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuBuildIndex);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
