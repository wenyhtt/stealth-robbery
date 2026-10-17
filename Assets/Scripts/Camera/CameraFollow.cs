using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform player;

    [Header("Follow Settings")]
    public Vector3 offset = new Vector3(0, 5, -5);

    private void LateUpdate()
    {
        if (player == null) return;

        // Calculate desired position based on player's position and the offset
        Vector3 desiredPosition = player.position + offset;

        // Set position directly to avoid dizzy smoothing effects
        transform.position = desiredPosition;

        // Look at the player to keep them in the center of the screen
        transform.LookAt(player);
    }
}
