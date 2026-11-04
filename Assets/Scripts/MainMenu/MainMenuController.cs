using System.Collections;
using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private GameObject levelChooserCanvas;

    private bool isTransitioning;

    private void Awake()
    {
        Time.timeScale = 1f;
        Animator animator = playerTransform != null ? playerTransform.GetComponentInChildren<Animator>() : null;
        if (animator != null) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
    }

    public void Play()
    {
        if (isTransitioning) return;

        if (playerTransform == null || mainMenuCanvas == null || levelChooserCanvas == null)
        {
            Debug.LogError("Assign the player and both canvases on MainMenuController.", this);
            return;
        }

        isTransitioning = true;
        StartCoroutine(TransitionToLevelChooser());
    }

    private IEnumerator TransitionToLevelChooser()
    {
        const float duration = 1f;
        Vector3 cameraStart = transform.position;
        Vector3 cameraTarget = new Vector3(4f, cameraStart.y, cameraStart.z);
        Vector3 playerEuler = playerTransform.eulerAngles;
        Quaternion playerStart = playerTransform.rotation;
        Quaternion playerTarget = Quaternion.Euler(playerEuler.x, 120f, playerEuler.z);
        float elapsed = 0f;

        mainMenuCanvas.SetActive(false);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            transform.position = Vector3.Lerp(cameraStart, cameraTarget, t);
            playerTransform.rotation = Quaternion.Slerp(playerStart, playerTarget, t);
            yield return null;
        }

        transform.position = cameraTarget;
        playerTransform.rotation = playerTarget;
        levelChooserCanvas.SetActive(true);
        isTransitioning = false;
    }
}
