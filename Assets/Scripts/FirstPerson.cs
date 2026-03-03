using System.Runtime.CompilerServices;
using UnityEngine;

public class FirstPerson : MonoBehaviour
{
    public CharacterController controller;
    public float speed = 10f;
    public float sprintMultiplier = 2f;
    public float mouseSensitivity = 100f;
    public Transform playerCamera;

    float xRotation = 0f;

    void Start()
    {
        if (controller == null) controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        // Mouse Look Logic
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f); // Prevents looking too far up / down

        playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);

        // WASD Movement Logic
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 move = transform.right * x + transform.forward * z;

        // Check is Shift is pressed
        float currentSpeed = speed;
        if (Input.GetKey(KeyCode.LeftShift))
        {
            currentSpeed *= sprintMultiplier;
        }
        controller.Move(move * currentSpeed * Time.deltaTime);

        // Simple Gravity
        controller.Move(Vector3.down * 9.81f * Time.deltaTime);
    }
}
