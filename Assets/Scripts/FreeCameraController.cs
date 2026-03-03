using UnityEngine;

public class FreeCameraController : MonoBehaviour
{
    public float moveSpeed = 3f;
    public float lookSpeed = 2f;

    private float rotX = 0f;

    void Update()
    {
        // Movement (WASD)
        float moveX = Input.GetAxis("Horizontal") * moveSpeed * Time.deltaTime;
        float moveZ = Input.GetAxis("Vertical") * moveSpeed * Time.deltaTime;

        transform.Translate(moveX, 0, moveZ);

        // Mouse look
        float mouseX = Input.GetAxis("Mouse X") * lookSpeed;
        float mouseY = Input.GetAxis("Mouse Y") * lookSpeed;

        rotX -= mouseY;
        rotX = Mathf.Clamp(rotX, -80f, 80f);

        transform.localRotation = Quaternion.Euler(rotX, 0, 0);
        transform.parent.Rotate(Vector3.up * mouseX);
    }
}
