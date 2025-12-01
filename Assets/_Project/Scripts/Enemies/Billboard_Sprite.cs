using UnityEngine;

/// <summary>
/// Makes sprite always face the camera (billboard effect)
/// Attach to the sprite GameObject
/// </summary>
public class BillboardSprite : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool lockYAxis = true; // Keep upright

    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (mainCamera == null)
            return;

        if (lockYAxis)
        {
            // Face camera but stay upright
            Vector3 directionToCamera = mainCamera.transform.position - transform.position;
            directionToCamera.y = 0; // Lock Y axis

            if (directionToCamera.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(-directionToCamera);
            }
        }
        else
        {
            // Full billboard - always face camera
            transform.LookAt(mainCamera.transform);
            transform.Rotate(0, 180, 0); // Flip to face forward
        }
    }
}