using UnityEngine;

public class RoomView : MonoBehaviour
{
    // Cameras
    public GameObject overviewCamera; // Current Main Camera
    public GameObject firstPersonPlayer; // Player capsule
    public GameObject uiCanvas; // Hide UI when walking

    public GameObject crosshairObject;

    public Transform currentSpawnPoint;

    // Camera Transition
    private Transform targetCameraTransform;
    private bool isTransitioning = false;
    private float transitionSpeed = 5f;

    void Start()
    {
        // Start with FPV disabled
        EnableOverview();
    }

    void Update()
    {
        // Press Escape to exit First Person View
        if (Input.GetKeyDown(KeyCode.Escape) && firstPersonPlayer.activeSelf)
        {
            EnableOverview();
        }

        // Handle smooth camera transition
        if (isTransitioning && targetCameraTransform != null)
        {
            SmoothCameraTransition();
        }
    }
    public void PositionOverviewCamera(Transform target, bool smooth = true, float speed = 5f)
    {
        if (target == null || overviewCamera == null) return;
        if (smooth)
        {
            // Start smooth transition
            targetCameraTransform = target;
            transitionSpeed = speed;
            isTransitioning = true;
        }
        else
        {
            // Instant positioning
            overviewCamera.transform.position = target.position;
            overviewCamera.transform.rotation = target.rotation;
            isTransitioning = false;
        }
    }
    private void SmoothCameraTransition()
    {
        Transform camTransform = overviewCamera.transform;

        // Smoothly move position
        camTransform.position = Vector3.Lerp(
            camTransform.position,
            targetCameraTransform.position,
            Time.deltaTime * transitionSpeed
            );
        // Smoothly rotate
        camTransform.rotation = Quaternion.Slerp(
            camTransform.rotation,
            targetCameraTransform.rotation,
            Time.deltaTime * transitionSpeed
            );

        // Stop transitioning when close enough
        float distance = Vector3.Distance(camTransform.position, targetCameraTransform.position);
        float angleDiff = Quaternion.Angle(camTransform.rotation, targetCameraTransform.rotation);

        if (distance < 0.01f && angleDiff < 0.1f)
        {
            camTransform.position = targetCameraTransform.position;
            camTransform.rotation = targetCameraTransform.rotation;
            isTransitioning = false;
        }
    }
        public void EnableFirstPerson()
    {
        if (currentSpawnPoint != null)
        {  
            firstPersonPlayer.transform.position = currentSpawnPoint.position;
            firstPersonPlayer.transform.rotation = currentSpawnPoint.rotation;
        }
        else
        {
            Debug.LogWarning("No Spawn Point yet!");
        }
        
        overviewCamera.SetActive(false);
        firstPersonPlayer.SetActive(true);

        if (crosshairObject != null) crosshairObject.SetActive(true);

        // Lock cursor to center of screen to avoid fly off
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Hide the button while walking
        uiCanvas.SetActive(false);
    }
    public void EnableOverview()
    {
        firstPersonPlayer.SetActive(false);
        overviewCamera.SetActive(true);

        // Hide crosshair in Overview
        if (crosshairObject != null) crosshairObject.SetActive(false);
        // Unlock cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Unhide the button
        uiCanvas.SetActive(true);
    }
    public void SetSpawnPoint(Transform newSpawn)
    {
        currentSpawnPoint = newSpawn;
    }
    public void StopTransition()
    {
        isTransitioning = false;
    }
}
