using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameOverController : MonoBehaviour
{
    [SerializeField] private int mainMenuBuildIndex;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button exitButton;
    private static GameOverController instance;
    private Canvas gameOverCanvas;

    public static bool IsGameOver { get; private set; }

    private void Awake()
    {
        instance = this;
        IsGameOver = false;
        Time.timeScale = 1f;
        gameOverCanvas = GetComponent<Canvas>();
        gameOverCanvas.enabled = false;
        restartButton.onClick.AddListener(Restart);
        exitButton.onClick.AddListener(ReturnToMainMenu);
    }

    public static void Show()
    {
        if (IsGameOver || NextLevelController.IsLevelComplete || instance == null) return;
        IsGameOver = true;
        Time.timeScale = 0f;
        instance.gameOverCanvas.enabled = true;
    }

    public void Restart()
    {
        string currentScene = SceneManager.GetActiveScene().path;
        IsGameOver = false;
        Time.timeScale = 1f;
        if (!Application.CanStreamedLevelBeLoaded(currentScene))
        {
            Debug.LogError($"Cannot restart scene because it is not in Build Settings: {currentScene}");
            return;
        }

        SceneManager.LoadScene(currentScene);
    }

    public void ReturnToMainMenu()
    {
        IsGameOver = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuBuildIndex);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
