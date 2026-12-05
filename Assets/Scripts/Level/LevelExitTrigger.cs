using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public sealed class LevelExitTrigger : MonoBehaviour
{
    [Header("Next Level Target")]
    [Tooltip("Scene name to load (e.g. Level2, MainMenu). Takes priority over build index if set.")]
    [SerializeField] private string nextSceneName = string.Empty;

    [Tooltip("Fallback build index to load if Next Scene Name is empty (-1 = unused).")]
    [SerializeField] private int nextSceneBuildIndex = -1;

    [Header("Detection")]
    [SerializeField] private string playerTag = "Player";

    private bool hasTriggered;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
        {
            Debug.LogWarning($"LevelExitTrigger on '{name}' requires Collider.isTrigger = true. Enabling it automatically.", this);
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered || GameOverController.IsGameOver || NextLevelController.IsLevelComplete) return;
        if (!IsPlayer(other)) return;

        TriggerNextLevel();
    }

    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag)) return true;
        return other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag);
    }

    private void TriggerNextLevel()
    {
        string trimmedName = nextSceneName != null ? nextSceneName.Trim() : string.Empty;

        if (!string.IsNullOrEmpty(trimmedName))
        {
            if (!Application.CanStreamedLevelBeLoaded(trimmedName))
            {
                Debug.LogError($"Cannot load scene '{trimmedName}' because it is not in Build Settings.", this);
                return;
            }

            hasTriggered = true;
            if (!NextLevelController.TryShow(trimmedName, nextSceneBuildIndex))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(trimmedName);
            }
            return;
        }

        if (nextSceneBuildIndex >= 0)
        {
            if (nextSceneBuildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogError($"Cannot load build index {nextSceneBuildIndex}: out of Build Settings range.", this);
                return;
            }

            hasTriggered = true;
            if (!NextLevelController.TryShow(string.Empty, nextSceneBuildIndex))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(nextSceneBuildIndex);
            }
            return;
        }

        Debug.LogError($"LevelExitTrigger on '{name}' has no target scene configured.", this);
    }

    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        if (col is BoxCollider box)
        {
            Gizmos.color = new Color(0f, 1f, 0.35f, 0.2f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0f, 1f, 0.35f, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else
        {
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(0f, 1f, 0.35f, 0.9f);
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
        }
    }
}
