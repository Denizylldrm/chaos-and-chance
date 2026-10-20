using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Takip Edilecek Nokta")]
    public Transform target;

    [Header("Kamera Ayarlarý")]
    [Tooltip("Kameranýn karaktere olan uzaklýðý")]
    public float distance = 6.5f;

    [Tooltip("Fare hassasiyeti")]
    public float mouseSensitivity = 3f;

    [Tooltip("Yukarý/Aþaðý bakma açý sýnýrlarý")]
    public float minVerticalAngle = -15f;
    public float maxVerticalAngle = 60f;

    [Tooltip("Kamera dönüþ yumuþaklýðý")]
    public float smoothTime = 0.04f;

    private float yaw;
    private float pitch;
    private Vector3 currentRotation;
    private Vector3 smoothVelocity;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);

        currentRotation = Vector3.SmoothDamp(currentRotation, new Vector3(pitch, yaw), ref smoothVelocity, smoothTime);
        transform.eulerAngles = currentRotation;

        transform.position = target.position - transform.forward * distance;

        // Kameranýn Y pozisyonu zeminin (0.3f) altýna inmesin
        if (transform.position.y < 0.3f)
        {
            transform.position = new Vector3(transform.position.x, 0.3f, transform.position.z);
        }

    }
}